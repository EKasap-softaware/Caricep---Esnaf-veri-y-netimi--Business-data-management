using System.Globalization;
using ksp1.Models;
using ksp1.Services.Trades;

namespace ksp1.Ui
{
    public sealed record TradeNavSpec(
        string HomeLabel, string HomeIcon, string HomeShort,
        string CalcLabel, string CalcIcon, string CalcShort,
        string DeskTitle, string BookTitle, string CashTitle,
        string[] GroupLabels, string[] GroupShort, string[] GroupIcons,
        string CalendarLabel, string CalendarIcon,
        string ExpenseLabel, string ExpenseIcon,
        string ReportLabel, string ReportIcon,
        string PanelName);

    public sealed record TradeDaySpec(
        string WriteLabel,
        string BuyLabel,
        string BuyIcon,
        string SupplierName,
        string SupplierDative,
        string CustomerHint);

    public sealed record AccountListVm(
        string Title,
        string Icon,
        string Tip,
        IReadOnlyList<Cari> Items,
        bool Supplier,
        string Empty,
        string? Subtitle = null);

    public sealed record PanelVm(
        TradeDashboardModel Data,
        string Title,
        string? Subtitle = null,
        string? Icon = null);

    public sealed class TradeDashboardModel
    {
        public ActiveTrade? Trade { get; init; }
        public ITradeProfile? Profile => Trade?.Profile;
        public string Code => Profile?.Code ?? "genel";
        public TradeNavSpec Nav => TradeUi.Nav(Profile?.Code);
        public string[] Groups { get; init; } = TradeUi.LegacyGroups;
        public string PeopleLabel { get; init; } = "Müşteri";
        public string FirmLabel { get; init; } = "Firma";
        public string SupplierLabel { get; init; } = "Tedarikçi";
        public string ShopName { get; init; } = "";

        public List<Cari> People { get; init; } = new();
        public List<Cari> Firms { get; init; } = new();
        public List<Cari> Suppliers { get; init; } = new();
        public int TotalCari { get; init; }

        public List<CariIslem> Recent { get; init; } = new();
        public List<CariIslem> FirmRecent { get; init; } = new();
        public List<CariIslem> Upcoming { get; init; } = new();
        public List<CariIslem> Late { get; init; } = new();
        public List<AuditLog> Audit { get; init; } = new();
        public bool ShowAllUsers { get; init; }
        public Dictionary<int, string> UserNames { get; init; } = new();

        public decimal MonthSatis { get; init; }
        public decimal MonthAlis { get; init; }
        public decimal MonthTahsilat { get; init; }
        public decimal MonthOdeme { get; init; }
        public decimal TodaySatis { get; init; }
        public decimal TodayAlis { get; init; }
        public decimal TodayTahsilat { get; init; }
        public decimal TodayOdeme { get; init; }
        public decimal MonthExpense { get; init; }
        public string[] ExpenseLabels { get; init; } = Array.Empty<string>();
        public decimal[] ExpenseValues { get; init; } = Array.Empty<decimal>();

        public decimal PeopleOpen => Receivable(People);
        public decimal FirmOpen => Receivable(Firms);
        public decimal SupplierOpen => Payable(Suppliers);
        public int PeopleOpenCount => People.Count(x => x.Borc > x.Alacak);
        public int FirmOpenCount => Firms.Count(x => x.Borc > x.Alacak);
        public int SupplierOpenCount => Suppliers.Count(x => x.Alacak > x.Borc);
        public decimal TotalReceivable => PeopleOpen + FirmOpen;
        public decimal Net => TotalReceivable - SupplierOpen;

        public string Tip(int index) => Groups[index];

        public List<Cari> TopDebtors(IEnumerable<Cari> list, int take = 6) => list
            .Where(x => x.Borc > x.Alacak)
            .OrderByDescending(x => x.Borc - x.Alacak)
            .Take(take)
            .ToList();

        public List<Cari> TopCreditors(IEnumerable<Cari> list, int take = 6) => list
            .Where(x => x.Alacak > x.Borc)
            .OrderByDescending(x => x.Alacak - x.Borc)
            .Take(take)
            .ToList();

        private static decimal Receivable(IEnumerable<Cari> list) => list.Where(x => x.Borc > x.Alacak).Sum(x => x.Borc - x.Alacak);

        private static decimal Payable(IEnumerable<Cari> list) => list.Where(x => x.Alacak > x.Borc).Sum(x => x.Alacak - x.Borc);
    }

    public static class TradeUi
    {
        public static readonly string[] LegacyGroups = { "Bireysel", "Kurumsal", "Tedarikci" };

        private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

        public static CultureInfo Tr => Turkish;

        private static readonly TradeNavSpec Generic = new(
            "Genel bakış", "fa-chart-pie", "Panel",
            "Hesap", "fa-calculator", "Hesap",
            "Panel", "Cari defter", "Kasa",
            new[] { "Müşteriler", "Firmalar", "Tedarikçiler" },
            new[] { "Müşteri", "Firma", "Tedarikçi" },
            new[] { "fa-user", "fa-building", "fa-truck" },
            "Ödeme takvimi", "fa-calendar-days",
            "Giderler", "fa-wallet",
            "Raporlar", "fa-chart-column",
            "Genel panel");

        public static TradeNavSpec Nav(string? code) => code switch
        {
            _ => Generic
        };

        public static TradeDaySpec Day(string? code) => code switch
        {
            _ => new("Veresiye yaz", "Tedarikçiden mal aldım", "fa-truck", "Tedarikçi", "Tedarikçiye", "Veresiye alan müşteri, firma")
        };

        public static string[] GroupHints(string? code) => code switch
        {
            _ => new[]
            {
                "Veresiye alışveriş yapan bireysel müşterilerin hesabı.",
                "Toplu alım yapan firma ve kurumların hesabı.",
                "Mal aldığın tedarikçilere olan borcun."
            }
        };

        public static string[] PlanExamples(string? code) => code switch
        {
            _ => new[]
            {
                "Yeni başlayan tek dükkan",
                "Tek dükkan, tek kullanıcı",
                "Birkaç çalışan, 2-3 şube",
                "Çok şube, çok kullanıcı"
            }
        };

        public static string[] Groups(ITradeProfile? profile)
        {
            return profile != null && profile.Groups.Count >= 3
                ? profile.Groups.Take(3).ToArray()
                : LegacyGroups;
        }

        public static int GroupIndex(string? tip, string[] groups)
        {
            if (string.IsNullOrWhiteSpace(tip))
            {
                return -1;
            }

            var index = Array.FindIndex(groups, x => string.Equals(x, tip, StringComparison.OrdinalIgnoreCase));
            return index >= 0
                ? index
                : Array.FindIndex(LegacyGroups, x => string.Equals(x, tip, StringComparison.OrdinalIgnoreCase));
        }

        public static string MapTip(string? tip, string[] groups)
        {
            var index = GroupIndex(tip, groups);
            return index >= 0 ? groups[index] : (string.IsNullOrWhiteSpace(tip) ? "Diğer" : tip);
        }

        public static string[] TipsFor(string[] groups, int index)
        {
            return string.Equals(groups[index], LegacyGroups[index], StringComparison.OrdinalIgnoreCase)
                ? new[] { groups[index] }
                : new[] { groups[index], LegacyGroups[index] };
        }

        public static bool IsLegacy(string? tip)
        {
            return LegacyGroups.Any(x => string.Equals(x, tip, StringComparison.OrdinalIgnoreCase));
        }

        public static string ListUrl(string tip, bool yeni = false)
        {
            return "/Home/CariListesi?tip=" + Uri.EscapeDataString(tip) + (yeni ? "&yeni=1" : "");
        }

        public static string Money(decimal value) => value.ToString("N0", Turkish) + " TL";

        public static string Money2(decimal value) => value.ToString("N2", Turkish) + " TL";

        public static string MovementLabel(string? type) => type switch
        {
            "Satis" => "Veresiye",
            "Alis" => "Mal alındı",
            "Tahsilat" => "Para alındı",
            "Odeme" => "Ödendi",
            "BorcEkle" => "Borç notu",
            "OdemePlani" => "Ödeme planı",
            _ => type ?? "-"
        };

        public static string MovementTone(string? type) => type switch
        {
            "Satis" => "is-red",
            "Alis" => "is-blue",
            "Tahsilat" => "is-green",
            "Odeme" => "is-amber",
            _ => "is-gray"
        };

        public static DateTime DueDate(CariIslem islem)
        {
            if (islem.VadeTarihi.HasValue)
            {
                return islem.VadeTarihi.Value;
            }

            if (!string.IsNullOrWhiteSpace(islem.Aciklama) && islem.Aciklama.Contains("|VADE:"))
            {
                var parts = islem.Aciklama.Split("|VADE:");
                if (parts.Length > 1 && DateTime.TryParse(parts[1], out var parsed))
                {
                    return parsed;
                }
            }

            return islem.Tarih.AddDays(15);
        }

        public static string Describe(CariIslem islem)
        {
            if (!string.IsNullOrWhiteSpace(islem.UrunCinsi))
            {
                return islem.UrunCinsi;
            }

            if (!string.IsNullOrWhiteSpace(islem.Aciklama))
            {
                return islem.Aciklama.Contains("|VADE:") ? islem.Aciklama.Split("|VADE:")[0] : islem.Aciklama;
            }

            return "-";
        }
    }
}
