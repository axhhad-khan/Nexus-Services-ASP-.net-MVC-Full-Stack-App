using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NexusService.Data;
using NexusService.Models;
using NexusService.Services;

namespace NexusService.Controllers;

[Authorize(Roles = Roles.Accounts + "," + Roles.Admin)]
public sealed class AccountsController(ApplicationDbContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        ViewBag.Connections = await db.Connections.Include(connection => connection.Customer).Include(connection => connection.Plan)
            .Where(connection => connection.Status == ConnectionStatus.Active).OrderBy(connection => connection.AccountId).ToListAsync();
        var bills = (await db.Bills.Include(bill => bill.Connection).ThenInclude(connection => connection.Customer)
            .ToListAsync()).OrderByDescending(bill => bill.BillingPeriod).Take(200).ToList();
        return View(bills);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> GenerateBill(GenerateBillViewModel model)
    {
        var connection = await db.Connections.Include(item => item.Plan)
            .FirstOrDefaultAsync(item => item.Id == model.ConnectionId);
        if (connection is null) return NotFound();
        if (!ModelState.IsValid || connection.Plan.Price is null)
        {
            TempData["Error"] = "A bill cannot be generated for this connection.";
            return RedirectToAction(nameof(Index));
        }

        var period = new DateTimeOffset(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1, 0, 0, 0, TimeSpan.Zero);
        if (await db.Bills.AnyAsync(bill => bill.ConnectionId == connection.Id && bill.BillingPeriod == period))
        {
            TempData["Error"] = "A bill already exists for this connection and month.";
            return RedirectToAction(nameof(Index));
        }

        var previousDue = await db.Bills.Where(bill => bill.ConnectionId == connection.Id)
            .SumAsync(bill => (decimal?)bill.DueAmount) ?? 0m;
        var calculation = BillingRules.CalculateBill(connection.Plan.Price.Value, model.EquipmentCharges, 0m);
        var bill = new Bill
        {
            BillNumber = $"TMP{Guid.NewGuid():N}",
            ConnectionId = connection.Id,
            BillingPeriod = period,
            PlanCharges = calculation.PlanCharges,
            EquipmentCharges = calculation.EquipmentCharges,
            TaxRate = BillingRules.ServiceTaxRate,
            TaxAmount = calculation.TaxAmount,
            TotalAmount = calculation.TotalAmount,
            PaidAmount = 0m,
            PreviousDueAmount = previousDue,
            DueAmount = calculation.DueAmount + previousDue,
            DueDate = period.AddMonths(1).AddDays(14)
        };
        db.Bills.Add(bill);
        await db.SaveChangesAsync();
        bill.BillNumber = $"INV{bill.Id:D8}";
        await db.SaveChangesAsync();
        TempData["Success"] = $"Bill {bill.BillNumber} generated.";
        return RedirectToAction(nameof(Index));
    }
}