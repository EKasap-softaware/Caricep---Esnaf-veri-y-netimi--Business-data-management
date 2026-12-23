using System.Security.Claims;
using ksp1.Models;
using ksp1.Security;
using ksp1.Services.Billing;
using Microsoft.EntityFrameworkCore;

namespace ksp1.Services.Assistant
{
    public sealed record AsistanHakki(bool Acik, DateTime? Bitis, bool TalepBekliyor);

    /// <summary>
    /// Ücretli asistan paketi. Kullanıcı ister, yönetici parayı alınca onaylar, 30 gün açılır ve
    /// kendiliğinden kapanır. Karttan otomatik çekim yoktur. Cari takip herkese ücretsiz kalır.
    /// </summary>
    public sealed class AsistanAbonelik
    {
        public const string PaketKodu = "asistan";
        public const int GunSayisi = 30;

        private readonly Context _context;
        private readonly IConfiguration _configuration;

        public AsistanAbonelik(Context context, IConfiguration configuration)
        {
            _context = context;
            _configuration = configuration;
        }

        public decimal AylikTutar => _configuration.GetValue<decimal?>("Asistan:AylikTutar") ?? 1545m;

        public string? OdemeBilgisi => _configuration["Asistan:OdemeBilgisi"];

        /// <summary>Kaydın CreatedAt alanı onaylanınca paketin başladığı ana çekilir.</summary>
        public static DateTime Bitis(AbonelikTalebi talep) => talep.CreatedAt.AddDays(GunSayisi);

        public static int? UyeId(ClaimsPrincipal user) =>
            string.Equals(user.FindFirstValue("AccountTable"), "Users", StringComparison.OrdinalIgnoreCase)
            && int.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;

        public async Task<AsistanHakki> HakAsync(ClaimsPrincipal user, CancellationToken ct = default)
        {
            if (user.IsInRole(AppRoles.Admin))
            {
                return new AsistanHakki(true, null, false);
            }

            if (UyeId(user) is not int userId)
            {
                return new AsistanHakki(false, null, false);
            }

            var limit = DateTime.Now.AddDays(-GunSayisi);
            var rows = await _context.AbonelikTalepleri.AsNoTracking()
                .Where(x => x.UserId == userId && x.PlanCode == PaketKodu
                    && ((x.Status == SubscriptionStatuses.Onaylandi && x.CreatedAt > limit) || x.Status == SubscriptionStatuses.BankaAnlasmasiBekleniyor))
                .ToListAsync(ct);
            var active = rows.Where(x => x.Status == SubscriptionStatuses.Onaylandi).MaxBy(x => x.CreatedAt);
            return new AsistanHakki(active != null, active == null ? null : Bitis(active), rows.Any(x => x.Status != SubscriptionStatuses.Onaylandi));
        }

        public async Task TalepEtAsync(int userId, CancellationToken ct = default)
        {
            if (await _context.AbonelikTalepleri.AnyAsync(x => x.UserId == userId && x.PlanCode == PaketKodu && x.Status == SubscriptionStatuses.BankaAnlasmasiBekleniyor, ct))
            {
                return;
            }

            _context.AbonelikTalepleri.Add(new AbonelikTalebi
            {
                UserId = userId,
                PlanCode = PaketKodu,
                PlanName = "Asistan",
                Amount = AylikTutar,
                Status = SubscriptionStatuses.BankaAnlasmasiBekleniyor,
                CreatedAt = DateTime.Now
            });
            await _context.SaveChangesAsync(ct);
        }

        /// <summary>Bekleyen talebi açar. Süresi dolmadan yenileyenin kalan günleri yanmaz.</summary>
        public async Task<bool> OnaylaAsync(int id, CancellationToken ct = default)
        {
            var request = await _context.AbonelikTalepleri.FirstOrDefaultAsync(x => x.Id == id && x.PlanCode == PaketKodu && x.Status == SubscriptionStatuses.BankaAnlasmasiBekleniyor, ct);
            if (request == null)
            {
                return false;
            }

            var now = DateTime.Now;
            var last = await _context.AbonelikTalepleri
                .Where(x => x.UserId == request.UserId && x.PlanCode == PaketKodu && x.Status == SubscriptionStatuses.Onaylandi)
                .MaxAsync(x => (DateTime?)x.CreatedAt, ct);
            var end = last?.AddDays(GunSayisi);
            request.CreatedAt = end > now ? end.Value : now;
            request.Status = SubscriptionStatuses.Onaylandi;
            await _context.SaveChangesAsync(ct);
            return true;
        }

        public async Task<bool> KapatAsync(int id, CancellationToken ct = default)
        {
            var request = await _context.AbonelikTalepleri.FirstOrDefaultAsync(x => x.Id == id && x.PlanCode == PaketKodu, ct);
            if (request == null || SubscriptionStatuses.IsClosed(request.Status))
            {
                return false;
            }

            request.Status = request.Status == SubscriptionStatuses.Onaylandi ? SubscriptionStatuses.IptalEdildi : SubscriptionStatuses.Reddedildi;
            await _context.SaveChangesAsync(ct);
            return true;
        }
    }
}
