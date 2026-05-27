using ksp1.Hubs;
using Microsoft.AspNetCore.SignalR;

namespace ksp1.Services
{
    public interface IRealtimeEventService
    {
        Task PublishDataChangedAsync(int ownerAdminId, string entityName, string actionType, int? entityId = null);
    }

    public class RealtimeEventService : IRealtimeEventService
    {
        private readonly IHubContext<AppEventHub> _hubContext;
        private readonly IRabbitMqPublisher _rabbitMqPublisher;

        public RealtimeEventService(IHubContext<AppEventHub> hubContext, IRabbitMqPublisher rabbitMqPublisher)
        {
            _hubContext = hubContext;
            _rabbitMqPublisher = rabbitMqPublisher;
        }

        public async Task PublishDataChangedAsync(int ownerAdminId, string entityName, string actionType, int? entityId = null)
        {
            var payload = new
            {
                OwnerAdminId = ownerAdminId,
                EntityName = entityName,
                ActionType = actionType,
                EntityId = entityId,
                CreatedAt = DateTimeOffset.UtcNow
            };

            await _hubContext.Clients.User(ownerAdminId.ToString()).SendAsync("DataChanged", payload);
            await _rabbitMqPublisher.PublishAsync("DataChanged", payload);
        }
    }
}
