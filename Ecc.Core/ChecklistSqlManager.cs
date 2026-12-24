using ECC.Data;
using ECC.Data.Models;

namespace ECC.Core
{
    public class ChecklistSqlManager : IChecklistManager
    {
        private readonly SQLiteStorageManager _storage;

        public ChecklistSqlManager(SQLiteStorageManager sqLiteStorage)
        {
            _storage = sqLiteStorage;
        }

        public async Task<List<Airplane>> GetAvailableAirplaneChecklists()
        {
            return await _storage.GetAirplanesListAsync();
        }

        public async Task<Airplane?> GetChecklistForAirplane(int checklistId)
        {
            return await _storage.GetAirplaneCheclistDataAsync(checklistId);
        }
    }
}
