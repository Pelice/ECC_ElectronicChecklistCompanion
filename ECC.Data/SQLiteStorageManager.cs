using ECC.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace ECC.Data
{
    public class SQLiteStorageManager : ISQLiteStorageManager
    {
        private readonly string _dbPath;

        public SQLiteStorageManager(string folder, string dbname)
        {
            var dbFile = Path.Combine(folder, dbname);
            if (!File.Exists(dbFile))
                throw new Exception($"Db file {dbFile} not found!");

            _dbPath = dbFile;
            DatabaseSchema.EnsureSimConnectColumns(_dbPath);
        }

        private AppDbContext CreateContext()
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlite($"Data Source={_dbPath}")
                .Options;
            return new AppDbContext(options);
        }

        public async Task<List<Airplane>> GetAirplanesListAsync()
        {
            using var db = CreateContext();
            return await db.Airplanes
                .AsNoTracking()
                .ToListAsync();
        }

        private async Task<Airplane?> GetAirplaneDataAsync(int airplaneId)
        {
            using var db = CreateContext();
            return await db.Airplanes
                .AsNoTracking()
                .FirstOrDefaultAsync(a => a.AirplaneId == airplaneId);
        }

        private async Task<Airplane?> GetAirplaneDataFromChecklistIdAsync(int checklistId)
        {
            using var db = CreateContext();
            return await db.Airplanes
                .AsNoTracking()
                .Where(a => a.Checklist.Any(c => c.ChecklistId == checklistId))
                .FirstOrDefaultAsync();
        }

        public async Task<List<Checklist>> GetAirplaneChecklistsListForAirplaneAsync(int airplaneId)
        {
            using var db = CreateContext();
            return await db.Checklists
                .AsNoTracking()
                .Where(c => c.AirplaneId == airplaneId)
                .ToListAsync();
        }

        private async Task<List<ChecklistSection>> GetAirplaneChecklistSectionListForChecklistAsync(int checklistId)
        {
            using var db = CreateContext();
            return await db.ChecklistSections
                .AsNoTracking()
                .Where(s => s.ChecklistId == checklistId)
                .OrderBy(s => s.SectionOrder)
                .ToListAsync();
        }

        private async Task<List<ChecklistItem>> GetChecklistItemListForSectionAsync(int sectionId)
        {
            using var db = CreateContext();
            return await db.ChecklistItems
                .AsNoTracking()
                .Where(i => i.SectionId == sectionId)
                .OrderBy(i => i.ItemOrder)
                .ToListAsync();
        }

        public async Task<Airplane?> GetAirplaneCheclistDataAsync(int checklistId)
        {
            using var db = CreateContext();

            var airplane = await db.Airplanes
                .AsNoTracking()
                .Where(a => a.Checklist.Any(c => c.ChecklistId == checklistId))
                .Include(a => a.Checklist)
                    .ThenInclude(c => c.Sections)
                        .ThenInclude(s => s.ChecklistItems)
                .FirstOrDefaultAsync();

            if (airplane == null)
                return null;

            // Ordina le sections e gli items
            foreach (var checklist in airplane.Checklist)
            {
                checklist.Sections = checklist.Sections.OrderBy(s => s.SectionOrder).ToList();
                foreach (var section in checklist.Sections)
                {
                    section.ChecklistItems = section.ChecklistItems.OrderBy(i => i.ItemOrder).ToList();
                }
            }

            return airplane;
        }
    }
}
