using ksp1.Models;
using ksp1.Models.ApiResponses;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ksp1.Controllers.Api.Mobile
{
    [Route("api/mobile/dashboard")]
    public class MobileDashboardController : MobileApiControllerBase
    {
        public MobileDashboardController(Context context) : base(context)
        {
        }

        [HttpGet]
        public async Task<IActionResult> GetDashboard()
        {
            // Gruplar web ile aynı: [0] müşteri, [1] firma, [2] tedarikçi (eski adlar dahil).
            var groups = await AccountGroupsAsync();
            var musteriTips = ksp1.Ui.TradeUi.TipsFor(groups, 0);
            var firmaTips = ksp1.Ui.TradeUi.TipsFor(groups, 1);
            var tedarikciTips = ksp1.Ui.TradeUi.TipsFor(groups, 2);

            var bireyselAlacak = await VisibleCariler
                .Where(x => musteriTips.Contains(x.Tip) && x.Borc > x.Alacak)
                .SumAsync(x => x.Borc - x.Alacak);

            var kurumsalAlacak = await VisibleCariler
                .Where(x => firmaTips.Contains(x.Tip) && x.Borc > x.Alacak)
                .SumAsync(x => x.Borc - x.Alacak);

            var tedarikciBorc = await VisibleCariler
                .Where(x => tedarikciTips.Contains(x.Tip) && x.Alacak > x.Borc)
                .SumAsync(x => x.Alacak - x.Borc);

            var sonIslemler = await VisibleCariIslemler
                .Include(x => x.Cari)
                .OrderByDescending(x => x.Tarih)
                .ThenByDescending(x => x.Id)
                .Take(8)
                .AsNoTracking()
                .ToListAsync();

            var sonCrudIslemleri = await VisibleAuditLogs
                .OrderByDescending(x => x.CreatedAt)
                .Take(12)
                .AsNoTracking()
                .ToListAsync();

            var today = DateTime.Today;
            var alisIslemleri = await VisibleCariIslemler
                .Include(x => x.Cari)
                .Where(x => x.IslemTuru == "Alis")
                .OrderByDescending(x => x.Tarih)
                .Take(250)
                .AsNoTracking()
                .ToListAsync();

            var yaklasanOdemeler = alisIslemleri
                .Where(x =>
                {
                    var dueDate = MobileApiSupport.GetDueDate(x);
                    return dueDate.Date >= today && dueDate.Date <= today.AddDays(7);
                })
                .OrderBy(MobileApiSupport.GetDueDate)
                .Select(x => new MobilePaymentItemResponse
                {
                    Id = x.Id,
                    CariId = x.CariId,
                    CariAd = x.Cari?.Ad ?? "Cari",
                    Title = "Yaklasan Odeme",
                    Detail = MobileApiSupport.DisplayText(x),
                    Date = MobileApiSupport.GetDueDate(x),
                    Amount = x.Tutar,
                    EventType = "Planned",
                    Status = "Yaklasiyor"
                })
                .ToList();

            var response = new MobileDashboardResponse
            {
                BireyselAlacak = bireyselAlacak,
                KurumsalAlacak = kurumsalAlacak,
                TedarikciBorc = tedarikciBorc,
                ToplamCari = await VisibleCariler.CountAsync(),
                ToplamAlacak = bireyselAlacak + kurumsalAlacak,
                NetDurum = (bireyselAlacak + kurumsalAlacak) - tedarikciBorc,
                SonIslemler = sonIslemler.Select(MobileApiSupport.MapTransactionListItem).ToList(),
                SonCrudIslemleri = sonCrudIslemleri.Select(MobileApiSupport.MapAudit).ToList(),
                YaklasanOdemeler = yaklasanOdemeler
            };

            return Success(response);
        }
    }
}
