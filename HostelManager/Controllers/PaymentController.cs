using System.Security.Claims;
using HostelManager.Data;
using HostelManager.Models;
using HostelManager.Models.ViewModels;
using HostelManager.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HostelManager.Controllers;

// Handles Student payment requests (Pay, MyPayments) and Owner approvals (Index, Details, Approve, Reject),
// plus protected screenshot serving (BR7, BR9-BR12, BR16, BR20-BR21, BR26).
[Authorize]
public class PaymentController : Controller
{
    private readonly HostelDbContext _context;
    private readonly IWebHostEnvironment _env;

    public PaymentController(HostelDbContext context, IWebHostEnvironment env)
    {
        _context = context;
        _env = env;
    }

    // Gets the logged-in user's Identity UserId from the login cookie (Rule 4.14).
    private string GetUserId()
    {
        return User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
    }

    // Helper: finds the currently logged-in Student by Student.UserId (BR7).
    private Student? GetLoggedInStudent()
    {
        string userId = GetUserId();
        return _context.Students
            .Include(s => s.Hostel)
            .FirstOrDefault(s => s.UserId == userId);
    }

    // Helper: validates and saves a payment screenshot to PrivateUploads/payments (Section 12).
    private string? SaveScreenshot(IFormFile? file, out string? errorMessage)
    {
        errorMessage = null;
        if (file == null || file.Length == 0)
        {
            errorMessage = "Please upload a payment screenshot.";
            return null;
        }

        string extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        string[] allowedExtensions = { ".jpg", ".jpeg", ".png" };

        if (!allowedExtensions.Contains(extension))
        {
            errorMessage = "Only .jpg, .jpeg, and .png screenshots are allowed.";
            return null;
        }

        // Maximum file size: 5 MB (Section 12.2).
        if (file.Length > 5 * 1024 * 1024)
        {
            errorMessage = "Screenshot file size must be 5 MB or smaller.";
            return null;
        }

        // Save outside wwwroot in PrivateUploads/payments (Section 12.4).
        string folder = Path.Combine(_env.ContentRootPath, "PrivateUploads", "payments");
        Directory.CreateDirectory(folder);

        string newFileName = Guid.NewGuid().ToString() + extension;
        string fullPath = Path.Combine(folder, newFileName);

        using (var stream = new FileStream(fullPath, FileMode.Create))
        {
            file.CopyTo(stream);
        }

        return newFileName;
    }

    // ==================== STUDENT ACTIONS ====================

    // GET: /Payment/Pay (Student only)
    [Authorize(Roles = "Student")]
    [HttpGet]
    public IActionResult Pay()
    {
        Student? student = GetLoggedInStudent();
        if (student == null)
        {
            return NotFound();
        }

        if (!student.IsActive)
        {
            return RedirectToAction("MyDashboard", "Dashboard");
        }

        // Get the UPI ID of the owner of THIS student's hostel (BR16).
        OwnerProfile? ownerProfile = _context.OwnerProfiles
            .FirstOrDefault(o => o.UserId == student.Hostel!.OwnerId);

        bool hasPending = _context.Payments
            .Any(p => p.StudentId == student.Id && p.Status == PaymentStatus.Pending);

        var model = new PaymentCreateViewModel
        {
            HostelName = student.Hostel!.Name,
            OwnerUpiId = ownerProfile?.UpiId ?? "Not set",
            MonthlyFee = student.MonthlyFee,
            NextDueDate = student.NextDueDate,
            HasPendingPayment = hasPending,
            MonthsPaid = 1
        };

        return View(model);
    }

    // POST: /Payment/Pay (Student only)
    [Authorize(Roles = "Student")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Pay(PaymentCreateViewModel model)
    {
        Student? student = GetLoggedInStudent();
        if (student == null)
        {
            return NotFound();
        }

        if (!student.IsActive)
        {
            return RedirectToAction("MyDashboard", "Dashboard");
        }

        OwnerProfile? ownerProfile = _context.OwnerProfiles
            .FirstOrDefault(o => o.UserId == student.Hostel!.OwnerId);

        bool hasPending = _context.Payments
            .Any(p => p.StudentId == student.Id && p.Status == PaymentStatus.Pending);

        model.HostelName = student.Hostel!.Name;
        model.OwnerUpiId = ownerProfile?.UpiId ?? "Not set";
        model.MonthlyFee = student.MonthlyFee;
        model.NextDueDate = student.NextDueDate;
        model.HasPendingPayment = hasPending;

        // BR10: A student can have only one Pending request at a time.
        if (hasPending)
        {
            TempData["Error"] = "You already have a pending payment request. Please wait for your owner to review it.";
            return RedirectToAction("MyPayments");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        string? savedFileName = SaveScreenshot(model.Screenshot, out string? fileError);
        if (fileError != null || savedFileName == null)
        {
            ModelState.AddModelError(nameof(model.Screenshot), fileError ?? "Invalid screenshot.");
            return View(model);
        }

        // BR11: AmountPaid is ALWAYS calculated on the server, never from the form.
        decimal serverAmount = student.MonthlyFee * model.MonthsPaid;

        var payment = new Payment
        {
            StudentId = student.Id,
            MonthsPaid = model.MonthsPaid,
            AmountPaid = serverAmount,
            RequestedOn = DateTime.Today, // Date-only (BR14)
            ScreenshotPath = savedFileName,
            Status = PaymentStatus.Pending
        };

        _context.Payments.Add(payment);
        _context.SaveChanges();

        TempData["Success"] = $"Payment request for {payment.MonthsPaid} month(s) ({payment.AmountPaid:0.00}) submitted and is Pending approval.";
        return RedirectToAction("MyPayments");
    }

    // GET: /Payment/MyPayments (Student only)
    [Authorize(Roles = "Student")]
    [HttpGet]
    public IActionResult MyPayments()
    {
        Student? student = GetLoggedInStudent();
        if (student == null)
        {
            return NotFound();
        }

        List<Payment> payments = _context.Payments
            .Where(p => p.StudentId == student.Id)
            .OrderByDescending(p => p.Id)
            .ToList();

        return View(payments);
    }

    // ==================== OWNER ACTIONS ====================

    // GET: /Payment (Owner only — Pending requests of MY hostels' students)
    [Authorize(Roles = "Owner")]
    [HttpGet]
    public IActionResult Index()
    {
        string ownerId = GetUserId();

        List<Payment> pendingPayments = _context.Payments
            .Include(p => p.Student)
            .ThenInclude(s => s!.Hostel)
            .Include(p => p.Student)
            .ThenInclude(s => s!.Bed)
            .ThenInclude(b => b!.Room)
            .Where(p => p.Student!.Hostel!.OwnerId == ownerId && p.Status == PaymentStatus.Pending)
            .OrderBy(p => p.RequestedOn)
            .ToList();

        return View(pendingPayments);
    }

    // GET: /Payment/Details/5 (Owner only)
    [Authorize(Roles = "Owner")]
    [HttpGet]
    public IActionResult Details(int id)
    {
        string ownerId = GetUserId();

        Payment? payment = _context.Payments
            .Include(p => p.Student)
            .ThenInclude(s => s!.Hostel)
            .Include(p => p.Student)
            .ThenInclude(s => s!.Bed)
            .ThenInclude(b => b!.Room)
            .FirstOrDefault(p => p.Id == id && p.Student!.Hostel!.OwnerId == ownerId);

        if (payment == null)
        {
            return NotFound();
        }

        return View(payment);
    }

    // POST: /Payment/Approve/5 (Owner only — follows exact 7 steps in Section 9)
    [Authorize(Roles = "Owner")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Approve(int id)
    {
        string ownerId = GetUserId();

        // Step 1: Load payment with Student and Hostel ONLY if OwnerId matches (BR21).
        Payment? payment = _context.Payments
            .Include(p => p.Student)
            .ThenInclude(s => s!.Hostel)
            .FirstOrDefault(p => p.Id == id && p.Student!.Hostel!.OwnerId == ownerId);

        if (payment == null)
        {
            return NotFound();
        }

        // Step 2: Only Pending payments can be approved (BR9).
        if (payment.Status != PaymentStatus.Pending)
        {
            TempData["Error"] = "This payment has already been processed.";
            return RedirectToAction("Details", new { id });
        }

        // Step 3: Record the due date before approval.
        payment.DueDateBefore = payment.Student!.NextDueDate;

        // Step 4: Move NextDueDate forward from the OLD due date (Section 10).
        payment.Student.NextDueDate = BillingRules.AddPeriods(payment.Student.NextDueDate, payment.MonthsPaid);

        // Step 5: Record the due date after approval.
        payment.DueDateAfter = payment.Student.NextDueDate;

        // Step 6: Mark Approved and set ApprovedOn to today.
        payment.Status = PaymentStatus.Approved;
        payment.ApprovedOn = DateTime.Today;

        // Step 7: Save inside one SaveChanges call.
        _context.SaveChanges();

        TempData["Success"] = $"Payment approved! {payment.Student.Name}'s next due date is now {payment.Student.NextDueDate:dd MMM yyyy}.";
        return RedirectToAction("Index");
    }

    // POST: /Payment/Reject/5 (Owner only)
    [Authorize(Roles = "Owner")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Reject(int id, string? rejectReason)
    {
        string ownerId = GetUserId();

        // Step 1: Load with ownership check (BR21).
        Payment? payment = _context.Payments
            .Include(p => p.Student)
            .ThenInclude(s => s!.Hostel)
            .FirstOrDefault(p => p.Id == id && p.Student!.Hostel!.OwnerId == ownerId);

        if (payment == null)
        {
            return NotFound();
        }

        // Step 2: Only Pending payments can be rejected (BR9).
        if (payment.Status != PaymentStatus.Pending)
        {
            TempData["Error"] = "This payment has already been processed.";
            return RedirectToAction("Details", new { id });
        }

        payment.Status = PaymentStatus.Rejected;
        payment.RejectReason = string.IsNullOrWhiteSpace(rejectReason) ? null : rejectReason.Trim();
        _context.SaveChanges();

        TempData["Success"] = $"Payment for {payment.Student!.Name} was rejected. Due date was not changed.";
        return RedirectToAction("Index");
    }

    // ==================== PROTECTED SCREENSHOT ACTION ====================

    // GET: /Payment/Screenshot/5 (Section 12.6, BR26)
    [HttpGet]
    public IActionResult Screenshot(int id)
    {
        string userId = GetUserId();

        Payment? payment = _context.Payments
            .Include(p => p.Student)
            .ThenInclude(s => s!.Hostel)
            .FirstOrDefault(p => p.Id == id);

        if (payment == null || payment.Student == null || payment.Student.Hostel == null)
        {
            return NotFound();
        }

        // BR26: Only the Owner of that student's hostel OR the Student who owns that payment may view it.
        bool isAllowedOwner = User.IsInRole("Owner") && payment.Student.Hostel.OwnerId == userId;
        bool isAllowedStudent = User.IsInRole("Student") && payment.Student.UserId == userId;

        if (!isAllowedOwner && !isAllowedStudent)
        {
            return NotFound();
        }

        string fullPath = Path.Combine(_env.ContentRootPath, "PrivateUploads", "payments", payment.ScreenshotPath);
        if (!System.IO.File.Exists(fullPath))
        {
            return NotFound();
        }

        string ext = Path.GetExtension(fullPath).ToLowerInvariant();
        string contentType = ext == ".png" ? "image/png" : "image/jpeg";

        return PhysicalFile(fullPath, contentType);
    }
}
