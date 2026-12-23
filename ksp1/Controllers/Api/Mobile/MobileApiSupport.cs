using System.Globalization;
using ksp1.Models.ApiResponses;
using ksp1.Models.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace ksp1.Models
{
    public static class MobileApiSupport
    {
        private static readonly CultureInfo TurkishCulture = new("tr-TR");

        private static readonly HazirKalemSecenekViewModel[] DefaultItemOptions =
        {
            new() { Ad = "Hizmet", VarsayilanBirim = "Adet" },
            new() { Ad = "Paket", VarsayilanBirim = "Paket" },
            new() { Ad = "Nakliye", VarsayilanBirim = "Adet" },
            new() { Ad = "Parca", VarsayilanBirim = "Adet" },
            new() { Ad = "Sarf Malzemesi", VarsayilanBirim = "Adet" },
            new() { Ad = "Danismanlik", VarsayilanBirim = "Saat" }
        };

        public static readonly string[] DefaultUnits =
        {
            "Adet",
            "Kg",
            "Litre",
            "Paket",
            "Koli",
            "Metre",
            "Saat"
        };

        public static MobileSessionResponse MapSession(Admin admin)
        {
            return new MobileSessionResponse
            {
                UserId = admin.Id,
                Username = admin.KullaniciAdi,
                Role = string.IsNullOrWhiteSpace(admin.Rol) ? "Admin" : admin.Rol,
                AccountTable = "Admins"
            };
        }

        public static MobileSessionResponse MapSession(User user)
        {
            return new MobileSessionResponse
            {
                UserId = user.Id,
                Username = user.Username,
                Role = string.IsNullOrWhiteSpace(user.Role) ? "User" : user.Role,
                AccountTable = "Users"
            };
        }

        public static MobileCariListItemResponse MapCari(Cari cari)
        {
            return new MobileCariListItemResponse
            {
                Id = cari.Id,
                Tip = cari.Tip,
                Ad = cari.Ad,
                Telefon = cari.Telefon,
                Adres = cari.Adres,
                Borc = cari.Borc,
                Alacak = cari.Alacak,
                Bakiye = cari.Bakiye,
                KayitTarihi = cari.KayitTarihi
            };
        }

        public static MobileAuditLogResponse MapAudit(AuditLog log)
        {
            return new MobileAuditLogResponse
            {
                Id = log.Id,
                EntityName = log.EntityName,
                ActionType = log.ActionType,
                Description = log.Description,
                UserName = log.UserName,
                CreatedAt = log.CreatedAt
            };
        }

        public static MobileTransactionListItemResponse MapTransactionListItem(CariIslem islem)
        {
            return new MobileTransactionListItemResponse
            {
                Id = islem.Id,
                CariId = islem.CariId,
                CariAd = islem.Cari?.Ad ?? "Cari",
                IslemTuru = islem.IslemTuru,
                DisplayText = DisplayText(islem),
                Tutar = islem.Tutar,
                Tarih = islem.Tarih
            };
        }

        public static List<MobileTransactionDetailResponse> MapTransactionDetails(IEnumerable<CariIslem> islemler)
        {
            var ordered = islemler
                .OrderBy(x => x.Tarih)
                .ThenBy(x => x.Id)
                .ToList();

            var result = new List<MobileTransactionDetailResponse>();
            decimal runningBalance = 0;

            foreach (var islem in ordered)
            {
                if (islem.IslemTuru == "Tahsilat" || islem.IslemTuru == "Alis")
                {
                    runningBalance -= islem.Tutar;
                }
                else if (islem.IslemTuru != "OdemePlani")
                {
                    runningBalance += islem.Tutar;
                }

                result.Add(new MobileTransactionDetailResponse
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
                    RunningBalance = runningBalance
                });
            }

            return result
                .OrderByDescending(x => x.Tarih)
                .ThenByDescending(x => x.Id)
                .ToList();
        }

        public static async Task<List<MobileReadyProductResponse>> BuildReadyItemsAsync(Context context, int ownerAdminId)
        {
            var readyItems = new Dictionary<string, MobileReadyProductResponse>(StringComparer.OrdinalIgnoreCase);

            foreach (var item in DefaultItemOptions)
            {
                readyItems[item.Ad] = new MobileReadyProductResponse
                {
                    Name = item.Ad,
                    Unit = item.VarsayilanBirim ?? "Adet"
                };
            }

            var savedItems = await context.HazirUrunler
                .Where(x => x.OwnerAdminId == ownerAdminId)
                .OrderBy(x => x.Ad)
                .AsNoTracking()
                .ToListAsync();

            foreach (var item in savedItems)
            {
                readyItems[item.Ad] = new MobileReadyProductResponse
                {
                    Name = item.Ad,
                    Unit = item.VarsayilanBirim ?? "Adet"
                };
            }

            var usedItems = await context.CariIslemler
                .Where(x => x.OwnerAdminId == ownerAdminId)
                .Where(x => (x.IslemTuru == "Satis" || x.IslemTuru == "Alis") && !string.IsNullOrWhiteSpace(x.UrunCinsi))
                .GroupBy(x => x.UrunCinsi!)
                .Select(grup => new MobileReadyProductResponse
                {
                    Name = grup.Key,
                    Unit = grup
                        .Where(x => !string.IsNullOrWhiteSpace(x.Birim))
                        .Select(x => x.Birim!)
                        .FirstOrDefault() ?? "Adet"
                })
                .ToListAsync();

            foreach (var item in usedItems)
            {
                if (!readyItems.ContainsKey(item.Name))
                {
                    readyItems[item.Name] = item;
                }
            }

            return readyItems.Values
                .OrderBy(x => x.Name)
                .ToList();
        }

        public static async Task<MobilePaymentCalendarResponse> BuildPaymentCalendarAsync(Context context, int ownerAdminId, int? year, int? month)
        {
            var now = DateTime.Today;
            var targetYear = year.GetValueOrDefault(now.Year);
            var targetMonth = month.GetValueOrDefault(now.Month);
            targetMonth = Math.Clamp(targetMonth, 1, 12);
            targetYear = Math.Clamp(targetYear, 2000, 2100);

            var monthStart = new DateTime(targetYear, targetMonth, 1);
            var monthEnd = monthStart.AddMonths(1).AddDays(-1);

            var plannedPayments = await context.CariIslemler
                .Include(x => x.Cari)
                .Where(x => x.OwnerAdminId == ownerAdminId)
                .Where(x => x.IslemTuru == "Alis" || x.IslemTuru == "OdemePlani")
                .AsNoTracking()
                .ToListAsync();

            var paidPayments = await context.CariIslemler
                .Include(x => x.Cari)
                .Where(x => x.OwnerAdminId == ownerAdminId)
                .Where(x => x.IslemTuru == "Odeme")
                .AsNoTracking()
                .ToListAsync();

            var plannedEvents = plannedPayments
                .Select(x => new MobilePaymentItemResponse
                {
                    Id = x.Id,
                    CariId = x.CariId,
                    CariAd = x.Cari?.Ad ?? "Cari",
                    Title = x.IslemTuru == "OdemePlani" ? "Manuel Odeme Plani" : "Planlanan Odeme",
                    Detail = DisplayText(x),
                    Date = GetDueDate(x),
                    Amount = x.Tutar,
                    EventType = "Planned",
                    Status = GetDueDate(x).Date < now ? "Gecikmis" : "Beklemede"
                })
                .ToList();

            var paidEvents = paidPayments
                .Select(x => new MobilePaymentItemResponse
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

            return new MobilePaymentCalendarResponse
            {
                Year = monthStart.Year,
                Month = monthStart.Month,
                MonthLabel = monthStart.ToString("MMMM yyyy", TurkishCulture),
                PlannedThisMonthTotal = plannedEvents.Where(x => x.Date.Date >= monthStart && x.Date.Date <= monthEnd).Sum(x => x.Amount),
                PaidThisMonthTotal = paidEvents.Where(x => x.Date.Date >= monthStart && x.Date.Date <= monthEnd).Sum(x => x.Amount),
                OverdueTotal = plannedEvents.Where(x => x.Date.Date < now).Sum(x => x.Amount),
                UpcomingWeekTotal = plannedEvents.Where(x => x.Date.Date >= now && x.Date.Date <= now.AddDays(7)).Sum(x => x.Amount),
                Events = plannedEvents
                    .Where(x => x.Date.Date >= monthStart && x.Date.Date <= monthEnd)
                    .Concat(paidEvents.Where(x => x.Date.Date >= monthStart && x.Date.Date <= monthEnd))
                    .OrderBy(x => x.Date)
                    .ThenBy(x => x.CariAd)
                    .ToList(),
                UpcomingPayments = plannedEvents
                    .Where(x => x.Date.Date >= now)
                    .OrderBy(x => x.Date)
                    .Take(8)
                    .ToList(),
                OverduePayments = plannedEvents
                    .Where(x => x.Date.Date < now)
                    .OrderBy(x => x.Date)
                    .Take(8)
                    .ToList(),
                RecentPayments = paidEvents
                    .OrderByDescending(x => x.Date)
                    .Take(8)
                    .ToList()
            };
        }

        public static async Task<MobileCategoryReportResponse> BuildCategoryReportAsync(Context context, int ownerAdminId)
        {
            var cariler = await context.Cariler
                .Where(x => x.OwnerAdminId == ownerAdminId)
                .OrderBy(x => x.Tip)
                .ThenBy(x => x.Ad)
                .AsNoTracking()
                .ToListAsync();

            var kategoriSirasi = new[] { "Bireysel", "Kurumsal", "Tedarikci" };

            return new MobileCategoryReportResponse
            {
                ToplamCariSayisi = cariler.Count,
                ToplamBorc = cariler.Sum(x => x.Borc),
                ToplamAlacak = cariler.Sum(x => x.Alacak),
                NetBakiye = cariler.Sum(x => x.Bakiye),
                Kategoriler = cariler
                    .GroupBy(x => x.Tip)
                    .OrderBy(x =>
                    {
                        var index = Array.IndexOf(kategoriSirasi, x.Key);
                        return index == -1 ? int.MaxValue : index;
                    })
                    .ThenBy(x => x.Key)
                    .Select(grup => new MobileCategoryReportGroupResponse
                    {
                        Kategori = grup.Key,
                        CariSayisi = grup.Count(),
                        ToplamBorc = grup.Sum(x => x.Borc),
                        ToplamAlacak = grup.Sum(x => x.Alacak),
                        NetBakiye = grup.Sum(x => x.Bakiye),
                        Cariler = grup
                            .Select(MapCari)
                            .OrderByDescending(x => Math.Abs(x.Bakiye))
                            .ThenBy(x => x.Ad)
                            .ToList()
                    })
                    .ToList()
            };
        }

        public static void PrepareTransaction(CariIslem islem)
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

        public static void ApplyBalance(Cari cari, CariIslem islem)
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

        public static void ReverseBalance(Cari cari, CariIslem islem)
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

        public static decimal ResolveTotal(CariIslem islem)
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

        public static string? CleanText(string? text)
        {
            return string.IsNullOrWhiteSpace(text) ? null : text.Trim();
        }

        public static string DisplayText(CariIslem islem)
        {
            if (!string.IsNullOrWhiteSpace(islem.UrunCinsi))
            {
                return islem.UrunCinsi;
            }

            if (!string.IsNullOrWhiteSpace(islem.Aciklama))
            {
                return islem.Aciklama.Contains("|VADE:", StringComparison.OrdinalIgnoreCase)
                    ? islem.Aciklama.Split("|VADE:")[0]
                    : islem.Aciklama;
            }

            return "-";
        }

        public static DateTime GetDueDate(CariIslem islem)
        {
            if (islem.VadeTarihi.HasValue)
            {
                return islem.VadeTarihi.Value;
            }

            if (!string.IsNullOrWhiteSpace(islem.Aciklama) && islem.Aciklama.Contains("|VADE:", StringComparison.OrdinalIgnoreCase))
            {
                var parts = islem.Aciklama.Split("|VADE:");
                if (parts.Length > 1 && DateTime.TryParse(parts[1], out var parsed))
                {
                    return parsed;
                }
            }

            return islem.Tarih.AddDays(15);
        }
    }
}
