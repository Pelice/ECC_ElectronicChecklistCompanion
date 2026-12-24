using ECC.Data.Models;

namespace ECC.Data
{
    public interface ISQLiteStorageManager
    {
        Task<List<Airplane>> GetAirplanesListAsync();
        Task<List<Checklist>> GetAirplaneChecklistsListForAirplaneAsync(int airplaneId);
        Task<Airplane?> GetAirplaneCheclistDataAsync(int checklistId);
    }
}
