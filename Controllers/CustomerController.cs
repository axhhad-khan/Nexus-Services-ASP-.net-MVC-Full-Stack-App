using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NexusService.Data;
using NexusService.Models;

namespace NexusService.Controllers;

[Authorize(Roles = Roles.Customer)]
public sealed class CustomerController(ApplicationDbContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var user = await db.Users.FirstOrDefaultAsync(item => item.Id == userId);
        if (user?.CustomerId is null) return Forbid();

        ViewBag.Orders = (await db.Orders.Include(order => order.Plan)
            .Where(order => order.CustomerId == user.CustomerId).ToListAsync())
            .OrderByDescending(order => order.CreatedAt).ToList();
        ViewBag.Connections = await db.Connections.Include(connection => connection.Plan).Include(connection => connection.Bills)
            .Where(connection => connection.CustomerId == user.CustomerId).ToListAsync();
        ViewBag.Feedback = (await db.Feedback.Where(item => item.CustomerId == user.CustomerId)
            .ToListAsync()).OrderByDescending(item => item.SubmittedAt).Take(5).ToList();
        return View();
    }

    [HttpGet]
    public async Task<IActionResult> EditProfile()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var user = await db.Users.Include(item => item.Customer).FirstOrDefaultAsync(item => item.Id == userId);
        if (user?.Customer is null) return Forbid();
        var model = new CustomerProfileViewModel
        {
            FullName = user.Customer.FullName,
            Phone = user.Customer.Phone,
            Address = user.Customer.Address,
            CityId = user.Customer.CityId,
            Cities = await db.Cities.OrderBy(city => city.Name).ToListAsync()
        };
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> EditProfile(CustomerProfileViewModel model)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var user = await db.Users.Include(item => item.Customer).FirstOrDefaultAsync(item => item.Id == userId);
        if (user?.Customer is null) return Forbid();
        model.Cities = await db.Cities.OrderBy(city => city.Name).ToListAsync();
        if (!ModelState.IsValid || !await db.Cities.AnyAsync(city => city.Id == model.CityId))
        {
            if (!ModelState.IsValid) return View(model);
            ModelState.AddModelError(nameof(model.CityId), "Select a valid service city.");
            return View(model);
        }
        user.Customer.FullName = model.FullName.Trim();
        user.Customer.Phone = model.Phone.Trim();
        user.Customer.Address = model.Address.Trim();
        user.Customer.CityId = model.CityId;
        user.DisplayName = model.FullName.Trim();
        await db.SaveChangesAsync();
        TempData["Success"] = "Contact details updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SubmitFeedback(FeedbackViewModel model)
    {
        if (!ModelState.IsValid) return RedirectToAction(nameof(Index));
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var customerId = await db.Users.Where(user => user.Id == userId).Select(user => user.CustomerId).FirstOrDefaultAsync();
        if (customerId is null) return Forbid();
        db.Feedback.Add(new CustomerFeedback { CustomerId = customerId.Value, Rating = model.Rating, Message = model.Message.Trim() });
        await db.SaveChangesAsync();
        TempData["Success"] = "Thank you for your feedback.";
        return RedirectToAction(nameof(Index));
    }
}