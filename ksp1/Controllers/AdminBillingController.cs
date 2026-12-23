using System.Globalization;
using System.Security.Claims;
using ksp1.Models;
using ksp1.Security;
using ksp1.Services.Billing;
using ksp1.Services.Trades;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ksp1.Controllers
{
    [Authorize(Roles = AppRoles.Admin)]
    [AutoValidateAntiforgeryToken]
    public class AdminBillingController : Controller
    {
        // Abonelik pasifken bu sayfalar kapalı, eski linkler yönlendirilir.
        public override void OnActionExecuting(Microsoft.AspNetCore.Mvc.Filters.ActionExecutingContext context)
        {
            if (!BillingSwitch.Enabled)
            {
                context.Result = Redirect("/Users/Index");
                return;
            }

            base.OnActionExecuting(context);
        }

        private const string BasePath = "/yonetim/abonelikler";
        private static readonly CultureInfo Turkish = new("tr-TR");

        private readonly Context _context;
        private readonly IPaymentGateway _gateway;
        private readonly ITradeCatalog _trades;
        private readonly IPlanCatalog _catalog;

        public AdminBillingController(Context context, IPaymentGateway gateway, ITradeCatalog trades, IPlanCatalog catalog)
        {
            _context = context;
            _gateway = gateway;
            _trades = trades;
            _catalog = catalog;
        }

        [HttpGet(BasePath)]
        public async Task<IActionResult> Index(string? durum, string? paket, string? q, int? kullanici, string? plan)
        {
            var requests = await _context.AbonelikTalepleri
                .AsNoTracking()
                .Where(x => x.PlanCode != ksp1.Services.Assistant.AsistanAbonelik.PaketKodu)
                .OrderByDescending(x => x.CreatedAt)
                .ThenByDescending(x => x.Id)
                .ToListAsync();

            var users = await _context.Users
                .AsNoTracking()
                .OrderBy(x => x.BusinessName ?? x.Username)
                .Select(x => new AdminBillingUser
                {
                    Id = x.Id,
                    Username = x.Username,
                    FullName = x.FullName,
                    Email = x.Email,
                    BusinessName = x.BusinessName,
                    TradeCode = x.TradeCode,
                    EmailConfirmed = x.EmailConfirmed,
                    IsActive = x.IsActive,
                    LegacyPlanAccess = x.LegacyPlanAccess
                })
                .ToListAsync();

            var approvedByUser = requests
                .Where(r => string.Equals(r.Status, SubscriptionStatuses.Onaylandi, StringComparison.OrdinalIgnoreCase))
                .GroupBy(r => r.UserId)
                .ToDictionary(g => g.Key, g => g.First().PlanCode);

            foreach (var user in users)
            {
                user.Trade = _trades.Find(user.TradeCode);
                user.CurrentPlan = _catalog.Find(approvedByUser.GetValueOrDefault(user.Id)) ?? _catalog.Free;
            }

            var userMap = users.ToDictionary(x => x.Id);
            var rows = requests
                .Select(x => new AdminBillingRow
                {
                    Request = x,
                    User = userMap.TryGetValue(x.UserId, out var user) ? user : null
                })
                .ToList();

            var page = new AdminBillingPage
            {
                Plans = _gateway.Plans,
                Catalog = _catalog.All,
                IsLive = _gateway.IsLive,
                ProviderName = _gateway.ProviderName,
                Users = users,
                Status = durum,
                Plan = paket,
                Query = q?.Trim(),
                PreselectUserId = kullanici,
                PreselectPlanCode = plan,
                Total = requests.Count,
                StatusCounts = SubscriptionStatuses.All.ToDictionary(
                    s => s,
                    s => requests.Count(r => string.Equals(r.Status, s, StringComparison.OrdinalIgnoreCase)),
                    StringComparer.OrdinalIgnoreCase),
                PlanSummaries = _gateway.Plans
                    .Select(p => new AdminPlanSummary
                    {
                        Plan = p,
                        Total = requests.Count(r => string.Equals(r.PlanCode, p.Code, StringComparison.OrdinalIgnoreCase)),
                        Approved = requests.Count(r => string.Equals(r.PlanCode, p.Code, StringComparison.OrdinalIgnoreCase)
                            && string.Equals(r.Status, SubscriptionStatuses.Onaylandi, StringComparison.OrdinalIgnoreCase)),
                        Pending = requests.Count(r => string.Equals(r.PlanCode, p.Code, StringComparison.OrdinalIgnoreCase)
                            && SubscriptionStatuses.IsPending(r.Status))
                    })
                    .ToList(),
                ApprovedMonthlyAmount = requests
                    .Where(r => string.Equals(r.Status, SubscriptionStatuses.Onaylandi, StringComparison.OrdinalIgnoreCase))
                    .Sum(r => r.Amount)
            };

            IEnumerable<AdminBillingRow> filtered = rows;
            if (string.Equals(durum, "bekleyen", StringComparison.OrdinalIgnoreCase))
            {
                filtered = filtered.Where(x => SubscriptionStatuses.IsPending(x.Request.Status));
            }
            else if (!string.IsNullOrWhiteSpace(durum))
            {
                filtered = filtered.Where(x => string.Equals(x.Request.Status, durum, StringComparison.OrdinalIgnoreCase));
            }

            if (!string.IsNullOrWhiteSpace(paket))
            {
                filtered = filtered.Where(x => string.Equals(x.Request.PlanCode, paket, StringComparison.OrdinalIgnoreCase));
            }

            if (!string.IsNullOrWhiteSpace(page.Query))
            {
                var term = page.Query;
                filtered = filtered.Where(x =>
                    Matches(x.User?.Username, term)
                    || Matches(x.User?.FullName, term)
                    || Matches(x.User?.Email, term)
                    || Matches(x.User?.BusinessName, term)
                    || Matches(x.Request.PlanName, term)
                    || Matches(x.Request.Note, term));
            }

            page.Rows = filtered.ToList();
            return View(page);
        }

        [HttpPost(BasePath + "/{id:int}/onayla")]
        public Task<IActionResult> Approve(int id, string? back)
        {
            return ChangeStatusAsync(id, SubscriptionStatuses.Onaylandi, back);
        }

        [HttpPost(BasePath + "/{id:int}/reddet")]
        public Task<IActionResult> Reject(int id, string? back)
        {
            return ChangeStatusAsync(id, SubscriptionStatuses.Reddedildi, back);
        }

        [HttpPost(BasePath + "/{id:int}/iptal")]
        public Task<IActionResult> Cancel(int id, string? back)
        {
            return ChangeStatusAsync(id, SubscriptionStatuses.IptalEdildi, back);
        }

        [HttpPost(BasePath + "/tanimla")]
        public async Task<IActionResult> Grant(int userId, string? planCode, string? note, string? back)
        {
            var user = await _context.Users.FindAsync(userId);
            var plan = _gateway.Plans.FirstOrDefault(x => string.Equals(x.Code, planCode, StringComparison.OrdinalIgnoreCase));
            if (user == null || plan == null)
            {
                TempData["AdminBillingHata"] = "Esnaf ve paket seçmelisin.";
                return RedirectBack(back);
            }

            var noteText = "Yönetici tanımladı (" + (User.Identity?.Name ?? "admin") + ")";
            if (!string.IsNullOrWhiteSpace(note))
            {
                noteText += ": " + note.Trim();
            }

            var superseded = await SupersedeApprovedAsync(user.Id, null);
            var request = new AbonelikTalebi
            {
                UserId = user.Id,
                PlanCode = plan.Code,
                PlanName = plan.Name,
                Amount = plan.Amount,
                Status = SubscriptionStatuses.Onaylandi,
                Note = Truncate(noteText, 400),
                CreatedAt = DateTime.Now
            };
            _context.AbonelikTalepleri.Add(request);
            await _context.SaveChangesAsync();

            AddAuditLog("Grant", $"{user.Username} için {plan.Name} paketi tanımlandı. Önceki onaylı talep: {superseded}.", request.Id);
            await _context.SaveChangesAsync();

            var opened = PlanSummary(_catalog.Find(plan.Code));
            TempData["AdminBillingMesaj"] = superseded > 0
                ? $"{DisplayName(user)} için {plan.Name} paketi tanımlandı ({opened}). Önceki {superseded} onaylı paket iptal edildi. Kart çekilmedi."
                : $"{DisplayName(user)} için {plan.Name} paketi tanımlandı ({opened}). Kart çekilmedi.";
            return RedirectBack(back);
        }

        private async Task<IActionResult> ChangeStatusAsync(int id, string status, string? back)
        {
            var request = await _context.AbonelikTalepleri.FirstOrDefaultAsync(x => x.Id == id && x.PlanCode != ksp1.Services.Assistant.AsistanAbonelik.PaketKodu);
            if (request == null)
            {
                TempData["AdminBillingHata"] = "Talep bulunamadı.";
                return RedirectBack(back);
            }

            if (string.Equals(request.Status, status, StringComparison.OrdinalIgnoreCase))
            {
                TempData["AdminBillingMesaj"] = $"#{request.Id} zaten {SubscriptionStatuses.Label(status).ToLower(Turkish)}.";
                return RedirectBack(back);
            }

            if (status == SubscriptionStatuses.Reddedildi && !SubscriptionStatuses.IsPending(request.Status))
            {
                TempData["AdminBillingHata"] = "Yalnızca bekleyen talepler reddedilebilir. Onaylı paketi iptal edebilirsin.";
                return RedirectBack(back);
            }

            if (status == SubscriptionStatuses.IptalEdildi && SubscriptionStatuses.IsClosed(request.Status))
            {
                TempData["AdminBillingHata"] = "Bu talep zaten kapalı.";
                return RedirectBack(back);
            }

            var previous = request.Status;
            var superseded = 0;
            if (status == SubscriptionStatuses.Onaylandi)
            {
                superseded = await SupersedeApprovedAsync(request.UserId, request.Id);
            }

            request.Status = status;
            var actionType = status switch
            {
                SubscriptionStatuses.Onaylandi => "Approve",
                SubscriptionStatuses.Reddedildi => "Reject",
                _ => "Cancel"
            };
            AddAuditLog(actionType, $"#{request.Id} {request.PlanName}: {SubscriptionStatuses.Label(previous)} -> {SubscriptionStatuses.Label(status)}.", request.Id);
            await _context.SaveChangesAsync();

            var message = $"#{request.Id} {request.PlanName} talebi: {SubscriptionStatuses.Label(status)}.";
            if (superseded > 0)
            {
                message += $" Aynı esnafın önceki {superseded} onaylı paketi iptal edildi.";
            }
            if (status == SubscriptionStatuses.Onaylandi && request.Amount > 0 && !_gateway.IsLive)
            {
                message += " Kart çekilmedi; tahsilat banka anlaşması sonrası başlar.";
            }

            TempData["AdminBillingMesaj"] = message;
            return RedirectBack(back);
        }

        private async Task<int> SupersedeApprovedAsync(int userId, int? exceptId)
        {
            var approved = await _context.AbonelikTalepleri
                .Where(x => x.UserId == userId && x.Status == SubscriptionStatuses.Onaylandi && x.Id != (exceptId ?? 0) && x.PlanCode != ksp1.Services.Assistant.AsistanAbonelik.PaketKodu)
                .ToListAsync();

            foreach (var item in approved)
            {
                item.Status = SubscriptionStatuses.IptalEdildi;
            }

            return approved.Count;
        }

        private IActionResult RedirectBack(string? back)
        {
            if (!string.IsNullOrWhiteSpace(back)
                && Url.IsLocalUrl(back)
                && back.StartsWith(BasePath, StringComparison.OrdinalIgnoreCase))
            {
                return Redirect(back);
            }

            return Redirect(BasePath);
        }

        private void AddAuditLog(string actionType, string description, int? entityId)
        {
            var value = User.FindFirstValue(ClaimTypes.NameIdentifier);
            _context.AuditLogs.Add(new AuditLog
            {
                OwnerAdminId = int.TryParse(value, out var id) ? id : 0,
                EntityName = "Abonelik",
                ActionType = actionType,
                Description = Truncate(description, 500),
                EntityId = entityId,
                UserName = User.Identity?.Name,
                CreatedAt = DateTime.Now
            });
        }

        public static string PlanSummary(PlanDefinition? plan)
        {
            if (plan == null)
            {
                return "-";
            }

            var parts = new List<string>
            {
                plan.MaxCari == null ? "sınırsız cari" : plan.MaxCari.Value.ToString("N0", Turkish) + " cari",
                plan.AuditDays switch
                {
                    null => "tüm işlem geçmişi",
                    365 => "1 yıl işlem geçmişi",
                    _ => plan.AuditDays + " gün işlem geçmişi"
                }
            };
            if (plan.Has(PlanFeatures.ReportExport))
            {
                parts.Add("Excel");
            }
            if (plan.Has(PlanFeatures.Reminders))
            {
                parts.Add("WhatsApp hatırlatma");
            }
            if (plan.Has(PlanFeatures.PrioritySupport))
            {
                parts.Add("öncelikli destek");
            }

            return string.Join(", ", parts);
        }

        private static string DisplayName(User user)
        {
            return string.IsNullOrWhiteSpace(user.BusinessName) ? user.Username : user.BusinessName;
        }

        private static string Truncate(string value, int max)
        {
            return value.Length > max ? value[..max] : value;
        }

        private static bool Matches(string? value, string term)
        {
            return !string.IsNullOrEmpty(value)
                && Turkish.CompareInfo.IndexOf(value, term, CompareOptions.IgnoreCase) >= 0;
        }
    }

    public sealed class AdminBillingPage
    {
        public IReadOnlyList<PaymentPlan> Plans { get; set; } = Array.Empty<PaymentPlan>();
        public IReadOnlyList<PlanDefinition> Catalog { get; set; } = Array.Empty<PlanDefinition>();
        public bool IsLive { get; set; }
        public string ProviderName { get; set; } = "";
        public List<AdminBillingRow> Rows { get; set; } = new();
        public List<AdminBillingUser> Users { get; set; } = new();
        public string? Status { get; set; }
        public string? Plan { get; set; }
        public string? Query { get; set; }
        public int? PreselectUserId { get; set; }
        public string? PreselectPlanCode { get; set; }
        public int Total { get; set; }
        public Dictionary<string, int> StatusCounts { get; set; } = new(StringComparer.OrdinalIgnoreCase);
        public List<AdminPlanSummary> PlanSummaries { get; set; } = new();
        public decimal ApprovedMonthlyAmount { get; set; }

        public int PendingCount => StatusCounts.Where(x => SubscriptionStatuses.IsPending(x.Key)).Sum(x => x.Value);
    }

    public sealed class AdminPlanSummary
    {
        public required PaymentPlan Plan { get; init; }
        public int Total { get; init; }
        public int Approved { get; init; }
        public int Pending { get; init; }
    }

    public sealed class AdminBillingRow
    {
        public required AbonelikTalebi Request { get; init; }
        public AdminBillingUser? User { get; init; }
    }

    public sealed class AdminBillingUser
    {
        public int Id { get; set; }
        public string Username { get; set; } = "";
        public string FullName { get; set; } = "";
        public string Email { get; set; } = "";
        public string? BusinessName { get; set; }
        public string? TradeCode { get; set; }
        public ITradeProfile? Trade { get; set; }
        public bool EmailConfirmed { get; set; }
        public bool IsActive { get; set; }
        public bool LegacyPlanAccess { get; set; }
        public PlanDefinition? CurrentPlan { get; set; }

        public string DisplayName => string.IsNullOrWhiteSpace(BusinessName) ? Username : BusinessName!;
    }
}
