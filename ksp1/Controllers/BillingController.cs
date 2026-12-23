using System.Security.Claims;
using ksp1.Services.Billing;
using ksp1.Services.Trades;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ksp1.Controllers
{
    [AllowAnonymous]
    public class BillingController : Controller
    {
        // Abonelik pasifken bu sayfalar kapalı, eski linkler yönlendirilir.
        public override void OnActionExecuting(Microsoft.AspNetCore.Mvc.Filters.ActionExecutingContext context)
        {
            if (!BillingSwitch.Enabled)
            {
                context.Result = Redirect(User.Identity?.IsAuthenticated == true ? "/Home/Index" : "/");
                return;
            }

            base.OnActionExecuting(context);
        }

        private readonly ksp1.Models.Context _context;
        private readonly IPaymentGateway _gateway;
        private readonly IPlanCatalog _catalog;
        private readonly IPlanGuard _planGuard;
        private readonly ITradeCatalog _trades;
        private readonly IActiveTradeResolver _activeTrade;

        public BillingController(
            ksp1.Models.Context context,
            IPaymentGateway gateway,
            IPlanCatalog catalog,
            IPlanGuard planGuard,
            ITradeCatalog trades,
            IActiveTradeResolver activeTrade)
        {
            _context = context;
            _gateway = gateway;
            _catalog = catalog;
            _planGuard = planGuard;
            _trades = trades;
            _activeTrade = activeTrade;
        }

        [HttpGet("/abonelik")]
        public async Task<IActionResult> Index()
        {
            var isLoggedIn = User.Identity?.IsAuthenticated == true;
            var trade = isLoggedIn
                ? (await _activeTrade.ResolveAsync(User, HttpContext))?.Profile
                : _trades.Find(TradeSelection.Read(HttpContext));
            var page = new BillingPage
            {
                Plans = _catalog.All,
                Features = _catalog.FeatureInfo,
                IsLive = _gateway.IsLive,
                ProviderName = _gateway.ProviderName,
                Requests = await LoadRequestsAsync(),
                Usage = isLoggedIn ? await _planGuard.UsageAsync(User) : null,
                Trade = trade,
                Trades = _trades.All
            };
            ViewData["Trade"] = trade;
            return View(page);
        }

        [HttpPost("/abonelik")]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(string planCode, string? note)
        {
            if (User.IsInRole(ksp1.Security.AppRoles.Admin)
                || string.Equals(User.FindFirstValue("AccountTable"), "Admins", StringComparison.OrdinalIgnoreCase))
            {
                var plan = _gateway.Plans.FirstOrDefault(x => string.Equals(x.Code, planCode, StringComparison.OrdinalIgnoreCase));
                TempData["AdminBillingMesaj"] = plan == null
                    ? "Yönetici olarak paketleri buradan yönetirsin. Bir esnafa paket vermek için aşağıdaki formu kullan."
                    : $"{plan.Name} paketini bir esnafa tanımlamak için aşağıdaki formdan esnafı seç.";
                return Redirect(plan == null ? "/yonetim/abonelikler" : "/yonetim/abonelikler?plan=" + Uri.EscapeDataString(plan.Code) + "#tanimla");
            }

            if (!string.Equals(User.FindFirstValue("AccountTable"), "Users", StringComparison.OrdinalIgnoreCase))
            {
                TempData["OdemeMesaj"] = "Abonelik talebi esnaf hesabıyla alınır.";
                return Redirect("/abonelik");
            }

            var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(userIdValue, out var userId))
            {
                return Redirect("/giris?returnUrl=/abonelik");
            }

            var result = await _gateway.CreateIntentAsync(userId, planCode, note);
            TempData["OdemeMesaj"] = result.Message;
            return Redirect("/abonelik");
        }

        private async Task<List<ksp1.Models.AbonelikTalebi>> LoadRequestsAsync()
        {
            if (User.Identity?.IsAuthenticated != true)
            {
                return new List<ksp1.Models.AbonelikTalebi>();
            }

            if (!string.Equals(User.FindFirstValue("AccountTable"), "Users", StringComparison.OrdinalIgnoreCase))
            {
                return new List<ksp1.Models.AbonelikTalebi>();
            }

            var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(userIdValue, out var userId))
            {
                return new List<ksp1.Models.AbonelikTalebi>();
            }

            return await _context.AbonelikTalepleri
                .Where(x => x.UserId == userId)
                .OrderByDescending(x => x.CreatedAt)
                .Take(5)
                .AsNoTracking()
                .ToListAsync();
        }
    }

    public sealed class BillingPage
    {
        public IReadOnlyList<PlanDefinition> Plans { get; init; } = Array.Empty<PlanDefinition>();
        public IReadOnlyList<PlanFeatureInfo> Features { get; init; } = Array.Empty<PlanFeatureInfo>();
        public bool IsLive { get; init; }
        public string ProviderName { get; init; } = "";
        public List<ksp1.Models.AbonelikTalebi> Requests { get; init; } = new();
        public PlanUsage? Usage { get; init; }
        public ITradeProfile? Trade { get; init; }
        public IReadOnlyList<ITradeProfile> Trades { get; init; } = Array.Empty<ITradeProfile>();
    }
}
