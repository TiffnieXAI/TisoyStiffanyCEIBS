using InventoryMvcApp.Data;
using InventoryMvcApp.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace InventoryMvcApp.Controllers;

public class CategoriesController(InventoryContext db) : Controller
{
    public async Task<IActionResult> Index(string? searchString)
    {
        var query = db.Categories.AsNoTracking().Include(c => c.Equipments).AsQueryable();
        if (!string.IsNullOrWhiteSpace(searchString))
            query = query.Where(c => c.Name.Contains(searchString.Trim()));

        ViewBag.Search = searchString;
        return View(await query.OrderBy(c => c.Name).ToListAsync());
    }

    public async Task<IActionResult> Details(int id)
    {
        var item = await db.Categories.AsNoTracking().Include(c => c.Equipments)
            .FirstOrDefaultAsync(c => c.Id == id);
        return item == null ? NotFound() : View(item);
    }

    public IActionResult Create() => View("Form", new Category());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name")] Category item)
    {
        await ValidateName(item);
        if (!ModelState.IsValid) return View("Form", item);
        db.Categories.Add(item);
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError("", "The category could not be saved. Check its name.");
            return View("Form", item);
        }
        TempData["Success"] = "Category created.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var item = await db.Categories.FindAsync(id);
        return item == null ? NotFound() : View("Form", item);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Name")] Category item)
    {
        var existing = await db.Categories.FindAsync(id);
        if (existing == null) return NotFound();
        item.Id = id;
        await ValidateName(item);
        if (!ModelState.IsValid) return View("Form", item);

        existing.Name = item.Name;
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError("", "The category could not be saved. Check its name.");
            return View("Form", item);
        }
        TempData["Success"] = "Category updated.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int id)
    {
        var item = await db.Categories.Include(c => c.Equipments).FirstOrDefaultAsync(c => c.Id == id);
        return item == null ? NotFound() : View(item);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var item = await db.Categories.Include(c => c.Equipments).FirstOrDefaultAsync(c => c.Id == id);
        if (item == null) return NotFound();
        if (item.Equipments.Count > 0)
        {
            ModelState.AddModelError("", "Cannot delete a category with assigned equipment.");
            return View("Delete", item);
        }
        db.Categories.Remove(item);
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError("", "The category is still being used.");
            return View("Delete", item);
        }
        TempData["Success"] = "Category deleted.";
        return RedirectToAction(nameof(Index));
    }

    private async Task ValidateName(Category item)
    {
        item.Name = (item.Name ?? "").Trim();
        if (string.IsNullOrWhiteSpace(item.Name))
            ModelState.AddModelError(nameof(item.Name), "Enter a category name.");
        else if (await db.Categories.AnyAsync(c => c.Name == item.Name && c.Id != item.Id))
            ModelState.AddModelError(nameof(item.Name), "That category already exists.");
    }
}
