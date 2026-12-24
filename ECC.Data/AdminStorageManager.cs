using ECC.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace ECC.Data
{
    public class AdminStorageManager : IAdminStorageManager
    {
        private readonly string _dbPath;

        public AdminStorageManager(string folder, string dbname)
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

        // ===== Airplanes =====

        public async Task<List<Airplane>> GetAirplanesAsync()
        {
            using var db = CreateContext();
            return await db.Airplanes
                .AsNoTracking()
                .OrderBy(a => a.AirplaneName)
                .ToListAsync();
        }

        public async Task<Airplane?> GetAirplaneAsync(int airplaneId)
        {
            using var db = CreateContext();
            return await db.Airplanes
                .AsNoTracking()
                .FirstOrDefaultAsync(a => a.AirplaneId == airplaneId);
        }

        public async Task<Airplane> SaveAirplaneAsync(Airplane airplane)
        {
            using var db = CreateContext();

            if (airplane.AirplaneId == 0)
            {
                db.Airplanes.Add(airplane);
            }
            else
            {
                var existing = await db.Airplanes.FindAsync(airplane.AirplaneId);
                if (existing == null)
                    throw new InvalidOperationException($"Airplane {airplane.AirplaneId} not found.");

                existing.AirplaneName = airplane.AirplaneName;
                existing.SimConnectName = airplane.SimConnectName;
            }

            await db.SaveChangesAsync();
            return airplane;
        }

        public async Task DeleteAirplaneAsync(int airplaneId)
        {
            using var db = CreateContext();
            var airplane = await db.Airplanes.FindAsync(airplaneId);
            if (airplane != null)
            {
                db.Airplanes.Remove(airplane); // cascade deletes checklists, sections, items
                await db.SaveChangesAsync();
            }
        }

        // ===== Checklists =====

        public async Task<List<Checklist>> GetChecklistsAsync(int? airplaneId = null)
        {
            using var db = CreateContext();
            var query = db.Checklists.AsNoTracking().AsQueryable();

            if (airplaneId.HasValue)
                query = query.Where(c => c.AirplaneId == airplaneId.Value);

            return await query
                .OrderBy(c => c.ChecklistName)
                .ToListAsync();
        }

        public async Task<Checklist?> GetChecklistAsync(int checklistId)
        {
            using var db = CreateContext();
            return await db.Checklists
                .AsNoTracking()
                .Include(c => c.Sections)
                    .ThenInclude(s => s.ChecklistItems)
                .FirstOrDefaultAsync(c => c.ChecklistId == checklistId);
        }

        public async Task<Checklist> SaveChecklistAsync(Checklist checklist)
        {
            using var db = CreateContext();

            // Normalize all item fields so every model property is persisted to the DB
            foreach (var section in checklist.Sections)
            {
                foreach (var item in section.ChecklistItems)
                {
                    NormalizeItem(item);
                }
            }

            if (checklist.ChecklistId == 0)
            {
                // New checklist — EF Core will insert the whole graph
                foreach (var section in checklist.Sections)
                {
                    section.SectionId = 0;
                    foreach (var item in section.ChecklistItems)
                        item.ChecklistItemId = 0;
                }
                db.Checklists.Add(checklist);
            }
            else
            {
                var existing = await db.Checklists
                    .Include(c => c.Sections)
                        .ThenInclude(s => s.ChecklistItems)
                    .FirstOrDefaultAsync(c => c.ChecklistId == checklist.ChecklistId);

                if (existing == null)
                    throw new InvalidOperationException($"Checklist {checklist.ChecklistId} not found.");

                existing.ChecklistName = checklist.ChecklistName;
                existing.AirplaneId = checklist.AirplaneId;

                SyncSections(existing, checklist.Sections);
            }

            await db.SaveChangesAsync();
            return checklist;
        }

        private static void SyncSections(Checklist existing, List<ChecklistSection> incomingSections)
        {
            var incomingIds = incomingSections.Where(s => s.SectionId != 0).Select(s => s.SectionId).ToList();

            // Remove sections that are no longer present
            var toRemove = existing.Sections.Where(s => !incomingIds.Contains(s.SectionId)).ToList();
            foreach (var section in toRemove)
            {
                existing.Sections.Remove(section);
            }

            // Add or update sections
            foreach (var incoming in incomingSections)
            {
                var existingSection = existing.Sections.FirstOrDefault(s => s.SectionId == incoming.SectionId && incoming.SectionId != 0);

                if (existingSection == null)
                {
                    incoming.SectionId = 0;
                    foreach (var item in incoming.ChecklistItems)
                        item.ChecklistItemId = 0;
                    existing.Sections.Add(incoming);
                }
                else
                {
                    existingSection.SectionName = incoming.SectionName;
                    existingSection.SectionOrder = incoming.SectionOrder;
                    SyncItems(existingSection, incoming.ChecklistItems);
                }
            }
        }

        private static void SyncItems(ChecklistSection existingSection, List<ChecklistItem> incomingItems)
        {
            var incomingIds = incomingItems.Where(i => i.ChecklistItemId != 0).Select(i => i.ChecklistItemId).ToList();

            // Remove items that are no longer present
            var toRemove = existingSection.ChecklistItems.Where(i => !incomingIds.Contains(i.ChecklistItemId)).ToList();
            foreach (var item in toRemove)
            {
                existingSection.ChecklistItems.Remove(item);
            }

            // Add or update items
            foreach (var incoming in incomingItems)
            {
                var existingItem = existingSection.ChecklistItems.FirstOrDefault(i => i.ChecklistItemId == incoming.ChecklistItemId && incoming.ChecklistItemId != 0);

                if (existingItem == null)
                {
                    incoming.ChecklistItemId = 0;
                    existingSection.ChecklistItems.Add(incoming);
                }
                else
                {
                    existingItem.SectionId = existingSection.SectionId;
                    existingItem.ItemOrder = incoming.ItemOrder;
                    existingItem.Description = incoming.Description;
                    existingItem.Value = incoming.Value;
                    existingItem.Notes = incoming.Notes;
                    existingItem.Image = incoming.Image;
                    existingItem.Checked = incoming.Checked;
                    existingItem.TextColor = incoming.TextColor;
                    existingItem.TextBackgroundColor = incoming.TextBackgroundColor;
                    existingItem.TextBold = incoming.TextBold;
                    existingItem.SimConnect_VarID = incoming.SimConnect_VarID;
                    existingItem.SimConnect_Unit = incoming.SimConnect_Unit;
                    existingItem.SimConnect_DataType = incoming.SimConnect_DataType;
                    existingItem.SimConnect_ExpectedExactValue = incoming.SimConnect_ExpectedExactValue;
                    existingItem.SimConnect_ExpectedMinValue = incoming.SimConnect_ExpectedMinValue;
                    existingItem.SimConnect_ExpectedMaxValue = incoming.SimConnect_ExpectedMaxValue;
                    existingItem.Fsuipc_VarID = incoming.Fsuipc_VarID;
                    existingItem.Fsuipc_ExpectedExactValue = incoming.Fsuipc_ExpectedExactValue;
                    existingItem.Fsuipc_ExpectedMinValue = incoming.Fsuipc_ExpectedMinValue;
                    existingItem.Fsuipc_ExpectedMaxValue = incoming.Fsuipc_ExpectedMaxValue;
                }
            }
        }

        /// <summary>
        /// Ensures all ChecklistItem fields have non-null defaults where the model
        /// declares them as non-nullable, so they are always persisted to the DB.
        /// </summary>
        private static void NormalizeItem(ChecklistItem item)
        {
            item.Description ??= string.Empty;
            item.Value ??= string.Empty;
            item.Notes ??= string.Empty;
            item.Image ??= string.Empty;
            item.TextColor ??= string.Empty;
            item.TextBackgroundColor ??= string.Empty;
            item.SimConnect_VarID ??= string.Empty;
            item.SimConnect_Unit ??= string.Empty;
            item.SimConnect_DataType ??= "FLOAT64";
            item.SimConnect_ExpectedExactValue ??= string.Empty;
            item.SimConnect_ExpectedMinValue ??= string.Empty;
            item.SimConnect_ExpectedMaxValue ??= string.Empty;
            item.Fsuipc_VarID ??= string.Empty;
            item.Fsuipc_ExpectedExactValue ??= string.Empty;
            item.Fsuipc_ExpectedMinValue ??= string.Empty;
            item.Fsuipc_ExpectedMaxValue ??= string.Empty;
        }

        public async Task DeleteChecklistAsync(int checklistId)
        {
            using var db = CreateContext();
            var checklist = await db.Checklists.FindAsync(checklistId);
            if (checklist != null)
            {
                db.Checklists.Remove(checklist); // cascade deletes sections and items
                await db.SaveChangesAsync();
            }
        }
    }
}
