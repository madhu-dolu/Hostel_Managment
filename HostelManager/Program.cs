using HostelManager.Data;
using HostelManager.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Register MVC controllers and Razor views.
builder.Services.AddControllersWithViews();

// Register email sender, reminder runner, and the hourly background reminder service.
builder.Services.AddScoped<EmailSender>();
builder.Services.AddScoped<ReminderRunner>();
builder.Services.AddHostedService<ReminderService>();

// Connect HostelDbContext to SQL Server LocalDB using the connection string in appsettings.json.
builder.Services.AddDbContext<HostelDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Add ASP.NET Core Identity for login, passwords, and roles (Owner and Student).
builder.Services.AddIdentity<IdentityUser, IdentityRole>(options =>
{
    // Require unique emails across the whole system (BR24).
    options.User.RequireUniqueEmail = true;

    // Simple password rules for beginner testing (at least 6 characters).
    options.Password.RequiredLength = 6;
    options.Password.RequireDigit = false;
    options.Password.RequireLowercase = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireNonAlphanumeric = false;
})
.AddEntityFrameworkStores<HostelDbContext>()
.AddDefaultTokenProviders();

// Tell Identity where our custom Login, Logout, and AccessDenied pages live.
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.LogoutPath = "/Account/Logout";
    options.AccessDeniedPath = "/Account/AccessDenied";
});

// Require login for the entire website by default (only [AllowAnonymous] pages are public).
builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
});

var app = builder.Build();

// Seed the Owner and Student roles when the app starts (skip during EF design-time commands).
if (!EF.IsDesignTime)
{
    using (var scope = app.Services.CreateScope())
    {
        await DbSeeder.SeedRolesAsync(scope.ServiceProvider);
    }
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

// Authentication checks WHO the user is (reads the login cookie).
app.UseAuthentication();

// Authorization checks WHAT the user is allowed to do (checks login and roles).
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
