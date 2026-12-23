using ksp1.Services.Billing;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ksp1.Controllers
{
    [AllowAnonymous]
    public class MarketingController : Controller
    {
        private readonly IPaymentGateway _gateway;

        public MarketingController(IPaymentGateway gateway)
        {
            _gateway = gateway;
        }

        public IActionResult Index()
        {
            ViewBag.Plans = _gateway.Plans;
            return View();
        }

        [HttpGet("/esnaf/{code}")]
        public IActionResult Trade()
        {
            // Eski esnaf sayfalarının linkleri (Google, paylaşımlar) kırılmasın.
            return RedirectPermanent("/");
        }
    }
}
