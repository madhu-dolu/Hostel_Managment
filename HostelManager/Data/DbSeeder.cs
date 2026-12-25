using System.Security.Cryptography;
using Microsoft.AspNetCore.Identity;

namespace HostelManager.Data;

// Seeds required roles ("Owner" and "Resident").
// No owner or hostel is seeded (BR1, BR18).
public static class DbSeeder
{
    public static async Task SeedRolesAsync(IServiceProvider serviceProvider)
    {
        var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();

        string[] roles = { "Owner", "Resident" };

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
}
