using Microsoft.AspNetCore.SignalR;
using System.Threading.Tasks;

namespace ksp1.Hubs
{
    public class NotificationHub : Hub
    {
        // Sunucudan tüm kullanıcılara bildirim gönderme
        public async Task SendNotification(string message)
        {
            await Clients.All.SendAsync("ReceiveNotification", message);
        }
    }
}
