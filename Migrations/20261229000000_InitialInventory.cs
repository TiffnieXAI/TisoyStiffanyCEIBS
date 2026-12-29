using InventoryMvcApp.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace InventoryMvcApp.Migrations;

[DbContext(typeof(InventoryContext))]
[Migration("20261229000000_InitialInventory")]
public class InitialInventory : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Categories",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false).Annotation("Sqlite:Autoincrement", true),
                Name = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false, collation: "NOCASE")
            },
            constraints: table => table.PrimaryKey("PK_Categories", x => x.Id));

        migrationBuilder.CreateTable(
            name: "Borrowers",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false).Annotation("Sqlite:Autoincrement", true),
                FullName = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                IdNumber = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false, collation: "NOCASE")
            },
            constraints: table => table.PrimaryKey("PK_Borrowers", x => x.Id));

        migrationBuilder.CreateTable(
            name: "Equipments",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false).Annotation("Sqlite:Autoincrement", true),
                AssetTag = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false, collation: "NOCASE"),
                ItemName = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                Brand = table.Column<string>(type: "TEXT", maxLength: 60, nullable: false),
                CategoryId = table.Column<int>(type: "INTEGER", nullable: false),
                UnitCost = table.Column<decimal>(type: "TEXT", nullable: false),
                TotalQuantity = table.Column<int>(type: "INTEGER", nullable: false),
                AvailableStock = table.Column<int>(type: "INTEGER", nullable: false),
                DateAcquired = table.Column<DateTime>(type: "TEXT", nullable: false),
                IsOperational = table.Column<bool>(type: "INTEGER", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Equipments", x => x.Id);
                table.ForeignKey("FK_Equipments_Categories_CategoryId", x => x.CategoryId, "Categories", "Id", onDelete: ReferentialAction.Restrict);
                table.CheckConstraint("CK_Equipments_Stock", "TotalQuantity >= 1 AND TotalQuantity <= 500 AND AvailableStock >= 0 AND AvailableStock <= TotalQuantity");
                table.CheckConstraint("CK_Equipments_Cost", "CAST(UnitCost AS REAL) >= 0 AND CAST(UnitCost AS REAL) <= 500000");
            });

        migrationBuilder.CreateTable(
            name: "BorrowRecords",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false).Annotation("Sqlite:Autoincrement", true),
                BorrowerId = table.Column<int>(type: "INTEGER", nullable: false),
                EquipmentId = table.Column<int>(type: "INTEGER", nullable: false),
                Quantity = table.Column<int>(type: "INTEGER", nullable: false),
                BorrowDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                IsReturned = table.Column<bool>(type: "INTEGER", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_BorrowRecords", x => x.Id);
                table.ForeignKey("FK_BorrowRecords_Borrowers_BorrowerId", x => x.BorrowerId, "Borrowers", "Id", onDelete: ReferentialAction.Restrict);
                table.ForeignKey("FK_BorrowRecords_Equipments_EquipmentId", x => x.EquipmentId, "Equipments", "Id", onDelete: ReferentialAction.Restrict);
                table.CheckConstraint("CK_BorrowRecords_Quantity", "Quantity >= 1 AND Quantity <= 500");
            });

        migrationBuilder.CreateIndex("IX_Categories_Name", "Categories", "Name", unique: true);
        migrationBuilder.CreateIndex("IX_Borrowers_IdNumber", "Borrowers", "IdNumber", unique: true);
        migrationBuilder.CreateIndex("IX_Equipments_AssetTag", "Equipments", "AssetTag", unique: true);
        migrationBuilder.CreateIndex("IX_Equipments_CategoryId", "Equipments", "CategoryId");
        migrationBuilder.CreateIndex("IX_BorrowRecords_BorrowerId", "BorrowRecords", "BorrowerId");
        migrationBuilder.CreateIndex("IX_BorrowRecords_EquipmentId", "BorrowRecords", "EquipmentId");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable("BorrowRecords");
        migrationBuilder.DropTable("Equipments");
        migrationBuilder.DropTable("Borrowers");
        migrationBuilder.DropTable("Categories");
    }

    protected override void BuildTargetModel(ModelBuilder modelBuilder) =>
        InitialInventoryModel.Build(modelBuilder);
}
