# ECC - Electronic Checklist Companion

A companion web application for flight simulator pilots to manage and execute aircraft checklists in a digital, interactive format.

## What it does

ECC allows flight simmers to:

- Browse available aircraft checklists (e.g. Boeing 737)
- View checklists organized by sections (e.g. "Secure cabin", "Before start", "Engine Start")
- Check off items as they complete them with a visual checkbox
- Track checklist progress interactively

Checklist data is stored in a SQLite database and includes:
- Aircraft information (name, SimConnect identifier)
- Checklists with sections and ordered items
- Items with description, expected value, notes, and styling options
- Optional SimConnect/FSUIPC variable mappings for future simulator integration

## How it works

The application follows a clean architecture with three projects:

```
ECC.sln
├── ECC.Data      — Data layer: models, EF Core DbContext, SQLite storage
├── Ecc.Core      — Business layer: checklist managers, interfaces, utilities
├── ECC.Web       — Web layer: Blazor Web App with MudBlazor UI
└── ECC.Tests     — Test project (xUnit, bUnit, Moq)
```

**Data flow:**

```
Browser → Blazor Component → IChecklistManager → SQLiteStorageManager → AppDbContext → SQLite DB
```

1. The Blazor page calls `IChecklistManager` (dependency injected)
2. `ChecklistSqlManager` delegates to `SQLiteStorageManager`
3. `SQLiteStorageManager` uses Entity Framework Core to query the SQLite database
4. Data is returned as `Airplane` → `Checklist` → `ChecklistSection` → `ChecklistItem` object graph

## Technology stack

| Layer | Technology |
|-------|-----------|
| Framework | .NET 10.0 |
| UI | Blazor Web App (Interactive Server) |
| Component library | MudBlazor 8.0 (Material Design) |
| ORM | Entity Framework Core 10.0 |
| Database | SQLite |
| Logging | Serilog 4.x (Console + File sinks) |
| Testing | xUnit, bUnit, Moq, EF Core InMemory |
| Mocking | Moq 4.20 |

## Getting started

### Prerequisites

- .NET 10 SDK
- Git

### Setup

```bash
# Clone the repository
git clone <repository-url>
cd ECC_ElectronicChecklistCompanion

# Restore dependencies
dotnet restore ECC.sln

# Build
 dotnet build ECC.sln

# Run the web application
 cd ECC.Web
dotnet run
```

The application will be available at `https://localhost:<port>` (check `launchSettings.json` for the port).

### Database

The SQLite database is expected at `Storage/database.db` in the solution root. If it doesn't exist, the application will log an error and exit.

## Running tests

```bash
dotnet test ECC.Tests/ECC.Tests.csproj
```

All 39 tests should pass.

## Project structure

```
ECC_ElectronicChecklistCompanion/
├── ECC.sln                 # Solution file
├── ECC.Data/               # Data layer
│   ├── Models/             # Entity models (Airplane, Checklist, etc.)
│   ├── AppDbContext.cs     # EF Core DbContext
│   ├── ISQLiteStorageManager.cs
│   └── SQLiteStorageManager.cs
├── Ecc.Core/               # Business layer
│   ├── IChecklistManager.cs
│   ├── ChecklistSqlManager.cs
│   ├── ChecklistFileManager.cs
│   └── Utils.cs
├── ECC.Web/                # Web layer (Blazor)
│   ├── Components/         # Razor components
│   │   ├── Pages/          # Index, ChecklistPage
│   │   ├── Layout/         # MainLayout, NavMenu
│   │   ├── Checklist/      # SectionView, ChecklistItemView
│   │   └── Index/          # AircraftChecklistList
│   ├── Program.cs
│   └── appsettings.json
├── ECC.Tests/              # Test project
│   ├── Data/               # Data layer tests
│   ├── Core/               # Business layer tests
│   └── Web/                # Component tests (bUnit)
└── Storage/                # SQLite database and SQL scripts
```

## License

See [LICENSE](LICENSE) file for details.
