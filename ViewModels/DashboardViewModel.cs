using InventoryMvcApp.Models;

namespace InventoryMvcApp.ViewModels;

public class DashboardViewModel
{
    public int EquipmentTypes { get; init; }
    public int TotalQuantity { get; init; }
    public int AvailableStock { get; init; }
    public int BorrowedUnits { get; init; }
    public int UnderRepair { get; init; }
    public int Categories { get; init; }
    public int Borrowers { get; init; }
    public List<BorrowRecord> RecentRecords { get; init; } = [];
    public List<Equipment> LowStock { get; init; } = [];
}
