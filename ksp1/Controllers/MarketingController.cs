using ksp1.Services.Billing;
using ksp1.Services.Trades;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ksp1.Controllers
{
    [AllowAnonymous]
    public class MarketingController : Controller
    {
        private readonly ITradeCatalog _trades;
        private readonly IPaymentGateway _gateway;

        public MarketingController(ITradeCatalog trades, IPaymentGateway gateway)
        {
            _trades = trades;
            _gateway = gateway;
        }

        public IActionResult Index()
        {
            ViewBag.Trades = _trades.All;
            ViewBag.Plans = _gateway.Plans;
            return View();
        }

        [HttpGet("/esnaf/{code}")]
        public IActionResult Trade(string? code)
        {
            // Esnaf bölüm sayfaları kaldırıldı; eski /esnaf/... linkleri ana sayfaya gider.
            var profile = _trades.Find(code);
            var showcase = TradeShowcases.Find(profile?.Code);
            if (profile == null || showcase == null)
            {
                return RedirectPermanent("/#bolumler");
            }

            if (!string.Equals(code, profile.Code, StringComparison.Ordinal))
            {
                return RedirectPermanent("/esnaf/" + profile.Code);
            }

            if (User.Identity?.IsAuthenticated != true)
            {
                TradeSelection.Remember(HttpContext, profile.Code);
            }

            return View(new TradeLandingModel(profile, showcase, _trades.All));
        }
    }
}
