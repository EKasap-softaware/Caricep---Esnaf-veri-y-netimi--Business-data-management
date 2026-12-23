using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace ksp1.Hubs
{
    [Authorize]
    public class AppEventHub : Hub
    {
    }
}
