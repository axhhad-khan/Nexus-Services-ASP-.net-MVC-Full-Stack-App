using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NexusService.Data;
using NexusService.Models;

namespace NexusService.Controllers;

[Authorize(Roles = Roles.Retail + "," + Roles.Admin)]
public sealed class RetailController(ApplicationDbContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        var orders = (await db.Orders.Include(order => order.Customer).Include(order => order.Plan)
            .ToListAsync()).OrderBy(order => order.Status).ThenByDescending(order => order.CreatedAt).Take(100).ToList();
        ViewBag.Bills = (await db.Bills.Include(bill => bill.Connection).ThenInclude(connection => connection.Customer)
            .Where(bill => bill.DueAmount > 0).ToListAsync()).OrderBy(bill => bill.DueDate).Take(100).ToList();
        return View(orders);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Verify(int id)
    {
        var order = await db.Orders.FindAsync(id);
        if (order is null) return NotFound();
        if (order.Status != OrderStatus.Pending)
        {
            TempData["Error"] = "Only pending applications can be verified.";
            return RedirectToAction(nameof(Index));
        }

        order.RetailVerified = true;
        order.Status = OrderStatus.UnderFeasibilityCheck;
        await db.SaveChangesAsync();
        TempData["Success"] = "Application verified and sent for feasibility review.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> RecordPayment(int billId, decimal amount, string method = "Cash")
    {
        if (amount <= 0) return BadRequest("Payment must be greater than zero.");
        var bill = await db.Bills.Include(item => item.Payments).FirstOrDefaultAsync(item => item.Id == billId);
        if (bill is null) return NotFound();
        if (amount > bill.DueAmount)
        {
            TempData["Error"] = "Payment cannot exceed the remaining due.";
            return RedirectToAction(nameof(Index), "Accounts");
        }

        bill.Payments.Add(new Payment
        {
            Amount = amount,
            Method = string.IsNullOrWhiteSpace(method) ? "Cash" : method.Trim(),
            ReceivedByUserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!
        });
        bill.PaidAmount += amount;
        bill.DueAmount -= amount;
        await db.SaveChangesAsync();
        TempData["Success"] = "Payment recorded.";
        return RedirectToAction(nameof(Index), "Accounts");
    }
}