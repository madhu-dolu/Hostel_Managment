using System.Text;
using HostelManager.Data;
using HostelManager.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace HostelManager.Services;

public class ReminderRunResult
{
    public int ResidentEmailsSent { get; set; }
    public int OwnerSummariesSent { get; set; }
}

// Contains the reminder check logic shared by ReminderService (background job) and ReminderController (Run now).
public class ReminderRunner
{
    private readonly HostelDbContext _context;
    private readonly UserManager<IdentityUser> _userManager;
    private readonly EmailSender _emailSender;

    public ReminderRunner(
        HostelDbContext context,
        UserManager<IdentityUser> userManager,
        EmailSender emailSender)
    {
        _context = context;
        _userManager = userManager;
        _emailSender = emailSender;
    }

    // Runs reminders for all owners (when onlyOwnerId is null) or for one specific owner.
    public async Task<ReminderRunResult> RunAsync(string? onlyOwnerId = null)
    {
        var result = new ReminderRunResult();
        DateTime today = DateTime.Today;

        // Only active resident memberships are checked (BR17).
        var query = _context.HostelMemberships
            .Include(m => m.Hostel)
            .Include(m => m.Room)
            .Include(m => m.Bed)
            .Where(m => m.Status == MembershipStatus.Active);

        if (!string.IsNullOrEmpty(onlyOwnerId))
        {
            query = query.Where(m => m.Hostel!.OwnerId == onlyOwnerId);
        }

        List<HostelMembership> activeMemberships = query.ToList();
        var userIds = activeMemberships.Select(m => m.UserId).Distinct().ToList();
        var profilesByUserId = _context.ResidentProfiles
            .Where(rp => userIds.Contains(rp.UserId))
            .ToDictionary(rp => rp.UserId);

        // Group memberships by OwnerId so each owner's data is handled separately (BR25).
        var membershipsByOwner = activeMemberships
            .Where(m => m.Hostel != null)
            .GroupBy(m => m.Hostel!.OwnerId);

        foreach (var ownerGroup in membershipsByOwner)
        {
            string ownerId = ownerGroup.Key;
            var ownerSummaryLines = new List<string>();

            foreach (HostelMembership membership in ownerGroup)
            {
                profilesByUserId.TryGetValue(membership.UserId, out ResidentProfile? profile);
                string residentName = profile?.FullName ?? "Resident";
                string residentEmail = profile?.Email ?? string.Empty;

                DateTime dueDate = BillingRules.GetEffectiveDueDate(membership.JoiningDate, membership.NextDueDate);
                int daysLeft = (dueDate.Date - today).Days;

                string? reminderType = null;
                string? statusLine = null;

                if (daysLeft == 1)
                {
                    reminderType = "DayBefore";
                    statusLine = "Your payment is due tomorrow.";
                }
                else if (daysLeft == 0)
                {
                    reminderType = "DueToday";
                    statusLine = "Your payment is due today.";
                }
                else if (daysLeft < 0)
                {
                    reminderType = "Overdue";
                    statusLine = $"Your payment is pending since {dueDate:dd MMM yyyy}.";
                }

                // daysLeft > 1 -> no reminder needed.
                if (reminderType == null || statusLine == null)
                {
                    continue;
                }

                string hostelName = membership.Hostel?.Name ?? "-";
                string roomNo = membership.Room?.RoomNumber ?? membership.Bed?.Room?.RoomNumber ?? "-";
                string bedNo = membership.Bed != null ? membership.Bed.BedNumber.ToString() : "-";

                // Add this resident to their own owner's daily summary list.
                ownerSummaryLines.Add(
                    $"- {residentName} | Hostel: {hostelName} | Room: {roomNo} | Bed: {bedNo} | Due: {dueDate:dd MMM yyyy} | Amount: {membership.MonthlyFee:0.00} ({reminderType})");

                // Prevent duplicate resident reminders on the same day.
                bool alreadySentResident = _context.ReminderLogs.Any(l =>
                    l.HostelMembershipId == membership.Id &&
                    l.ReminderType == reminderType &&
                    l.SentOn == today);

                if (!alreadySentResident && !string.IsNullOrWhiteSpace(residentEmail))
                {
                    string subject = $"Hostel Fee Reminder ({reminderType}) - {hostelName}";
                    string body =
                        $"Hello {residentName},\n\n" +
                        $"{statusLine}\n\n" +
                        $"Hostel: {hostelName}\n" +
                        $"Room No: {roomNo}\n" +
                        $"Bed No: {bedNo}\n" +
                        $"Due Date: {dueDate:dd MMM yyyy}\n" +
                        $"Amount: {membership.MonthlyFee:0.00}\n\n" +
                        $"Please pay via UPI and upload your screenshot in HostelManager.";

                    await _emailSender.SendEmailAsync(residentEmail, subject, body);

                    _context.ReminderLogs.Add(new ReminderLog
                    {
                        HostelMembershipId = membership.Id,
                        ReminderType = reminderType,
                        ForDueDate = dueDate.Date,
                        SentOn = today
                    });
                    _context.SaveChanges();
                    result.ResidentEmailsSent++;
                }
            }

            // Send ONE daily summary email per owner listing only their own residents (BR25).
            if (ownerSummaryLines.Count > 0)
            {
                bool alreadySentOwner = _context.ReminderLogs.Any(l =>
                    l.OwnerId == ownerId &&
                    l.ReminderType == "OwnerSummary" &&
                    l.SentOn == today);

                if (!alreadySentOwner)
                {
                    IdentityUser? ownerUser = await _userManager.FindByIdAsync(ownerId);
                    if (ownerUser != null && !string.IsNullOrWhiteSpace(ownerUser.Email))
                    {
                        var sb = new StringBuilder();
                        sb.AppendLine($"Daily Payment Reminder Summary ({today:dd MMM yyyy}):");
                        sb.AppendLine();
                        foreach (string line in ownerSummaryLines)
                        {
                            sb.AppendLine(line);
                        }

                        await _emailSender.SendEmailAsync(
                            ownerUser.Email,
                            $"HostelManager Daily Summary - {today:dd MMM yyyy}",
                            sb.ToString());

                        _context.ReminderLogs.Add(new ReminderLog
                        {
                            OwnerId = ownerId,
                            ReminderType = "OwnerSummary",
                            SentOn = today
                        });
                        _context.SaveChanges();
                        result.OwnerSummariesSent++;
                    }
                }
            }
        }

        return result;
    }
}
