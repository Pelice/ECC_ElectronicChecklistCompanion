using ECC.Data.Models;

namespace ECC.Data
{
    public interface IAdminStorageManager
    {
        // Airplanes
        Task<List<Airplane>> GetAirplanesAsync();
        Task<Airplane?> GetAirplaneAsync(int airplaneId);
        Task<Airplane> SaveAirplaneAsync(Airplane airplane);
        Task DeleteAirplaneAsync(int airplaneId);

        // Checklists
        Task<List<Checklist>> GetChecklistsAsync(int? airplaneId = null);
        Task<Checklist?> GetChecklistAsync(int checklistId);
        Task<Checklist> SaveChecklistAsync(Checklist checklist);
        Task DeleteChecklistAsync(int checklistId);
    }
}
