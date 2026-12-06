using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NexusService.Data;
using NexusService.Models;

namespace NexusService.Controllers;

[Authorize(Roles = Roles.Technical + "," + Roles.Admin)]
public sealed class TechnicalController(ApplicationDbContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        ViewBag.Orders = (await db.Orders.Include(order => order.Customer).ThenInclude(customer => customer.City).Include(order => order.Plan)
            .Where(order => order.Status == OrderStatus.UnderFeasibilityCheck || order.Status == OrderStatus.Feasible || order.Status == OrderStatus.Approved)
            .ToListAsync()).OrderBy(order => order.CreatedAt).ToList();
        ViewBag.Connections = (await db.Connections.Include(connection => connection.Customer).Include(connection => connection.Plan)
            .ToListAsync()).OrderByDescending(connection => connection.ActivatedAt).Take(100).ToList();
        ViewBag.Products = await db.Products.OrderBy(product => product.Name).ToListAsync();
        ViewBag.Equipment = await db.ConnectionEquipment.Include(item => item.Connection).Include(item => item.Product)
            .Where(item => item.ReturnedAt == null).ToListAsync();
        return View();
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CheckFeasibility(FeasibilityViewModel model)
    {
        var order = await db.Orders.FindAsync(model.OrderId);
        if (order is null) return NotFound();
        if (!ModelState.IsValid || order.Status != OrderStatus.UnderFeasibilityCheck)
        {
            TempData["Error"] = "This order is not awaiting a feasibility check.";
            return RedirectToAction(nameof(Index));
        }

        db.FeasibilityReports.Add(new FeasibilityReport
        {
            OrderId = order.Id,
            IsFeasible = model.IsFeasible,
            Notes = model.Notes.Trim(),
            CheckedByUserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!
        });
        order.FeasibilityNotes = model.Notes.Trim();
        order.Status = model.IsFeasible ? OrderStatus.Feasible : OrderStatus.NotFeasible;
        await db.SaveChangesAsync();
        TempData["Success"] = "Feasibility decision saved.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(int id)
    {
        var order = await db.Orders.FindAsync(id);
        if (order is null) return NotFound();
        if (order.Status != OrderStatus.NotFeasible)
        {
            TempData["Error"] = "Only not-feasible orders can be rejected.";
            return RedirectToAction(nameof(Index));
        }
        order.Status = OrderStatus.Rejected;
        await db.SaveChangesAsync();
        TempData["Success"] = "Order rejected after feasibility review.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(int id)
    {
        var order = await db.Orders.FindAsync(id);
        if (order is null) return NotFound();
        if (order.Status != OrderStatus.Feasible)
        {
            TempData["Error"] = "Only feasible orders can be approved.";
            return RedirectToAction(nameof(Index));
        }
        order.Status = OrderStatus.Approved;
        await db.SaveChangesAsync();
        TempData["Success"] = "Connection approved. Provision it when equipment is ready.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Provision(int id)
    {
        var order = await db.Orders.Include(item => item.Customer).ThenInclude(customer => customer.City)
            .Include(item => item.Plan).FirstOrDefaultAsync(item => item.Id == id);
        if (order is null) return NotFound();
        if (order.Status != OrderStatus.Approved)
        {
            TempData["Error"] = "Only approved orders can be provisioned.";
            return RedirectToAction(nameof(Index));
        }

        var connections = Enumerable.Range(0, order.Quantity).Select(_ => new CustomerConnection
        {
            AccountId = $"TMP{Guid.NewGuid():N}",
            CustomerId = order.CustomerId,
            OrderId = order.Id,
            PlanId = order.PlanId,
            Status = ConnectionStatus.Active
        }).ToList();
        db.Connections.AddRange(connections);
        await db.SaveChangesAsync();

        var prefix = order.Plan.ServiceType switch
        {
            ServiceType.DialUp => "D",
            ServiceType.Landline => "T",
            _ => "B"
        };
        foreach (var connection in connections)
            connection.AccountId = $"{prefix}{order.Customer.City.Code}{connection.Id:D12}";
        order.Status = OrderStatus.ConnectionProvided;
        await db.SaveChangesAsync();
        TempData["Success"] = $"{connections.Count} connection(s) provisioned.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SetConnectionStatus(int id, ConnectionStatus status)
    {
        if (!Enum.IsDefined(status)) return BadRequest();
        var connection = await db.Connections.FindAsync(id);
        if (connection is null) return NotFound();
        connection.Status = status;
        await db.SaveChangesAsync();
        TempData["Success"] = "Connection status updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ReturnEquipment(int assignmentId)
    {
        var assignment = await db.ConnectionEquipment.Include(item => item.Product).FirstOrDefaultAsync(item => item.Id == assignmentId);
        if (assignment is null) return NotFound();
        if (assignment.ReturnedAt is not null)
        {
            TempData["Error"] = "This equipment has already been returned.";
            return RedirectToAction(nameof(Index));
        }
        assignment.ReturnedAt = DateTimeOffset.UtcNow;
        assignment.Product.QuantityOnHand++;
        await db.SaveChangesAsync();
        TempData["Success"] = "Equipment returned and stock restored.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AssignEquipment(int connectionId, int productId)
    {
        var connection = await db.Connections.FindAsync(connectionId);
        var product = await db.Products.FindAsync(productId);
        if (connection is null || product is null) return NotFound();
        if (product.QuantityOnHand < 1)
        {
            TempData["Error"] = "Selected equipment is out of stock.";
            return RedirectToAction(nameof(Index));
        }

        product.QuantityOnHand--;
        db.ConnectionEquipment.Add(new ConnectionEquipment { ConnectionId = connection.Id, ProductStockId = product.Id });
        await db.SaveChangesAsync();
        TempData["Success"] = "Equipment assigned and stock updated.";
        return RedirectToAction(nameof(Index));
    }
}