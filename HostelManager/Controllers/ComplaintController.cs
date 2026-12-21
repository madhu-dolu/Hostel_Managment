using System.Security.Claims;
using HostelManager.Data;
using HostelManager.Models;
using HostelManager.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HostelManager.Controllers;

// WHY: Handles student complaint submission/history and owner complaint management with strict role & ownership isolation.
[Authorize]
public class ComplaintController : Controller
{
    private const int MaxOpenComplaintsPerStudent = 5;
    private const long MaxImageBytes = 5 * 1024 * 1024;
    private const long MaxVideoBytes = 20 * 1024 * 1024;
    private static readonly string[] AllowedImageExtensions = { ".jpg", ".jpeg", ".png", ".webp" };
    private static readonly string[] AllowedVideoExtensions = { ".mp4", ".webm", ".mov" };

    private readonly HostelDbContext _context;
    private readonly IWebHostEnvironment _env;

    public ComplaintController(HostelDbContext context, IWebHostEnvironment env)
    {
        _context = context;
        _env = env;
    }

    // WHY: Reads the logged-in user's Identity UserId from the cookie, never from URL or form inputs.
    private string GetUserId()
    {
        return User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
    }

    // WHY: Finds the Student row linked to the logged-in user so StudentId and HostelId are always trusted.
    private Student? GetLoggedInStudent()
    {
        string userId = GetUserId();
        return _context.Students
            .Include(s => s.Hostel)
            .FirstOrDefault(s => s.UserId == userId);
    }

    // ==================== STUDENT ACTIONS ====================

    // WHY: Shows all complaints ever posted by this student, newest first (students cannot edit or delete).
    [Authorize(Roles = "Student")]
    [HttpGet]
    public IActionResult MyComplaints()
    {
        Student? student = GetLoggedInStudent();
        if (student == null)
        {
            return NotFound();
        }

        List<Complaint> complaints = _context.Complaints
            .Include(c => c.Hostel)
            .Where(c => c.StudentId == student.Id)
            .OrderByDescending(c => c.CreatedAt)
            .ThenByDescending(c => c.Id)
            .ToList();

        int openCount = complaints.Count(c => c.Status == ComplaintStatus.Open);

        ViewBag.IsActive = student.IsActive;
        ViewBag.OpenCount = openCount;
        ViewBag.HostelName = student.Hostel?.Name ?? "Your Hostel";
        return View(complaints);
    }

    // WHY: Shows the complaint form for active students only; left students see a clear blocked message.
    [Authorize(Roles = "Student")]
    [HttpGet]
    public IActionResult Create()
    {
        Student? student = GetLoggedInStudent();
        if (student == null)
        {
            return NotFound();
        }

        int openCount = _context.Complaints
            .Count(c => c.StudentId == student.Id && c.Status == ComplaintStatus.Open);

        ViewBag.IsActive = student.IsActive;
        ViewBag.OpenCount = openCount;
        ViewBag.HostelName = student.Hostel?.Name ?? "Your Hostel";
        return View(new ComplaintCreateViewModel());
    }

    // WHY: Saves a new complaint for an active student, enforcing the max 5 Open complaints limit.
    [Authorize(Roles = "Student")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Create(ComplaintCreateViewModel model)
    {
        Student? student = GetLoggedInStudent();
        if (student == null)
        {
            return NotFound();
        }

        int openCount = _context.Complaints
            .Count(c => c.StudentId == student.Id && c.Status == ComplaintStatus.Open);

        ViewBag.IsActive = student.IsActive;
        ViewBag.OpenCount = openCount;
        ViewBag.HostelName = student.Hostel?.Name ?? "Your Hostel";

        // WHY: Only active students (not marked as Left) may post complaints.
        if (!student.IsActive)
        {
            TempData["Error"] = "You have been marked as left, so you cannot post new complaints.";
            return RedirectToAction("MyComplaints");
        }

        // WHY: Spam limit — at most 5 Open complaints per student at the same time.
        if (openCount >= MaxOpenComplaintsPerStudent)
        {
            ModelState.AddModelError(string.Empty, $"You already have {MaxOpenComplaintsPerStudent} open complaints. Wait for your owner to resolve one before posting another.");
            return View(model);
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        // WHY: Validate and save optional photo/video attachment in PrivateUploads/complaints.
        string? savedFileName = null;
        string? attachmentType = null;
        if (model.Attachment != null && model.Attachment.Length > 0)
        {
            string ext = Path.GetExtension(model.Attachment.FileName).ToLowerInvariant();
            bool isImage = AllowedImageExtensions.Contains(ext);
            bool isVideo = AllowedVideoExtensions.Contains(ext);

            if (!isImage && !isVideo)
            {
                ModelState.AddModelError(nameof(model.Attachment), "Only images (.jpg, .jpeg, .png, .webp) or videos (.mp4, .webm, .mov) are allowed.");
                return View(model);
            }

            if (isImage && model.Attachment.Length > MaxImageBytes)
            {
                ModelState.AddModelError(nameof(model.Attachment), "Image size must be 5 MB or smaller.");
                return View(model);
            }

            if (isVideo && model.Attachment.Length > MaxVideoBytes)
            {
                ModelState.AddModelError(nameof(model.Attachment), "Video size must be 20 MB or smaller.");
                return View(model);
            }

            string folder = Path.Combine(_env.ContentRootPath, "PrivateUploads", "complaints");
            Directory.CreateDirectory(folder);

            savedFileName = Guid.NewGuid().ToString() + ext;
            attachmentType = isImage ? "image" : "video";
            string fullPath = Path.Combine(folder, savedFileName);

            using (var stream = new FileStream(fullPath, FileMode.Create))
            {
                model.Attachment.CopyTo(stream);
            }
        }

        // WHY: StudentId, HostelId, Status, and CreatedAt are always set on the server.
        var complaint = new Complaint
        {
            StudentId = student.Id,
            HostelId = student.HostelId,
            Title = model.Title.Trim(),
            Message = model.Message.Trim(),
            Status = ComplaintStatus.Open,
            CreatedAt = DateTime.UtcNow,
            AttachmentFileName = savedFileName,
            AttachmentType = attachmentType
        };

        try
        {
            _context.Complaints.Add(complaint);
            _context.SaveChanges();
        }
        catch
        {
            if (!string.IsNullOrEmpty(savedFileName))
            {
                string fullPath = Path.Combine(_env.ContentRootPath, "PrivateUploads", "complaints", savedFileName);
                if (System.IO.File.Exists(fullPath))
                {
                    System.IO.File.Delete(fullPath);
                }
            }
            throw;
        }

        TempData["Success"] = "Your complaint has been sent to the hostel owner.";
        return RedirectToAction("MyComplaints");
    }

    // WHY: Serves a complaint's private attachment ONLY to the student who posted it or that hostel's owner.
    [HttpGet]
    public IActionResult Attachment(int id)
    {
        string userId = GetUserId();

        Complaint? complaint = _context.Complaints
            .Include(c => c.Student)
            .Include(c => c.Hostel)
            .FirstOrDefault(c => c.Id == id);

        if (complaint == null || string.IsNullOrEmpty(complaint.AttachmentFileName) || complaint.Student == null || complaint.Hostel == null)
        {
            return NotFound();
        }

        bool isAllowedOwner = User.IsInRole("Owner") && complaint.Hostel.OwnerId == userId;
        bool isAllowedStudent = User.IsInRole("Student") && complaint.Student.UserId == userId;
        if (!isAllowedOwner && !isAllowedStudent)
        {
            return NotFound();
        }

        string safeFileName = Path.GetFileName(complaint.AttachmentFileName);
        string fullPath = Path.Combine(_env.ContentRootPath, "PrivateUploads", "complaints", safeFileName);
        if (!System.IO.File.Exists(fullPath))
        {
            return NotFound();
        }

        string ext = Path.GetExtension(fullPath).ToLowerInvariant();
        string contentType = ext switch
        {
            ".png" => "image/png",
            ".webp" => "image/webp",
            ".mp4" => "video/mp4",
            ".webm" => "video/webm",
            ".mov" => "video/quicktime",
            _ => "image/jpeg"
        };

        return PhysicalFile(fullPath, contentType, enableRangeProcessing: true);
    }

    // ==================== OWNER ACTIONS ====================

    // WHY: Lists all complaints for this owner's hostels only, with optional status filter, newest first.
    [Authorize(Roles = "Owner")]
    [HttpGet]
    public IActionResult Index(string? status)
    {
        string ownerId = GetUserId();

        var query = _context.Complaints
            .Include(c => c.Hostel)
            .Include(c => c.Student)
            .Where(c => c.Hostel!.OwnerId == ownerId);

        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<ComplaintStatus>(status, true, out ComplaintStatus parsedStatus))
        {
            query = query.Where(c => c.Status == parsedStatus);
            ViewBag.SelectedStatus = parsedStatus.ToString();
        }
        else
        {
            ViewBag.SelectedStatus = "";
        }

        List<Complaint> complaints = query
            .OrderByDescending(c => c.CreatedAt)
            .ThenByDescending(c => c.Id)
            .ToList();

        return View(complaints);
    }

    // WHY: Shows one complaint and the owner's reply/status form; returns 404 if owned by another owner.
    [Authorize(Roles = "Owner")]
    [HttpGet]
    public IActionResult Details(int id)
    {
        string ownerId = GetUserId();

        Complaint? complaint = _context.Complaints
            .Include(c => c.Hostel)
            .Include(c => c.Student)
            .FirstOrDefault(c => c.Id == id && c.Hostel!.OwnerId == ownerId);

        if (complaint == null)
        {
            return NotFound();
        }

        ViewBag.ReplyForm = new ComplaintReplyViewModel
        {
            ComplaintId = complaint.Id,
            OwnerReply = complaint.OwnerReply,
            Status = complaint.Status
        };

        return View(complaint);
    }

    // WHY: Saves the owner's reply and status change (including reopening Resolved -> Open) with ownership check.
    [Authorize(Roles = "Owner")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Reply(int id, ComplaintReplyViewModel model)
    {
        string ownerId = GetUserId();

        Complaint? complaint = _context.Complaints
            .Include(c => c.Hostel)
            .Include(c => c.Student)
            .FirstOrDefault(c => c.Id == id && c.Hostel!.OwnerId == ownerId);

        if (complaint == null)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            model.ComplaintId = complaint.Id;
            ViewBag.ReplyForm = model;
            return View("Details", complaint);
        }

        DateTime now = DateTime.UtcNow;
        complaint.Status = model.Status;
        complaint.UpdatedAt = now;

        string? cleanedReply = string.IsNullOrWhiteSpace(model.OwnerReply) ? null : model.OwnerReply.Trim();
        complaint.OwnerReply = cleanedReply;
        if (cleanedReply != null)
        {
            complaint.RepliedAt = now;
        }

        _context.SaveChanges();

        TempData["Success"] = "Complaint updated successfully.";
        return RedirectToAction("Details", new { id = complaint.Id });
    }
}
