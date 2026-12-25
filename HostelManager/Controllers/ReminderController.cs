using System.Security.Claims;
using HostelManager.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HostelManager.Controllers;

// Owner-only page to manually trigger today's reminders for their own hostels (for testing).
[Authorize(Roles = "Owner")]
public class ReminderController : Controller
{
    private readonly ReminderRunner _runner;

    public ReminderController(ReminderRunner runner)
    {
        _runner = runner;
    }

    private string GetOwnerId()
    {
        return User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
    }

    // GET: /Reminder
    [HttpGet]
    public IActionResult Index()
    {
        return View();
    }

    // POST: /Reminder/RunNow
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RunNow()
    {
        string ownerId = GetOwnerId();

        // Only check and send reminders for THIS owner's hostels (BR20, BR25).
        ReminderRunResult result = await _runner.RunAsync(ownerId);

        if (result.ResidentEmailsSent == 0 && result.OwnerSummariesSent == 0)
        {
            TempData["Success"] = "Reminder check finished: no new reminders needed today (or already sent today).";
        }
        else
        {
            TempData["Success"] = $"Reminder check finished: {result.ResidentEmailsSent} resident reminder(s) and {result.OwnerSummariesSent} owner summary email(s) sent/logged.";
        }

        return RedirectToAction("Index");
    }
}
