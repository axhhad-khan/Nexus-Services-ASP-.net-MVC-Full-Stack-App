using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NexusService.Data;
using NexusService.Models;

namespace NexusService.Controllers;

public sealed class AccountController(
    UserManager<AppUser> userManager,
    SignInManager<AppUser> signInManager,
    ApplicationDbContext db) : Controller
{
    [AllowAnonymous]
    public IActionResult Login(string? returnUrl = null) => View(new LoginViewModel { ReturnUrl = returnUrl });

    [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var result = await signInManager.PasswordSignInAsync(model.Email, model.Password, model.RememberMe, lockoutOnFailure: true);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, "Email or password is incorrect.");
            return View(model);
        }

        if (!string.IsNullOrWhiteSpace(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
            return Redirect(model.ReturnUrl);

        var user = await userManager.FindByEmailAsync(model.Email);
        IList<string> roles = user is null ? new List<string>() : await userManager.GetRolesAsync(user);
        if (roles.Contains(Roles.Admin)) return RedirectToAction("Index", "Admin");
        if (roles.Contains(Roles.Retail)) return RedirectToAction("Index", "Retail");
        if (roles.Contains(Roles.Technical)) return RedirectToAction("Index", "Technical");
        if (roles.Contains(Roles.Accounts)) return RedirectToAction("Index", "Accounts");
        return RedirectToAction("Index", "Customer");
    }

    [AllowAnonymous]
    public async Task<IActionResult> Register()
    {
        var model = new RegisterCustomerViewModel { Cities = await db.Cities.OrderBy(city => city.Name).ToListAsync() };
        return View(model);
    }

    [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterCustomerViewModel model)
    {
        model.Cities = await db.Cities.OrderBy(city => city.Name).ToListAsync();
        if (!ModelState.IsValid)
            return View(model);

        var customer = new Customer
        {
            FullName = model.FullName.Trim(),
            Email = model.Email.Trim(),
            Phone = model.Phone.Trim(),
            Address = model.Address.Trim(),
            CityId = model.CityId
        };
        db.Customers.Add(customer);
        await db.SaveChangesAsync();

        var user = new AppUser
        {
            UserName = model.Email.Trim(),
            Email = model.Email.Trim(),
            DisplayName = model.FullName.Trim(),
            CustomerId = customer.Id
        };
        var result = await userManager.CreateAsync(user, model.Password);
        if (!result.Succeeded)
        {
            db.Customers.Remove(customer);
            await db.SaveChangesAsync();
            foreach (var error in result.Errors)
                ModelState.AddModelError(string.Empty, error.Description);
            return View(model);
        }

        await userManager.AddToRoleAsync(user, Roles.Customer);
        await signInManager.SignInAsync(user, isPersistent: false);
        return RedirectToAction("Index", "Customer");
    }

    [Authorize]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await signInManager.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    [AllowAnonymous]
    public IActionResult AccessDenied() => View();
}