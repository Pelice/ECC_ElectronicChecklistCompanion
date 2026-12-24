using ECC.Data;
using ECC.Data.Models;

namespace ECC.Core
{
    public class ChecklistSqlManager : IChecklistManager
    {
        private readonly ISQLiteStorageManager _storage;

        public ChecklistSqlManager(ISQLiteStorageManager sqLiteStorage)
        {
            _storage = sqLiteStorage;
        }

        public async Task<List<Airplane>> GetAvailableAirplaneChecklists()
        {
            return await _storage.GetAirplanesListAsync();
        }

        public async Task<List<Checklist>> GetChecklistsForAirplane(int airplaneId)
        {
            return await _storage.GetAirplaneChecklistsListForAirplaneAsync(airplaneId);
        }

        public async Task<Airplane?> GetChecklistForAirplane(int checklistId)
        {
            return await _storage.GetAirplaneCheclistDataAsync(checklistId);
        }
    }
}
