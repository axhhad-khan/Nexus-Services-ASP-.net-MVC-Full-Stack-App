using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NexusService.Data;
using NexusService.Models;

namespace NexusService.Controllers;

public sealed class PlansController(ApplicationDbContext db) : Controller
{
    [AllowAnonymous]
    public async Task<IActionResult> Index() => View(await db.Plans.OrderBy(plan => plan.ServiceType).ThenBy(plan => plan.Price).ToListAsync());

    [Authorize(Roles = Roles.Admin)]
    public IActionResult Create() => View(new Plan());

    [HttpPost, Authorize(Roles = Roles.Admin), ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Plan plan)
    {
        if (!ModelState.IsValid) return View(plan);
        db.Plans.Add(plan);
        await db.SaveChangesAsync();
        TempData["Success"] = "Plan created.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Edit(int id)
    {
        var plan = await db.Plans.FindAsync(id);
        return plan is null ? NotFound() : View(plan);
    }

    [HttpPost, Authorize(Roles = Roles.Admin), ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Plan input)
    {
        if (id != input.Id) return BadRequest();
        if (!ModelState.IsValid) return View(input);
        var plan = await db.Plans.FindAsync(id);
        if (plan is null) return NotFound();
        plan.ServiceType = input.ServiceType;
        plan.Name = input.Name;
        plan.Validity = input.Validity;
        plan.Price = input.Price;
        plan.SecurityDeposit = input.SecurityDeposit;
        plan.IsActive = input.IsActive;
        await db.SaveChangesAsync();
        TempData["Success"] = "Plan updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, Authorize(Roles = Roles.Admin), ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var plan = await db.Plans.FindAsync(id);
        if (plan is null) return NotFound();
        if (await db.Orders.AnyAsync(order => order.PlanId == id) || await db.Connections.AnyAsync(connection => connection.PlanId == id))
        {
            plan.IsActive = false;
            TempData["Success"] = "Plan is in use, so it was deactivated instead of deleted.";
        }
        else
        {
            db.Plans.Remove(plan);
            TempData["Success"] = "Plan deleted.";
        }
        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }
}