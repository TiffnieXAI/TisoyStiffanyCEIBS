using InventoryMvcApp.Models;
using Microsoft.EntityFrameworkCore;

namespace InventoryMvcApp.Data;

public class InventoryContext(DbContextOptions<InventoryContext> options) : DbContext(options)
{
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Equipment> Equipments => Set<Equipment>();
    public DbSet<Borrower> Borrowers => Set<Borrower>();
    public DbSet<BorrowRecord> BorrowRecords => Set<BorrowRecord>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.Entity<Category>().Property(c => c.Name).UseCollation("NOCASE");
        builder.Entity<Category>().HasIndex(c => c.Name).IsUnique();

        builder.Entity<Equipment>().Property(e => e.AssetTag).UseCollation("NOCASE");
        builder.Entity<Equipment>().HasIndex(e => e.AssetTag).IsUnique();
        builder.Entity<Equipment>().HasOne(e => e.Category).WithMany(c => c.Equipments)
            .HasForeignKey(e => e.CategoryId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<Equipment>().ToTable(t =>
        {
            t.HasCheckConstraint("CK_Equipments_Stock", "TotalQuantity >= 1 AND TotalQuantity <= 500 AND AvailableStock >= 0 AND AvailableStock <= TotalQuantity");
            t.HasCheckConstraint("CK_Equipments_Cost", "CAST(UnitCost AS REAL) >= 0 AND CAST(UnitCost AS REAL) <= 500000");
        });

        builder.Entity<Borrower>().Property(b => b.IdNumber).UseCollation("NOCASE");
        builder.Entity<Borrower>().HasIndex(b => b.IdNumber).IsUnique();

        builder.Entity<BorrowRecord>().HasOne(r => r.Borrower).WithMany(b => b.BorrowRecords)
            .HasForeignKey(r => r.BorrowerId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<BorrowRecord>().HasOne(r => r.Equipment).WithMany(e => e.BorrowRecords)
            .HasForeignKey(r => r.EquipmentId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<BorrowRecord>().ToTable(t =>
            t.HasCheckConstraint("CK_BorrowRecords_Quantity", "Quantity >= 1 AND Quantity <= 500"));
    }
}
