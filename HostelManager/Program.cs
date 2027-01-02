using HostelManager.Data;
using HostelManager.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

// Register MVC controllers and Razor views.
builder.Services.AddControllersWithViews();

// Persist Data Protection keys on disk (outside wwwroot, git-ignored) so login cookies
// and Google OAuth state cookies survive app pool restarts on shared hosting.
string dataProtectionKeysPath = Path.Combine(builder.Environment.ContentRootPath, "PrivateUploads", "keys");
Directory.CreateDirectory(dataProtectionKeysPath);
builder.Services.AddDataProtection()
    .PersistKeysToFileSystem(new DirectoryInfo(dataProtectionKeysPath))
    .SetApplicationName("HostelManager");

// Register email sender, resident OTP service, reminder runner, and the hourly background reminder service.
builder.Services.AddScoped<EmailSender>();
builder.Services.AddScoped<ResidentEmailOtpService>();
builder.Services.AddScoped<ReminderRunner>();
builder.Services.AddHostedService<ReminderService>();

// Add per-IP rate limiting for the resident email OTP endpoints.
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = async (context, cancellationToken) =>
    {
        context.HttpContext.Response.ContentType = "text/plain; charset=utf-8";
        await context.HttpContext.Response.WriteAsync(
            "Too many requests. Please wait a few minutes and try again.",
            cancellationToken);
    };

    options.AddPolicy("resident-otp-request", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(15),
                QueueLimit = 0,
                AutoReplenishment = true
            }));

    options.AddPolicy("resident-otp-verify", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 15,
                Window = TimeSpan.FromMinutes(15),
                QueueLimit = 0,
                AutoReplenishment = true
            }));
});

// Connect HostelDbContext to SQL Server LocalDB using the connection string in appsettings.json.
builder.Services.AddDbContext<HostelDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Add ASP.NET Core Identity for login, passwords, and roles (Owner and Resident).
builder.Services.AddIdentity<IdentityUser, IdentityRole>(options =>
{
    // Require unique emails across the whole system (BR24).
    options.User.RequireUniqueEmail = true;

    // Strong Google-style password rules (applies to password accounts only, not Google OAuth 2.0).
    options.Password.RequiredLength = 8;
    options.Password.RequireDigit = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireNonAlphanumeric = true;
})
.AddPasswordValidator<StrongPasswordValidator>()
.AddEntityFrameworkStores<HostelDbContext>()
.AddDefaultTokenProviders();

// Register Google sign-in only when both secrets are configured so clones without secrets still start normally.
string? googleClientId = builder.Configuration["Authentication:Google:ClientId"];
string? googleClientSecret = builder.Configuration["Authentication:Google:ClientSecret"];
if (!string.IsNullOrWhiteSpace(googleClientId) && !string.IsNullOrWhiteSpace(googleClientSecret))
{
    builder.Services.AddAuthentication()
        .AddGoogle(options =>
        {
            options.ClientId = googleClientId;
            options.ClientSecret = googleClientSecret;
            options.SaveTokens = false;
            // OAuth failures occur in middleware, before the MVC callback.
            options.Events.OnRemoteFailure = context =>
            {
                var logger = context.HttpContext.RequestServices
                    .GetRequiredService<ILoggerFactory>().CreateLogger("GoogleOAuth");
                // Log only a bounded category; provider messages may contain credentials.
                string message = context.Failure?.Message ?? string.Empty;
                string category = message.Contains("correlation", StringComparison.OrdinalIgnoreCase) ? "correlation"
                    : message.Contains("state", StringComparison.OrdinalIgnoreCase) ? "state"
                    : message.Contains("invalid_client", StringComparison.OrdinalIgnoreCase) ? "invalid_client"
                    : message.Contains("invalid_grant", StringComparison.OrdinalIgnoreCase) ? "invalid_grant"
                    : message.Contains("access_denied", StringComparison.OrdinalIgnoreCase) ? "access_denied"
                    : "other";
                logger.LogWarning("Google OAuth callback failed ({Category}); request {TraceId}.",
                    category, context.HttpContext.TraceIdentifier);
                context.HandleResponse();
                // Do not include state, code, provider errors or a callback URL in this redirect.
                context.Response.Redirect(context.Request.PathBase.Add(new PathString("/Account/Login"))
                    .ToUriComponent() + "?googleError=true");
                return Task.CompletedTask;
            };
        });
}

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

// Ensure private upload folders exist on startup.
Directory.CreateDirectory(Path.Combine(app.Environment.ContentRootPath, "PrivateUploads", "payments"));
Directory.CreateDirectory(Path.Combine(app.Environment.ContentRootPath, "PrivateUploads", "complaints"));

// Apply pending migrations and seed Owner/Resident roles on startup (skip during EF design-time commands).
if (!EF.IsDesignTime)
{
    using (var scope = app.Services.CreateScope())
    {
        try
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<HostelDbContext>();
            dbContext.Database.Migrate();
            await DbSeeder.SeedRolesAsync(scope.ServiceProvider);
        }
        catch (Exception ex)
        {
            var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
            logger.LogError(ex, "An error occurred while migrating or seeding the database on startup.");
            // Do not accept requests when the database or required roles are not ready.
            throw;
        }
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
// Serve static files (CSS, JS, Bootstrap) before authorization so Login/Register pages are styled.
app.UseStaticFiles();
app.UseRouting();
app.UseRateLimiter();

// Authentication checks WHO the user is (reads the login cookie).
app.UseAuthentication();

// Authorization checks WHAT the user is allowed to do (checks login and roles).
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
