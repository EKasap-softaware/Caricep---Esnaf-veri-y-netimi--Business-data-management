using ksp1.Infrastructure;
using ksp1.Models;
using ksp1.Models.ApiResponses;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ksp1.Controllers.Api.Mobile
{
    [Route("api/mobile/giderler")]
    public class MobileGiderlerController : MobileApiControllerBase
    {
        public MobileGiderlerController(Context context) : base(context)
        {
        }

        [HttpGet]
        public async Task<IActionResult> GetExpenses()
        {
            var today = DateTime.Today;
            var monthStart = new DateTime(today.Year, today.Month, 1);
            var yearStart = new DateTime(today.Year, 1, 1);
            var giderler = await ScopedGiderler
                .OrderByDescending(x => x.Tarih)
                .AsNoTracking()
                .ToListAsync();

            var response = new MobileExpenseSummaryResponse
            {
                Gunluk = await ScopedGiderler.Where(x => x.Tarih >= today && x.Tarih < today.AddDays(1)).SumAsync(x => (decimal?)x.Tutar) ?? 0,
                Aylik = await ScopedGiderler.Where(x => x.Tarih >= monthStart && x.Tarih < monthStart.AddMonths(1)).SumAsync(x => (decimal?)x.Tutar) ?? 0,
                Yillik = await ScopedGiderler.Where(x => x.Tarih >= yearStart && x.Tarih < yearStart.AddYears(1)).SumAsync(x => (decimal?)x.Tutar) ?? 0,
                Giderler = giderler.Select(x => new MobileExpenseResponse
                {
                    Id = x.Id,
                    Tur = x.Tur,
                    Aciklama = x.Aciklama,
                    Tutar = x.Tutar,
                    Tarih = x.Tarih
                }).ToList()
            };

            return Success(response);
        }

        [HttpPost]
        [TekKayit]
        public async Task<IActionResult> CreateExpense([FromBody] MobileSaveExpenseRequest request)
        {
            var tur = request.Tur?.Trim() ?? string.Empty;
            var aciklama = request.Aciklama?.Trim() ?? string.Empty;

            if (string.IsNullOrWhiteSpace(tur) || string.IsNullOrWhiteSpace(aciklama) || request.Tutar <= 0)
            {
                return Failure("Tur, aciklama ve gecerli tutar zorunludur.");
            }

            var gider = new Gider
            {
                OwnerAdminId = CurrentUserId,
                Tur = tur,
                Aciklama = aciklama,
                Tutar = request.Tutar,
                Tarih = request.Tarih == DateTime.MinValue ? DateTime.Now : request.Tarih
            };

            Context.Giderler.Add(gider);
            AddAuditLog("Gider", "Create", $"{gider.Tur} gideri eklendi: {gider.Tutar:N2} TL");
            await Context.SaveChangesAsync();

            return Success(new MobileExpenseResponse
            {
                Id = gider.Id,
                Tur = gider.Tur,
                Aciklama = gider.Aciklama,
                Tutar = gider.Tutar,
                Tarih = gider.Tarih
            }, "Gider kaydedildi.");
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> DeleteExpense(int id)
        {
            var gider = await FindOwnedExpenseAsync(id);
            if (gider == null)
            {
                return Failure("Gider bulunamadi.", StatusCodes.Status404NotFound);
            }

            AddAuditLog("Gider", "Delete", $"{gider.Tur} gideri silindi: {gider.Tutar:N2} TL", gider.Id);
            Context.Giderler.Remove(gider);
            await Context.SaveChangesAsync();

            return Success("OK", "Gider silindi.");
        }
    }
}
