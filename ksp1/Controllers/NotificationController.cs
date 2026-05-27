using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using ksp1.Hubs;

namespace ksp1.Controllers
{
    [Route("/api/notification")]
    [ApiController]
    public class NotificationController : ControllerBase
    {
        private readonly IHubContext<NotificationHub> _hubContext;

        public NotificationController(IHubContext<NotificationHub> hubContext)
        {
            _hubContext = hubContext;
        }

        // Admin tüm kullanıcılara bildirim göndersin
        [HttpPost("send")]
        public async Task<IActionResult> Send([FromForm] string message)
        {
            await _hubContext.Clients.All.SendAsync("ReceiveNotification", message);
            return Ok(new { success = true });
        }
    }
}
