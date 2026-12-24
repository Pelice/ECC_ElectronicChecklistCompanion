using ECC.Data;
using ECC.Data.Models;

namespace ECC.Core
{
    public class ChecklistAdminManager : IChecklistAdminManager
    {
        private readonly IAdminStorageManager _storage;
        private readonly ISimConnectAutoMatcher? _autoMatcher;

        public ChecklistAdminManager(IAdminStorageManager storage, ISimConnectAutoMatcher? autoMatcher = null)
        {
            _storage = storage;
            _autoMatcher = autoMatcher;
        }

        public async Task<List<Airplane>> GetAirplanesAsync()
        {
            return await _storage.GetAirplanesAsync();
        }

        public async Task<Airplane?> GetAirplaneAsync(int airplaneId)
        {
            return await _storage.GetAirplaneAsync(airplaneId);
        }

        public async Task<Airplane> SaveAirplaneAsync(Airplane airplane)
        {
            if (string.IsNullOrWhiteSpace(airplane.AirplaneName))
                throw new ArgumentException("Airplane name is required.", nameof(airplane));

            return await _storage.SaveAirplaneAsync(airplane);
        }

        public async Task DeleteAirplaneAsync(int airplaneId)
        {
            await _storage.DeleteAirplaneAsync(airplaneId);
        }

        public async Task<List<Checklist>> GetChecklistsAsync(int? airplaneId = null)
        {
            return await _storage.GetChecklistsAsync(airplaneId);
        }

        public async Task<Checklist?> GetChecklistAsync(int checklistId)
        {
            return await _storage.GetChecklistAsync(checklistId);
        }

        public async Task<Checklist> SaveChecklistAsync(Checklist checklist)
        {
            if (string.IsNullOrWhiteSpace(checklist.ChecklistName))
                throw new ArgumentException("Checklist name is required.", nameof(checklist));

            _autoMatcher?.ApplyAutomaticMatches(checklist);

            // Ensure ordering is sequential
            for (int i = 0; i < checklist.Sections.Count; i++)
            {
                checklist.Sections[i].SectionOrder = i + 1;
                for (int j = 0; j < checklist.Sections[i].ChecklistItems.Count; j++)
                {
                    checklist.Sections[i].ChecklistItems[j].ItemOrder = j + 1;
                }
            }

            return await _storage.SaveChecklistAsync(checklist);
        }

        public async Task DeleteChecklistAsync(int checklistId)
        {
            await _storage.DeleteChecklistAsync(checklistId);
        }
    }
}
