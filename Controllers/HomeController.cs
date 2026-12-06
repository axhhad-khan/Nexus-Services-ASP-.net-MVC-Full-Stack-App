using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NexusService.Data;
using NexusService.Models;

namespace NexusService.Controllers;

public sealed class HomeController(ApplicationDbContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        ViewBag.Plans = await db.Plans.Where(plan => plan.IsActive && plan.Price != null)
            .OrderBy(plan => plan.ServiceType).ThenBy(plan => plan.Price).ToListAsync();
        return View();
    }

    public async Task<IActionResult> About()
    {
        ViewBag.ConnectionCount = await db.Connections.CountAsync();
        return View();
    }

    public IActionResult Contact() => View();

    public IActionResult Error() => View();
}