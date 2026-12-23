using System.Globalization;
using ksp1.Models;
using Microsoft.EntityFrameworkCore;

namespace ksp1.Services.Reports
{
    /// <summary>Raporların içeriği. Her sorgu yalnızca verilen işletmenin kayıtlarını okur.</summary>
    public sealed class ReportBuilder
    {
        private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");
        private readonly Context _context;

        public ReportBuilder(Context context)
        {
            _context = context;
        }

        public static string MovementLabel(string type) => type switch
        {
            "Satis" => "Satış",
            "Alis" => "Alış",
            "Tahsilat" => "Tahsilat",
            "Odeme" => "Ödeme",
            "BorcEkle" => "Borç notu",
            "OdemePlani" => "Ödeme planı",
            _ => type
        };

        public static string BalanceLabel(decimal balance) =>
            balance > 0 ? "Bize borçlu" : balance < 0 ? "Biz borçluyuz" : "Kapalı";

        public async Task<ReportTable> CarilerAsync(int ownerId, string shop, IReadOnlyCollection<string>? tips, string? groupName, CancellationToken ct = default)
        {
            var query = _context.Cariler.AsNoTracking().Where(x => x.OwnerAdminId == ownerId);
            if (tips != null)
            {
                query = query.Where(x => tips.Contains(x.Tip));
            }

            var list = await query.OrderBy(x => x.Tip).ThenBy(x => x.Ad).ToListAsync(ct);
            var table = new ReportTable
            {
                Title = "Cari listesi",
                Subtitle = groupName,
                ShopName = shop,
                Columns = new ReportColumn[]
                {
                    new("Ad / Unvan", Width: 2.6), new("Grup", Width: 1.3), new("Telefon", Width: 1.5),
                    new("Borç", ColumnKind.Money, 1.3), new("Alacak", ColumnKind.Money, 1.3), new("Bakiye", ColumnKind.Money, 1.3), new("Durum", Width: 1.5)
                }
            };
            foreach (var x in list)
            {
                table.Rows.Add(new object?[] { x.Ad, x.Tip, x.Telefon, x.Borc, x.Alacak, Math.Abs(x.Bakiye), BalanceLabel(x.Bakiye) });
            }

            table.Summary.Add(("Cari sayısı", list.Count.ToString("N0", Turkish)));
            table.Summary.Add(("Toplanacak", Money(list.Where(x => x.Bakiye > 0).Sum(x => x.Bakiye))));
            table.Summary.Add(("Ödenecek", Money(-list.Where(x => x.Bakiye < 0).Sum(x => x.Bakiye))));
            return table;
        }

        public async Task<ReportTable> HareketlerAsync(int ownerId, string shop, DateTime month, CancellationToken ct = default)
        {
            var start = new DateTime(month.Year, month.Month, 1);
            var rows = await _context.CariIslemler.AsNoTracking()
                .Where(x => x.OwnerAdminId == ownerId && x.Tarih >= start && x.Tarih < start.AddMonths(1))
                .OrderBy(x => x.Tarih).ThenBy(x => x.Id)
                .Select(x => new { x.Tarih, Cari = x.Cari!.Ad, x.IslemTuru, x.UrunCinsi, x.Aciklama, x.Miktar, x.Birim, x.Tutar })
                .ToListAsync(ct);
            var table = new ReportTable
            {
                Title = "Hareketler",
                Subtitle = start.ToString("MMMM yyyy", Turkish),
                ShopName = shop,
                Columns = new ReportColumn[]
                {
                    new("Tarih", ColumnKind.Date, 1.2), new("Cari", Width: 2.3), new("İşlem", Width: 1.2), new("Ürün / açıklama", Width: 2.2),
                    new("Miktar", ColumnKind.Number, .9), new("Birim", Width: .8), new("Tutar", ColumnKind.Money, 1.4)
                }
            };
            foreach (var x in rows)
            {
                table.Rows.Add(new object?[] { x.Tarih, x.Cari, MovementLabel(x.IslemTuru), Describe(x.UrunCinsi, x.Aciklama), x.Miktar > 0 ? x.Miktar : null, x.Birim, x.Tutar });
            }

            foreach (var type in new[] { "Satis", "Alis", "Tahsilat", "Odeme" })
            {
                table.Summary.Add((MovementLabel(type), Money(rows.Where(x => x.IslemTuru == type).Sum(x => x.Tutar))));
            }

            return table;
        }

        public async Task<ReportTable> GiderlerAsync(int ownerId, string shop, DateTime month, CancellationToken ct = default)
        {
            var start = new DateTime(month.Year, month.Month, 1);
            var rows = await _context.Giderler.AsNoTracking()
                .Where(x => x.OwnerAdminId == ownerId && x.Tarih >= start && x.Tarih < start.AddMonths(1))
                .OrderBy(x => x.Tarih).ThenBy(x => x.Id)
                .ToListAsync(ct);
            var table = new ReportTable
            {
                Title = "Giderler",
                Subtitle = start.ToString("MMMM yyyy", Turkish),
                ShopName = shop,
                Columns = new ReportColumn[]
                {
                    new("Tarih", ColumnKind.Date), new("Kategori", Width: 1.4), new("Açıklama", Width: 3), new("Tutar", ColumnKind.Money, 1.3)
                }
            };
            foreach (var x in rows)
            {
                table.Rows.Add(new object?[] { x.Tarih, x.Tur, x.Aciklama, x.Tutar });
            }

            table.Total = new object?[] { "Toplam", null, null, rows.Sum(x => x.Tutar) };
            return table;
        }

        public async Task<ReportTable?> EkstreAsync(int ownerId, string shop, int cariId, CancellationToken ct = default)
        {
            var cari = await _context.Cariler.AsNoTracking().FirstOrDefaultAsync(x => x.Id == cariId && x.OwnerAdminId == ownerId, ct);
            if (cari == null)
            {
                return null;
            }

            var rows = await _context.CariIslemler.AsNoTracking()
                .Where(x => x.CariId == cariId && x.OwnerAdminId == ownerId && x.IslemTuru != "OdemePlani")
                .OrderBy(x => x.Tarih).ThenBy(x => x.Id)
                .ToListAsync(ct);
            var table = new ReportTable
            {
                Title = "Hesap ekstresi",
                Subtitle = cari.Ad,
                ShopName = shop,
                Columns = new ReportColumn[]
                {
                    new("Tarih", ColumnKind.Date, 1.2), new("İşlem", Width: 1.2), new("Açıklama", Width: 2.6),
                    new("Borç", ColumnKind.Money, 1.3), new("Alacak", ColumnKind.Money, 1.3), new("Bakiye", ColumnKind.Money, 1.4)
                }
            };
            decimal borc = 0, alacak = 0;
            foreach (var x in rows)
            {
                var isAlacak = x.IslemTuru is "Tahsilat" or "Alis";
                borc += isAlacak ? 0 : x.Tutar;
                alacak += isAlacak ? x.Tutar : 0;
                table.Rows.Add(new object?[] { x.Tarih, MovementLabel(x.IslemTuru), Describe(x.UrunCinsi, x.Aciklama), isAlacak ? null : x.Tutar, isAlacak ? x.Tutar : null, borc - alacak });
            }

            table.Total = new object?[] { "Toplam", null, null, borc, alacak, borc - alacak };
            table.Summary.Add(("Toplam borç", Money(borc)));
            table.Summary.Add(("Toplam alacak", Money(alacak)));
            // Ekstreyi müşteri de okur: "bize/biz" yerine işletmenin adıyla taraf belirtilir.
            var balance = borc - alacak;
            table.Summary.Add((balance > 0 ? cari.Ad + " borçlu" : balance < 0 ? shop + " borçlu" : "Hesap kapalı", Money(Math.Abs(balance))));
            return table;
        }

        private static string Money(decimal value) => value.ToString("N2", Turkish) + " TL";

        private static string Describe(string? product, string? note)
        {
            note = note?.Split("|VADE:")[0];
            return string.Join(" - ", new[] { product, note }.Where(x => !string.IsNullOrWhiteSpace(x)));
        }
    }
}
