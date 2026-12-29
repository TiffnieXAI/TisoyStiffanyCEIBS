using InventoryMvcApp.Data;
using InventoryMvcApp.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace InventoryMvcApp.Controllers;

public class BorrowersController(InventoryContext db) : Controller
{
    public async Task<IActionResult> Index(string? searchString)
    {
        var query = db.Borrowers.AsNoTracking().Include(b => b.BorrowRecords).AsQueryable();
        if (!string.IsNullOrWhiteSpace(searchString))
        {
            var term = searchString.Trim();
            query = query.Where(b => b.FullName.Contains(term) || b.IdNumber.Contains(term));
        }
        ViewBag.Search = searchString;
        return View(await query.OrderBy(b => b.FullName).ToListAsync());
    }

    public async Task<IActionResult> Details(int id)
    {
        var item = await db.Borrowers.AsNoTracking().Include(b => b.BorrowRecords)
            .ThenInclude(r => r.Equipment).FirstOrDefaultAsync(b => b.Id == id);
        return item == null ? NotFound() : View(item);
    }

    public IActionResult Create() => View("Form", new Borrower());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("FullName,IdNumber")] Borrower item)
    {
        await ValidateBorrower(item);
        if (!ModelState.IsValid) return View("Form", item);
        db.Borrowers.Add(item);
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError("", "The borrower could not be saved. Check the ID number.");
            return View("Form", item);
        }
        TempData["Success"] = "Borrower created.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var item = await db.Borrowers.FindAsync(id);
        return item == null ? NotFound() : View("Form", item);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("FullName,IdNumber")] Borrower item)
    {
        var existing = await db.Borrowers.FindAsync(id);
        if (existing == null) return NotFound();
        item.Id = id;
        await ValidateBorrower(item);
        if (!ModelState.IsValid) return View("Form", item);

        existing.FullName = item.FullName;
        existing.IdNumber = item.IdNumber;
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError("", "The borrower could not be saved. Check the ID number.");
            return View("Form", item);
        }
        TempData["Success"] = "Borrower updated.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int id)
    {
        var item = await db.Borrowers.Include(b => b.BorrowRecords).FirstOrDefaultAsync(b => b.Id == id);
        return item == null ? NotFound() : View(item);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var item = await db.Borrowers.Include(b => b.BorrowRecords).FirstOrDefaultAsync(b => b.Id == id);
        if (item == null) return NotFound();
        if (item.BorrowRecords.Count > 0)
        {
            ModelState.AddModelError("", "Cannot delete a borrower with borrowing records.");
            return View("Delete", item);
        }
        db.Borrowers.Remove(item);
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError("", "This borrower is still being used.");
            return View("Delete", item);
        }
        TempData["Success"] = "Borrower deleted.";
        return RedirectToAction(nameof(Index));
    }

    private async Task ValidateBorrower(Borrower item)
    {
        item.FullName = (item.FullName ?? "").Trim();
        item.IdNumber = (item.IdNumber ?? "").Trim();
        if (string.IsNullOrWhiteSpace(item.FullName))
            ModelState.AddModelError(nameof(item.FullName), "Enter the borrower's name.");
        if (string.IsNullOrWhiteSpace(item.IdNumber))
            ModelState.AddModelError(nameof(item.IdNumber), "Enter an ID number.");
        else if (await db.Borrowers.AnyAsync(b => b.IdNumber == item.IdNumber && b.Id != item.Id))
            ModelState.AddModelError(nameof(item.IdNumber), "That ID number already exists.");
    }
}
