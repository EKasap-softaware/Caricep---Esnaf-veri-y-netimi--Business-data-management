using System.Globalization;
using ksp1.Models;
using Microsoft.EntityFrameworkCore;

namespace ksp1.Services
{
    public sealed record ReminderResult(bool Ok, string Message, string? Phone = null, string? Text = null, string? WhatsAppUrl = null);

    /// <summary>
    /// Borcu olan cariye WhatsApp ile ödeme hatırlatması. Web (/isletme/hatirlat) ve
    /// mobil API (/api/mobile/cariler/{id}/hatirlatma) aynı metni ve kuralları kullanır.
    /// Sektöre bağlı değil: her işletme için genel, kibar bir mesaj üretir.
    /// </summary>
    public static class ReminderService
    {
        private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

        public static async Task<ReminderResult> BuildAsync(Context context, int ownerId, int cariId, CancellationToken cancellationToken = default)
        {
            var cari = await context.Cariler.AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == cariId && x.OwnerAdminId == ownerId, cancellationToken);
            if (cari == null)
            {
                return new ReminderResult(false, "Cari bulunamadı.");
            }

            var bakiye = cari.Borc - cari.Alacak;
            if (bakiye <= 0)
            {
                return new ReminderResult(false, $"{cari.Ad} için açık borç görünmüyor, hatırlatma gerekmiyor.");
            }

            var phone = WhatsAppPhone(cari.Telefon);
            if (phone == null)
            {
                return new ReminderResult(false, $"{cari.Ad} için geçerli bir cep telefonu yok. Önce telefonunu ekle.");
            }

            var shop = await ShopNameAsync(context, ownerId, cancellationToken);

            // Yaklaşan en yakın vade (bugün ve sonrası). Geçmiş vadeler ödenmiş olabileceği için yazılmaz.
            var today = DateTime.Today;
            var nextDue = await context.CariIslemler.AsNoTracking()
                .Where(x => x.CariId == cari.Id && x.OwnerAdminId == ownerId && x.VadeTarihi != null && x.VadeTarihi >= today)
                .OrderBy(x => x.VadeTarihi)
                .Select(x => x.VadeTarihi)
                .FirstOrDefaultAsync(cancellationToken);

            var text = $"Merhaba {cari.Ad}, {shop} olarak hatırlatmak isteriz: hesabınızda {bakiye.ToString("N2", Turkish)} TL açık bakiye bulunuyor.";
            if (nextDue.HasValue)
            {
                text += $" Son ödeme tarihi {nextDue.Value.ToString("dd.MM.yyyy", Turkish)}.";
            }
            text += " Uygun olduğunuzda ödemenizi rica ederiz. Teşekkür ederiz.";

            var url = "https://wa.me/" + phone + "?text=" + Uri.EscapeDataString(text);
            return new ReminderResult(true, "Hatırlatma hazır.", phone, text, url);
        }

        public static void LogSent(Context context, int ownerId, string userName, int cariId, string cariAd, decimal bakiye)
        {
            context.AuditLogs.Add(new AuditLog
            {
                OwnerAdminId = ownerId,
                EntityName = "Hatirlatma",
                ActionType = "WhatsApp",
                Description = $"{cariAd} için {bakiye:N2} TL WhatsApp hatırlatması açıldı.",
                EntityId = cariId,
                UserName = userName,
                CreatedAt = DateTime.Now
            });
        }

        private static async Task<string> ShopNameAsync(Context context, int ownerId, CancellationToken cancellationToken)
        {
            var row = await context.Users.AsNoTracking()
                .Where(x => x.Id == ownerId)
                .Select(x => new { x.BusinessName, x.FullName })
                .FirstOrDefaultAsync(cancellationToken);
            if (!string.IsNullOrWhiteSpace(row?.BusinessName))
            {
                return row.BusinessName;
            }

            return !string.IsNullOrWhiteSpace(row?.FullName) ? row.FullName : "işletmemiz";
        }

        public static string? WhatsAppPhone(string? raw)
        {
            var digits = new string((raw ?? "").Where(char.IsDigit).ToArray());
            if (digits.StartsWith("00"))
            {
                digits = digits[2..];
            }

            if (digits.Length == 11 && digits.StartsWith("05"))
            {
                return "9" + digits;
            }

            if (digits.Length == 10 && digits.StartsWith("5"))
            {
                return "90" + digits;
            }

            if (digits.Length == 12 && digits.StartsWith("905"))
            {
                return digits;
            }

            return null;
        }
    }
}
