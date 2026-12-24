using ECC.Data.Models;

namespace ECC.Core
{
    public interface IChecklistAdminManager
    {
        Task<List<Airplane>> GetAirplanesAsync();
        Task<Airplane?> GetAirplaneAsync(int airplaneId);
        Task<Airplane> SaveAirplaneAsync(Airplane airplane);
        Task DeleteAirplaneAsync(int airplaneId);

        Task<List<Checklist>> GetChecklistsAsync(int? airplaneId = null);
        Task<Checklist?> GetChecklistAsync(int checklistId);
        Task<Checklist> SaveChecklistAsync(Checklist checklist);
        Task DeleteChecklistAsync(int checklistId);
    }
}
