using ksp1.Infrastructure;
using ksp1.Models;
using ksp1.Models.ApiResponses;
using ksp1.Services;
using ksp1.Services.Billing;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ksp1.Controllers.Api.Mobile
{
    [Route("api/mobile/cariler")]
    public class MobileCarilerController : MobileApiControllerBase
    {
        private static readonly HashSet<string> AllowedTransactionTypes = new(StringComparer.OrdinalIgnoreCase)
        {
            "Satis",
            "Alis",
            "Tahsilat",
            "Odeme",
            "BorcEkle"
        };

        private readonly IRealtimeEventService _realtimeEvents;
        private readonly IPlanGuard _planGuard;

        public MobileCarilerController(Context context, IRealtimeEventService realtimeEvents, IPlanGuard planGuard) : base(context)
        {
            _realtimeEvents = realtimeEvents;
            _planGuard = planGuard;
        }

        [HttpGet("kategoriler")]
        public async Task<IActionResult> GetKategoriler()
        {
            return Success(await GetCategoryNamesAsync());
        }

        [HttpPost("kategoriler")]
        [TekKayit]
        public async Task<IActionResult> CreateKategori([FromBody] MobileSaveCategoryRequest request)
        {
            var ad = request.Ad?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(ad))
            {
                return Failure("Kategori adi zorunludur.");
            }

            var exists = await ScopedCariKategorileri.AnyAsync(x => x.Ad == ad)
                || await ScopedCariler.AnyAsync(x => x.Tip == ad);
            if (!exists)
            {
                Context.CariKategorileri.Add(new CariKategori
                {
                    OwnerAdminId = CurrentUserId,
                    Ad = ad,
                    CreatedAt = DateTime.Now
                });
                AddAuditLog("CariKategori", "Create", $"{ad} cari kategorisi olusturuldu.");
                await Context.SaveChangesAsync();
                await _realtimeEvents.PublishDataChangedAsync(CurrentUserId, "CariKategori", "Create");
            }

            return Success(ad, "Kategori kaydedildi.");
        }

        [HttpGet]
        public async Task<IActionResult> GetCariler([FromQuery] string? tip, [FromQuery] string? search)
        {
            var query = ScopedCariler.AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(tip) && !string.Equals(tip, "Hepsi", StringComparison.OrdinalIgnoreCase))
            {
                query = query.Where(x => x.Tip == tip);
            }

            search = search?.Trim();
            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(x =>
                    x.Ad.Contains(search) ||
                    (x.Telefon != null && x.Telefon.Contains(search)) ||
                    (x.Adres != null && x.Adres.Contains(search)));
            }

            var cariler = await query
                .OrderBy(x => x.Tip)
                .ThenBy(x => x.Ad)
                .ToListAsync();

            return Success(cariler.Select(MobileApiSupport.MapCari).ToList());
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetCariDetail(int id)
        {
            var cari = await Context.Cariler
                .Where(x => x.OwnerAdminId == CurrentUserId)
                .Include(x => x.Islemler)
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == id);

            if (cari == null)
            {
                return Failure("Cari bulunamadi.", StatusCodes.Status404NotFound);
            }

            var response = new MobileCariDetailResponse
            {
                Cari = MobileApiSupport.MapCari(cari),
                Islemler = MobileApiSupport.MapTransactionDetails(cari.Islemler ?? new List<CariIslem>()),
                HazirKalemler = await MobileApiSupport.BuildReadyItemsAsync(Context, CurrentUserId),
                Birimler = MobileApiSupport.DefaultUnits.ToList()
            };

            return Success(response);
        }

        /// <summary>Borcu olan cariye gönderilecek WhatsApp hatırlatma mesajı ve linki.</summary>
        [HttpGet("{id:int}/hatirlatma")]
        public async Task<IActionResult> GetReminder(int id)
        {
            var decision = await _planGuard.CanUseAsync(User, PlanFeatures.Reminders);
            if (!decision.Allowed)
            {
                return Failure(decision.Message, StatusCodes.Status403Forbidden);
            }

            var reminder = await ReminderService.BuildAsync(Context, CurrentUserId, id);
            if (!reminder.Ok)
            {
                return Failure(reminder.Message);
            }

            var cari = await FindOwnedCariAsync(id);
            if (cari != null)
            {
                ReminderService.LogSent(Context, CurrentUserId, CurrentUsername, cari.Id, cari.Ad, cari.Borc - cari.Alacak);
                await Context.SaveChangesAsync();
            }

            return Success(new MobileReminderResponse
            {
                Phone = reminder.Phone ?? string.Empty,
                Text = reminder.Text ?? string.Empty,
                WhatsAppUrl = reminder.WhatsAppUrl ?? string.Empty
            }, reminder.Message);
        }

        [HttpPost]
        [TekKayit]
        public async Task<IActionResult> CreateCari([FromBody] MobileSaveCariRequest request)
        {
            var tip = request.Tip?.Trim() ?? string.Empty;
            var ad = request.Ad?.Trim() ?? string.Empty;

            if (string.IsNullOrWhiteSpace(tip) || string.IsNullOrWhiteSpace(ad))
            {
                return Failure("Cari tipi ve adi zorunludur.");
            }

            var decision = await _planGuard.CanAddCariAsync(User);
            if (!decision.Allowed)
            {
                return Failure(decision.Message);
            }

            var cari = new Cari
            {
                OwnerAdminId = CurrentUserId,
                Tip = tip,
                Ad = ad,
                Telefon = MobileApiSupport.CleanText(request.Telefon),
                Adres = MobileApiSupport.CleanText(request.Adres),
                Borc = 0,
                Alacak = 0,
                KayitTarihi = DateTime.Now
            };

            Context.Cariler.Add(cari);
            AddAuditLog("Cari", "Create", $"{cari.Ad} adli cari olusturuldu.");
            await Context.SaveChangesAsync();
            await EnsureCategoryExistsAsync(cari.Tip);
            await _realtimeEvents.PublishDataChangedAsync(CurrentUserId, "Cari", "Create", cari.Id);

            return Success(MobileApiSupport.MapCari(cari), "Cari kaydedildi.");
        }

        [HttpPut("{id:int}")]
        public async Task<IActionResult> UpdateCari(int id, [FromBody] MobileSaveCariRequest request)
        {
            var cari = await FindOwnedCariAsync(id);
            if (cari == null)
            {
                return Failure("Cari bulunamadi.", StatusCodes.Status404NotFound);
            }

            var tip = request.Tip?.Trim() ?? string.Empty;
            var ad = request.Ad?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(tip) || string.IsNullOrWhiteSpace(ad))
            {
                return Failure("Cari tipi ve adi zorunludur.");
            }

            cari.Tip = tip;
            cari.Ad = ad;
            cari.Telefon = MobileApiSupport.CleanText(request.Telefon);
            cari.Adres = MobileApiSupport.CleanText(request.Adres);

            AddAuditLog("Cari", "Update", $"{cari.Ad} carisi guncellendi.", cari.Id);
            await Context.SaveChangesAsync();
            await EnsureCategoryExistsAsync(cari.Tip);
            await _realtimeEvents.PublishDataChangedAsync(CurrentUserId, "Cari", "Update", cari.Id);

            return Success(MobileApiSupport.MapCari(cari), "Cari guncellendi.");
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> DeleteCari(int id)
        {
            var cari = await FindOwnedCariAsync(id);
            if (cari == null)
            {
                return Failure("Cari bulunamadi.", StatusCodes.Status404NotFound);
            }

            AddAuditLog("Cari", "Delete", $"{cari.Ad} carisi silindi.", cari.Id);
            Context.Cariler.Remove(cari);
            await Context.SaveChangesAsync();
            await _realtimeEvents.PublishDataChangedAsync(CurrentUserId, "Cari", "Delete", id);

            return Success("OK", "Cari silindi.");
        }

        [HttpPost("{id:int}/islemler")]
        [TekKayit]
        public async Task<IActionResult> AddTransaction(int id, [FromBody] MobileSaveTransactionRequest request)
        {
            var type = request.IslemTuru?.Trim() ?? string.Empty;
            if (!AllowedTransactionTypes.Contains(type))
            {
                return Failure("Gecersiz islem turu.");
            }

            using var transaction = await Context.Database.BeginTransactionAsync();
            try
            {
                await Context.LockCariAsync(CurrentUserId, id);
                var cari = await FindOwnedCariAsync(id);
                if (cari == null)
                {
                    return Failure("Cari bulunamadi.", StatusCodes.Status404NotFound);
                }

                var islem = new CariIslem
                {
                    CariId = id,
                    OwnerAdminId = CurrentUserId,
                    IslemTuru = type,
                    UrunCinsi = request.UrunCinsi,
                    Birim = request.Birim,
                    Miktar = request.Miktar,
                    BirimFiyat = request.BirimFiyat,
                    Tutar = request.Tutar,
                    Aciklama = request.Aciklama,
                    VadeTarihi = request.VadeTarihi,
                    Tarih = request.Tarih
                };

                MobileApiSupport.PrepareTransaction(islem);
                if (islem.Tutar <= 0)
                {
                    return Failure("Tutar sifirdan buyuk olmalidir.");
                }

                Context.CariIslemler.Add(islem);
                MobileApiSupport.ApplyBalance(cari, islem);
                AddAuditLog("CariIslem", "Create", $"{cari.Ad} icin {islem.IslemTuru} islemi eklendi: {MobileApiSupport.DisplayText(islem)}", cari.Id);

                await Context.SaveChangesAsync();
                await transaction.CommitAsync();
                await _realtimeEvents.PublishDataChangedAsync(CurrentUserId, "CariIslem", "Create", islem.Id);

                return Success(new MobileTransactionDetailResponse
                {
                    Id = islem.Id,
                    CariId = islem.CariId,
                    IslemTuru = islem.IslemTuru,
                    UrunCinsi = islem.UrunCinsi,
                    Birim = islem.Birim,
                    Miktar = islem.Miktar,
                    BirimFiyat = islem.BirimFiyat,
                    Tutar = islem.Tutar,
                    Aciklama = islem.Aciklama,
                    VadeTarihi = islem.VadeTarihi,
                    Tarih = islem.Tarih,
                    RunningBalance = cari.Bakiye
                }, "Islem kaydedildi.");
            }
            catch
            {
                await transaction.RollbackAsync();
                return Failure("Islem kaydedilemedi.");
            }
        }

        [HttpPost("{id:int}/satislar")]
        [TekKayit]
        public async Task<IActionResult> AddBulkSales(int id, [FromBody] MobileBulkSaleRequest request)
        {
            if (request.Items == null || request.Items.Count == 0)
            {
                return Failure("En az bir satis kalemi eklemelisiniz.");
            }

            using var transaction = await Context.Database.BeginTransactionAsync();
            try
            {
                await Context.LockCariAsync(CurrentUserId, id);
                var cari = await FindOwnedCariAsync(id);
                if (cari == null)
                {
                    return Failure("Cari bulunamadi.", StatusCodes.Status404NotFound);
                }

                var createdItems = new List<MobileTransactionDetailResponse>();
                var date = request.Tarih == DateTime.MinValue ? DateTime.Now : request.Tarih;

                foreach (var item in request.Items)
                {
                    if (string.IsNullOrWhiteSpace(item.UrunCinsi))
                    {
                        return Failure("Tum satis kalemlerinde urun secilmelidir.");
                    }

                    var islem = new CariIslem
                    {
                        CariId = id,
                        OwnerAdminId = CurrentUserId,
                        IslemTuru = "Satis",
                        Tarih = date,
                        UrunCinsi = item.UrunCinsi,
                        Birim = item.Birim,
                        Miktar = item.Miktar,
                        BirimFiyat = item.BirimFiyat,
                        Tutar = item.Tutar
                    };

                    MobileApiSupport.PrepareTransaction(islem);
                    if (islem.Tutar <= 0)
                    {
                        return Failure("Tum satis satirlarinda toplam fiyat sifirdan buyuk olmalidir.");
                    }

                    Context.CariIslemler.Add(islem);
                    MobileApiSupport.ApplyBalance(cari, islem);
                    createdItems.Add(new MobileTransactionDetailResponse
                    {
                        CariId = islem.CariId,
                        IslemTuru = islem.IslemTuru,
                        UrunCinsi = islem.UrunCinsi,
                        Birim = islem.Birim,
                        Miktar = islem.Miktar,
                        BirimFiyat = islem.BirimFiyat,
                        Tutar = islem.Tutar,
                        Tarih = islem.Tarih,
                        RunningBalance = cari.Bakiye
                    });
                }

                AddAuditLog("CariIslem", "Create", $"{cari.Ad} icin {request.Items.Count} satis kalemi eklendi.", cari.Id);
                await Context.SaveChangesAsync();
                await transaction.CommitAsync();
                await _realtimeEvents.PublishDataChangedAsync(CurrentUserId, "CariIslem", "Create", id);

                foreach (var item in createdItems)
                {
                    var matched = Context.CariIslemler.Local
                        .Where(x => x.OwnerAdminId == CurrentUserId && x.CariId == id && x.IslemTuru == "Satis")
                        .OrderByDescending(x => x.Id)
                        .FirstOrDefault(x =>
                            x.Tarih == item.Tarih &&
                            x.UrunCinsi == item.UrunCinsi &&
                            x.Tutar == item.Tutar);

                    if (matched != null)
                    {
                        item.Id = matched.Id;
                    }
                }

                return Success(createdItems, "Satis kalemleri kaydedildi.");
            }
            catch
            {
                await transaction.RollbackAsync();
                return Failure("Toplu satis kaydedilemedi.");
            }
        }

        [HttpPut("/api/mobile/islemler/{id:int}")]
        public async Task<IActionResult> UpdateTransaction(int id, [FromBody] MobileSaveTransactionRequest request)
        {
            var type = request.IslemTuru?.Trim() ?? string.Empty;
            if (!AllowedTransactionTypes.Contains(type))
            {
                return Failure("Gecersiz islem turu.");
            }

            using var transaction = await Context.Database.BeginTransactionAsync();
            try
            {
                await LockCariOfTransactionAsync(id);
                var current = await FindOwnedTransactionAsync(id);
                if (current == null)
                {
                    return Failure("Hareket bulunamadi.", StatusCodes.Status404NotFound);
                }

                var cari = await FindOwnedCariAsync(current.CariId);
                if (cari == null)
                {
                    return Failure("Cari bulunamadi.", StatusCodes.Status404NotFound);
                }

                MobileApiSupport.ReverseBalance(cari, current);

                current.IslemTuru = type;
                current.Tarih = request.Tarih == DateTime.MinValue ? current.Tarih : request.Tarih;
                current.UrunCinsi = request.UrunCinsi;
                current.Birim = request.Birim;
                current.Miktar = request.Miktar;
                current.BirimFiyat = request.BirimFiyat;
                current.Tutar = request.Tutar;
                current.Aciklama = request.Aciklama;
                current.VadeTarihi = request.VadeTarihi;

                MobileApiSupport.PrepareTransaction(current);
                if (current.Tutar <= 0)
                {
                    return Failure("Tutar sifirdan buyuk olmalidir.");
                }

                MobileApiSupport.ApplyBalance(cari, current);
                AddAuditLog("CariIslem", "Update", $"{cari.Ad} icin {current.IslemTuru} islemi guncellendi: {MobileApiSupport.DisplayText(current)}", current.Id);

                await Context.SaveChangesAsync();
                await transaction.CommitAsync();
                await _realtimeEvents.PublishDataChangedAsync(CurrentUserId, "CariIslem", "Update", current.Id);

                return Success(new MobileTransactionDetailResponse
                {
                    Id = current.Id,
                    CariId = current.CariId,
                    IslemTuru = current.IslemTuru,
                    UrunCinsi = current.UrunCinsi,
                    Birim = current.Birim,
                    Miktar = current.Miktar,
                    BirimFiyat = current.BirimFiyat,
                    Tutar = current.Tutar,
                    Aciklama = current.Aciklama,
                    VadeTarihi = current.VadeTarihi,
                    Tarih = current.Tarih,
                    RunningBalance = cari.Bakiye
                }, "Hareket guncellendi.");
            }
            catch
            {
                await transaction.RollbackAsync();
                return Failure("Hareket guncellenemedi.");
            }
        }

        [HttpDelete("/api/mobile/islemler/{id:int}")]
        public async Task<IActionResult> DeleteTransaction(int id)
        {
            using var transaction = await Context.Database.BeginTransactionAsync();
            try
            {
                await LockCariOfTransactionAsync(id);
                var islem = await FindOwnedTransactionAsync(id);
                if (islem == null)
                {
                    return Failure("Hareket bulunamadi.", StatusCodes.Status404NotFound);
                }

                var cari = await FindOwnedCariAsync(islem.CariId);
                if (cari != null)
                {
                    MobileApiSupport.ReverseBalance(cari, islem);
                }

                AddAuditLog("CariIslem", "Delete", $"{cari?.Ad ?? "Cari"} icin {islem.IslemTuru} islemi silindi: {MobileApiSupport.DisplayText(islem)}", islem.Id);
                Context.CariIslemler.Remove(islem);
                await Context.SaveChangesAsync();
                await transaction.CommitAsync();
                await _realtimeEvents.PublishDataChangedAsync(CurrentUserId, "CariIslem", "Delete", id);

                return Success("OK", "Hareket silindi.");
            }
            catch
            {
                await transaction.RollbackAsync();
                return Failure("Hareket silinemedi.");
            }
        }

        private async Task LockCariOfTransactionAsync(int islemId)
        {
            var cariId = await ScopedCariIslemler.Where(x => x.Id == islemId).Select(x => x.CariId).FirstOrDefaultAsync();
            await Context.LockCariAsync(CurrentUserId, cariId);
        }

        private async Task EnsureCategoryExistsAsync(string? ad)
        {
            ad = (ad ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(ad) || await ScopedCariKategorileri.AnyAsync(x => x.Ad == ad))
            {
                return;
            }

            Context.CariKategorileri.Add(new CariKategori
            {
                OwnerAdminId = CurrentUserId,
                Ad = ad,
                CreatedAt = DateTime.Now
            });
            await Context.SaveChangesAsync();
        }

        private async Task<List<string>> GetCategoryNamesAsync()
        {
            var defaults = await AccountGroupsAsync();
            var saved = await ScopedCariKategorileri
                .Select(x => x.Ad)
                .ToListAsync();
            var used = await ScopedCariler
                .Select(x => x.Tip)
                .Distinct()
                .ToListAsync();

            return defaults
                .Concat(saved)
                .Concat(used)
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(x => Array.IndexOf(defaults, x) == -1 ? 1 : 0)
                .ThenBy(x => Array.IndexOf(defaults, x) == -1 ? x : Array.IndexOf(defaults, x).ToString())
                .ToList();
        }
    }
}
