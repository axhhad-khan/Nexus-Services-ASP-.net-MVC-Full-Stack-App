using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NexusService.Data;
using NexusService.Models;

namespace NexusService.Controllers;

[Authorize(Roles = Roles.Admin)]
public sealed class AdminController(
    ApplicationDbContext db,
    UserManager<AppUser> userManager) : Controller
{
    public async Task<IActionResult> Index()
    {
        ViewBag.CustomerCount = await db.Customers.CountAsync();
        ViewBag.OrderCount = await db.Orders.CountAsync();
        ViewBag.ConnectionCount = await db.Connections.CountAsync();
        ViewBag.DueAmount = await db.Bills.SumAsync(bill => (decimal?)bill.DueAmount) ?? 0m;
        ViewBag.RecentOrders = (await db.Orders.Include(order => order.Customer).Include(order => order.Plan)
            .ToListAsync()).OrderByDescending(order => order.CreatedAt).Take(8).ToList();
        return View();
    }

    public async Task<IActionResult> Employees()
    {
        var users = await userManager.Users.OrderBy(user => user.DisplayName).ToListAsync();
        var employees = new List<EmployeeRowViewModel>();
        foreach (var user in users)
        {
            var roles = await userManager.GetRolesAsync(user);
            var role = roles.FirstOrDefault(item => item != Roles.Customer);
            if (role is not null)
                employees.Add(new EmployeeRowViewModel(user, role, user.LockoutEnd > DateTimeOffset.UtcNow));
        }
        return View(employees);
    }

    [HttpGet]
    public IActionResult CreateEmployee() => View(new EmployeeCreateViewModel());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateEmployee(EmployeeCreateViewModel model)
    {
        if (!Roles.All.Where(role => role != Roles.Customer).Contains(model.Role))
            ModelState.AddModelError(nameof(model.Role), "Select a valid employee role.");
        if (!ModelState.IsValid)
            return View(model);

        var user = new AppUser
        {
            UserName = model.Email.Trim(),
            Email = model.Email.Trim(),
            DisplayName = model.DisplayName.Trim(),
            EmailConfirmed = true
        };
        var result = await userManager.CreateAsync(user, model.Password);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
                ModelState.AddModelError(string.Empty, error.Description);
            return View(model);
        }

        await userManager.AddToRoleAsync(user, model.Role);
        TempData["Success"] = "Employee account created.";
        return RedirectToAction(nameof(Employees));
    }

    [HttpGet]
    public async Task<IActionResult> EditEmployee(string id)
    {
        var user = await userManager.FindByIdAsync(id);
        if (user is null) return NotFound();
        var role = (await userManager.GetRolesAsync(user)).FirstOrDefault(item => item != Roles.Customer);
        if (role is null) return NotFound();
        return View(new EmployeeEditViewModel { Id = user.Id, DisplayName = user.DisplayName, Email = user.Email ?? "", Role = role });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> EditEmployee(EmployeeEditViewModel model)
    {
        if (!Roles.All.Where(role => role != Roles.Customer).Contains(model.Role))
            ModelState.AddModelError(nameof(model.Role), "Select a valid employee role.");
        if (!ModelState.IsValid) return View(model);
        var user = await userManager.FindByIdAsync(model.Id);
        if (user is null) return NotFound();

        user.DisplayName = model.DisplayName.Trim();
        var emailResult = await userManager.SetEmailAsync(user, model.Email.Trim());
        var nameResult = await userManager.SetUserNameAsync(user, model.Email.Trim());
        if (!emailResult.Succeeded || !nameResult.Succeeded)
        {
            foreach (var error in emailResult.Errors.Concat(nameResult.Errors))
                ModelState.AddModelError(string.Empty, error.Description);
            return View(model);
        }
        await userManager.UpdateAsync(user);
        var currentRoles = await userManager.GetRolesAsync(user);
        await userManager.RemoveFromRolesAsync(user, currentRoles);
        await userManager.AddToRoleAsync(user, model.Role);
        TempData["Success"] = "Employee details updated.";
        return RedirectToAction(nameof(Employees));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteEmployee(string id)
    {
        if (id == userManager.GetUserId(User))
        {
            TempData["Error"] = "You cannot delete your own admin account.";
            return RedirectToAction(nameof(Employees));
        }
        var user = await userManager.FindByIdAsync(id);
        if (user is null) return NotFound();
        var result = await userManager.DeleteAsync(user);
        if (!result.Succeeded)
        {
            TempData["Error"] = string.Join("; ", result.Errors.Select(error => error.Description));
            return RedirectToAction(nameof(Employees));
        }
        TempData["Success"] = "Employee account deleted.";
        return RedirectToAction(nameof(Employees));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SetEmployeeAccess(string id, bool disabled)
    {
        if (id == userManager.GetUserId(User))
        {
            TempData["Error"] = "You cannot disable your own admin account.";
            return RedirectToAction(nameof(Employees));
        }
        var user = await userManager.FindByIdAsync(id);
        if (user is null) return NotFound();
        user.LockoutEnabled = true;
        user.LockoutEnd = disabled ? DateTimeOffset.MaxValue : DateTimeOffset.UtcNow.AddMinutes(-1);
        await userManager.UpdateAsync(user);
        TempData["Success"] = disabled ? "Employee access disabled." : "Employee access restored.";
        return RedirectToAction(nameof(Employees));
    }

    public async Task<IActionResult> Resources()
    {
        ViewBag.Vendors = await db.Vendors.OrderBy(vendor => vendor.Name).ToListAsync();
        ViewBag.Shops = await db.RetailShops.Include(shop => shop.City).OrderBy(shop => shop.Name).ToListAsync();
        ViewBag.Cities = await db.Cities.OrderBy(city => city.Name).ToListAsync();
        return View();
    }

    public async Task<IActionResult> Customers()
    {
        var customers = await db.Customers.Include(customer => customer.City)
            .OrderBy(customer => customer.FullName).ToListAsync();
        return View(customers);
    }

    [HttpGet]
    public async Task<IActionResult> EditCustomer(int id)
    {
        var customer = await db.Customers.FindAsync(id);
        if (customer is null) return NotFound();
        ViewBag.Cities = await db.Cities.OrderBy(city => city.Name).ToListAsync();
        return View(customer);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> EditCustomer(Customer customer)
    {
        if (!ModelState.IsValid || !await db.Cities.AnyAsync(city => city.Id == customer.CityId))
            return RedirectToAction(nameof(Customers));
        var existing = await db.Customers.FindAsync(customer.Id);
        if (existing is null) return NotFound();
        existing.FullName = customer.FullName.Trim();
        existing.Email = customer.Email.Trim();
        existing.Phone = customer.Phone.Trim();
        existing.Address = customer.Address.Trim();
        existing.CityId = customer.CityId;
        await db.SaveChangesAsync();
        TempData["Success"] = "Customer details updated.";
        return RedirectToAction(nameof(Customers));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteCustomer(int id)
    {
        var customer = await db.Customers.FindAsync(id);
        if (customer is null) return NotFound();
        if (await db.Orders.AnyAsync(order => order.CustomerId == id) || await db.Connections.AnyAsync(connection => connection.CustomerId == id))
        {
            TempData["Error"] = "Customer has orders or connections and cannot be deleted.";
            return RedirectToAction(nameof(Customers));
        }
        db.Customers.Remove(customer);
        await db.SaveChangesAsync();
        TempData["Success"] = "Customer deleted.";
        return RedirectToAction(nameof(Customers));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateCity(City city)
    {
        city.Name = city.Name?.Trim() ?? "";
        city.Code = city.Code?.Trim().ToUpperInvariant() ?? "";
        if (!ModelState.IsValid) return RedirectToAction(nameof(Resources));
        if (await db.Cities.AnyAsync(item => item.Code == city.Code))
        {
            TempData["Error"] = "That city code is already in use.";
            return RedirectToAction(nameof(Resources));
        }
        db.Cities.Add(city);
        await db.SaveChangesAsync();
        TempData["Success"] = "City added.";
        return RedirectToAction(nameof(Resources));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> EditCity(int id, string name, string code)
    {
        var city = await db.Cities.FindAsync(id);
        if (city is null) return NotFound();
        name = name?.Trim() ?? "";
        code = code?.Trim().ToUpperInvariant() ?? "";
        if (name.Length == 0 || code.Length != 3)
        {
            TempData["Error"] = "City name and a 3-character city code are required.";
            return RedirectToAction(nameof(Resources));
        }
        if (await db.Cities.AnyAsync(item => item.Id != id && item.Code == code))
        {
            TempData["Error"] = "That city code is already in use.";
            return RedirectToAction(nameof(Resources));
        }
        city.Name = name;
        city.Code = code;
        await db.SaveChangesAsync();
        TempData["Success"] = "City updated.";
        return RedirectToAction(nameof(Resources));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteCity(int id)
    {
        var city = await db.Cities.FindAsync(id);
        if (city is null) return NotFound();
        if (await db.Customers.AnyAsync(customer => customer.CityId == id) || await db.RetailShops.AnyAsync(shop => shop.CityId == id))
        {
            TempData["Error"] = "City is referenced by customers or shops and cannot be deleted.";
            return RedirectToAction(nameof(Resources));
        }
        db.Cities.Remove(city);
        await db.SaveChangesAsync();
        TempData["Success"] = "City deleted.";
        return RedirectToAction(nameof(Resources));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateVendor(Vendor vendor)
    {
        if (!ModelState.IsValid) return RedirectToAction(nameof(Resources));
        db.Vendors.Add(vendor);
        await db.SaveChangesAsync();
        TempData["Success"] = "Vendor added.";
        return RedirectToAction(nameof(Resources));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateShop(RetailShop shop)
    {
        if (!ModelState.IsValid || !await db.Cities.AnyAsync(city => city.Id == shop.CityId))
        {
            TempData["Error"] = "Enter valid retail shop details and select an existing city.";
            return RedirectToAction(nameof(Resources));
        }
        db.RetailShops.Add(shop);
        await db.SaveChangesAsync();
        TempData["Success"] = "Retail shop added.";
        return RedirectToAction(nameof(Resources));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SetShopStatus(int id, bool isActive)
    {
        var shop = await db.RetailShops.FindAsync(id);
        if (shop is null) return NotFound();
        shop.IsActive = isActive;
        await db.SaveChangesAsync();
        TempData["Success"] = isActive ? "Retail shop activated." : "Retail shop deactivated.";
        return RedirectToAction(nameof(Resources));
    }

    [HttpGet]
    public async Task<IActionResult> EditVendor(int id)
    {
        var vendor = await db.Vendors.FindAsync(id);
        return vendor is null ? NotFound() : View(vendor);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> EditVendor(Vendor vendor)
    {
        var existing = await db.Vendors.FindAsync(vendor.Id);
        if (existing is null) return NotFound();
        existing.Name = vendor.Name.Trim();
        existing.Email = vendor.Email?.Trim() ?? "";
        existing.Phone = vendor.Phone?.Trim() ?? "";
        existing.Address = vendor.Address?.Trim() ?? "";
        await db.SaveChangesAsync();
        TempData["Success"] = "Vendor updated.";
        return RedirectToAction(nameof(Resources));
    }

    [HttpGet]
    public async Task<IActionResult> EditShop(int id)
    {
        var shop = await db.RetailShops.Include(item => item.City).FirstOrDefaultAsync(item => item.Id == id);
        if (shop is null) return NotFound();
        ViewBag.Cities = await db.Cities.OrderBy(city => city.Name).ToListAsync();
        return View(shop);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> EditShop(RetailShop shop)
    {
        var existing = await db.RetailShops.FindAsync(shop.Id);
        if (existing is null) return NotFound();
        if (!await db.Cities.AnyAsync(city => city.Id == shop.CityId))
        {
            TempData["Error"] = "Select a valid city.";
            return RedirectToAction(nameof(Resources));
        }
        existing.Name = shop.Name.Trim();
        existing.Address = shop.Address.Trim();
        existing.Phone = shop.Phone?.Trim() ?? "";
        existing.CityId = shop.CityId;
        existing.IsActive = shop.IsActive;
        await db.SaveChangesAsync();
        TempData["Success"] = "Retail shop updated.";
        return RedirectToAction(nameof(Resources));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteShop(int id)
    {
        var shop = await db.RetailShops.FindAsync(id);
        if (shop is null) return NotFound();
        if (await db.Orders.AnyAsync(order => order.RetailShopId == id))
        {
            shop.IsActive = false;
            TempData["Success"] = "Shop is referenced by orders, so it was deactivated.";
        }
        else
        {
            db.RetailShops.Remove(shop);
            TempData["Success"] = "Retail shop deleted.";
        }
        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Resources));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteVendor(int id)
    {
        var vendor = await db.Vendors.FindAsync(id);
        if (vendor is null) return NotFound();
        if (await db.Products.AnyAsync(product => product.VendorId == id))
        {
            TempData["Error"] = "Vendor is attached to stock items and cannot be deleted.";
            return RedirectToAction(nameof(Resources));
        }
        db.Vendors.Remove(vendor);
        await db.SaveChangesAsync();
        TempData["Success"] = "Vendor deleted.";
        return RedirectToAction(nameof(Resources));
    }
}