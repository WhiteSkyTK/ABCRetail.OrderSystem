using Azure.Data.Tables;
using ABCRetail.OrderSystem.Interfaces;
using ABCRetail.OrderSystem.Models;

namespace ABCRetail.OrderSystem.Services
{
    public class SeasonalEventService : ISeasonalEventService
    {
        private readonly TableClient _tableClient;

        public SeasonalEventService(string connectionString)
        {
            var svc = new TableServiceClient(connectionString);
            _tableClient = svc.GetTableClient("SeasonalEvents");
            _tableClient.CreateIfNotExists();
        }

        public async Task AddEventAsync(SeasonalEvent evt)
        {
            evt.RowKey = Guid.NewGuid().ToString();
            evt.PartitionKey = "SeasonalEvent";
            await _tableClient.AddEntityAsync(evt);
        }

        public async Task<List<SeasonalEvent>> GetAllEventsAsync()
        {
            var list = new List<SeasonalEvent>();
            await foreach (var e in _tableClient.QueryAsync<SeasonalEvent>())
                list.Add(e);
            return list.OrderByDescending(e => e.StartDate).ToList();
        }

        public async Task<List<SeasonalEvent>> GetActiveEventsAsync()
        {
            var all = await GetAllEventsAsync();
            return all.Where(e => e.IsCurrentlyRunning).ToList();
        }

        public async Task<SeasonalEvent?> GetEventAsync(string rowKey)
        {
            try
            {
                var r = await _tableClient.GetEntityAsync<SeasonalEvent>("SeasonalEvent", rowKey);
                return r.Value;
            }
            catch { return null; }
        }

        public async Task UpdateEventAsync(SeasonalEvent evt)
            => await _tableClient.UpdateEntityAsync(evt, Azure.ETag.All, TableUpdateMode.Replace);

        public async Task DeleteEventAsync(string rowKey)
            => await _tableClient.DeleteEntityAsync("SeasonalEvent", rowKey);

        public async Task ToggleActiveAsync(string rowKey, bool isActive)
        {
            var evt = await GetEventAsync(rowKey);
            if (evt == null) return;
            evt.IsActive = isActive;
            await UpdateEventAsync(evt);
        }
    }
}