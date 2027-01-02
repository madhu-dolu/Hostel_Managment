using System.Security.Claims;
using HostelManager.Data;
using HostelManager.Models;
using HostelManager.Models.ViewModels;
using HostelManager.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace HostelManager.Controllers;

// Handles registration (Owner only), login, logout, password changes, and access denied.
public class AccountController : Controller
{
    private readonly UserManager<IdentityUser> _userManager;
    private readonly SignInManager<IdentityUser> _signInManager;
    private readonly HostelDbContext _context;
    private readonly ResidentEmailOtpService _otpService;

    public AccountController(
        UserManager<IdentityUser> userManager,
        SignInManager<IdentityUser> signInManager,
        HostelDbContext context,
        ResidentEmailOtpService otpService)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _context = context;
        _otpService = otpService;
    }

    // GET: /Account/Register (public page for new hostel owners only)
    [AllowAnonymous]
    [HttpGet]
    public IActionResult Register()
    {
        return View();
    }

    // POST: /Account/Register
    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        string email = model.Email.Trim();

        // Create the Identity login user.
        var user = new IdentityUser
        {
            UserName = email,
            Email = email
        };

        IdentityResult result = await _userManager.CreateAsync(user, model.Password);

        if (!result.Succeeded)
        {
            foreach (IdentityError error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }
            return View(model);
        }

        // Always assign the "Owner" role on the server — never from a form field (BR1).
        await _userManager.AddToRoleAsync(user, "Owner");

        // Create the owner's profile row with their DisplayName and UPI ID.
        var profile = new OwnerProfile
        {
            UserId = user.Id,
            DisplayName = model.DisplayName.Trim(),
            UpiId = model.UpiId.Trim()
        };

        _context.OwnerProfiles.Add(profile);
        _context.SaveChanges();

        // Log the new owner in right away.
        await _signInManager.SignInAsync(user, isPersistent: false);

        TempData["Success"] = "Welcome! Your owner account has been created.";
        return RedirectToAction("Index", "Home");
    }

    // GET: /Account/RegisterResident (public page for students and working professionals)
    [AllowAnonymous]
    [HttpGet]
    public IActionResult RegisterResident(string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View(new ResidentRegisterViewModel());
    }

    // POST: /Account/RegisterResident
    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RegisterResident(ResidentRegisterViewModel model, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        string email = model.Email.Trim();
        string phone = model.PhoneNumber.Trim();

        IdentityUser? existingUser = await _userManager.FindByEmailAsync(email);
        if (existingUser != null)
        {
            ModelState.AddModelError(nameof(model.Email), "An account with this email already exists. Please log in instead.");
            return View(model);
        }

        var user = new IdentityUser
        {
            UserName = email,
            Email = email,
            PhoneNumber = phone,
            EmailConfirmed = false,
            PhoneNumberConfirmed = false
        };

        IdentityResult result = await _userManager.CreateAsync(user, model.Password);
        if (!result.Succeeded)
        {
            foreach (IdentityError error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }
            return View(model);
        }

        // Always assign the "Resident" role on the server — never from a form field.
        await _userManager.AddToRoleAsync(user, "Resident");

        var profile = new ResidentProfile
        {
            UserId = user.Id,
            FullName = model.FullName.Trim(),
            Email = email,
            PhoneNumber = phone,
            IsEmailVerified = false,
            IsPhoneVerified = false,
            AccountCode = DbSeeder.GenerateAccountCode(_context),
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _context.ResidentProfiles.Add(profile);
        _context.SaveChanges();

        await _signInManager.SignInAsync(user, isPersistent: false);

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return Redirect(returnUrl);
        }

        TempData["Success"] = $"Welcome, {profile.FullName}! Your resident account ({profile.AccountCode}) is ready.";
        return RedirectToAction("Dashboard", "Resident");
    }

    // GET: /Account/Login
    [AllowAnonymous]
    [HttpGet]
    public IActionResult Login(string? returnUrl = null, bool googleError = false)
    {
        ViewData["ReturnUrl"] = googleError ? null : returnUrl;
        if (googleError)
        {
            ModelState.AddModelError(string.Empty, "Google sign-in could not be completed. Please try again or use your email and password.");
        }
        return View();
    }

    // POST: /Account/Login
    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await _signInManager.PasswordSignInAsync(
            model.Email.Trim(),
            model.Password,
            model.RememberMe,
            lockoutOnFailure: false);

        if (result.Succeeded)
        {
            IdentityUser? loggedInUser = await _userManager.FindByEmailAsync(model.Email.Trim());
            return await RedirectAfterSignInAsync(loggedInUser, returnUrl);
        }

        ModelState.AddModelError(string.Empty, "Invalid email or password.");
        return View(model);
    }

    // Shared post-login redirect so password and Google sign-in behave identically.
    private async Task<IActionResult> RedirectAfterSignInAsync(IdentityUser? user, string? returnUrl)
    {
        // Redirect back to the page they tried to open, if it is a safe local URL.
        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return Redirect(returnUrl);
        }

        // Send Residents to Resident Dashboard, and Owners to Owner Dashboard.
        if (user != null && await _userManager.IsInRoleAsync(user, "Resident"))
        {
            return RedirectToAction("Dashboard", "Resident");
        }

        return RedirectToAction("Index", "Dashboard");
    }

    // POST: /Account/ExternalLogin (starts the Google OAuth 2.0 challenge)
    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ExternalLogin(string provider, string? returnUrl = null)
    {
        // Only allow Google; do not challenge if secrets are missing and the scheme is not registered.
        if (!string.Equals(provider, "Google", StringComparison.OrdinalIgnoreCase))
        {
            TempData["Error"] = "Google sign-in failed. Please try again.";
            return RedirectToAction(nameof(Login), new { returnUrl });
        }

        var schemes = await _signInManager.GetExternalAuthenticationSchemesAsync();
        bool googleEnabled = schemes.Any(s => string.Equals(s.Name, "Google", StringComparison.OrdinalIgnoreCase));
        if (!googleEnabled)
        {
            TempData["Error"] = "Google sign-in is not configured.";
            return RedirectToAction(nameof(Login), new { returnUrl });
        }

        string? redirectUrl = Url.Action(nameof(ExternalLoginCallback), "Account", new { returnUrl });
        var properties = _signInManager.ConfigureExternalAuthenticationProperties("Google", redirectUrl);
        return Challenge(properties, "Google");
    }

    // GET: /Account/ExternalLoginCallback (handles Google's response; existing accounts only)
    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> ExternalLoginCallback(string? returnUrl = null, string? remoteError = null)
    {
        if (!string.IsNullOrEmpty(remoteError))
        {
            TempData["Error"] = "Google sign-in failed. Please try again.";
            return RedirectToAction(nameof(Login), new { returnUrl });
        }

        ExternalLoginInfo? info = await _signInManager.GetExternalLoginInfoAsync();
        if (info == null)
        {
            TempData["Error"] = "Google sign-in failed. Please try again.";
            return RedirectToAction(nameof(Login), new { returnUrl });
        }

        string? email = info.Principal.FindFirstValue(ClaimTypes.Email);
        if (string.IsNullOrWhiteSpace(email))
        {
            TempData["Error"] = "Google sign-in failed. Please try again.";
            return RedirectToAction(nameof(Login), new { returnUrl });
        }

        // If this Google login is already linked in AspNetUserLogins, sign that user in right away.
        var signInResult = await _signInManager.ExternalLoginSignInAsync(
            info.LoginProvider,
            info.ProviderKey,
            isPersistent: false,
            bypassTwoFactor: true);

        if (signInResult.Succeeded)
        {
            IdentityUser? linkedUser = await _userManager.FindByLoginAsync(info.LoginProvider, info.ProviderKey);
            return await RedirectAfterSignInAsync(linkedUser, returnUrl);
        }

        // Otherwise match an EXISTING account by email. Never create accounts or assign roles (BR1, BR2).
        IdentityUser? user = await _userManager.FindByEmailAsync(email.Trim());
        if (user == null)
        {
            TempData["Error"] = "No account found for this Google email. Please create an owner or resident account first.";
            return RedirectToAction(nameof(Login), new { returnUrl });
        }

        // Link this Google login to the existing account in AspNetUserLogins and sign them in.
        IdentityResult addLoginResult = await _userManager.AddLoginAsync(user, info);
        if (!addLoginResult.Succeeded)
        {
            TempData["Error"] = "Google sign-in failed. Please try again.";
            return RedirectToAction(nameof(Login), new { returnUrl });
        }

        await _signInManager.SignInAsync(user, isPersistent: false);
        return await RedirectAfterSignInAsync(user, returnUrl);
    }

    // GET: /Account/ResidentEmailLogin (public passwordless email code sign-in for Residents only)
    [AllowAnonymous]
    [HttpGet]
    public IActionResult ResidentEmailLogin(string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View(new ResidentEmailOtpRequestViewModel());
    }

    // POST: /Account/ResidentEmailLogin
    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("resident-otp-request")]
    public async Task<IActionResult> ResidentEmailLogin(ResidentEmailOtpRequestViewModel model, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        string? clientIp = HttpContext.Connection.RemoteIpAddress?.ToString();
        OtpRequestResult result = await _otpService.RequestOtpAsync(model.Email, clientIp);

        if (result.Status == OtpRequestStatus.Sent)
        {
            TempData["OtpEmail"] = model.Email.Trim();
            TempData["Success"] = result.Message;
            if (result.UsedConsoleFallback)
            {
                TempData["Info"] = "Development mode: SMTP is not configured, so the code was written to the application console log.";
            }
            return RedirectToAction(nameof(VerifyResidentEmailOtp), new { returnUrl });
        }

        ModelState.AddModelError(string.Empty, result.Message);
        return View(model);
    }

    // GET: /Account/VerifyResidentEmailOtp
    [AllowAnonymous]
    [HttpGet]
    public IActionResult VerifyResidentEmailOtp(string? email = null, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        string? rememberedEmail = TempData.Peek("OtpEmail") as string;
        return View(new ResidentEmailOtpVerifyViewModel
        {
            Email = !string.IsNullOrWhiteSpace(email) ? email.Trim() : (rememberedEmail ?? string.Empty)
        });
    }

    // POST: /Account/VerifyResidentEmailOtp
    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("resident-otp-verify")]
    public async Task<IActionResult> VerifyResidentEmailOtp(ResidentEmailOtpVerifyViewModel model, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        OtpVerifyResult result = await _otpService.VerifyOtpAsync(model.Email, model.Code);
        if (!result.Succeeded || result.User == null)
        {
            ModelState.AddModelError(string.Empty, result.Message);
            return View(model);
        }

        await _signInManager.SignInAsync(result.User, isPersistent: model.RememberMe);
        TempData.Remove("OtpEmail");

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return Redirect(returnUrl);
        }

        return RedirectToAction("Dashboard", "Resident");
    }

    // POST: /Account/Logout
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();
        TempData["Success"] = "You have been logged out.";
        return RedirectToAction("Index", "Home");
    }

    // GET: /Account/ChangePassword
    [HttpGet]
    public IActionResult ChangePassword()
    {
        return View();
    }

    // POST: /Account/ChangePassword
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        IdentityUser? user = await _userManager.GetUserAsync(User);
        if (user == null)
        {
            return RedirectToAction("Login");
        }

        IdentityResult result = await _userManager.ChangePasswordAsync(
            user,
            model.CurrentPassword,
            model.NewPassword);

        if (!result.Succeeded)
        {
            foreach (IdentityError error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }
            return View(model);
        }

        // Refresh the login cookie so the user stays signed in.
        await _signInManager.RefreshSignInAsync(user);
        TempData["Success"] = "Your password has been changed.";
        return RedirectToAction("Index", "Home");
    }

    // GET: /Account/AccessDenied
    [AllowAnonymous]
    [HttpGet]
    public IActionResult AccessDenied()
    {
        return View();
    }
}
