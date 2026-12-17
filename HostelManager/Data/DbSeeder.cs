using Microsoft.AspNetCore.Identity;

namespace HostelManager.Data;

// Creates the two required roles ("Owner" and "Student") when the app starts.
// No owner or hostel is seeded (BR1, BR18).
public static class DbSeeder
{
    public static async Task SeedRolesAsync(IServiceProvider serviceProvider)
    {
        // Get RoleManager from the dependency injection container.
        var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();

        string[] roles = { "Owner", "Student" };

        foreach (string roleName in roles)
        {
            // Only create the role if it does not already exist.
            bool exists = await roleManager.RoleExistsAsync(roleName);
            if (!exists)
            {
                await roleManager.CreateAsync(new IdentityRole(roleName));
            }
        }
    }
}
