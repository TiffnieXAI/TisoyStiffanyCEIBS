using InventoryMvcApp.Data;
using InventoryMvcApp.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace InventoryMvcApp.Controllers;

public class EquipmentsController(InventoryContext db) : Controller
{
    public async Task<IActionResult> Index(string? searchString, int? categoryId, string? status)
    {
        var query = db.Equipments.AsNoTracking().Include(e => e.Category).AsQueryable();

        if (!string.IsNullOrWhiteSpace(searchString))
        {
            var term = searchString.Trim();
            query = query.Where(e => e.ItemName.Contains(term) || e.AssetTag.Contains(term));
        }

        if (categoryId.HasValue)
            query = query.Where(e => e.CategoryId == categoryId.Value);

        query = status switch
        {
            "available" => query.Where(e => e.IsOperational && e.AvailableStock > 0),
            "out" => query.Where(e => e.IsOperational && e.AvailableStock == 0),
            "repair" => query.Where(e => !e.IsOperational),
            _ => query
        };

        ViewBag.Search = searchString;
        ViewBag.Status = status;
        await LoadCategories(categoryId);
        return View(await query.OrderBy(e => e.ItemName).ToListAsync());
    }

    public async Task<IActionResult> Details(int id)
    {
        var item = await db.Equipments.AsNoTracking().Include(e => e.Category)
            .Include(e => e.BorrowRecords).ThenInclude(r => r.Borrower)
            .FirstOrDefaultAsync(e => e.Id == id);
        return item == null ? NotFound() : View(item);
    }

    public async Task<IActionResult> Create()
    {
        await LoadCategories(null);
        return View("Form", new Equipment { TotalQuantity = 1, AvailableStock = 1 });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("AssetTag,ItemName,Brand,CategoryId,UnitCost,TotalQuantity,DateAcquired,IsOperational")] Equipment item)
    {
        await ValidateEquipment(item);
        item.AvailableStock = item.TotalQuantity;
        if (!ModelState.IsValid)
        {
            await LoadCategories(item.CategoryId);
            return View("Form", item);
        }
        db.Equipments.Add(item);
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError("", "Equipment could not be saved. Check the asset tag and category.");
            await LoadCategories(item.CategoryId);
            return View("Form", item);
        }
        TempData["Success"] = "Equipment added to inventory.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var item = await db.Equipments.FindAsync(id);
        if (item == null) return NotFound();
        await LoadCategories(item.CategoryId);
        return View("Form", item);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("AssetTag,ItemName,Brand,CategoryId,UnitCost,TotalQuantity,DateAcquired,IsOperational")] Equipment item)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        var existing = await db.Equipments.FindAsync(id);
        if (existing == null) return NotFound();

        item.Id = id;
        var borrowed = existing.TotalQuantity - existing.AvailableStock;
        await ValidateEquipment(item);
        if (item.TotalQuantity < borrowed)
            ModelState.AddModelError(nameof(item.TotalQuantity), $"At least {borrowed} units are currently borrowed.");

        item.AvailableStock = Math.Max(0, item.TotalQuantity - borrowed);
        if (!ModelState.IsValid)
        {
            await LoadCategories(item.CategoryId);
            return View("Form", item);
        }

        existing.AssetTag = item.AssetTag;
        existing.ItemName = item.ItemName;
        existing.Brand = item.Brand;
        existing.CategoryId = item.CategoryId;
        existing.UnitCost = item.UnitCost;
        existing.TotalQuantity = item.TotalQuantity;
        existing.AvailableStock = item.AvailableStock;
        existing.DateAcquired = item.DateAcquired;
        existing.IsOperational = item.IsOperational;

        try
        {
            await db.SaveChangesAsync();
            await transaction.CommitAsync();
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError("", "Equipment could not be saved. Check the asset tag and category.");
            await LoadCategories(item.CategoryId);
            return View("Form", item);
        }
        TempData["Success"] = "Equipment updated.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int id)
    {
        var item = await db.Equipments.Include(e => e.Category).Include(e => e.BorrowRecords)
            .FirstOrDefaultAsync(e => e.Id == id);
        return item == null ? NotFound() : View(item);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var item = await db.Equipments.Include(e => e.Category).Include(e => e.BorrowRecords)
            .FirstOrDefaultAsync(e => e.Id == id);
        if (item == null) return NotFound();
        if (item.BorrowRecords.Count != 0)
        {
            ModelState.AddModelError("", "Cannot delete equipment with borrowing records.");
            return View("Delete", item);
        }
        db.Equipments.Remove(item);
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError("", "The equipment is still being used.");
            return View("Delete", item);
        }
        TempData["Success"] = "Equipment deleted.";
        return RedirectToAction(nameof(Index));
    }

    private async Task LoadCategories(int? selected)
    {
        var categories = await db.Categories.AsNoTracking().OrderBy(c => c.Name).ToListAsync();
        ViewBag.Categories = new SelectList(categories, "Id", "Name", selected);
    }

    private async Task ValidateEquipment(Equipment item)
    {
        item.AssetTag = (item.AssetTag ?? "").Trim().ToUpperInvariant();
        item.ItemName = (item.ItemName ?? "").Trim();
        item.Brand = (item.Brand ?? "").Trim();

        if (string.IsNullOrWhiteSpace(item.AssetTag))
            ModelState.AddModelError(nameof(item.AssetTag), "Enter an asset tag.");
        else if (await db.Equipments.AnyAsync(e => e.AssetTag == item.AssetTag && e.Id != item.Id))
            ModelState.AddModelError(nameof(item.AssetTag), "That asset tag already exists.");

        if (string.IsNullOrWhiteSpace(item.ItemName))
            ModelState.AddModelError(nameof(item.ItemName), "Enter an item name.");
        if (string.IsNullOrWhiteSpace(item.Brand))
            ModelState.AddModelError(nameof(item.Brand), "Enter a brand.");
        if (!await db.Categories.AnyAsync(c => c.Id == item.CategoryId))
            ModelState.AddModelError(nameof(item.CategoryId), "Choose an existing category.");
        if (item.DateAcquired == default)
            ModelState.AddModelError(nameof(item.DateAcquired), "Choose an acquisition date.");
    }
}
