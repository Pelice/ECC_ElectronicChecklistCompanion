using ECC.Data.Models;

namespace ECC.Core
{
    public interface IChecklistManager
    {
        Task<List<Airplane>> GetAvailableAirplaneChecklists();
        Task<Airplane?> GetChecklistForAirplane(int checklistId);
    }
}
