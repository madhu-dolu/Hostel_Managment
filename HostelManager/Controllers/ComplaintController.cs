using System.Security.Claims;
using HostelManager.Data;
using HostelManager.Models;
using HostelManager.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HostelManager.Controllers;

// Resident complaints (active membership required) and Owner complaint management with strict isolation.
[Authorize]
public class ComplaintController : Controller
{
    private const int MaxOpenComplaintsPerResident = 5;
    private const long MaxImageBytes = 5 * 1024 * 1024;
    private static readonly string[] AllowedImageExtensions = { ".jpg", ".jpeg", ".png", ".webp" };

    private readonly HostelDbContext _context;
    private readonly IWebHostEnvironment _env;

    public ComplaintController(HostelDbContext context, IWebHostEnvironment env)
    {
        _context = context;
        _env = env;
    }

    private string GetUserId()
    {
        return User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
    }

    private (int? HostelId, int? MembershipId, string HostelName) GetActiveStay(string userId)
    {
        HostelMembership? activeMembership = _context.HostelMemberships
            .Include(m => m.Hostel)
            .FirstOrDefault(m => m.UserId == userId && m.Status == MembershipStatus.Active);

        if (activeMembership != null)
        {
            return (activeMembership.HostelId, activeMembership.Id, activeMembership.Hostel?.Name ?? "Your Hostel");
        }

        Student? legacyStudent = _context.Students
            .Include(s => s.Hostel)
            .FirstOrDefault(s => s.UserId == userId && s.IsActive);

        if (legacyStudent != null)
        {
            return (legacyStudent.HostelId, null, legacyStudent.Hostel?.Name ?? "Your Hostel");
        }

        return (null, null, string.Empty);
    }

    // ==================== RESIDENT ACTIONS ====================

    [Authorize(Roles = "Resident,Student")]
    [HttpGet]
    public IActionResult MyComplaints()
    {
        string userId = GetUserId();
        var stay = GetActiveStay(userId);

        List<Complaint> complaints = _context.Complaints
            .Include(c => c.Hostel)
            .Where(c => c.UserId == userId)
            .OrderByDescending(c => c.CreatedAt)
            .ThenByDescending(c => c.Id)
            .ToList();

        ViewBag.HasActiveStay = stay.HostelId.HasValue;
        ViewBag.OpenCount = complaints.Count(c => c.Status == ComplaintStatus.Open);
        ViewBag.HostelName = stay.HostelName;
        return View(complaints);
    }

    [Authorize(Roles = "Resident,Student")]
    [HttpGet]
    public IActionResult Create()
    {
        string userId = GetUserId();
        var stay = GetActiveStay(userId);

        int openCount = _context.Complaints.Count(c => c.UserId == userId && c.Status == ComplaintStatus.Open);
        ViewBag.HasActiveStay = stay.HostelId.HasValue;
        ViewBag.OpenCount = openCount;
        ViewBag.HostelName = stay.HostelName;

        return View(new ComplaintCreateViewModel());
    }

    [Authorize(Roles = "Resident,Student")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Create(ComplaintCreateViewModel model)
    {
        string userId = GetUserId();
        var stay = GetActiveStay(userId);
        int openCount = _context.Complaints.Count(c => c.UserId == userId && c.Status == ComplaintStatus.Open);

        ViewBag.HasActiveStay = stay.HostelId.HasValue;
        ViewBag.OpenCount = openCount;
        ViewBag.HostelName = stay.HostelName;

        if (!stay.HostelId.HasValue)
        {
            TempData["Error"] = "You need an active hostel membership to submit a complaint.";
            return RedirectToAction("MyComplaints");
        }

        if (openCount >= MaxOpenComplaintsPerResident)
        {
            ModelState.AddModelError(string.Empty, $"You already have {MaxOpenComplaintsPerResident} open complaints.");
            return View(model);
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        string? savedFileName = null;
        string? attachmentType = null;

        if (model.Attachment != null && model.Attachment.Length > 0)
        {
            string ext = Path.GetExtension(model.Attachment.FileName).ToLowerInvariant();
            if (!AllowedImageExtensions.Contains(ext))
            {
                ModelState.AddModelError(nameof(model.Attachment), "Only .jpg, .jpeg, .png, and .webp photos are allowed.");
                return View(model);
            }

            if (model.Attachment.Length > MaxImageBytes)
            {
                ModelState.AddModelError(nameof(model.Attachment), "Attachment size must be 5 MB or smaller.");
                return View(model);
            }

            string folder = Path.Combine(_env.ContentRootPath, "PrivateUploads", "complaints");
            Directory.CreateDirectory(folder);

            savedFileName = Guid.NewGuid().ToString() + ext;
            attachmentType = "image";
            using (var stream = new FileStream(Path.Combine(folder, savedFileName), FileMode.Create))
            {
                model.Attachment.CopyTo(stream);
            }
        }

        var complaint = new Complaint
        {
            UserId = userId,
            HostelId = stay.HostelId.Value,
            HostelMembershipId = stay.MembershipId,
            Category = string.IsNullOrWhiteSpace(model.Category) ? "General" : model.Category.Trim(),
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
                string path = Path.Combine(_env.ContentRootPath, "PrivateUploads", "complaints", savedFileName);
                if (System.IO.File.Exists(path))
                {
                    System.IO.File.Delete(path);
                }
            }
            throw;
        }

        TempData["Success"] = "Your complaint has been submitted to the hostel owner.";
        return RedirectToAction("MyComplaints");
    }

    [HttpGet]
    public IActionResult Attachment(int id)
    {
        string userId = GetUserId();
        Complaint? complaint = _context.Complaints
            .Include(c => c.Hostel)
            .FirstOrDefault(c => c.Id == id);

        if (complaint == null || string.IsNullOrEmpty(complaint.AttachmentFileName) || complaint.Hostel == null)
        {
            return NotFound();
        }

        bool isAllowedOwner = User.IsInRole("Owner") && complaint.Hostel.OwnerId == userId;
        bool isAllowedResident = (User.IsInRole("Resident") || User.IsInRole("Student")) && complaint.UserId == userId;
        if (!isAllowedOwner && !isAllowedResident)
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
        string contentType = ext == ".png" ? "image/png" : (ext == ".webp" ? "image/webp" : "image/jpeg");
        return PhysicalFile(fullPath, contentType);
    }

    // ==================== OWNER ACTIONS ====================

    [Authorize(Roles = "Owner")]
    [HttpGet]
    public IActionResult Index(string? status)
    {
        string ownerId = GetUserId();

        var query = _context.Complaints
            .Include(c => c.Hostel)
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

        ViewBag.Profiles = _context.ResidentProfiles.ToDictionary(rp => rp.UserId, rp => rp.FullName);
        return View(complaints);
    }

    [Authorize(Roles = "Owner")]
    [HttpGet]
    public IActionResult Details(int id)
    {
        string ownerId = GetUserId();
        Complaint? complaint = _context.Complaints
            .Include(c => c.Hostel)
            .FirstOrDefault(c => c.Id == id && c.Hostel!.OwnerId == ownerId);

        if (complaint == null)
        {
            return NotFound();
        }

        ResidentProfile? resident = _context.ResidentProfiles.FirstOrDefault(rp => rp.UserId == complaint.UserId);
        ViewBag.ResidentName = resident?.FullName ?? "Resident";
        ViewBag.ReplyForm = new ComplaintReplyViewModel
        {
            ComplaintId = complaint.Id,
            OwnerReply = complaint.OwnerReply,
            Status = complaint.Status
        };

        return View(complaint);
    }

    [Authorize(Roles = "Owner")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Reply(int id, ComplaintReplyViewModel model)
    {
        string ownerId = GetUserId();
        Complaint? complaint = _context.Complaints
            .Include(c => c.Hostel)
            .FirstOrDefault(c => c.Id == id && c.Hostel!.OwnerId == ownerId);

        if (complaint == null)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            ResidentProfile? resident = _context.ResidentProfiles.FirstOrDefault(rp => rp.UserId == complaint.UserId);
            ViewBag.ResidentName = resident?.FullName ?? "Resident";
            model.ComplaintId = complaint.Id;
            ViewBag.ReplyForm = model;
            return View("Details", complaint);
        }

        DateTime now = DateTime.UtcNow;
        complaint.Status = model.Status;
        complaint.UpdatedAt = now;
        complaint.OwnerReply = string.IsNullOrWhiteSpace(model.OwnerReply) ? null : model.OwnerReply.Trim();
        if (complaint.OwnerReply != null)
        {
            complaint.RepliedAt = now;
        }

        _context.SaveChanges();
        TempData["Success"] = "Complaint updated successfully.";
        return RedirectToAction("Details", new { id = complaint.Id });
    }
}
