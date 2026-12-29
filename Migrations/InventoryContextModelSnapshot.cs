using InventoryMvcApp.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace InventoryMvcApp.Migrations;

[DbContext(typeof(InventoryContext))]
public class InventoryContextModelSnapshot : ModelSnapshot
{
    protected override void BuildModel(ModelBuilder modelBuilder) =>
        InitialInventoryModel.Build(modelBuilder);
}

internal static class InitialInventoryModel
{
    public static void Build(ModelBuilder modelBuilder)
    {
        modelBuilder.HasAnnotation("ProductVersion", "10.0.5");

        modelBuilder.Entity("InventoryMvcApp.Models.Category", b =>
        {
            b.Property<int>("Id").ValueGeneratedOnAdd().HasColumnType("INTEGER");
            b.Property<string>("Name").IsRequired().HasMaxLength(100).HasColumnType("TEXT").UseCollation("NOCASE");
            b.HasKey("Id");
            b.HasIndex("Name").IsUnique();
            b.ToTable("Categories");
        });

        modelBuilder.Entity("InventoryMvcApp.Models.Borrower", b =>
        {
            b.Property<int>("Id").ValueGeneratedOnAdd().HasColumnType("INTEGER");
            b.Property<string>("FullName").IsRequired().HasMaxLength(100).HasColumnType("TEXT");
            b.Property<string>("IdNumber").IsRequired().HasMaxLength(30).HasColumnType("TEXT").UseCollation("NOCASE");
            b.HasKey("Id");
            b.HasIndex("IdNumber").IsUnique();
            b.ToTable("Borrowers");
        });

        modelBuilder.Entity("InventoryMvcApp.Models.Equipment", b =>
        {
            b.Property<int>("Id").ValueGeneratedOnAdd().HasColumnType("INTEGER");
            b.Property<string>("AssetTag").IsRequired().HasMaxLength(20).HasColumnType("TEXT").UseCollation("NOCASE");
            b.Property<string>("ItemName").IsRequired().HasMaxLength(100).HasColumnType("TEXT");
            b.Property<string>("Brand").IsRequired().HasMaxLength(60).HasColumnType("TEXT");
            b.Property<int>("CategoryId").HasColumnType("INTEGER");
            b.Property<decimal>("UnitCost").HasColumnType("TEXT");
            b.Property<int>("TotalQuantity").HasColumnType("INTEGER");
            b.Property<int>("AvailableStock").HasColumnType("INTEGER");
            b.Property<DateTime>("DateAcquired").HasColumnType("TEXT");
            b.Property<bool>("IsOperational").HasColumnType("INTEGER");
            b.HasKey("Id");
            b.HasIndex("AssetTag").IsUnique();
            b.HasIndex("CategoryId");
            b.ToTable("Equipments", t =>
            {
                t.HasCheckConstraint("CK_Equipments_Stock", "TotalQuantity >= 1 AND TotalQuantity <= 500 AND AvailableStock >= 0 AND AvailableStock <= TotalQuantity");
                t.HasCheckConstraint("CK_Equipments_Cost", "CAST(UnitCost AS REAL) >= 0 AND CAST(UnitCost AS REAL) <= 500000");
            });
        });

        modelBuilder.Entity("InventoryMvcApp.Models.BorrowRecord", b =>
        {
            b.Property<int>("Id").ValueGeneratedOnAdd().HasColumnType("INTEGER");
            b.Property<int>("BorrowerId").HasColumnType("INTEGER");
            b.Property<int>("EquipmentId").HasColumnType("INTEGER");
            b.Property<int>("Quantity").HasColumnType("INTEGER");
            b.Property<DateTime>("BorrowDate").HasColumnType("TEXT");
            b.Property<bool>("IsReturned").HasColumnType("INTEGER");
            b.HasKey("Id");
            b.HasIndex("BorrowerId");
            b.HasIndex("EquipmentId");
            b.ToTable("BorrowRecords", t =>
                t.HasCheckConstraint("CK_BorrowRecords_Quantity", "Quantity >= 1 AND Quantity <= 500"));
        });

        modelBuilder.Entity("InventoryMvcApp.Models.Equipment", b =>
        {
            b.HasOne("InventoryMvcApp.Models.Category", "Category").WithMany("Equipments")
                .HasForeignKey("CategoryId").OnDelete(DeleteBehavior.Restrict).IsRequired();
            b.Navigation("Category");
        });

        modelBuilder.Entity("InventoryMvcApp.Models.BorrowRecord", b =>
        {
            b.HasOne("InventoryMvcApp.Models.Borrower", "Borrower").WithMany("BorrowRecords")
                .HasForeignKey("BorrowerId").OnDelete(DeleteBehavior.Restrict).IsRequired();
            b.HasOne("InventoryMvcApp.Models.Equipment", "Equipment").WithMany("BorrowRecords")
                .HasForeignKey("EquipmentId").OnDelete(DeleteBehavior.Restrict).IsRequired();
            b.Navigation("Borrower");
            b.Navigation("Equipment");
        });

        modelBuilder.Entity("InventoryMvcApp.Models.Category", b => b.Navigation("Equipments"));
        modelBuilder.Entity("InventoryMvcApp.Models.Borrower", b => b.Navigation("BorrowRecords"));
        modelBuilder.Entity("InventoryMvcApp.Models.Equipment", b => b.Navigation("BorrowRecords"));
    }
}
