using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NexusService.Data;
using NexusService.Models;

namespace NexusService.Controllers;

[Authorize(Roles = Roles.Admin)]
public sealed class ReportsController(ApplicationDbContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        var orders = await db.Orders.Include(order => order.Plan).Include(order => order.Customer).ToListAsync();
        var connections = await db.Connections.Include(connection => connection.Plan).Include(connection => connection.Customer).ToListAsync();
        var bills = await db.Bills.Include(bill => bill.Connection).ThenInclude(connection => connection.Customer).ToListAsync();
        var payments = await db.Payments.Include(payment => payment.Bill).ThenInclude(bill => bill.Connection).ThenInclude(connection => connection.Customer).ToListAsync();
        var stock = await db.Products.Include(product => product.Vendor).ToListAsync();

        ViewBag.Orders = orders;
        ViewBag.Connections = connections;
        ViewBag.Bills = bills;
        ViewBag.Payments = payments;
        ViewBag.Stock = stock;
        ViewBag.OrderStatus = orders.GroupBy(order => order.Status).ToDictionary(group => group.Key, group => group.Count());
        ViewBag.ConnectionStatus = connections.GroupBy(connection => connection.Status).ToDictionary(group => group.Key, group => group.Count());
        ViewBag.TotalRevenue = payments.Sum(payment => payment.Amount);
        ViewBag.TotalOutstanding = bills.Sum(bill => bill.DueAmount);
        ViewBag.StockValue = stock.Sum(product => product.UnitPrice * product.QuantityOnHand);
        return View();
    }

    [HttpGet]
    public async Task<IActionResult> ExportOrdersCsv()
    {
        var orders = await db.Orders.Include(order => order.Customer).Include(order => order.Plan).ToListAsync();
        var rows = new StringBuilder("OrderId,Customer,Plan,ServiceType,Quantity,Status,CreatedAt\n");
        foreach (var order in orders)
        {
            rows.AppendJoin(',',
                Csv(order.OrderCode), Csv(order.Customer.FullName), Csv(order.Plan.Name),
                Csv(order.Plan.ServiceType.ToString()), Csv(order.Quantity.ToString()),
                Csv(order.Status.ToString()), Csv(order.CreatedAt.ToString("O"))).AppendLine();
        }
        return File(Encoding.UTF8.GetBytes(rows.ToString()), "text/csv", "nexus-orders.csv");
    }

    [HttpGet]
    public async Task<IActionResult> ExportBillingCsv()
    {
        var bills = await db.Bills.Include(bill => bill.Connection).ThenInclude(connection => connection.Customer).ToListAsync();
        var rows = new StringBuilder("BillNumber,AccountId,Customer,Period,PlanCharges,EquipmentCharges,Tax,Total,Paid,Due,DueDate\n");
        foreach (var bill in bills)
        {
            rows.AppendJoin(',',
                Csv(bill.BillNumber), Csv(bill.Connection.AccountId), Csv(bill.Connection.Customer.FullName),
                Csv(bill.BillingPeriod.ToString("yyyy-MM")), Csv(bill.PlanCharges.ToString("0.00")),
                Csv(bill.EquipmentCharges.ToString("0.00")), Csv(bill.TaxAmount.ToString("0.00")),
                Csv(bill.TotalAmount.ToString("0.00")), Csv(bill.PaidAmount.ToString("0.00")),
                Csv(bill.DueAmount.ToString("0.00")), Csv(bill.DueDate.ToString("yyyy-MM-dd"))).AppendLine();
        }
        return File(Encoding.UTF8.GetBytes(rows.ToString()), "text/csv", "nexus-billing.csv");
    }

    [HttpGet]
    public async Task<IActionResult> ExportStockCsv()
    {
        var stock = await db.Products.Include(product => product.Vendor).ToListAsync();
        var rows = new StringBuilder("SKU,Product,Vendor,Quantity,UnitPrice,StockValue\n");
        foreach (var product in stock)
        {
            rows.AppendJoin(',', Csv(product.SKU), Csv(product.Name), Csv(product.Vendor?.Name ?? ""),
                Csv(product.QuantityOnHand.ToString()), Csv(product.UnitPrice.ToString("0.00")),
                Csv((product.UnitPrice * product.QuantityOnHand).ToString("0.00"))).AppendLine();
        }
        return File(Encoding.UTF8.GetBytes(rows.ToString()), "text/csv", "nexus-stock.csv");
    }

    private static string Csv(string value) => "\"" + value.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"";
}
