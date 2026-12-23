namespace ksp1.Services
{
    public interface IRealtimeEventService
    {
        Task PublishDataChangedAsync(int ownerAdminId, string entityName, string actionType, int? entityId = null);
    }
}
