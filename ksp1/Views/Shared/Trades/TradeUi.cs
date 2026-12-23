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

    public sealed record CalcFieldVm(
        string Key,
        string Label,
        string Unit,
        decimal Value,
        string? Hint = null);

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

        public TradeInsight? Insight { get; init; }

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

        public decimal Answer(string key, decimal fallback)
        {
            if (Trade != null && Trade.Answers.TryGetValue(key, out var value) && value != 0)
            {
                return value;
            }

            var question = Profile?.Questions.FirstOrDefault(x => string.Equals(x.Key, key, StringComparison.OrdinalIgnoreCase));
            return question != null && TradeAnswers.TryParse(question.Placeholder, out var placeholder) ? placeholder : fallback;
        }

        public decimal Raw(string key)
        {
            return Trade != null && Trade.Answers.TryGetValue(key, out var value) ? value : 0;
        }

        public string? Hint(string key)
        {
            return Profile?.Questions.FirstOrDefault(x => string.Equals(x.Key, key, StringComparison.OrdinalIgnoreCase))?.Hint;
        }

        public static string Js(decimal value) => value.ToString("0.##", CultureInfo.InvariantCulture);

        public TradeMetric? Metric(int index) => Insight?.Metrics.ElementAtOrDefault(index);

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
            "pastane" => new(
                "Bugün", "fa-sun", "Bugün",
                "Tepsi hesabı", "fa-cake-candles", "Tepsi",
                "Tezgah", "Defter", "Kasa",
                new[] { "Mahalle defteri", "Siparişler", "Uncu hesabı" },
                new[] { "Mahalle", "Sipariş", "Uncu" },
                new[] { "fa-house-chimney", "fa-clipboard-list", "fa-wheat-awn" },
                "Ödeme günleri", "fa-calendar-days",
                "Fırın giderleri", "fa-fire-burner",
                "Ay sonu", "fa-chart-simple",
                "Pastane paneli"),
            "kasap" => new(
                "Tezgah panosu", "fa-gauge-high", "Pano",
                "Randıman hesabı", "fa-scale-balanced", "Randıman",
                "Tezgah", "Hesaplar", "Kasa",
                new[] { "Tezgah veresiyesi", "Lokanta hesapları", "Besici borcu" },
                new[] { "Veresiye", "Lokanta", "Besici" },
                new[] { "fa-user-group", "fa-utensils", "fa-cow" },
                "Vade günleri", "fa-calendar-check",
                "Dükkan giderleri", "fa-receipt",
                "Kilo raporu", "fa-chart-column",
                "Kasap paneli"),
            "market" => new(
                "Kasa özeti", "fa-cash-register", "Kasa",
                "Marj hesabı", "fa-percent", "Marj",
                "Mağaza", "Defterler", "Takip",
                new[] { "Veresiye defteri", "Bayiler", "Toptancı vadeleri" },
                new[] { "Veresiye", "Bayi", "Toptancı" },
                new[] { "fa-book-open", "fa-store", "fa-truck-ramp-box" },
                "Vade takvimi", "fa-calendar-days",
                "Market giderleri", "fa-file-invoice",
                "Reyon raporu", "fa-chart-bar",
                "Market paneli"),
            "manav" => new(
                "Sabah tezgahı", "fa-seedling", "Tezgah",
                "Çürüme hesabı", "fa-scale-unbalanced", "Çürüme",
                "Tezgah", "Defter", "Kasa",
                new[] { "Mahalle", "Pazarcılar", "Hal hesabı" },
                new[] { "Mahalle", "Pazarcı", "Hal" },
                new[] { "fa-house", "fa-cart-flatbed", "fa-warehouse" },
                "Hal ödeme günleri", "fa-calendar-days",
                "Giderler", "fa-wallet",
                "Hafta raporu", "fa-chart-line",
                "Manav paneli"),
            "lokanta" => new(
                "Servis özeti", "fa-bell-concierge", "Servis",
                "Masa ve adisyon", "fa-chair", "Masa",
                "Salon", "Hesaplar", "Kasa",
                new[] { "Açık hesaplar", "Firma yemekleri", "Mutfakçı borcu" },
                new[] { "Açık", "Firma", "Mutfakçı" },
                new[] { "fa-receipt", "fa-building", "fa-truck-field" },
                "Ödeme günleri", "fa-calendar-days",
                "Mutfak giderleri", "fa-kitchen-set",
                "Ciro raporu", "fa-chart-pie",
                "Lokanta paneli"),
            _ => Generic
        };

        public static TradeDaySpec Day(string? code) => code switch
        {
            "pastane" => new("Veresiye yaz", "Uncudan mal aldım", "fa-wheat-awn", "Uncu", "Uncuya", "Ekmeği veresiye alan komşu, sipariş veren kafe"),
            "kasap" => new("Veresiye yaz", "Besiciden mal aldım", "fa-cow", "Besici", "Besiciye", "Tezgahtan veresiye alan müşteri, et alan lokanta"),
            "market" => new("Veresiye yaz", "Toptancıdan mal aldım", "fa-truck-ramp-box", "Toptancı", "Toptancıya", "Deftere yazdıran mahalle müşterisi, bayi"),
            "manav" => new("Veresiye yaz", "Halden mal aldım", "fa-warehouse", "Hal", "Hale", "Mahalle müşterisi, senden mal alan pazarcı"),
            "lokanta" => new("Açık hesaba yaz", "Mutfak alışı yaz", "fa-truck-field", "Mutfakçı", "Mutfakçıya", "Açık hesap yiyen müşteri, yemek alan firma"),
            _ => new("Veresiye yaz", "Tedarikçiden mal aldım", "fa-truck", "Tedarikçi", "Tedarikçiye", "Veresiye alan müşteri, firma")
        };

        public static string[] GroupHints(string? code) => code switch
        {
            "pastane" => new[]
            {
                "Mahalleden ekmek, simit, pasta alıp ay sonunda ödeyen komşuların veresiye hesabı.",
                "Kafe, lokanta, firma ve düğün, nişan için toplu sipariş verenlerin hesabı.",
                "Un, şeker, yağ, maya aldığın tedarikçilere olan borcun."
            },
            "kasap" => new[]
            {
                "Tezgahtan et, kıyma alıp deftere yazdıran müşterilerin hesabı.",
                "Senden düzenli et alan lokanta, otel ve yemek firmalarının hesabı.",
                "Hayvan veya karkas aldığın besici ve toptancılara olan borcun."
            },
            "market" => new[]
            {
                "Mahalleden alışveriş yapıp ay sonunda ödeyen müşterilerin veresiye hesabı.",
                "Senden toptan mal alan bayi, büfe ve küçük marketlerin hesabı.",
                "Mal aldığın toptancı ve distribütörlere vadeli borcun."
            },
            "manav" => new[]
            {
                "Meyve, sebzeyi veresiye alan mahalle müşterilerinin hesabı.",
                "Senden toplu mal alıp pazarda satan pazarcıların hesabı.",
                "Halden aldığın mal için komisyoncuya olan borcun."
            },
            "lokanta" => new[]
            {
                "Yemeği yiyip hesabı sonra ödeyen düzenli müşterilerin hesabı.",
                "Çalışanına öğle yemeği aldıran firmaların aylık hesabı.",
                "Et, sebze, erzak aldığın tedarikçilere olan borcun."
            },
            _ => new[]
            {
                "Veresiye alışveriş yapan bireysel müşterilerin hesabı.",
                "Toplu alım yapan firma ve kurumların hesabı.",
                "Mal aldığın tedarikçilere olan borcun."
            }
        };

        public static string[] PlanExamples(string? code) => code switch
        {
            "pastane" => new[]
            {
                "Yeni açılan tek tezgah fırın",
                "Tek fırın: mahalle defteri ve uncu hesabı",
                "Fırın ve 2-3 şube, kafe ve düğün siparişleri, çalışanlar",
                "Pastane zinciri: tüm şubeler ve toplu sipariş firmaları tek merkezde"
            },
            "kasap" => new[]
            {
                "Yeni açılan tek tezgah kasap",
                "Tek dükkan: tezgah veresiyesi ve besici borcu",
                "Kasap ve lokanta tedariği, 2-3 şube, çalışanlar",
                "Zincir kasap veya et toptancısı: çok şube, çok lokanta hesabı"
            },
            "market" => new[]
            {
                "Yeni açılan bakkal",
                "Mahalle marketi: veresiye defteri ve toptancı vadeleri",
                "Market ve 2-3 şube, bayi hesapları, kasiyerler",
                "Market zinciri: çok şube, çok kasiyer, merkezi rapor"
            },
            "manav" => new[]
            {
                "Yeni açılan tek tezgah manav",
                "Tek manav: mahalle hesabı ve hal borcu",
                "Manav ve pazarcılara toptan satış, 2-3 tezgah",
                "Toptan manav veya hal komisyoncusu: çok kullanıcı, çok pazarcı"
            },
            "lokanta" => new[]
            {
                "Yeni açılan küçük lokanta",
                "Tek lokanta: açık hesaplar ve mutfakçı borcu",
                "Lokanta ve firma yemekleri, garson ve kasiyer hesapları",
                "Yemek firması veya çok şubeli restoran"
            },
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

        public static string Input(decimal value) => value.ToString("0.##", Turkish);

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
