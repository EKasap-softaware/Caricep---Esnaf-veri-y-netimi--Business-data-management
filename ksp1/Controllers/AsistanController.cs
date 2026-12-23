using System.Security.Claims;
using ksp1.Models;
using ksp1.Security;
using ksp1.Services.Assistant;
using ksp1.Services.Trades;
using ksp1.Ui;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace ksp1.Controllers
{
    [Authorize]
    [AutoValidateAntiforgeryToken]
    public class AsistanController : Controller
    {
        private readonly AsistanService _asistan;
        private readonly AsistanAbonelik _abonelik;
        private readonly Context _context;
        private readonly IActiveTradeResolver _activeTrade;
        private readonly IConfiguration _configuration;

        public AsistanController(AsistanService asistan, AsistanAbonelik abonelik, Context context, IActiveTradeResolver activeTrade, IConfiguration configuration)
        {
            _asistan = asistan;
            _abonelik = abonelik;
            _context = context;
            _activeTrade = activeTrade;
            _configuration = configuration;
        }

        [HttpGet("/asistan")]
        public async Task<IActionResult> Index(CancellationToken cancellationToken)
        {
            var hazir = AsistanService.Hazir(_configuration);
            var hak = await _abonelik.HakAsync(User, cancellationToken);
            if (!hazir || hak.Acik)
            {
                ViewBag.Bitis = hak.Bitis;
                return View(hazir);
            }

            return View("Paket", new AsistanPaketPage(_abonelik.AylikTutar, hak.TalepBekliyor, _abonelik.OdemeBilgisi));
        }

        [HttpPost("/asistan/iste")]
        public async Task<IActionResult> Iste(CancellationToken cancellationToken)
        {
            if (AsistanService.Hazir(_configuration) && AsistanAbonelik.UyeId(User) is int userId)
            {
                await _abonelik.TalepEtAsync(userId, cancellationToken);
            }

            return Redirect("/asistan");
        }

        [Authorize(Roles = AppRoles.Admin)]
        [HttpGet("/yonetim/asistan")]
        public async Task<IActionResult> Yonetim(CancellationToken cancellationToken)
        {
            var rows = await _context.AbonelikTalepleri.AsNoTracking()
                .Where(x => x.PlanCode == AsistanAbonelik.PaketKodu)
                .Join(_context.Users, x => x.UserId, u => u.Id, (x, u) => new { Talep = x, u.BusinessName, u.FullName, u.Email, u.Phone })
                .OrderByDescending(x => x.Talep.Status == ksp1.Services.Billing.SubscriptionStatuses.BankaAnlasmasiBekleniyor)
                .ThenByDescending(x => x.Talep.CreatedAt)
                .Take(300)
                .ToListAsync(cancellationToken);
            return View(rows.Select(x => new AsistanYonetimSatiri(x.Talep, string.IsNullOrWhiteSpace(x.BusinessName) ? x.FullName : x.BusinessName, x.Email, x.Phone)).ToList());
        }

        [Authorize(Roles = AppRoles.Admin)]
        [HttpPost("/yonetim/asistan/{id:int}/onayla")]
        public Task<IActionResult> Onayla(int id, CancellationToken cancellationToken) => DegistirAsync(id, "Approve", _abonelik.OnaylaAsync, cancellationToken);

        [Authorize(Roles = AppRoles.Admin)]
        [HttpPost("/yonetim/asistan/{id:int}/kapat")]
        public Task<IActionResult> Kapat(int id, CancellationToken cancellationToken) => DegistirAsync(id, "Cancel", _abonelik.KapatAsync, cancellationToken);

        private async Task<IActionResult> DegistirAsync(int id, string action, Func<int, CancellationToken, Task<bool>> change, CancellationToken cancellationToken)
        {
            if (await change(id, cancellationToken))
            {
                _context.AuditLogs.Add(new AuditLog
                {
                    OwnerAdminId = int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var adminId) ? adminId : 0,
                    EntityName = "Asistan",
                    ActionType = action,
                    Description = $"#{id} asistan paketi {(action == "Approve" ? "açıldı" : "kapatıldı")}.",
                    EntityId = id,
                    UserName = User.Identity?.Name,
                    CreatedAt = DateTime.Now
                });
                await _context.SaveChangesAsync(cancellationToken);
            }

            return Redirect("/yonetim/asistan");
        }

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

            if (!(await _abonelik.HakAsync(User, cancellationToken)).Acik)
            {
                return Json(new AsistanCevap("Asistan paketin kapalı ya da süresi doldu.", Link: "/asistan"));
            }

            var groups = TradeUi.Groups((await _activeTrade.ResolveAsync(User, HttpContext))?.Profile);
            return Json(await _asistan.SorAsync(ownerId, groups, mesaj, cancellationToken));
        }
    }

    public sealed record AsistanPaketPage(decimal Tutar, bool TalepBekliyor, string? OdemeBilgisi);

    public sealed record AsistanYonetimSatiri(AbonelikTalebi Talep, string Ad, string Eposta, string? Telefon);
}
