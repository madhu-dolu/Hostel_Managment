using System.Security.Claims;
using HostelManager.Data;
using HostelManager.Models;
using HostelManager.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HostelManager.Controllers;

// WHY: Handles student feedback submission/history (15-day rule) and owner feedback review/soft-delete.
[Authorize]
public class FeedbackController : Controller
{
    private const int FeedbackCooldownDays = 15;
    private readonly HostelDbContext _context;

    public FeedbackController(HostelDbContext context)
    {
        _context = context;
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

    // WHY: Enforces the 15-day rule counted from the student's most recent feedback, INCLUDING hidden ones.
    private DateTime? GetNextAllowedFeedbackDate(int studentId)
    {
        Feedback? latestFeedback = _context.Feedbacks
            .Where(f => f.StudentId == studentId)
            .OrderByDescending(f => f.CreatedAt)
            .ThenByDescending(f => f.Id)
            .FirstOrDefault();

        if (latestFeedback == null)
        {
            return null;
        }

        DateTime nextAllowedDate = latestFeedback.CreatedAt.Date.AddDays(FeedbackCooldownDays);
        if (DateTime.UtcNow.Date < nextAllowedDate)
        {
            return nextAllowedDate;
        }

        return null;
    }

    // ==================== STUDENT ACTIONS ====================

    // WHY: Lists every feedback ever posted by this student, newest first, marking owner-hidden items.
    [Authorize(Roles = "Student")]
    [HttpGet]
    public IActionResult MyFeedback()
    {
        Student? student = GetLoggedInStudent();
        if (student == null)
        {
            return NotFound();
        }

        List<Feedback> feedbackList = _context.Feedbacks
            .Include(f => f.Hostel)
            .Where(f => f.StudentId == student.Id)
            .OrderByDescending(f => f.CreatedAt)
            .ThenByDescending(f => f.Id)
            .ToList();

        ViewBag.IsActive = student.IsActive;
        ViewBag.NextAllowedDate = GetNextAllowedFeedbackDate(student.Id);
        return View(feedbackList);
    }

    // WHY: Shows the feedback form for active students if the 15-day cooldown has passed.
    [Authorize(Roles = "Student")]
    [HttpGet]
    public IActionResult Create()
    {
        Student? student = GetLoggedInStudent();
        if (student == null)
        {
            return NotFound();
        }

        ViewBag.IsActive = student.IsActive;
        ViewBag.NextAllowedDate = GetNextAllowedFeedbackDate(student.Id);
        ViewBag.HostelName = student.Hostel?.Name ?? "Your Hostel";
        return View(new FeedbackCreateViewModel());
    }

    // WHY: Saves a new feedback row (never replaces old rows) after checking IsActive and the 15-day cooldown.
    [Authorize(Roles = "Student")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Create(FeedbackCreateViewModel model)
    {
        Student? student = GetLoggedInStudent();
        if (student == null)
        {
            return NotFound();
        }

        DateTime? nextAllowedDate = GetNextAllowedFeedbackDate(student.Id);
        ViewBag.IsActive = student.IsActive;
        ViewBag.NextAllowedDate = nextAllowedDate;
        ViewBag.HostelName = student.Hostel?.Name ?? "Your Hostel";

        // WHY: Only active students may post feedback.
        if (!student.IsActive)
        {
            TempData["Error"] = "You have been marked as left, so you cannot post new feedback.";
            return RedirectToAction("MyFeedback");
        }

        // WHY: Enforce 15-day cooldown on the server (including hidden feedback).
        if (nextAllowedDate.HasValue)
        {
            TempData["Error"] = $"You can give feedback again on {nextAllowedDate.Value:dd MMM yyyy}";
            return RedirectToAction("MyFeedback");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        // WHY: StudentId, HostelId, CreatedAt, and IsHiddenByOwner are always set on the server.
        var feedback = new Feedback
        {
            StudentId = student.Id,
            HostelId = student.HostelId,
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

    // WHY: Lets a student edit their own feedback (unless hidden by the owner).
    [Authorize(Roles = "Student")]
    [HttpGet]
    public IActionResult Edit(int id)
    {
        Student? student = GetLoggedInStudent();
        if (student == null)
        {
            return NotFound();
        }

        Feedback? feedback = _context.Feedbacks
            .Include(f => f.Hostel)
            .FirstOrDefault(f => f.Id == id && f.StudentId == student.Id);

        if (feedback == null)
        {
            return NotFound();
        }

        if (feedback.IsHiddenByOwner)
        {
            TempData["Error"] = "Feedback removed by the owner cannot be edited.";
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

    // WHY: Saves edits to a student's own feedback after verifying ownership and validation.
    [Authorize(Roles = "Student")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Edit(int id, FeedbackCreateViewModel model)
    {
        Student? student = GetLoggedInStudent();
        if (student == null)
        {
            return NotFound();
        }

        Feedback? feedback = _context.Feedbacks
            .Include(f => f.Hostel)
            .FirstOrDefault(f => f.Id == id && f.StudentId == student.Id);

        if (feedback == null)
        {
            return NotFound();
        }

        if (feedback.IsHiddenByOwner)
        {
            TempData["Error"] = "Feedback removed by the owner cannot be edited.";
            return RedirectToAction("MyFeedback");
        }

        ViewBag.FeedbackId = feedback.Id;
        ViewBag.HostelName = feedback.Hostel?.Name ?? "Your Hostel";

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        feedback.Rating = model.Rating!.Value;
        feedback.Comment = model.Comment.Trim();
        _context.SaveChanges();

        TempData["Success"] = "Your feedback has been updated.";
        return RedirectToAction("MyFeedback");
    }

    // WHY: Lets a student delete their own feedback after verifying StudentId ownership.
    [Authorize(Roles = "Student")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Delete(int id)
    {
        Student? student = GetLoggedInStudent();
        if (student == null)
        {
            return NotFound();
        }

        Feedback? feedback = _context.Feedbacks
            .FirstOrDefault(f => f.Id == id && f.StudentId == student.Id);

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

    // WHY: Lists all feedback for this owner's hostels only (with student name, rating, comment, and visibility).
    [Authorize(Roles = "Owner")]
    [HttpGet]
    public IActionResult Index()
    {
        string ownerId = GetUserId();

        List<Feedback> feedbackList = _context.Feedbacks
            .Include(f => f.Hostel)
            .Include(f => f.Student)
            .Where(f => f.Hostel!.OwnerId == ownerId)
            .OrderByDescending(f => f.CreatedAt)
            .ThenByDescending(f => f.Id)
            .ToList();

        return View(feedbackList);
    }

    // WHY: Soft-deletes feedback (sets IsHiddenByOwner = true) after verifying the hostel belongs to this owner.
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

        TempData["Success"] = "Feedback has been removed from public view.";
        return RedirectToAction("Index");
    }
}
