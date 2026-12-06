using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using NexusService.Data;
using NexusService.Models;
using NexusService.Services;

namespace NexusService.Controllers;

public sealed class OrdersController(ApplicationDbContext db) : Controller
{
    [AllowAnonymous]
    public async Task<IActionResult> Apply()
    {
        var model = new ApplyOrderViewModel();
        await LoadOptionsAsync(model);
        return View(model);
    }

    [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
    public async Task<IActionResult> Apply(ApplyOrderViewModel model)
    {
        var plan = await db.Plans.FirstOrDefaultAsync(item => item.Id == model.PlanId && item.IsActive && item.Price != null);
        if (plan is null)
            ModelState.AddModelError(nameof(model.PlanId), "Select an available service plan.");
        if (!await db.Cities.AnyAsync(city => city.Id == model.CityId))
            ModelState.AddModelError(nameof(model.CityId), "Select a valid service city.");

        if (!ModelState.IsValid)
        {
            await LoadOptionsAsync(model);
            return View(model);
        }

        var customer = await db.Customers.FirstOrDefaultAsync(item => item.Email == model.Email.Trim());
        if (customer is null)
        {
            customer = new Customer
            {
                FullName = model.FullName.Trim(),
                Email = model.Email.Trim(),
                Phone = model.Phone.Trim(),
                Address = model.Address.Trim(),
                CityId = model.CityId
            };
            db.Customers.Add(customer);
            await db.SaveChangesAsync();
        }

        var order = new ServiceOrder
        {
            OrderCode = $"TMP{Guid.NewGuid():N}",
            CustomerId = customer.Id,
            PlanId = plan!.Id,
            Quantity = model.Quantity,
            AdvanceAmount = plan.Price!.Value * model.Quantity,
            SecurityDepositAmount = plan.SecurityDeposit * model.Quantity,
            CustomerInitiated = true,
            RetailVerified = false,
            Status = OrderStatus.Pending
        };
        order.BulkDiscountAmount = BillingRules.CalculateOrderAmounts(
            plan.Price.Value, plan.SecurityDeposit, model.Quantity).Discount;
        db.Orders.Add(order);
        await db.SaveChangesAsync();
        order.OrderCode = OrderCode(plan.ServiceType, order.Id);
        await db.SaveChangesAsync();

        return RedirectToAction(nameof(Submitted), new { code = order.OrderCode });
    }

    [AllowAnonymous]
    public IActionResult Submitted(string code) => View("Submitted", model: code);

    [AllowAnonymous]
    public IActionResult Track(string? orderCode = null) => View(new OrderTrackingViewModel { OrderCode = orderCode });

    [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
    public async Task<IActionResult> TrackOrder(string orderCode)
    {
        var model = new OrderTrackingViewModel { OrderCode = orderCode.Trim() };
        model.Order = await db.Orders.Include(order => order.Plan).Include(order => order.Customer)
            .FirstOrDefaultAsync(order => order.OrderCode == model.OrderCode);
        if (model.Order is null)
            ViewBag.TrackError = "No order was found with that ID.";
        return View("Track", model);
    }

    [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
    public async Task<IActionResult> TrackConnection(string accountId)
    {
        var model = new OrderTrackingViewModel { AccountId = accountId.Trim() };
        model.Connection = await db.Connections.Include(connection => connection.Plan)
            .Include(connection => connection.Customer).FirstOrDefaultAsync(connection => connection.AccountId == model.AccountId);
        if (model.Connection is null)
            ViewBag.TrackError = "No connection was found with that account ID.";
        return View("Track", model);
    }

    private async Task LoadOptionsAsync(ApplyOrderViewModel model)
    {
        model.Cities = await db.Cities.OrderBy(city => city.Name).ToListAsync();
        model.Plans = await db.Plans.Where(plan => plan.IsActive && plan.Price != null)
            .OrderBy(plan => plan.ServiceType).ThenBy(plan => plan.Price).ToListAsync();
    }

    private static string OrderCode(ServiceType type, int id)
    {
        var prefix = type switch
        {
            ServiceType.DialUp => "D",
            ServiceType.Landline => "T",
            _ => "B"
        };
        return $"{prefix}{id:D10}";
    }
}