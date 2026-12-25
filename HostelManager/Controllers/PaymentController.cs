using System.Security.Claims;
using HostelManager.Data;
using HostelManager.Models;
using HostelManager.Models.ViewModels;
using HostelManager.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HostelManager.Controllers;

// Handles Resident payment requests (Pay, MyPayments) and Owner approvals (Index, Details, Approve, Reject),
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

    // Helper: finds the currently logged-in Resident's active HostelMembership (BR7).
    private HostelMembership? GetActiveMembership()
    {
        string userId = GetUserId();
        return _context.HostelMemberships
            .Include(m => m.Hostel)
            .Include(m => m.Room)
            .Include(m => m.Bed)
            .FirstOrDefault(m => m.UserId == userId && m.Status == MembershipStatus.Active);
    }

    private Dictionary<string, string> GetResidentNamesByUserId(IEnumerable<string?> userIds)
    {
        var ids = userIds.Where(id => !string.IsNullOrEmpty(id)).Select(id => id!).Distinct().ToList();
        return _context.ResidentProfiles
            .Where(rp => ids.Contains(rp.UserId))
            .ToDictionary(rp => rp.UserId, rp => rp.FullName);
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

    // ==================== RESIDENT ACTIONS ====================

    // GET: /Payment/Pay (Resident only)
    [Authorize(Roles = "Resident")]
    [HttpGet]
    public IActionResult Pay()
    {
        HostelMembership? membership = GetActiveMembership();
        if (membership == null || membership.Hostel == null)
        {
            return RedirectToAction("Dashboard", "Resident");
        }

        // Get the UPI ID of the owner of THIS resident's hostel (BR16).
        OwnerProfile? ownerProfile = _context.OwnerProfiles
            .FirstOrDefault(o => o.UserId == membership.Hostel.OwnerId);

        bool hasPending = _context.Payments
            .Any(p => p.HostelMembershipId == membership.Id && p.Status == PaymentStatus.Pending);

        DateTime nextDueDate = BillingRules.GetEffectiveDueDate(membership.JoiningDate, membership.NextDueDate);

        var model = new PaymentCreateViewModel
        {
            HostelName = membership.Hostel.Name,
            OwnerUpiId = ownerProfile?.UpiId ?? "Not set",
            MonthlyFee = membership.MonthlyFee,
            NextDueDate = nextDueDate,
            HasPendingPayment = hasPending,
            MonthsPaid = 1
        };

        return View(model);
    }

    // POST: /Payment/Pay (Resident only)
    [Authorize(Roles = "Resident")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Pay(PaymentCreateViewModel model)
    {
        HostelMembership? membership = GetActiveMembership();
        if (membership == null || membership.Hostel == null)
        {
            return RedirectToAction("Dashboard", "Resident");
        }

        OwnerProfile? ownerProfile = _context.OwnerProfiles
            .FirstOrDefault(o => o.UserId == membership.Hostel.OwnerId);

        bool hasPending = _context.Payments
            .Any(p => p.HostelMembershipId == membership.Id && p.Status == PaymentStatus.Pending);

        DateTime nextDueDate = BillingRules.GetEffectiveDueDate(membership.JoiningDate, membership.NextDueDate);

        model.HostelName = membership.Hostel.Name;
        model.OwnerUpiId = ownerProfile?.UpiId ?? "Not set";
        model.MonthlyFee = membership.MonthlyFee;
        model.NextDueDate = nextDueDate;
        model.HasPendingPayment = hasPending;

        // BR10: A resident can have only one Pending request at a time.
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
        decimal serverAmount = membership.MonthlyFee * model.MonthsPaid;

        var payment = new Payment
        {
            HostelMembershipId = membership.Id,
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

    // GET: /Payment/MyPayments (Resident only)
    [Authorize(Roles = "Resident")]
    [HttpGet]
    public IActionResult MyPayments()
    {
        string userId = GetUserId();
        var membershipIds = _context.HostelMemberships
            .Where(m => m.UserId == userId)
            .Select(m => m.Id)
            .ToList();

        List<Payment> payments = _context.Payments
            .Where(p => p.HostelMembershipId != null && membershipIds.Contains(p.HostelMembershipId.Value))
            .OrderByDescending(p => p.Id)
            .ToList();

        return View(payments);
    }

    // ==================== OWNER ACTIONS ====================

    // GET: /Payment (Owner only — Pending requests of MY hostels' residents)
    [Authorize(Roles = "Owner")]
    [HttpGet]
    public IActionResult Index()
    {
        string ownerId = GetUserId();

        List<Payment> pendingPayments = _context.Payments
            .Include(p => p.HostelMembership)
            .ThenInclude(m => m!.Hostel)
            .Include(p => p.HostelMembership)
            .ThenInclude(m => m!.Room)
            .Include(p => p.HostelMembership)
            .ThenInclude(m => m!.Bed)
            .Where(p => p.HostelMembership != null &&
                        p.HostelMembership.Hostel!.OwnerId == ownerId &&
                        p.Status == PaymentStatus.Pending)
            .OrderBy(p => p.RequestedOn)
            .ToList();

        ViewBag.ResidentNames = GetResidentNamesByUserId(pendingPayments.Select(p => p.HostelMembership?.UserId));
        return View(pendingPayments);
    }

    // GET: /Payment/Details/5 (Owner only)
    [Authorize(Roles = "Owner")]
    [HttpGet]
    public IActionResult Details(int id)
    {
        string ownerId = GetUserId();

        Payment? payment = _context.Payments
            .Include(p => p.HostelMembership)
            .ThenInclude(m => m!.Hostel)
            .Include(p => p.HostelMembership)
            .ThenInclude(m => m!.Room)
            .Include(p => p.HostelMembership)
            .ThenInclude(m => m!.Bed)
            .FirstOrDefault(p => p.Id == id &&
                                 p.HostelMembership != null &&
                                 p.HostelMembership.Hostel!.OwnerId == ownerId);

        if (payment == null)
        {
            return NotFound();
        }

        ViewBag.ResidentNames = GetResidentNamesByUserId(new[] { payment.HostelMembership?.UserId });
        return View(payment);
    }

    // POST: /Payment/Approve/5 (Owner only — follows exact 7 steps in Section 9)
    [Authorize(Roles = "Owner")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Approve(int id)
    {
        string ownerId = GetUserId();

        // Step 1: Load payment with HostelMembership and Hostel ONLY if OwnerId matches (BR21).
        Payment? payment = _context.Payments
            .Include(p => p.HostelMembership)
            .ThenInclude(m => m!.Hostel)
            .FirstOrDefault(p => p.Id == id &&
                                 p.HostelMembership != null &&
                                 p.HostelMembership.Hostel!.OwnerId == ownerId);

        if (payment == null || payment.HostelMembership == null)
        {
            return NotFound();
        }

        // Step 2: Only Pending payments can be approved (BR9).
        if (payment.Status != PaymentStatus.Pending)
        {
            TempData["Error"] = "This payment has already been processed.";
            return RedirectToAction("Details", new { id });
        }

        DateTime currentDueDate = BillingRules.GetEffectiveDueDate(
            payment.HostelMembership.JoiningDate,
            payment.HostelMembership.NextDueDate);

        // Step 3: Record the due date before approval.
        payment.DueDateBefore = currentDueDate;

        // Step 4: Move NextDueDate forward from the OLD due date (Section 10).
        DateTime nextDueDate = BillingRules.AddPeriods(currentDueDate, payment.MonthsPaid);
        payment.HostelMembership.NextDueDate = nextDueDate;
        payment.HostelMembership.UpdatedAt = DateTime.UtcNow;

        // Step 5: Record the due date after approval.
        payment.DueDateAfter = nextDueDate;

        // Step 6: Mark Approved and set ApprovedOn to today.
        payment.Status = PaymentStatus.Approved;
        payment.ApprovedOn = DateTime.Today;

        // Step 7: Save inside one SaveChanges call.
        _context.SaveChanges();

        string residentName = _context.ResidentProfiles
            .Where(rp => rp.UserId == payment.HostelMembership.UserId)
            .Select(rp => rp.FullName)
            .FirstOrDefault() ?? "Resident";

        TempData["Success"] = $"Payment approved! {residentName}'s next due date is now {nextDueDate:dd MMM yyyy}.";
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
            .Include(p => p.HostelMembership)
            .ThenInclude(m => m!.Hostel)
            .FirstOrDefault(p => p.Id == id &&
                                 p.HostelMembership != null &&
                                 p.HostelMembership.Hostel!.OwnerId == ownerId);

        if (payment == null || payment.HostelMembership == null)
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

        string residentName = _context.ResidentProfiles
            .Where(rp => rp.UserId == payment.HostelMembership.UserId)
            .Select(rp => rp.FullName)
            .FirstOrDefault() ?? "Resident";

        TempData["Success"] = $"Payment for {residentName} was rejected. Due date was not changed.";
        return RedirectToAction("Index");
    }

    // ==================== PROTECTED SCREENSHOT ACTION ====================

    // GET: /Payment/Screenshot/5 (Section 12.6, BR26)
    [HttpGet]
    public IActionResult Screenshot(int id)
    {
        string userId = GetUserId();

        Payment? payment = _context.Payments
            .Include(p => p.HostelMembership)
            .ThenInclude(m => m!.Hostel)
            .FirstOrDefault(p => p.Id == id);

        if (payment == null || payment.HostelMembership == null || payment.HostelMembership.Hostel == null)
        {
            return NotFound();
        }

        // BR26: Only the Owner of that resident's hostel OR the Resident who owns that payment may view it.
        bool isAllowedOwner = User.IsInRole("Owner") && payment.HostelMembership.Hostel.OwnerId == userId;
        bool isAllowedResident = User.IsInRole("Resident") && payment.HostelMembership.UserId == userId;

        if (!isAllowedOwner && !isAllowedResident)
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
