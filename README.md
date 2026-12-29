# CampusVault

Campus Equipment Inventory & Borrowing System built with ASP.NET Core MVC, EF Core SQLite and Bootstrap 5.

## Run

Requires the .NET 10 SDK.

```bash
dotnet restore
dotnet run
```

Open the URL printed by the application. The database is created by EF Core migrations and starts with no categories, equipment, borrowers or borrowing records.

Create a category, add equipment, register a borrower and record a borrowing. The ledger handles stock deduction, return restoration, editing and cancellation. Returned records cannot restore stock twice.

## Verification

```bash
dotnet build
```

The GitHub Actions workflow builds the app, starts it against an empty database, runs browser and database smoke checks, and uploads screenshots when it executes successfully. The test data is created during testing, not seeded into the application. Locally, run the smoke test from the repository root against a fresh test database with the app listening on port 5081.

```bash
pip install playwright
playwright install chromium
python tests/smoke.py
```

Do not run the smoke test against a database containing real inventory records.
