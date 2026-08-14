using ABCRetail.OrderSystem.Models;

namespace ABCRetail.OrderSystem.Interfaces
{
    public interface ISeasonalEventService
    {
        Task AddEventAsync(SeasonalEvent evt);
        Task<List<SeasonalEvent>> GetAllEventsAsync();
        Task<List<SeasonalEvent>> GetActiveEventsAsync();
        Task<SeasonalEvent?> GetEventAsync(string rowKey);
        Task UpdateEventAsync(SeasonalEvent evt);
        Task DeleteEventAsync(string rowKey);
        Task ToggleActiveAsync(string rowKey, bool isActive);
    }
}