using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MBBSFMetricsDashboard.Models;
using MBBSFMetricsDashboard.Services;

namespace MBBSFMetricsDashboard.Controllers;

[Authorize(Roles = "User")]
[ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
public class StaffController(AccountService accounts, DashboardViewModelService dashboards) : Controller
{
    [AllowAnonymous]
    [HttpGet]
    public IActionResult Login()
    {
        if (User.IsInRole("User")) return RedirectToAction(nameof(Dashboard));
        if (User.IsInRole("Admin")) return RedirectToAction("Dashboard", "Admin");
        return View(new LoginViewModel());
    }

    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid) return View(model);
        var account = accounts.Authenticate(model.Username, model.Password, "User");
        if (account is null)
        {
            ModelState.AddModelError(string.Empty, "The username or password is incorrect.");
            return View(model);
        }
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
            AccountService.PrincipalFor(account), new AuthenticationProperties { IsPersistent = false });
        return account.MustChangePassword
            ? RedirectToAction("ChangePassword", "Account")
            : RedirectToAction(nameof(Dashboard));
    }

    [HttpGet]
    public async Task<IActionResult> Dashboard(
        string? courseraSort,
        string? activeTab,
        string? courseraCourse,
        CancellationToken cancellationToken)
    {
        if (courseraSort is not null && !DashboardViewModelFactory.IsCourseraSortSupported(courseraSort))
        {
            return BadRequest("Unsupported Coursera sort option.");
        }

        return View(await dashboards.CreateAsync(false, courseraSort, activeTab, courseraCourse, cancellationToken));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Index", "Login");
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult AccessDenied()
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        return View();
    }
}
