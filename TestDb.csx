using ECC.Data;
using ECC.Data.Models;
using Microsoft.EntityFrameworkCore;

var storageFolder = "/c/Users/marco2/Downloads/MY/DEV/ECC_ElectronicChecklistCompanion/Storage";
var dbFile = Path.Combine(storageFolder, "database.db");

Console.WriteLine($"DB file: {dbFile}");
Console.WriteLine($"Exists: {File.Exists(dbFile)}");

if (!File.Exists(dbFile))
{
    Console.WriteLine("DB file not found!");
    return;
}

var options = new DbContextOptionsBuilder<AppDbContext>()
    .UseSqlite($"Data Source={dbFile}")
    .EnableSensitiveDataLogging()
    .LogTo(Console.WriteLine, Microsoft.Extensions.Logging.LogLevel.Information)
    .Options;

using var db = new AppDbContext(options);

// Test 1: Conteggia i record in ogni tabella
Console.WriteLine("\n=== Count records ===");
Console.WriteLine($"Airplanes: {await db.Airplanes.CountAsync()}");
Console.WriteLine($"Checklists: {await db.Checklists.CountAsync()}");
Console.WriteLine($"ChecklistSections: {await db.ChecklistSections.CountAsync()}");
Console.WriteLine($"ChecklistItems: {await db.ChecklistItems.CountAsync()}");

// Test 2: Lista airplanes
Console.WriteLine("\n=== Airplanes ===");
var airplanes = await db.Airplanes.AsNoTracking().ToListAsync();
foreach (var a in airplanes)
{
    Console.WriteLine($"  ID={a.AirplaneId}, Name={a.AirplaneName}");
}

// Test 3: Lista checklists
Console.WriteLine("\n=== Checklists ===");
var checklists = await db.Checklists.AsNoTracking().ToListAsync();
foreach (var c in checklists)
{
    Console.WriteLine($"  ID={c.ChecklistId}, Name={c.ChecklistName}, AirplaneId={c.AirplaneId}");
}

// Test 4: Prova la query con Include per checklistId=1
Console.WriteLine("\n=== Query with Include for checklistId=1 ===");
var airplane = await db.Airplanes
    .AsNoTracking()
    .Where(a => a.Checklist.Any(c => c.ChecklistId == 1))
    .Include(a => a.Checklist)
        .ThenInclude(c => c.Sections)
            .ThenInclude(s => s.ChecklistItems)
    .FirstOrDefaultAsync();

if (airplane == null)
{
    Console.WriteLine("  Airplane not found for checklistId=1");
}
else
{
    Console.WriteLine($"  Airplane: ID={airplane.AirplaneId}, Name={airplane.AirplaneName}");
    Console.WriteLine($"  Checklists loaded: {airplane.Checklist.Count}");
    foreach (var c in airplane.Checklist)
    {
        Console.WriteLine($"    Checklist ID={c.ChecklistId}, Name={c.ChecklistName}, Sections={c.Sections.Count}");
        foreach (var s in c.Sections)
        {
            Console.WriteLine($"      Section ID={s.SectionId}, Name={s.SectionName}, Items={s.ChecklistItems.Count}");
        }
    }
}

// Test 5: Query diretta senza Include
Console.WriteLine("\n=== Direct query checklistId=1 ===");
var checklist = await db.Checklists
    .AsNoTracking()
    .Include(c => c.Sections)
        .ThenInclude(s => s.ChecklistItems)
    .FirstOrDefaultAsync(c => c.ChecklistId == 1);

if (checklist == null)
{
    Console.WriteLine("  Checklist not found");
}
else
{
    Console.WriteLine($"  Checklist: ID={checklist.ChecklistId}, Name={checklist.ChecklistName}");
    Console.WriteLine($"  Sections: {checklist.Sections.Count}");
    foreach (var s in checklist.Sections)
    {
        Console.WriteLine($"    Section: {s.SectionName}, Items: {s.ChecklistItems.Count}");
    }
}

Console.WriteLine("\n=== Done ===");
