using InventoryMvcApp.Data;
using InventoryMvcApp.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace InventoryMvcApp.Controllers;

public class HomeController(InventoryContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        var equipment = await db.Equipments.AsNoTracking().Include(e => e.Category).ToListAsync();
        var records = await db.BorrowRecords.AsNoTracking()
            .Include(r => r.Equipment).Include(r => r.Borrower)
            .OrderByDescending(r => r.Id).Take(5).ToListAsync();

        var model = new DashboardViewModel
        {
            EquipmentTypes = equipment.Count,
            TotalQuantity = equipment.Sum(e => e.TotalQuantity),
            AvailableStock = equipment.Sum(e => e.AvailableStock),
            BorrowedUnits = equipment.Sum(e => e.TotalQuantity - e.AvailableStock),
            UnderRepair = equipment.Count(e => !e.IsOperational),
            Categories = await db.Categories.CountAsync(),
            Borrowers = await db.Borrowers.CountAsync(),
            RecentRecords = records,
            LowStock = equipment.Where(e => e.IsOperational && e.AvailableStock <= 2)
                .OrderBy(e => e.AvailableStock).Take(5).ToList()
        };
        return View(model);
    }

    public IActionResult Error() => View();
}
