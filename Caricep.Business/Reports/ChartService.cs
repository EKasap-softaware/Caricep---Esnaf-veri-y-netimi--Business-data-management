using System.Globalization;
using ksp1.Models;
using Microsoft.EntityFrameworkCore;

namespace ksp1.Services.Reports
{
    public sealed record ChartPoint(string Label, decimal Value);

    public sealed record MonthPoint(string Label, decimal Satis, decimal Alis, decimal Gider);

    public sealed record DayPoint(string Label, decimal Satis, decimal Tahsilat);

    public sealed record DashboardCharts(
        IReadOnlyList<MonthPoint> Aylar,
        IReadOnlyList<DayPoint> Gunler,
        IReadOnlyList<ChartPoint> Giderler,
        IReadOnlyList<ChartPoint> Urunler,
        IReadOnlyList<ChartPoint> Odemeler);

    /// <summary>Ana sayfa grafikleri. Toplamları SQL Server hesaplar, satırlar belleğe çekilmez.</summary>
    public static class ChartService
    {
        private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

        public static async Task<DashboardCharts> BuildAsync(Context context, int ownerId, DateTime today, CancellationToken cancellationToken = default)
        {
            today = today.Date;
            var monthStart = new DateTime(today.Year, today.Month, 1);
            var firstMonth = monthStart.AddMonths(-5);
            var firstDay = today.AddDays(-29);
            var tomorrow = today.AddDays(1);

            var islemler = context.CariIslemler.AsNoTracking().Where(x => x.OwnerAdminId == ownerId);
            var giderler = context.Giderler.AsNoTracking().Where(x => x.OwnerAdminId == ownerId);

            var months = await islemler
                .Where(x => x.Tarih >= firstMonth && x.Tarih < tomorrow && (x.IslemTuru == "Satis" || x.IslemTuru == "Alis"))
                .GroupBy(x => new { x.Tarih.Year, x.Tarih.Month, x.IslemTuru })
                .Select(x => new { x.Key.Year, x.Key.Month, x.Key.IslemTuru, Total = x.Sum(i => i.Tutar) })
                .ToListAsync(cancellationToken);

            var expenseMonths = await giderler
                .Where(x => x.Tarih >= firstMonth && x.Tarih < tomorrow)
                .GroupBy(x => new { x.Tarih.Year, x.Tarih.Month })
                .Select(x => new { x.Key.Year, x.Key.Month, Total = x.Sum(i => i.Tutar) })
                .ToListAsync(cancellationToken);

            var days = await islemler
                .Where(x => x.Tarih >= firstDay && x.Tarih < tomorrow && (x.IslemTuru == "Satis" || x.IslemTuru == "Tahsilat"))
                .GroupBy(x => new { Day = x.Tarih.Date, x.IslemTuru })
                .Select(x => new { x.Key.Day, x.Key.IslemTuru, Total = x.Sum(i => i.Tutar) })
                .ToListAsync(cancellationToken);

            var expenses = await giderler
                .Where(x => x.Tarih >= monthStart && x.Tarih < monthStart.AddMonths(1))
                .GroupBy(x => x.Tur)
                .Select(x => new { Label = x.Key, Total = x.Sum(i => i.Tutar) })
                .ToListAsync(cancellationToken);

            var products = await islemler
                .Where(x => x.Tarih >= firstDay && x.Tarih < tomorrow && x.IslemTuru == "Satis" && x.UrunCinsi != null && x.UrunCinsi != "")
                .GroupBy(x => x.UrunCinsi!)
                .Select(x => new { Label = x.Key, Total = x.Sum(i => i.Tutar) })
                .OrderByDescending(x => x.Total)
                .Take(6)
                .ToListAsync(cancellationToken);

            // Vadesi yazılmamış alışlar uygulamanın her yerinde 15 gün vadeli sayılır.
            var due = await islemler
                .Where(x => x.IslemTuru == "Alis" || x.IslemTuru == "OdemePlani")
                .Select(x => new { Due = x.VadeTarihi ?? x.Tarih.AddDays(15), x.Tutar })
                .Where(x => x.Due >= today && x.Due < today.AddDays(28))
                .GroupBy(x => x.Due.Date)
                .Select(x => new { Day = x.Key, Total = x.Sum(i => i.Tutar) })
                .ToListAsync(cancellationToken);

            return new DashboardCharts(
                Enumerable.Range(0, 6).Select(i => firstMonth.AddMonths(i)).Select(m => new MonthPoint(
                    m.ToString("MMM", Turkish),
                    months.Where(x => x.Year == m.Year && x.Month == m.Month && x.IslemTuru == "Satis").Sum(x => x.Total),
                    months.Where(x => x.Year == m.Year && x.Month == m.Month && x.IslemTuru == "Alis").Sum(x => x.Total),
                    expenseMonths.Where(x => x.Year == m.Year && x.Month == m.Month).Sum(x => x.Total))).ToList(),
                Enumerable.Range(0, 30).Select(i => firstDay.AddDays(i)).Select(d => new DayPoint(
                    d.ToString("d MMM", Turkish),
                    days.Where(x => x.Day == d && x.IslemTuru == "Satis").Sum(x => x.Total),
                    days.Where(x => x.Day == d && x.IslemTuru == "Tahsilat").Sum(x => x.Total))).ToList(),
                TopWithOther(expenses.Select(x => new ChartPoint(x.Label, x.Total)), 5),
                products.Select(x => new ChartPoint(x.Label, x.Total)).ToList(),
                Enumerable.Range(0, 4).Select(i => today.AddDays(i * 7)).Select(w => new ChartPoint(
                    w.ToString("d MMM", Turkish) + " - " + w.AddDays(6).ToString("d MMM", Turkish),
                    due.Where(x => x.Day >= w && x.Day < w.AddDays(7)).Sum(x => x.Total))).ToList());
        }

        public static IReadOnlyList<ChartPoint> TopWithOther(IEnumerable<ChartPoint> points, int take)
        {
            var ordered = points.OrderByDescending(x => x.Value).ToList();
            var rest = ordered.Skip(take).Sum(x => x.Value);
            var top = ordered.Take(take).ToList();
            if (rest > 0)
            {
                top.Add(new ChartPoint("Diğerleri", rest));
            }

            return top;
        }
    }
}
