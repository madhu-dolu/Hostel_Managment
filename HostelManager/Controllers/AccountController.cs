using HostelManager.Data;
using HostelManager.Models;
using HostelManager.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace HostelManager.Controllers;

// Handles registration (Owner only), login, logout, password changes, and access denied.
public class AccountController : Controller
{
    private readonly UserManager<IdentityUser> _userManager;
    private readonly SignInManager<IdentityUser> _signInManager;
    private readonly HostelDbContext _context;

    public AccountController(
        UserManager<IdentityUser> userManager,
        SignInManager<IdentityUser> signInManager,
        HostelDbContext context)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _context = context;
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
    public IActionResult Login(string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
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
            // Redirect back to the page they tried to open, if it is a safe local URL.
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }

            // Send Residents to Resident Dashboard, legacy Students to My Dashboard, and Owners to Owner Dashboard.
            IdentityUser? loggedInUser = await _userManager.FindByEmailAsync(model.Email.Trim());
            if (loggedInUser != null)
            {
                if (await _userManager.IsInRoleAsync(loggedInUser, "Resident"))
                {
                    return RedirectToAction("Dashboard", "Resident");
                }
                if (await _userManager.IsInRoleAsync(loggedInUser, "Student"))
                {
                    return RedirectToAction("MyDashboard", "Dashboard");
                }
            }

            return RedirectToAction("Index", "Dashboard");
        }

        ModelState.AddModelError(string.Empty, "Invalid email or password.");
        return View(model);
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
