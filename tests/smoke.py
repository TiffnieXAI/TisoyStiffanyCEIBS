from datetime import date
from pathlib import Path
import sqlite3

from playwright.sync_api import sync_playwright, expect

base = "http://127.0.0.1:5081"
shots = Path("screenshots")
shots.mkdir(exist_ok=True)

def scalar(sql, args=()):
    with sqlite3.connect("InventoryMvcApp.db") as connection:
        return connection.execute(sql, args).fetchone()[0]

def stock(asset):
    return scalar("SELECT AvailableStock FROM Equipments WHERE AssetTag = ?", (asset,))

def capture(page, filename):
    page.screenshot(path=str(shots / filename), full_page=True, animations="disabled")

def visit(page, path):
    response = page.goto(base + path)
    assert response is not None and response.ok, f"{path}: {response.status if response else 'No response'}"

def add_category(page, name):
    visit(page, "/Categories/Create")
    page.locator("#Name").fill(name)
    page.get_by_role("button", name="Save category").click()
    expect(page.get_by_text("Category created.")).to_be_visible()
    return scalar("SELECT Id FROM Categories WHERE Name = ?", (name,))

def add_borrower(page, name, number):
    visit(page, "/Borrowers/Create")
    page.locator("#FullName").fill(name)
    page.locator("#IdNumber").fill(number)
    page.get_by_role("button", name="Save borrower").click()
    expect(page.get_by_text("Borrower created.")).to_be_visible()
    return scalar("SELECT Id FROM Borrowers WHERE IdNumber = ?", (number,))

def fill_equipment(page, tag, name, brand, category, quantity, operational=True):
    page.locator("#AssetTag").fill(tag)
    page.locator("#ItemName").fill(name)
    page.locator("#Brand").fill(brand)
    page.locator("#CategoryId").select_option(str(category))
    page.locator("#UnitCost").fill("12000")
    page.locator("#DateAcquired").fill(date.today().isoformat())
    page.locator("#TotalQuantity").fill(str(quantity))
    page.locator("#IsOperational").set_checked(operational)

def add_equipment(page, tag, name, brand, category, quantity, operational=True, screenshot=False):
    visit(page, "/Equipments/Create")
    fill_equipment(page, tag, name, brand, category, quantity, operational)
    if screenshot:
        capture(page, "02_create_equipment.png")
    page.get_by_role("button", name="Save equipment").click()
    expect(page.get_by_text("Equipment added to inventory.")).to_be_visible()
    return scalar("SELECT Id FROM Equipments WHERE AssetTag = ?", (tag,))

def fill_loan(page, borrower, equipment, quantity):
    page.locator("#BorrowerId").select_option(str(borrower))
    page.locator("#EquipmentId").select_option(str(equipment))
    page.locator("#Quantity").fill(str(quantity))
    page.locator("#BorrowDate").fill(date.today().isoformat())

with sync_playwright() as playwright:
    browser = playwright.chromium.launch()
    page = browser.new_page(viewport={"width": 1440, "height": 900}, device_scale_factor=1)

    for table in ("Categories", "Equipments", "Borrowers", "BorrowRecords"):
        assert scalar(f"SELECT COUNT(*) FROM {table}") == 0, f"{table} was not empty"
    visit(page, "/")
    expect(page.get_by_text("Set up your inventory")).to_be_visible()
    capture(page, "01_empty_database.png")

    computers = add_category(page, "Computers")
    cameras = add_category(page, "Audio Visual")
    borrower = add_borrower(page, "Alex Rivera", "DEMO-001")
    laptop = add_equipment(page, "LAB-PC-001", "Dell Latitude", "Dell", computers, 5, screenshot=True)
    repair = add_equipment(page, "LAB-CAM-001", "Canon Camera", "Canon", cameras, 2, False)
    spare = add_equipment(page, "LAB-MON-001", "Spare Monitor", "Acer", computers, 1)
    assert stock("LAB-PC-001") == 5
    visit(page, "/Equipments")
    capture(page, "03_equipment_list.png")

    visit(page, "/Equipments/Details/" + str(laptop))
    expect(page.get_by_role("heading", name="Dell Latitude")).to_be_visible()
    capture(page, "04_equipment_details.png")

    visit(page, "/Equipments")
    page.locator("#searchString").fill("LAB-PC")
    page.locator("#categoryId").select_option(str(computers))
    page.get_by_role("button", name="Filter").click()
    expect(page.get_by_role("row").filter(has_text="Dell Latitude")).to_be_visible()
    expect(page.get_by_role("row").filter(has_text="Canon Camera")).to_have_count(0)
    capture(page, "05_search_and_filter.png")

    visit(page, "/Equipments/Edit/" + str(laptop))
    page.locator("#ItemName").fill("Dell Latitude 5420")
    capture(page, "06_update_equipment.png")
    page.get_by_role("button", name="Save equipment").click()
    expect(page.get_by_text("Equipment updated.")).to_be_visible()
    assert scalar("SELECT ItemName FROM Equipments WHERE Id = ?", (laptop,)) == "Dell Latitude 5420"

    visit(page, "/Equipments/Delete/" + str(spare))
    capture(page, "07_delete_confirmation.png")
    page.get_by_role("button", name="Delete equipment").click()
    expect(page.get_by_text("Equipment deleted.")).to_be_visible()
    assert scalar("SELECT COUNT(*) FROM Equipments WHERE Id = ?", (spare,)) == 0
    capture(page, "08_delete_success.png")

    visit(page, "/BorrowRecords/Create")
    fill_loan(page, borrower, laptop, 2)
    capture(page, "09_create_borrowing.png")
    page.get_by_role("button", name="Confirm borrowing").click()
    expect(page.get_by_text("Borrowing recorded. Available stock has been deducted.")).to_be_visible()
    assert stock("LAB-PC-001") == 3
    record = scalar("SELECT Id FROM BorrowRecords WHERE EquipmentId = ?", (laptop,))
    capture(page, "10_borrowing_success.png")

    visit(page, "/BorrowRecords/Create")
    fill_loan(page, borrower, laptop, 4)
    page.get_by_role("button", name="Confirm borrowing").click()
    expect(page.get_by_text("Insufficient stock. Only 3 unit(s) are available.")).to_be_visible()
    assert stock("LAB-PC-001") == 3
    capture(page, "11_stock_validation.png")

    visit(page, "/BorrowRecords/Create")
    fill_loan(page, borrower, repair, 1)
    page.get_by_role("button", name="Confirm borrowing").click()
    expect(page.get_by_text("This equipment is under repair and cannot be borrowed.")).to_be_visible()
    assert stock("LAB-CAM-001") == 2
    capture(page, "12_repair_validation.png")

    visit(page, "/BorrowRecords/Edit/" + str(record))
    page.locator("#Quantity").fill("3")
    page.get_by_role("button", name="Save changes").click()
    expect(page.get_by_text("Borrowing record updated.")).to_be_visible()
    assert stock("LAB-PC-001") == 2

    visit(page, "/Equipments/Edit/" + str(laptop))
    page.locator("#TotalQuantity").fill("2")
    page.get_by_role("button", name="Save equipment").click()
    expect(page.get_by_text("At least 3 units are currently borrowed.")).to_be_visible()
    assert stock("LAB-PC-001") == 2

    visit(page, "/BorrowRecords/Return/" + str(record))
    capture(page, "13_return_confirmation.png")
    page.get_by_role("button", name="Confirm return").click()
    expect(page.get_by_text("Returned 3 unit(s). Available stock has been restored.")).to_be_visible()
    assert stock("LAB-PC-001") == 5
    assert scalar("SELECT IsReturned FROM BorrowRecords WHERE Id = ?", (record,)) == 1
    capture(page, "14_return_success.png")

    visit(page, "/BorrowRecords/Return/" + str(record))
    token = page.locator('input[name="__RequestVerificationToken"]').get_attribute("value")
    response = page.request.post(base + "/BorrowRecords/Return/" + str(record), form={"__RequestVerificationToken": token})
    assert response.ok, response.status
    assert stock("LAB-PC-001") == 5

    visit(page, "/Categories/Delete/" + str(computers))
    page.get_by_role("button", name="Delete category").click()
    expect(page.get_by_text("Cannot delete a category with assigned equipment.")).to_be_visible()

    visit(page, "/")
    capture(page, "15_dashboard.png")
    page.get_by_role("button", name="Switch color theme").click()
    capture(page, "16_light_theme.png")
    browser.close()

print("All browser and database smoke checks passed.")
