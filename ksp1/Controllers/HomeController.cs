using ksp1.Models;
using ksp1.Models.ViewModels;
using ksp1.Security;
using ksp1.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace ksp1.Controllers
{
    [Authorize]
    [AutoValidateAntiforgeryToken]
    public class HomeController : Controller
    {
        private static readonly HazirKalemSecenekViewModel[] DefaultItemOptions =
        {
            new() { Ad = "Hizmet", VarsayilanBirim = "Adet" },
            new() { Ad = "Paket", VarsayilanBirim = "Paket" },
            new() { Ad = "Nakliye", VarsayilanBirim = "Adet" },
            new() { Ad = "Parca", VarsayilanBirim = "Adet" },
            new() { Ad = "Sarf Malzemesi", VarsayilanBirim = "Adet" },
            new() { Ad = "Danismanlik", VarsayilanBirim = "Saat" }
        };

        private static readonly string[] DefaultUnits =
        {
            "Adet",
            "Kg",
            "Litre",
            "Paket",
            "Koli",
            "Metre",
            "Saat"
        };

        private readonly Context _context;
        private readonly IRealtimeEventService _realtimeEvents;
        private readonly ILogger<HomeController> _logger;

        public HomeController(Context context, IRealtimeEventService realtimeEvents, ILogger<HomeController> logger)
        {
            _context = context;
            _realtimeEvents = realtimeEvents;
            _logger = logger;
        }

        private int CurrentUserId
        {
            get
            {
                var value = User.FindFirstValue(ClaimTypes.NameIdentifier);
                return int.TryParse(value, out var id) ? id : 0;
            }
        }

        private bool IsAdmin => User.IsInRole(AppRoles.Admin);

        private IQueryable<Cari> ScopedCariler => _context.Cariler.Where(x => x.OwnerAdminId == CurrentUserId);

        private IQueryable<CariIslem> ScopedCariIslemler => _context.CariIslemler.Where(x => x.OwnerAdminId == CurrentUserId);

        private IQueryable<Gider> ScopedGiderler => _context.Giderler.Where(x => x.OwnerAdminId == CurrentUserId);

        private IQueryable<HazirUrun> ScopedHazirUrunler => _context.HazirUrunler.Where(x => x.OwnerAdminId == CurrentUserId);

        private IQueryable<AuditLog> ScopedAuditLogs => _context.AuditLogs.Where(x => x.OwnerAdminId == CurrentUserId);

        private IQueryable<Cari> VisibleCariler => ScopedCariler;

        private IQueryable<CariIslem> VisibleCariIslemler => ScopedCariIslemler;

        private IQueryable<AuditLog> VisibleAuditLogs => IsAdmin ? _context.AuditLogs : ScopedAuditLogs;

        private IQueryable<CariKategori> ScopedCariKategorileri => _context.CariKategorileri.Where(x => x.OwnerAdminId == CurrentUserId);

        private IQueryable<CariKategori> VisibleCariKategorileri => ScopedCariKategorileri;

        public async Task<IActionResult> Index()
        {
            var bireyselAlacak = await VisibleCariler
                .Where(x => x.Tip == "Bireysel" && x.Borc > x.Alacak)
                .SumAsync(x => x.Borc - x.Alacak);
            ViewBag.BireyselAlacak = bireyselAlacak;

            var kurumsalAlacak = await VisibleCariler
                .Where(x => x.Tip == "Kurumsal" && x.Borc > x.Alacak)
                .SumAsync(x => x.Borc - x.Alacak);
            ViewBag.KurumsalAlacak = kurumsalAlacak;

            var tedarikciBorc = await VisibleCariler
                .Where(x => x.Tip == "Tedarikci" && x.Alacak > x.Borc)
                .SumAsync(x => x.Alacak - x.Borc);
            ViewBag.TedarikciBorc = tedarikciBorc;
            var netDurum = bireyselAlacak + kurumsalAlacak - tedarikciBorc;

            ViewBag.ToplamCari = await VisibleCariler.CountAsync();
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

            ViewBag.SonIslemler = sonIslemler;
            ViewBag.SonCrudIslemleri = sonCrudIslemleri;
            ViewBag.CanSeeAllUserActivity = IsAdmin;
            ViewBag.ChartLabels = new[] { "Bireysel", "Kurumsal", "Tedarikci" };
            ViewBag.ChartValues = new[] { bireyselAlacak, kurumsalAlacak, tedarikciBorc };
            ViewBag.ChartNet = netDurum;

            var today = DateTime.Today;
            var monthStart = new DateTime(today.Year, today.Month, 1);
            var monthlyTotals = await VisibleCariIslemler
                .Where(x => x.Tarih.Date >= monthStart)
                .GroupBy(x => x.IslemTuru)
                .Select(x => new { Type = x.Key, Total = x.Sum(i => i.Tutar) })
                .AsNoTracking()
                .ToDictionaryAsync(x => x.Type, x => x.Total);
            ViewBag.MonthlyChartLabels = new[] { "Satis", "Alis", "Tahsilat", "Odeme" };
            ViewBag.MonthlyChartValues = new[]
            {
                monthlyTotals.GetValueOrDefault("Satis"),
                monthlyTotals.GetValueOrDefault("Alis"),
                monthlyTotals.GetValueOrDefault("Tahsilat"),
                monthlyTotals.GetValueOrDefault("Odeme")
            };

            var expenseTotals = await ScopedGiderler
                .Where(x => x.Tarih.Date >= monthStart)
                .GroupBy(x => x.Tur)
                .Select(x => new { Category = x.Key, Total = x.Sum(g => g.Tutar) })
                .OrderByDescending(x => x.Total)
                .Take(6)
                .AsNoTracking()
                .ToListAsync();
            ViewBag.ExpenseChartLabels = expenseTotals.Select(x => x.Category).ToArray();
            ViewBag.ExpenseChartValues = expenseTotals.Select(x => x.Total).ToArray();
            ViewBag.MonthlyExpenseTotal = expenseTotals.Sum(x => x.Total);

            var ownerIds = sonIslemler
                .Select(x => x.OwnerAdminId)
                .Concat(sonCrudIslemleri.Select(x => x.OwnerAdminId))
                .Distinct()
                .ToList();
            ViewBag.ActivityUserNames = await _context.Admins
                .Where(x => ownerIds.Contains(x.Id))
                .AsNoTracking()
                .ToDictionaryAsync(x => x.Id, x => x.KullaniciAdi);

            var alisIslemleri = await VisibleCariIslemler
                .Include(x => x.Cari)
                .Where(x => x.IslemTuru == "Alis" || x.IslemTuru == "OdemePlani")
                .OrderByDescending(x => x.Tarih)
                .Take(250)
                .AsNoTracking()
                .ToListAsync();

            ViewBag.YaklasanOdemeler = alisIslemleri
                .Where(x =>
                {
                    var dueDate = GetDueDate(x);
                    return dueDate.Date >= today && dueDate.Date <= today.AddDays(7);
                })
                .OrderBy(GetDueDate)
                .ToList();
            ViewBag.GecikenOdemeler = alisIslemleri
                .Where(x => GetDueDate(x).Date < today)
                .OrderBy(GetDueDate)
                .ToList();

            return View();
        }

        public async Task<IActionResult> CariListesi(string? tip)
        {
            var kategoriler = await GetCategoryNamesAsync();
            tip = string.IsNullOrWhiteSpace(tip) ? kategoriler.FirstOrDefault() ?? "Bireysel" : tip.Trim();

            var list = await VisibleCariler
                .Where(x => x.Tip == tip)
                .OrderByDescending(x => x.KayitTarihi)
                .AsNoTracking()
                .ToListAsync();

            ViewBag.Kategori = tip;
            ViewBag.Kategoriler = kategoriler;
            return View(list);
        }

        [HttpPost]
        public async Task<IActionResult> SaveCariKategori(string ad)
        {
            ad = (ad ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(ad))
            {
                return Json(new { success = false, message = "Kategori adi zorunludur." });
            }

            var exists = await ScopedCariKategorileri.AnyAsync(x => x.Ad == ad)
                || await ScopedCariler.AnyAsync(x => x.Tip == ad);
            if (exists)
            {
                return Json(new { success = true });
            }

            _context.CariKategorileri.Add(new CariKategori
            {
                OwnerAdminId = CurrentUserId,
                Ad = ad,
                CreatedAt = DateTime.Now
            });
            AddAuditLog("CariKategori", "Create", $"{ad} cari kategorisi olusturuldu.");
            await _context.SaveChangesAsync();
            await _realtimeEvents.PublishDataChangedAsync(CurrentUserId, "CariKategori", "Create");

            return Json(new { success = true });
        }

        [HttpPost]
        public async Task<IActionResult> SaveCari(Cari cari)
        {
            if (!ModelState.IsValid)
            {
                return Json(new { success = false, message = "Eksik veya hatali bilgi girdiniz." });
            }

            try
            {
                var isNew = cari.Id == 0;
                if (isNew)
                {
                    cari.OwnerAdminId = CurrentUserId;
                    cari.KayitTarihi = DateTime.Now;
                    cari.Borc = 0;
                    cari.Alacak = 0;
                    _context.Cariler.Add(cari);
                    AddAuditLog("Cari", "Create", $"{cari.Ad} adli cari olusturuldu.");
                }
                else
                {
                    var current = await ScopedCariler.FirstOrDefaultAsync(x => x.Id == cari.Id);
                    if (current == null)
                    {
                        return Json(new { success = false, message = "Kayit bulunamadi." });
                    }

                    current.Ad = cari.Ad;
                    current.Telefon = cari.Telefon;
                    current.Adres = cari.Adres;
                    current.Tip = cari.Tip;
                    AddAuditLog("Cari", "Update", $"{current.Ad} carisi guncellendi.", current.Id);
                }

                await _context.SaveChangesAsync();
                await EnsureCategoryExistsAsync(cari.Tip);
                await _realtimeEvents.PublishDataChangedAsync(CurrentUserId, "Cari", isNew ? "Create" : "Update", cari.Id);
                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Cari kaydi yapilamadi. UserId: {UserId}, CariId: {CariId}, Tip: {Tip}", CurrentUserId, cari.Id, cari.Tip);
                return Json(new { success = false, message = "Sistemsel bir hata olustu." });
            }
        }

        [HttpPost]
        public async Task<IActionResult> DeleteCari(int id)
        {
            try
            {
                var cari = await ScopedCariler.FirstOrDefaultAsync(x => x.Id == id);
                if (cari == null)
                {
                    return Json(new { success = false, message = "Kayit bulunamadi." });
                }

                AddAuditLog("Cari", "Delete", $"{cari.Ad} carisi silindi.", cari.Id);
                _context.Cariler.Remove(cari);
                await _context.SaveChangesAsync();
                await _realtimeEvents.PublishDataChangedAsync(CurrentUserId, "Cari", "Delete", id);
                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Cari silinemedi. UserId: {UserId}, CariId: {CariId}", CurrentUserId, id);
                return Json(new { success = false, message = "Silme islemi basarisiz. Bagli hareketler olabilir." });
            }
        }

        public async Task<IActionResult> CariDetay(int id)
        {
            var cari = await VisibleCariler
                .Include(x => x.Islemler)
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == id);

            if (cari == null)
            {
                return RedirectToAction("Index");
            }

            ViewBag.HazirKalemler = await BuildReadyItemsAsync();
            ViewBag.Birimler = DefaultUnits.ToList();
            return View(cari);
        }

        [HttpPost]
        public async Task<IActionResult> AddHazirUrun(string ad, string? varsayilanBirim)
        {
            ad = (ad ?? string.Empty).Trim();
            varsayilanBirim = CleanText(varsayilanBirim);

            if (string.IsNullOrWhiteSpace(ad))
            {
                return Json(new { success = false, message = "Urun adi zorunludur." });
            }

            var existing = await ScopedHazirUrunler
                .FirstOrDefaultAsync(x => x.Ad.ToLower() == ad.ToLower());

            if (existing != null)
            {
                return Json(new
                {
                    success = true,
                    message = "Bu urun zaten hazir listede var.",
                    item = new { name = existing.Ad, unit = existing.VarsayilanBirim ?? "Adet" }
                });
            }

            var item = new HazirUrun
            {
                OwnerAdminId = CurrentUserId,
                Ad = ad,
                VarsayilanBirim = string.IsNullOrWhiteSpace(varsayilanBirim) ? "Adet" : varsayilanBirim
            };

            _context.HazirUrunler.Add(item);
            AddAuditLog("HazirUrun", "Create", $"{item.Ad} hazir urunu eklendi.");
            await _context.SaveChangesAsync();

            return Json(new
            {
                success = true,
                item = new { name = item.Ad, unit = item.VarsayilanBirim ?? "Adet" }
            });
        }

        [HttpPost]
        public async Task<IActionResult> AddCokluIslem([FromBody] List<CariIslem>? islemler)
        {
            if (islemler == null || !islemler.Any())
            {
                return Json(new { success = false, message = "En az bir hareket eklemelisiniz." });
            }

            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var cariId = islemler.First().CariId;
                var cari = await ScopedCariler.FirstOrDefaultAsync(x => x.Id == cariId);
                if (cari == null)
                {
                    return Json(new { success = false, message = "Cari bulunamadi." });
                }

                foreach (var islem in islemler)
                {
                    islem.OwnerAdminId = CurrentUserId;
                    PrepareTransaction(islem);
                    _context.CariIslemler.Add(islem);
                    ApplyBalance(cari, islem);
                }

                AddAuditLog("CariIslem", "Create", $"{cari.Ad} icin {islemler.Count} satis kalemi eklendi.", cari.Id);
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();
                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Toplu cari islemi eklenemedi. UserId: {UserId}, CariId: {CariId}", CurrentUserId, islemler?.FirstOrDefault()?.CariId);
                await transaction.RollbackAsync();
                return Json(new { success = false, message = "Toplu kayit olusturulamadi." });
            }
        }

        [HttpPost]
        public async Task<IActionResult> AddIslem(CariIslem islem)
        {
            if (islem == null || islem.CariId == 0)
            {
                return Json(new { success = false, message = "Gecersiz islem verisi." });
            }

            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var cari = await ScopedCariler.FirstOrDefaultAsync(x => x.Id == islem.CariId);
                if (cari == null)
                {
                    return Json(new { success = false, message = "Cari bulunamadi." });
                }

                islem.OwnerAdminId = CurrentUserId;
                PrepareTransaction(islem);
                _context.CariIslemler.Add(islem);
                ApplyBalance(cari, islem);

                AddAuditLog("CariIslem", "Create", $"{cari.Ad} icin {islem.IslemTuru} islemi eklendi: {DisplayText(islem)}", cari.Id);
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();
                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Cari islemi eklenemedi. UserId: {UserId}, CariId: {CariId}, Tur: {IslemTuru}", CurrentUserId, islem.CariId, islem.IslemTuru);
                await transaction.RollbackAsync();
                return Json(new { success = false, message = "Islem kaydedilemedi." });
            }
        }

        [HttpPost]
        public async Task<IActionResult> UpdateIslem(CariIslem islem)
        {
            if (islem == null || islem.Id == 0 || islem.CariId == 0)
            {
                return Json(new { success = false, message = "Gecersiz guncelleme verisi." });
            }

            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var current = await ScopedCariIslemler.FirstOrDefaultAsync(x => x.Id == islem.Id);

                if (current == null)
                {
                    return Json(new { success = false, message = "Kayit bulunamadi." });
                }

                var cari = await ScopedCariler.FirstOrDefaultAsync(x => x.Id == current.CariId);
                if (cari == null)
                {
                    return Json(new { success = false, message = "Kayit bulunamadi." });
                }

                ReverseBalance(cari, current);

                current.IslemTuru = islem.IslemTuru;
                current.Tarih = islem.Tarih == DateTime.MinValue ? current.Tarih : islem.Tarih;
                current.UrunCinsi = CleanText(islem.UrunCinsi);
                current.Birim = CleanText(islem.Birim);
                current.Miktar = islem.Miktar;
                current.BirimFiyat = islem.BirimFiyat;
                current.Tutar = ResolveTotal(islem);
                current.Aciklama = CleanText(islem.Aciklama);
                current.VadeTarihi = islem.IslemTuru == "Alis" ? islem.VadeTarihi : null;

                PrepareTransaction(current);
                ApplyBalance(cari, current);

                AddAuditLog("CariIslem", "Update", $"{cari.Ad} icin {current.IslemTuru} islemi guncellendi: {DisplayText(current)}", current.Id);
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();
                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Cari islemi guncellenemedi. UserId: {UserId}, IslemId: {IslemId}", CurrentUserId, islem.Id);
                await transaction.RollbackAsync();
                return Json(new { success = false, message = "Guncelleme yapilamadi." });
            }
        }

        [HttpPost]
        public async Task<IActionResult> DeleteIslem(int id)
        {
            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var islem = await ScopedCariIslemler.FirstOrDefaultAsync(x => x.Id == id);
                if (islem == null)
                {
                    return Json(new { success = false, message = "Kayit bulunamadi." });
                }

                var cari = await ScopedCariler.FirstOrDefaultAsync(x => x.Id == islem.CariId);
                if (cari != null)
                {
                    ReverseBalance(cari, islem);
                }

                AddAuditLog("CariIslem", "Delete", $"{cari?.Ad ?? "Cari"} icin {islem.IslemTuru} islemi silindi: {DisplayText(islem)}", islem.Id);
                _context.CariIslemler.Remove(islem);
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();
                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Cari islemi silinemedi. UserId: {UserId}, IslemId: {IslemId}", CurrentUserId, id);
                await transaction.RollbackAsync();
                return Json(new { success = false, message = "Silme islemi basarisiz." });
            }
        }

        public async Task<IActionResult> Gider(string? kategori)
        {
            var today = DateTime.Today;
            var monthStart = new DateTime(today.Year, today.Month, 1);
            kategori = string.IsNullOrWhiteSpace(kategori) || kategori == "Hepsi" ? null : kategori.Trim();

            var tumKategoriler = await ScopedGiderler
                .Select(x => x.Tur)
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Distinct()
                .OrderBy(x => x)
                .AsNoTracking()
                .ToListAsync();

            var giderQuery = ScopedGiderler;
            if (!string.IsNullOrWhiteSpace(kategori))
            {
                giderQuery = giderQuery.Where(x => x.Tur == kategori);
            }

            ViewBag.SeciliKategori = kategori ?? "Hepsi";
            ViewBag.TumKategoriler = tumKategoriler;
            ViewBag.Gunluk = await giderQuery.Where(x => x.Tarih.Date == today).SumAsync(x => (decimal?)x.Tutar) ?? 0;
            ViewBag.Aylik = await giderQuery.Where(x => x.Tarih.Month == today.Month && x.Tarih.Year == today.Year).SumAsync(x => (decimal?)x.Tutar) ?? 0;
            ViewBag.Yillik = await giderQuery.Where(x => x.Tarih.Year == today.Year).SumAsync(x => (decimal?)x.Tutar) ?? 0;
            var kategoriOzetleri = await giderQuery
                .Where(x => x.Tarih.Date >= monthStart)
                .GroupBy(x => x.Tur)
                .Select(x => new
                {
                    Tur = x.Key,
                    Toplam = x.Sum(g => g.Tutar),
                    Adet = x.Count()
                })
                .OrderByDescending(x => x.Toplam)
                .AsNoTracking()
                .ToListAsync();
            ViewBag.KategoriOzetleri = kategoriOzetleri;
            ViewBag.GiderChartLabels = kategoriOzetleri.Select(x => x.Tur).ToArray();
            ViewBag.GiderChartValues = kategoriOzetleri.Select(x => x.Toplam).ToArray();

            return View(await giderQuery
                .OrderByDescending(x => x.Tarih)
                .AsNoTracking()
                .ToListAsync());
        }

        [HttpPost]
        public async Task<IActionResult> AddGider(Gider gider)
        {
            gider.OwnerAdminId = CurrentUserId;
            gider.Tarih = gider.Tarih == DateTime.MinValue ? DateTime.Now : gider.Tarih;
            _context.Giderler.Add(gider);
            AddAuditLog("Gider", "Create", $"{gider.Tur} gideri eklendi: {gider.Tutar:N2} TL");
            await _context.SaveChangesAsync();
            return RedirectToAction("Gider");
        }

        [HttpPost]
        public async Task<IActionResult> DeleteGider(int id)
        {
            var gider = await ScopedGiderler.FirstOrDefaultAsync(x => x.Id == id);
            if (gider == null)
            {
                return Json(new { success = false });
            }

            AddAuditLog("Gider", "Delete", $"{gider.Tur} gideri silindi: {gider.Tutar:N2} TL", gider.Id);
            _context.Giderler.Remove(gider);
            await _context.SaveChangesAsync();
            return Json(new { success = true });
        }

        public async Task<IActionResult> Raporlar()
        {
            var cariler = await VisibleCariler
                .OrderBy(x => x.Tip)
                .ThenBy(x => x.Ad)
                .AsNoTracking()
                .ToListAsync();

            var today = DateTime.Today;
            var monthStart = new DateTime(today.Year, today.Month, 1);
            var raporIslemleri = await VisibleCariIslemler
                .Include(x => x.Cari)
                .Where(x => x.Tarih.Date >= monthStart)
                .AsNoTracking()
                .ToListAsync();
            var kategoriSirasi = new[] { "Bireysel", "Kurumsal", "Tedarikci" };
            var gunlukRapor = BuildPeriodReports(raporIslemleri.Where(x => x.Tarih.Date == today), x => x.Cari?.Tip ?? "Diger");
            var aylikRapor = BuildPeriodReports(raporIslemleri, x => x.Cari?.Tip ?? "Diger");

            var model = new RaporlarViewModel
            {
                ToplamCariSayisi = cariler.Count,
                ToplamBorc = cariler.Sum(x => x.Borc),
                ToplamAlacak = cariler.Sum(x => x.Alacak),
                NetBakiye = cariler.Sum(x => x.Bakiye),
                GunlukIslemRaporu = gunlukRapor,
                AylikIslemRaporu = aylikRapor,
                Kategoriler = cariler
                    .GroupBy(x => x.Tip)
                    .OrderBy(x =>
                    {
                        var index = Array.IndexOf(kategoriSirasi, x.Key);
                        return index == -1 ? int.MaxValue : index;
                    })
                    .ThenBy(x => x.Key)
                    .Select(grup => new KategoriRaporuViewModel
                    {
                        Kategori = grup.Key,
                        CariSayisi = grup.Count(),
                        ToplamBorc = grup.Sum(x => x.Borc),
                        ToplamAlacak = grup.Sum(x => x.Alacak),
                        NetBakiye = grup.Sum(x => x.Bakiye),
                        GunlukSatis = gunlukRapor.FirstOrDefault(x => x.Donem == grup.Key)?.Satis ?? 0,
                        GunlukAlis = gunlukRapor.FirstOrDefault(x => x.Donem == grup.Key)?.Alis ?? 0,
                        AylikSatis = aylikRapor.FirstOrDefault(x => x.Donem == grup.Key)?.Satis ?? 0,
                        AylikAlis = aylikRapor.FirstOrDefault(x => x.Donem == grup.Key)?.Alis ?? 0,
                        Cariler = grup.Select(x => new CariRaporSatiriViewModel
                        {
                            Id = x.Id,
                            Ad = x.Ad,
                            Telefon = x.Telefon,
                            Adres = x.Adres,
                            Borc = x.Borc,
                            Alacak = x.Alacak,
                            Bakiye = x.Bakiye
                        }).ToList()
                    })
                    .ToList()
            };

            return View(model);
        }

        public async Task<IActionResult> OdemeTakvimi(int? year, int? month)
        {
            var model = await BuildPaymentCalendarModel(year, month);
            ViewBag.ManualPlanCariler = await ScopedCariler
                .OrderBy(x => x.Ad)
                .AsNoTracking()
                .ToListAsync();
            return View(model);
        }

        public IActionResult Hakkimizda()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> AddOdemePlani(int cariId, DateTime vadeTarihi, decimal tutar, string? aciklama)
        {
            if (cariId <= 0 || tutar <= 0 || vadeTarihi == DateTime.MinValue)
            {
                TempData["OdemePlanHata"] = "Cari, tarih ve tutar bilgisi zorunludur.";
                return RedirectToAction(nameof(OdemeTakvimi));
            }

            var cari = await ScopedCariler.FirstOrDefaultAsync(x => x.Id == cariId);
            if (cari == null)
            {
                TempData["OdemePlanHata"] = "Cari bulunamadi.";
                return RedirectToAction(nameof(OdemeTakvimi));
            }

            var plan = new CariIslem
            {
                CariId = cari.Id,
                OwnerAdminId = CurrentUserId,
                IslemTuru = "OdemePlani",
                UrunCinsi = "Odeme plani",
                VadeTarihi = vadeTarihi,
                Tutar = tutar,
                Aciklama = CleanText(aciklama) ?? "Odeme plani",
                Tarih = DateTime.Now
            };

            _context.CariIslemler.Add(plan);
            AddAuditLog("OdemePlani", "Create", $"{cari.Ad} icin manuel odeme plani eklendi: {tutar:N2} TL", cari.Id);
            await _context.SaveChangesAsync();
            await _realtimeEvents.PublishDataChangedAsync(CurrentUserId, "OdemePlani", "Create", plan.Id);

            TempData["OdemePlanBasari"] = "Odeme plani eklendi.";
            return RedirectToAction(nameof(OdemeTakvimi), new { year = vadeTarihi.Year, month = vadeTarihi.Month });
        }

        [HttpGet]
        public async Task<IActionResult> GetCalendarEvents(string? filter)
        {
            filter ??= "all";
            var events = new List<object>();

            var plannedPayments = await VisibleCariIslemler
                .Include(x => x.Cari)
                .Where(x => x.IslemTuru == "Alis" || x.IslemTuru == "OdemePlani")
                .AsNoTracking()
                .ToListAsync();

            var paidPayments = await VisibleCariIslemler
                .Include(x => x.Cari)
                .Where(x => x.IslemTuru == "Odeme")
                .AsNoTracking()
                .ToListAsync();

            if (filter == "all" || filter == "planned")
            {
                events.AddRange(plannedPayments.Select(x => new
                {
                    id = x.Id,
                    title = $"Planlanan Odeme: {x.Cari?.Ad}",
                    start = GetDueDate(x).ToString("yyyy-MM-dd"),
                    backgroundColor = "#f59e0b",
                    borderColor = "#f59e0b"
                }));

            }

            if (filter == "all" || filter == "paid")
            {
                events.AddRange(paidPayments.Select(x => new
                {
                    id = x.Id,
                    title = $"Gerceklesen Odeme: {x.Cari?.Ad}",
                    start = x.Tarih.ToString("yyyy-MM-dd"),
                    backgroundColor = "#10b981",
                    borderColor = "#10b981"
                }));
            }

            return Json(events);
        }

        private async Task<List<HazirKalemSecenekViewModel>> BuildReadyItemsAsync()
        {
            var readyItems = new Dictionary<string, HazirKalemSecenekViewModel>(StringComparer.OrdinalIgnoreCase);

            foreach (var item in DefaultItemOptions)
            {
                readyItems[item.Ad] = new HazirKalemSecenekViewModel
                {
                    Ad = item.Ad,
                    VarsayilanBirim = item.VarsayilanBirim
                };
            }

            var savedItems = await ScopedHazirUrunler
                .OrderBy(x => x.Ad)
                .AsNoTracking()
                .ToListAsync();

            foreach (var item in savedItems)
            {
                readyItems[item.Ad] = new HazirKalemSecenekViewModel
                {
                    Ad = item.Ad,
                    VarsayilanBirim = item.VarsayilanBirim
                };
            }

            var usedItems = await ScopedCariIslemler
                .Where(x => (x.IslemTuru == "Satis" || x.IslemTuru == "Alis") && !string.IsNullOrWhiteSpace(x.UrunCinsi))
                .GroupBy(x => x.UrunCinsi!)
                .Select(grup => new HazirKalemSecenekViewModel
                {
                    Ad = grup.Key,
                    VarsayilanBirim = grup
                        .Where(x => !string.IsNullOrWhiteSpace(x.Birim))
                        .Select(x => x.Birim)
                        .FirstOrDefault()
                })
                .ToListAsync();

            foreach (var item in usedItems)
            {
                if (!readyItems.ContainsKey(item.Ad))
                {
                    readyItems[item.Ad] = item;
                }
            }

            return readyItems.Values
                .OrderBy(x => x.Ad)
                .ToList();
        }

        private async Task<OdemeTakvimiViewModel> BuildPaymentCalendarModel(int? year, int? month)
        {
            var baseDate = new DateTime(year ?? DateTime.Today.Year, month ?? DateTime.Today.Month, 1);
            var monthStart = new DateTime(baseDate.Year, baseDate.Month, 1);
            var monthEnd = monthStart.AddMonths(1).AddDays(-1);
            var today = DateTime.Today;

            var plannedPayments = await VisibleCariIslemler
                .Include(x => x.Cari)
                .Where(x => x.IslemTuru == "Alis" || x.IslemTuru == "OdemePlani")
                .AsNoTracking()
                .ToListAsync();

            var plannedEvents = plannedPayments
                .Select(x => new OdemeTakvimiEventViewModel
                {
                    Id = x.Id,
                    CariId = x.CariId,
                    CariAd = x.Cari?.Ad ?? "Cari",
                    Title = x.IslemTuru == "OdemePlani" ? "Manuel Odeme Plani" : "Planlanan Odeme",
                    Detail = DisplayText(x),
                    Date = GetDueDate(x),
                    Amount = x.Tutar,
                    EventType = "Planned",
                    Status = GetDueDate(x).Date < today ? "Gecikmis" : "Beklemede",
                    IsManualPlan = x.IslemTuru == "OdemePlani"
                })
                .ToList();

            var paidPayments = await VisibleCariIslemler
                .Include(x => x.Cari)
                .Where(x => x.IslemTuru == "Odeme")
                .AsNoTracking()
                .ToListAsync();

            var paidEvents = paidPayments
                .Select(x => new OdemeTakvimiEventViewModel
                {
                    Id = x.Id,
                    CariId = x.CariId,
                    CariAd = x.Cari?.Ad ?? "Cari",
                    Title = "Gerceklesen Odeme",
                    Detail = DisplayText(x),
                    Date = x.Tarih,
                    Amount = x.Tutar,
                    EventType = "Paid",
                    Status = "Tamamlandi"
                })
                .ToList();

            return new OdemeTakvimiViewModel
            {
                Year = monthStart.Year,
                Month = monthStart.Month,
                MonthLabel = monthStart.ToString("MMMM yyyy"),
                PlannedThisMonthTotal = plannedEvents.Where(x => x.Date.Date >= monthStart && x.Date.Date <= monthEnd).Sum(x => x.Amount),
                PaidThisMonthTotal = paidEvents.Where(x => x.Date.Date >= monthStart && x.Date.Date <= monthEnd).Sum(x => x.Amount),
                OverdueTotal = plannedEvents.Where(x => x.Date.Date < today).Sum(x => x.Amount),
                UpcomingWeekTotal = plannedEvents.Where(x => x.Date.Date >= today && x.Date.Date <= today.AddDays(7)).Sum(x => x.Amount),
                Events = plannedEvents
                    .Where(x => x.Date.Date >= monthStart && x.Date.Date <= monthEnd)
                    .Concat(paidEvents.Where(x => x.Date.Date >= monthStart && x.Date.Date <= monthEnd))
                    .OrderBy(x => x.Date)
                    .ThenBy(x => x.CariAd)
                    .ToList(),
                UpcomingPayments = plannedEvents
                    .Where(x => x.Date.Date >= today)
                    .OrderBy(x => x.Date)
                    .Take(8)
                    .ToList(),
                OverduePayments = plannedEvents
                    .Where(x => x.Date.Date < today)
                    .OrderBy(x => x.Date)
                    .Take(8)
                    .ToList(),
                RecentPayments = paidEvents
                    .OrderByDescending(x => x.Date)
                    .Take(8)
                    .ToList()
            };
        }

        private static List<DonemIslemRaporuViewModel> BuildPeriodReports(IEnumerable<CariIslem> islemler, Func<CariIslem, string> groupSelector)
        {
            return islemler
                .GroupBy(groupSelector)
                .Select(grup => new DonemIslemRaporuViewModel
                {
                    Donem = string.IsNullOrWhiteSpace(grup.Key) ? "Diger" : grup.Key,
                    Satis = grup.Where(x => x.IslemTuru == "Satis").Sum(x => x.Tutar),
                    Alis = grup.Where(x => x.IslemTuru == "Alis").Sum(x => x.Tutar),
                    Tahsilat = grup.Where(x => x.IslemTuru == "Tahsilat").Sum(x => x.Tutar),
                    Odeme = grup.Where(x => x.IslemTuru == "Odeme").Sum(x => x.Tutar)
                })
                .OrderBy(x => x.Donem)
                .ToList();
        }

        private void AddAuditLog(string entityName, string actionType, string description, int? entityId = null)
        {
            _context.AuditLogs.Add(new AuditLog
            {
                OwnerAdminId = CurrentUserId,
                EntityName = entityName,
                ActionType = actionType,
                Description = description,
                EntityId = entityId,
                UserName = User.Identity?.Name,
                CreatedAt = DateTime.Now
            });
        }

        private static void ApplyBalance(Cari cari, CariIslem islem)
        {
            switch (islem.IslemTuru)
            {
                case "Satis":
                case "BorcEkle":
                case "Odeme":
                    cari.Borc += islem.Tutar;
                    break;
                case "Tahsilat":
                case "Alis":
                    cari.Alacak += islem.Tutar;
                    break;
            }
        }

        private static void ReverseBalance(Cari cari, CariIslem islem)
        {
            switch (islem.IslemTuru)
            {
                case "Satis":
                case "BorcEkle":
                case "Odeme":
                    cari.Borc -= islem.Tutar;
                    break;
                case "Tahsilat":
                case "Alis":
                    cari.Alacak -= islem.Tutar;
                    break;
            }
        }

        private static void PrepareTransaction(CariIslem islem)
        {
            islem.Tarih = islem.Tarih == DateTime.MinValue ? DateTime.Now : islem.Tarih;
            islem.UrunCinsi = CleanText(islem.UrunCinsi);
            islem.Birim = CleanText(islem.Birim);
            islem.Aciklama = CleanText(islem.Aciklama);
            islem.Tutar = ResolveTotal(islem);

            if (islem.IslemTuru != "Alis" && islem.IslemTuru != "OdemePlani")
            {
                islem.VadeTarihi = null;
            }

            if (islem.Tutar > 0 && islem.Miktar > 0 && islem.BirimFiyat <= 0)
            {
                islem.BirimFiyat = islem.Tutar / islem.Miktar;
            }
        }

        private static decimal ResolveTotal(CariIslem islem)
        {
            if (islem.Tutar > 0)
            {
                return islem.Tutar;
            }

            if (islem.Miktar > 0 && islem.BirimFiyat > 0)
            {
                return islem.Miktar * islem.BirimFiyat;
            }

            return 0;
        }

        private static string? CleanText(string? text)
        {
            return string.IsNullOrWhiteSpace(text) ? null : text.Trim();
        }

        private static string DisplayText(CariIslem islem)
        {
            if (!string.IsNullOrWhiteSpace(islem.UrunCinsi))
            {
                return islem.UrunCinsi;
            }

            if (!string.IsNullOrWhiteSpace(islem.Aciklama))
            {
                return islem.Aciklama.Contains("|VADE:")
                    ? islem.Aciklama.Split("|VADE:")[0]
                    : islem.Aciklama;
            }

            return "-";
        }

        private static DateTime GetDueDate(CariIslem islem)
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

        private async Task EnsureCategoryExistsAsync(string? ad)
        {
            ad = (ad ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(ad))
            {
                return;
            }

            var exists = await ScopedCariKategorileri.AnyAsync(x => x.Ad == ad);
            if (exists)
            {
                return;
            }

            _context.CariKategorileri.Add(new CariKategori
            {
                OwnerAdminId = CurrentUserId,
                Ad = ad,
                CreatedAt = DateTime.Now
            });
            await _context.SaveChangesAsync();
        }

        private async Task<List<string>> GetCategoryNamesAsync()
        {
            var defaults = new[] { "Bireysel", "Kurumsal", "Tedarikci" };
            var saved = await VisibleCariKategorileri
                .Select(x => x.Ad)
                .ToListAsync();
            var used = await VisibleCariler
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
