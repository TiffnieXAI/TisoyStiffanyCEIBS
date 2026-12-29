using InventoryMvcApp.Data;
using InventoryMvcApp.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace InventoryMvcApp.Controllers;

public class BorrowRecordsController(InventoryContext db) : Controller
{
    public async Task<IActionResult> Index(string? searchString, string? status)
    {
        var query = db.BorrowRecords.AsNoTracking().Include(r => r.Equipment).Include(r => r.Borrower).AsQueryable();

        if (!string.IsNullOrWhiteSpace(searchString))
        {
            var term = searchString.Trim();
            query = query.Where(r => r.Equipment!.ItemName.Contains(term) ||
                r.Equipment.AssetTag.Contains(term) || r.Borrower!.FullName.Contains(term) ||
                r.Borrower.IdNumber.Contains(term));
        }

        query = status switch
        {
            "active" => query.Where(r => !r.IsReturned),
            "returned" => query.Where(r => r.IsReturned),
            _ => query
        };
        ViewBag.Search = searchString;
        ViewBag.Status = status;
        return View(await query.OrderByDescending(r => r.BorrowDate).ThenByDescending(r => r.Id).ToListAsync());
    }

    public async Task<IActionResult> Details(int id)
    {
        var record = await FindRecord(id);
        return record == null ? NotFound() : View(record);
    }

    public async Task<IActionResult> Create(int? equipmentId)
    {
        await LoadChoices(null, equipmentId);
        return View("Form", new BorrowRecord { EquipmentId = equipmentId ?? 0, Quantity = 1 });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("BorrowerId,EquipmentId,Quantity,BorrowDate")] BorrowRecord record)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        var equipment = await ValidateRecord(record);

        if (equipment != null)
        {
            if (!equipment.IsOperational)
                ModelState.AddModelError(nameof(record.EquipmentId), "This equipment is under repair and cannot be borrowed.");
            else if (equipment.AvailableStock < record.Quantity)
                ModelState.AddModelError(nameof(record.Quantity), $"Insufficient stock. Only {equipment.AvailableStock} unit(s) are available.");
        }

        if (!ModelState.IsValid || equipment == null)
        {
            await LoadChoices(record.BorrowerId, record.EquipmentId);
            return View("Form", record);
        }

        equipment.AvailableStock -= record.Quantity;
        record.IsReturned = false;
        db.BorrowRecords.Add(record);

        try
        {
            await db.SaveChangesAsync();
            await transaction.CommitAsync();
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError("", "The loan could not be recorded. Refresh the stock and try again.");
            await LoadChoices(record.BorrowerId, record.EquipmentId);
            return View("Form", record);
        }

        TempData["Success"] = "Borrowing recorded. Available stock has been deducted.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var record = await FindRecord(id);
        if (record == null) return NotFound();
        await LoadChoices(record.BorrowerId, record.EquipmentId);
        return View("Form", record);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("BorrowerId,EquipmentId,Quantity,BorrowDate")] BorrowRecord record)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        var existing = await FindRecord(id);
        if (existing == null) return NotFound();

        record.Id = id;
        record.IsReturned = existing.IsReturned;
        if (existing.IsReturned)
        {
            record.EquipmentId = existing.EquipmentId;
            record.Quantity = existing.Quantity;
            ModelState.Remove(nameof(record.EquipmentId));
            ModelState.Remove(nameof(record.Quantity));
        }

        var equipment = await ValidateRecord(record);
        if (!existing.IsReturned && equipment != null)
        {
            var sameEquipment = equipment.Id == existing.EquipmentId;
            var available = equipment.AvailableStock + (sameEquipment ? existing.Quantity : 0);
            var extraUnits = !sameEquipment || record.Quantity > existing.Quantity;

            if (extraUnits && !equipment.IsOperational)
                ModelState.AddModelError(nameof(record.EquipmentId), "Equipment under repair cannot be borrowed.");
            if (record.Quantity > available)
                ModelState.AddModelError(nameof(record.Quantity), $"Only {available} unit(s) are available for this loan.");
        }

        if (!ModelState.IsValid || equipment == null)
        {
            await LoadChoices(record.BorrowerId, record.EquipmentId);
            return View("Form", record);
        }

        if (!existing.IsReturned)
        {
            existing.Equipment!.AvailableStock += existing.Quantity;
            equipment.AvailableStock -= record.Quantity;
            existing.EquipmentId = record.EquipmentId;
            existing.Quantity = record.Quantity;
        }

        existing.BorrowerId = record.BorrowerId;
        existing.BorrowDate = record.BorrowDate;
        try
        {
            await db.SaveChangesAsync();
            await transaction.CommitAsync();
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError("", "The borrowing record could not be updated.");
            await LoadChoices(record.BorrowerId, record.EquipmentId);
            return View("Form", record);
        }
        TempData["Success"] = "Borrowing record updated.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Return(int id)
    {
        var record = await FindRecord(id);
        if (record == null) return NotFound();
        return View(record);
    }

    [HttpPost, ActionName("Return"), ValidateAntiForgeryToken]
    public async Task<IActionResult> ReturnConfirmed(int id)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        var record = await FindRecord(id);
        if (record == null) return NotFound();

        if (record.IsReturned)
        {
            TempData["Warning"] = "This item has already been returned. Stock was not changed.";
            return RedirectToAction(nameof(Index));
        }

        record.Equipment!.AvailableStock += record.Quantity;
        record.IsReturned = true;
        await db.SaveChangesAsync();
        await transaction.CommitAsync();

        TempData["Success"] = $"Returned {record.Quantity} unit(s). Available stock has been restored.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int id)
    {
        var record = await FindRecord(id);
        return record == null ? NotFound() : View(record);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        var record = await FindRecord(id);
        if (record == null) return NotFound();

        if (!record.IsReturned)
            record.Equipment!.AvailableStock += record.Quantity;

        db.BorrowRecords.Remove(record);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        TempData["Success"] = record.IsReturned ? "Borrowing history deleted." : "Loan cancelled and stock restored.";
        return RedirectToAction(nameof(Index));
    }

    private Task<BorrowRecord?> FindRecord(int id) =>
        db.BorrowRecords.Include(r => r.Equipment).Include(r => r.Borrower)
            .FirstOrDefaultAsync(r => r.Id == id);

    private async Task<Equipment?> ValidateRecord(BorrowRecord record)
    {
        if (!await db.Borrowers.AnyAsync(b => b.Id == record.BorrowerId))
            ModelState.AddModelError(nameof(record.BorrowerId), "Choose an existing borrower.");

        var equipment = await db.Equipments.FindAsync(record.EquipmentId);
        if (equipment == null)
            ModelState.AddModelError(nameof(record.EquipmentId), "Choose existing equipment.");

        if (record.Quantity < 1 || record.Quantity > 500)
            ModelState.AddModelError(nameof(record.Quantity), "Quantity must be between 1 and 500.");
        if (record.BorrowDate == default)
            ModelState.AddModelError(nameof(record.BorrowDate), "Choose a borrow date.");

        return equipment;
    }

    private async Task LoadChoices(int? borrowerId, int? equipmentId)
    {
        var borrowers = await db.Borrowers.AsNoTracking().OrderBy(b => b.FullName).ToListAsync();
        var equipment = await db.Equipments.AsNoTracking().OrderBy(e => e.ItemName).ToListAsync();
        ViewBag.Borrowers = new SelectList(borrowers.Select(b => new
        {
            b.Id,
            Label = $"{b.FullName} · {b.IdNumber}"
        }), "Id", "Label", borrowerId);
        ViewBag.Equipments = new SelectList(equipment.Select(e => new
        {
            e.Id,
            Label = $"{e.ItemName} · {e.AssetTag} · {e.AvailableStock} available{(e.IsOperational ? "" : " · Under repair")}"
        }), "Id", "Label", equipmentId);
    }
}
