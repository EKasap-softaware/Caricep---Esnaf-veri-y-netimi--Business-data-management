using System.Security.Claims;
using ksp1.Services.Assistant;
using ksp1.Services.Trades;
using ksp1.Ui;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ksp1.Controllers
{
    [Authorize]
    [AutoValidateAntiforgeryToken]
    public class AsistanController : Controller
    {
        private readonly AsistanService _asistan;
        private readonly IActiveTradeResolver _activeTrade;
        private readonly IConfiguration _configuration;

        public AsistanController(AsistanService asistan, IActiveTradeResolver activeTrade, IConfiguration configuration)
        {
            _asistan = asistan;
            _activeTrade = activeTrade;
            _configuration = configuration;
        }

        [HttpGet("/asistan")]
        public IActionResult Index() => View(AsistanService.Hazir(_configuration));

        [HttpPost("/asistan/sor")]
        [EnableRateLimiting("asistan")]
        public async Task<IActionResult> Sor(string? mesaj, CancellationToken cancellationToken)
        {
            mesaj = mesaj?.Trim();
            if (string.IsNullOrWhiteSpace(mesaj) || mesaj.Length > AsistanService.EnUzunMesaj)
            {
                return Json(new AsistanCevap($"Mesajın 1 ile {AsistanService.EnUzunMesaj} harf arasında olmalı."));
            }

            if (!AsistanService.Hazir(_configuration) || !int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var ownerId))
            {
                return Json(new AsistanCevap("Asistan henüz açılmadı."));
            }

            var groups = TradeUi.Groups((await _activeTrade.ResolveAsync(User, HttpContext))?.Profile);
            return Json(await _asistan.SorAsync(ownerId, groups, mesaj, cancellationToken));
        }
    }
}
