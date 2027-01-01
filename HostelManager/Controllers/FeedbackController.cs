using System.Security.Claims;
using HostelManager.Data;
using HostelManager.Models;
using HostelManager.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HostelManager.Controllers;

// Resident feedback (15-day rule, active membership required) and Owner moderation.
[Authorize]
public class FeedbackController : Controller
{
    private const int FeedbackCooldownDays = 15;
    private readonly HostelDbContext _context;

    public FeedbackController(HostelDbContext context)
    {
        _context = context;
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

        return (null, null, string.Empty);
    }

    private DateTime? GetNextAllowedFeedbackDate(string userId, int hostelId)
    {
        Feedback? latest = _context.Feedbacks
            .Where(f => f.UserId == userId && f.HostelId == hostelId)
            .OrderByDescending(f => f.CreatedAt)
            .ThenByDescending(f => f.Id)
            .FirstOrDefault();

        if (latest == null)
        {
            return null;
        }

        DateTime nextAllowed = latest.CreatedAt.Date.AddDays(FeedbackCooldownDays);
        return DateTime.UtcNow.Date < nextAllowed ? nextAllowed : null;
    }

    // ==================== RESIDENT ACTIONS ====================

    [Authorize(Roles = "Resident")]
    [HttpGet]
    public IActionResult MyFeedback()
    {
        string userId = GetUserId();
        var stay = GetActiveStay(userId);

        List<Feedback> items = _context.Feedbacks
            .Include(f => f.Hostel)
            .Where(f => f.UserId == userId)
            .OrderByDescending(f => f.CreatedAt)
            .ThenByDescending(f => f.Id)
            .ToList();

        ViewBag.HasActiveStay = stay.HostelId.HasValue;
        ViewBag.NextAllowedDate = stay.HostelId.HasValue ? GetNextAllowedFeedbackDate(userId, stay.HostelId.Value) : null;
        return View(items);
    }

    [Authorize(Roles = "Resident")]
    [HttpGet]
    public IActionResult Create()
    {
        string userId = GetUserId();
        var stay = GetActiveStay(userId);

        ViewBag.HasActiveStay = stay.HostelId.HasValue;
        ViewBag.NextAllowedDate = stay.HostelId.HasValue ? GetNextAllowedFeedbackDate(userId, stay.HostelId.Value) : null;
        ViewBag.HostelName = stay.HostelName;

        return View(new FeedbackCreateViewModel());
    }

    [Authorize(Roles = "Resident")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Create(FeedbackCreateViewModel model)
    {
        string userId = GetUserId();
        var stay = GetActiveStay(userId);

        if (!stay.HostelId.HasValue)
        {
            TempData["Error"] = "You need an active hostel membership to submit feedback.";
            return RedirectToAction("MyFeedback");
        }

        DateTime? nextAllowed = GetNextAllowedFeedbackDate(userId, stay.HostelId.Value);
        ViewBag.HasActiveStay = true;
        ViewBag.NextAllowedDate = nextAllowed;
        ViewBag.HostelName = stay.HostelName;

        if (nextAllowed.HasValue)
        {
            TempData["Error"] = $"You can give feedback again on {nextAllowed.Value:dd MMM yyyy}";
            return RedirectToAction("MyFeedback");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var feedback = new Feedback
        {
            UserId = userId,
            HostelId = stay.HostelId.Value,
            HostelMembershipId = stay.MembershipId,
            Rating = model.Rating!.Value,
            Comment = model.Comment.Trim(),
            CreatedAt = DateTime.UtcNow,
            IsHiddenByOwner = false
        };

        _context.Feedbacks.Add(feedback);
        _context.SaveChanges();

        TempData["Success"] = "Thank you! Your feedback has been submitted.";
        return RedirectToAction("MyFeedback");
    }

    [Authorize(Roles = "Resident")]
    [HttpGet]
    public IActionResult Edit(int id)
    {
        string userId = GetUserId();
        Feedback? feedback = _context.Feedbacks
            .Include(f => f.Hostel)
            .FirstOrDefault(f => f.Id == id && f.UserId == userId);

        if (feedback == null)
        {
            return NotFound();
        }

        if (feedback.IsHiddenByOwner)
        {
            TempData["Error"] = "This feedback was removed by the owner and cannot be edited.";
            return RedirectToAction("MyFeedback");
        }

        ViewBag.FeedbackId = feedback.Id;
        ViewBag.HostelName = feedback.Hostel?.Name ?? "Your Hostel";

        var model = new FeedbackCreateViewModel
        {
            Rating = feedback.Rating,
            Comment = feedback.Comment
        };
        return View(model);
    }

    [Authorize(Roles = "Resident")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Edit(int id, FeedbackCreateViewModel model)
    {
        string userId = GetUserId();
        Feedback? feedback = _context.Feedbacks
            .Include(f => f.Hostel)
            .FirstOrDefault(f => f.Id == id && f.UserId == userId);

        if (feedback == null)
        {
            return NotFound();
        }

        if (feedback.IsHiddenByOwner)
        {
            TempData["Error"] = "This feedback was removed by the owner and cannot be edited.";
            return RedirectToAction("MyFeedback");
        }

        if (!ModelState.IsValid)
        {
            ViewBag.FeedbackId = feedback.Id;
            ViewBag.HostelName = feedback.Hostel?.Name ?? "Your Hostel";
            return View(model);
        }

        feedback.Rating = model.Rating!.Value;
        feedback.Comment = model.Comment.Trim();
        _context.SaveChanges();

        TempData["Success"] = "Your feedback has been updated.";
        return RedirectToAction("MyFeedback");
    }

    [Authorize(Roles = "Resident")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Delete(int id)
    {
        string userId = GetUserId();
        Feedback? feedback = _context.Feedbacks
            .FirstOrDefault(f => f.Id == id && f.UserId == userId);

        if (feedback == null)
        {
            return NotFound();
        }

        _context.Feedbacks.Remove(feedback);
        _context.SaveChanges();

        TempData["Success"] = "Your feedback has been deleted.";
        return RedirectToAction("MyFeedback");
    }

    // ==================== OWNER ACTIONS ====================

    [Authorize(Roles = "Owner")]
    [HttpGet]
    public IActionResult Index()
    {
        string ownerId = GetUserId();

        List<Feedback> items = _context.Feedbacks
            .Include(f => f.Hostel)
            .Where(f => f.Hostel!.OwnerId == ownerId)
            .OrderByDescending(f => f.CreatedAt)
            .ThenByDescending(f => f.Id)
            .ToList();

        ViewBag.Profiles = _context.ResidentProfiles.ToDictionary(rp => rp.UserId, rp => rp.FullName);
        return View(items);
    }

    [Authorize(Roles = "Owner")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Remove(int id)
    {
        string ownerId = GetUserId();
        Feedback? feedback = _context.Feedbacks
            .Include(f => f.Hostel)
            .FirstOrDefault(f => f.Id == id && f.Hostel!.OwnerId == ownerId);

        if (feedback == null)
        {
            return NotFound();
        }

        if (!feedback.IsHiddenByOwner)
        {
            feedback.IsHiddenByOwner = true;
            feedback.HiddenAt = DateTime.UtcNow;
            _context.SaveChanges();
        }

        TempData["Success"] = "Feedback removed from public view.";
        return RedirectToAction("Index");
    }
}
