using System.Security.Cryptography;
using HostelManager.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace HostelManager.Data;

// Seeds required roles ("Owner", "Student", "Resident") and safely backfills legacy resident memberships.
// No owner or hostel is seeded (BR1, BR18).
public static class DbSeeder
{
    public static async Task SeedRolesAsync(IServiceProvider serviceProvider)
    {
        var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();

        string[] roles = { "Owner", "Student", "Resident" };

        foreach (string roleName in roles)
        {
            bool exists = await roleManager.RoleExistsAsync(roleName);
            if (!exists)
            {
                await roleManager.CreateAsync(new IdentityRole(roleName));
            }
        }
    }

    // Generates a unique readable resident AccountCode such as BMB-482913.
    public static string GenerateAccountCode(HostelDbContext db)
    {
        for (int attempt = 0; attempt < 20; attempt++)
        {
            int num = RandomNumberGenerator.GetInt32(100000, 999999);
            string code = $"BMB-{num}";
            if (!db.ResidentProfiles.Any(r => r.AccountCode == code))
            {
                return code;
            }
        }

        return $"BMB-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";
    }

    // Safely backfills ResidentProfile + HostelMembership for legacy Student rows without touching passwords or deleting anything.
    public static Task BackfillLegacyResidentsAsync(IServiceProvider serviceProvider)
    {
        var db = serviceProvider.GetRequiredService<HostelDbContext>();

        List<Student> legacyStudents = db.Students
            .Include(s => s.Bed)
            .Where(s => !string.IsNullOrEmpty(s.UserId))
            .ToList();

        bool changed = false;

        foreach (Student student in legacyStudents)
        {
            string userId = student.UserId!;

            if (!db.ResidentProfiles.Any(rp => rp.UserId == userId))
            {
                db.ResidentProfiles.Add(new ResidentProfile
                {
                    UserId = userId,
                    FullName = student.Name,
                    Email = student.Email,
                    PhoneNumber = student.Phone,
                    IsEmailVerified = false,
                    IsPhoneVerified = false,
                    AccountCode = GenerateAccountCode(db),
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                });
                changed = true;
            }

            if (!db.HostelMemberships.Any(m => m.LegacyStudentId == student.Id))
            {
                int? roomId = student.Bed?.RoomId;
                if (roomId == null)
                {
                    // If legacy student already left (BedId is null), link to first room of their hostel if any exists.
                    roomId = db.Rooms.Where(r => r.HostelId == student.HostelId).Select(r => (int?)r.Id).FirstOrDefault();
                }

                if (roomId.HasValue)
                {
                    db.HostelMemberships.Add(new HostelMembership
                    {
                        UserId = userId,
                        LegacyStudentId = student.Id,
                        HostelId = student.HostelId,
                        RoomId = roomId.Value,
                        BedId = student.BedId,
                        JoiningDate = student.JoinDate,
                        VacatingDate = student.IsActive ? null : DateTime.Today,
                        Status = student.IsActive ? MembershipStatus.Active : MembershipStatus.Vacated,
                        MonthlyFee = student.MonthlyFee,
                        CreatedAt = DateTime.UtcNow,
                        UpdatedAt = DateTime.UtcNow
                    });
                    changed = true;
                }
            }
        }

        if (changed)
        {
            db.SaveChanges();
        }

        return Task.CompletedTask;
    }
}
