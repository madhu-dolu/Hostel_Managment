using System.Text;
using HostelManager.Data;
using HostelManager.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace HostelManager.Services;

public class ReminderRunResult
{
    public int StudentEmailsSent { get; set; }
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

        // Only active students are checked (BR17).
        var query = _context.Students
            .Include(s => s.Hostel)
            .Include(s => s.Bed)
            .ThenInclude(b => b!.Room)
            .Where(s => s.IsActive);

        if (!string.IsNullOrEmpty(onlyOwnerId))
        {
            query = query.Where(s => s.Hostel!.OwnerId == onlyOwnerId);
        }

        List<Student> activeStudents = query.ToList();

        // Group students by OwnerId so each owner's data is handled separately (BR25).
        var studentsByOwner = activeStudents
            .Where(s => s.Hostel != null)
            .GroupBy(s => s.Hostel!.OwnerId);

        foreach (var ownerGroup in studentsByOwner)
        {
            string ownerId = ownerGroup.Key;
            var ownerSummaryLines = new List<string>();

            foreach (Student student in ownerGroup)
            {
                int daysLeft = (student.NextDueDate.Date - today).Days;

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
                    statusLine = $"Your payment is pending since {student.NextDueDate:dd MMM yyyy}.";
                }

                // daysLeft > 1 -> no reminder needed.
                if (reminderType == null || statusLine == null)
                {
                    continue;
                }

                string hostelName = student.Hostel?.Name ?? "-";
                string roomNo = student.Bed?.Room?.RoomNumber ?? "-";
                string bedNo = student.Bed != null ? student.Bed.BedNumber.ToString() : "-";

                // Add this student to their own owner's daily summary list.
                ownerSummaryLines.Add(
                    $"- {student.Name} | Hostel: {hostelName} | Room: {roomNo} | Bed: {bedNo} | Due: {student.NextDueDate:dd MMM yyyy} | Amount: {student.MonthlyFee:0.00} ({reminderType})");

                // Prevent duplicate student reminders on the same day.
                bool alreadySentStudent = _context.ReminderLogs.Any(l =>
                    l.StudentId == student.Id &&
                    l.ReminderType == reminderType &&
                    l.SentOn == today);

                if (!alreadySentStudent)
                {
                    string subject = $"Hostel Fee Reminder ({reminderType}) - {hostelName}";
                    string body =
                        $"Hello {student.Name},\n\n" +
                        $"{statusLine}\n\n" +
                        $"Hostel: {hostelName}\n" +
                        $"Room No: {roomNo}\n" +
                        $"Bed No: {bedNo}\n" +
                        $"Due Date: {student.NextDueDate:dd MMM yyyy}\n" +
                        $"Amount: {student.MonthlyFee:0.00}\n\n" +
                        $"Please pay via UPI and upload your screenshot in HostelManager.";

                    await _emailSender.SendEmailAsync(student.Email, subject, body);

                    _context.ReminderLogs.Add(new ReminderLog
                    {
                        StudentId = student.Id,
                        ReminderType = reminderType,
                        ForDueDate = student.NextDueDate.Date,
                        SentOn = today
                    });
                    _context.SaveChanges();
                    result.StudentEmailsSent++;
                }
            }

            // Send ONE daily summary email per owner listing only their own students (BR25).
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
