using Microsoft.AspNetCore.Mvc;

namespace ksp1.Controllers
{
    public class AdminController : Controller
    {
        // Bildirim gönderme ekranı
        [HttpGet]
        public IActionResult SendNotification()
        {
            return View();
        }
    }
}
