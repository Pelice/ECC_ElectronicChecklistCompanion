using ECC.Data.Models;

namespace ECC.Core
{
    public interface IChecklistManager
    {
        Task<List<Airplane>> GetAvailableAirplaneChecklists();
        Task<List<Checklist>> GetChecklistsForAirplane(int airplaneId);
        Task<Airplane?> GetChecklistForAirplane(int checklistId);
    }
}
