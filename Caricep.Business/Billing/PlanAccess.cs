using System.Globalization;
using System.Security.Claims;
using ksp1.Models;
using ksp1.Security;
using Microsoft.EntityFrameworkCore;

namespace ksp1.Services.Billing
{
    public enum PlanSource
    {
        Free,
        Approved,
        Admin
    }

    public sealed class EffectivePlan
    {
        public required PlanDefinition Plan { get; init; }
        public PlanSource Source { get; init; }
        public bool IsAdmin { get; init; }
        public bool IsLegacy { get; init; }
        public DateTime? Since { get; init; }

        public int? MaxCari => IsAdmin || IsLegacy ? null : Plan.MaxCari;

        public int? AuditDays => IsAdmin ? null : Plan.AuditDays;

        public bool Has(string feature) => IsAdmin || Plan.Has(feature);

        public string SourceLabel => Source switch
        {
            PlanSource.Admin => "Yönetici hesabı, her şey açık",
            PlanSource.Approved => "Onaylı paket",
            _ => "Ücretsiz paket"
        };
    }

    public sealed class PlanUsage
    {
        public required EffectivePlan Effective { get; init; }
        public int CariCount { get; init; }

        public int? CariLimit => Effective.MaxCari;

        public int Percent => CariLimit is int limit && limit > 0 ? Math.Min(100, (int)Math.Round(CariCount * 100m / limit)) : 0;

        public bool NearLimit => CariLimit != null && Percent >= 80;

        public bool AtLimit => CariLimit is int limit && CariCount >= limit;
    }

    public sealed record PlanDecision(bool Allowed, string Message, string UpgradeUrl)
    {
        public static PlanDecision Allow { get; } = new(true, "", "");
    }

    public static class PlanLinks
    {
        public const string Upgrade = "/abonelik";
        public const string Compare = "/abonelik#karsilastir";
    }

    public interface IPlanResolver
    {
        Task<EffectivePlan> ResolveAsync(ClaimsPrincipal user, CancellationToken cancellationToken = default);
    }

    public interface IPlanGuard
    {
        Task<PlanUsage> UsageAsync(ClaimsPrincipal user, CancellationToken cancellationToken = default);
        Task<PlanDecision> CanAddCariAsync(ClaimsPrincipal user, CancellationToken cancellationToken = default);
        Task<PlanDecision> CanUseAsync(ClaimsPrincipal user, string feature, CancellationToken cancellationToken = default);
    }

    public sealed class PlanResolver : IPlanResolver
    {
        private readonly Context _context;
        private readonly IPlanCatalog _catalog;
        private readonly Dictionary<string, EffectivePlan> _cache = new(StringComparer.Ordinal);

        public PlanResolver(Context context, IPlanCatalog catalog)
        {
            _context = context;
            _catalog = catalog;
        }

        public async Task<EffectivePlan> ResolveAsync(ClaimsPrincipal user, CancellationToken cancellationToken = default)
        {
            var key = (user.FindFirstValue("AccountTable") ?? "") + ":" + (user.FindFirstValue(ClaimTypes.NameIdentifier) ?? "");
            if (_cache.TryGetValue(key, out var cached))
            {
                return cached;
            }

            var resolved = await ResolveCoreAsync(user, cancellationToken);
            _cache[key] = resolved;
            return resolved;
        }

        private async Task<EffectivePlan> ResolveCoreAsync(ClaimsPrincipal user, CancellationToken cancellationToken)
        {
            if (user.Identity?.IsAuthenticated != true)
            {
                return new EffectivePlan { Plan = _catalog.Free };
            }

            if (user.IsInRole(AppRoles.Admin))
            {
                return new EffectivePlan { Plan = _catalog.Top, Source = PlanSource.Admin, IsAdmin = true };
            }

            // Abonelik pasif: herkes sınırsız ücretsiz pakette.
            if (!BillingSwitch.Enabled)
            {
                return new EffectivePlan { Plan = _catalog.FreeForAll, Source = PlanSource.Free };
            }

            var isUserAccount = string.Equals(user.FindFirstValue("AccountTable"), "Users", StringComparison.OrdinalIgnoreCase);
            if (!isUserAccount || !int.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
            {
                return new EffectivePlan { Plan = _catalog.Free, IsLegacy = true };
            }

            var legacy = await _context.Users.AsNoTracking()
                .Where(x => x.Id == userId)
                .Select(x => (bool?)x.LegacyPlanAccess)
                .FirstOrDefaultAsync(cancellationToken) ?? false;

            var approved = await _context.AbonelikTalepleri.AsNoTracking()
                .Where(x => x.UserId == userId && x.Status == SubscriptionStatuses.Onaylandi && x.PlanCode != Assistant.AsistanAbonelik.PaketKodu)
                .OrderByDescending(x => x.CreatedAt)
                .ThenByDescending(x => x.Id)
                .Select(x => new { x.PlanCode, x.CreatedAt })
                .FirstOrDefaultAsync(cancellationToken);

            var plan = _catalog.Find(approved?.PlanCode) ?? _catalog.Free;
            return new EffectivePlan
            {
                Plan = plan,
                Source = plan.Rank > 0 ? PlanSource.Approved : PlanSource.Free,
                IsLegacy = legacy,
                Since = plan.Rank > 0 ? approved?.CreatedAt : null
            };
        }
    }

    public sealed class PlanGuard : IPlanGuard
    {
        private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

        private readonly Context _context;
        private readonly IPlanCatalog _catalog;
        private readonly IPlanResolver _resolver;

        public PlanGuard(Context context, IPlanCatalog catalog, IPlanResolver resolver)
        {
            _context = context;
            _catalog = catalog;
            _resolver = resolver;
        }

        public async Task<PlanUsage> UsageAsync(ClaimsPrincipal user, CancellationToken cancellationToken = default)
        {
            var effective = await _resolver.ResolveAsync(user, cancellationToken);
            var ownerId = OwnerId(user);
            var count = ownerId == 0
                ? 0
                : await _context.Cariler.CountAsync(x => x.OwnerAdminId == ownerId, cancellationToken);
            return new PlanUsage { Effective = effective, CariCount = count };
        }

        public async Task<PlanDecision> CanAddCariAsync(ClaimsPrincipal user, CancellationToken cancellationToken = default)
        {
            var effective = await _resolver.ResolveAsync(user, cancellationToken);
            if (effective.MaxCari is not int limit)
            {
                return PlanDecision.Allow;
            }

            var usage = await UsageAsync(user, cancellationToken);
            if (usage.CariCount < limit)
            {
                return PlanDecision.Allow;
            }

            var next = _catalog.CheapestAbove(usage.CariCount);
            var nextText = next == null ? "" : $" Daha fazla hesap için {next.Name} paketine geçebilirsin.";
            return new PlanDecision(
                false,
                $"{effective.Plan.Name} paketinde en fazla {limit.ToString("N0", Turkish)} cari açılabilir, şu an {usage.CariCount.ToString("N0", Turkish)} carin var.{nextText} Mevcut kayıtların silinmez.",
                PlanLinks.Compare);
        }

        public async Task<PlanDecision> CanUseAsync(ClaimsPrincipal user, string feature, CancellationToken cancellationToken = default)
        {
            var effective = await _resolver.ResolveAsync(user, cancellationToken);
            if (effective.Has(feature))
            {
                return PlanDecision.Allow;
            }

            var label = _catalog.FeatureInfo.FirstOrDefault(x => x.Key == feature)?.Label ?? "Bu özellik";
            var needed = _catalog.CheapestWith(feature);
            var neededText = needed == null ? "" : $" {needed.Name} ve üstü paketlerde açık.";
            return new PlanDecision(
                false,
                $"{label} {effective.Plan.Name} paketinde yok.{neededText} Paketler sayfasından yükseltebilirsin.",
                PlanLinks.Compare);
        }

        private static int OwnerId(ClaimsPrincipal user)
        {
            return int.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;
        }
    }
}
