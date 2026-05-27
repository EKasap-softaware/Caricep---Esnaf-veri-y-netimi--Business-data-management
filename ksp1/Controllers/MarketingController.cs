using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ksp1.Controllers
{
    [AllowAnonymous]
    public class MarketingController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
