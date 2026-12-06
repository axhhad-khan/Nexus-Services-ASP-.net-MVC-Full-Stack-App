using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NexusService.Data;
using NexusService.Models;

namespace NexusService.Controllers;

[Authorize(Roles = Roles.Admin + "," + Roles.Technical)]
public sealed class StockController(ApplicationDbContext db) : Controller
{
    public async Task<IActionResult> Index() => View(await db.Products.Include(product => product.Vendor)
        .OrderBy(product => product.Name).ToListAsync());

    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Create()
    {
        ViewBag.Vendors = await db.Vendors.OrderBy(vendor => vendor.Name).ToListAsync();
        return View(new ProductStock());
    }

    [HttpPost, Authorize(Roles = Roles.Admin), ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ProductStock product)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.Vendors = await db.Vendors.OrderBy(vendor => vendor.Name).ToListAsync();
            return View(product);
        }
        db.Products.Add(product);
        await db.SaveChangesAsync();
        TempData["Success"] = "Stock item added.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Edit(int id)
    {
        var product = await db.Products.FindAsync(id);
        if (product is null) return NotFound();
        ViewBag.Vendors = await db.Vendors.OrderBy(vendor => vendor.Name).ToListAsync();
        return View(product);
    }

    [HttpPost, Authorize(Roles = Roles.Admin), ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ProductStock product)
    {
        if (id != product.Id) return BadRequest();
        var existing = await db.Products.FindAsync(id);
        if (existing is null) return NotFound();
        existing.Name = product.Name.Trim();
        existing.SKU = product.SKU.Trim();
        existing.QuantityOnHand = product.QuantityOnHand;
        existing.UnitPrice = product.UnitPrice;
        existing.VendorId = product.VendorId;
        await db.SaveChangesAsync();
        TempData["Success"] = "Stock item updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, Authorize(Roles = Roles.Admin), ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var product = await db.Products.FindAsync(id);
        if (product is null) return NotFound();
        if (await db.ConnectionEquipment.AnyAsync(item => item.ProductStockId == id))
        {
            TempData["Error"] = "This stock item is assigned to connections and cannot be deleted.";
            return RedirectToAction(nameof(Index));
        }
        db.Products.Remove(product);
        await db.SaveChangesAsync();
        TempData["Success"] = "Stock item deleted.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, Authorize(Roles = Roles.Admin), ValidateAntiForgeryToken]
    public async Task<IActionResult> Adjust(int id, int quantity)
    {
        var product = await db.Products.FindAsync(id);
        if (product is null) return NotFound();
        if (product.QuantityOnHand + quantity < 0)
        {
            TempData["Error"] = "Stock cannot be reduced below zero.";
            return RedirectToAction(nameof(Index));
        }
        product.QuantityOnHand += quantity;
        await db.SaveChangesAsync();
        TempData["Success"] = "Stock quantity adjusted.";
        return RedirectToAction(nameof(Index));
    }
}