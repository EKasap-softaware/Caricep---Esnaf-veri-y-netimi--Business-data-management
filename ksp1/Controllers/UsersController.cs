using System.Globalization;
using ksp1.Models;
using ksp1.Security;
using ksp1.Services.Email;
using ksp1.Services.Trades;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace ksp1.Controllers
{
    [Authorize(Roles = AppRoles.Admin)]
    [AutoValidateAntiforgeryToken]
    public class UsersController : Controller
    {
        private static readonly CultureInfo Turkish = new("tr-TR");

        private readonly Context _context;
        private readonly ITradeCatalog _trades;
        private readonly IEmailSender _email;
        private readonly IConfiguration _configuration;

        public UsersController(Context context, ITradeCatalog trades, IEmailSender email, IConfiguration configuration)
        {
            _context = context;
            _trades = trades;
            _email = email;
            _configuration = configuration;
        }

        private int CurrentUserId
        {
            get
            {
                var value = User.FindFirstValue(ClaimTypes.NameIdentifier);
                return int.TryParse(value, out var id) ? id : 0;
            }
        }

        public async Task<IActionResult> Index(string? esnaf, string? dogrulama, string? durum, string? q)
        {
            var users = await _context.Users
                .AsNoTracking()
                .Select(x => new AdminUserRow
                {
                    Id = x.Id,
                    Username = x.Username,
                    FullName = x.FullName,
                    Email = x.Email,
                    Phone = x.Phone,
                    BusinessName = x.BusinessName,
                    TradeCode = x.TradeCode,
                    EmailConfirmed = x.EmailConfirmed,
                    VerificationExpiresUtc = x.EmailVerificationExpiresUtc,
                    IsActive = x.IsActive,
                    CreatedAt = x.CreatedAt,
                    LastLogin = x.LastLogin
                })
                .ToListAsync();

            var latestRequests = (await _context.AbonelikTalepleri
                    .AsNoTracking()
                    .Select(x => new { x.Id, x.UserId, x.PlanName, x.PlanCode, x.Status, x.CreatedAt })
                    .ToListAsync())
                .GroupBy(x => x.UserId)
                .ToDictionary(g => g.Key, g => g.OrderByDescending(x => x.CreatedAt).ThenByDescending(x => x.Id).First());

            foreach (var row in users)
            {
                row.Trade = _trades.Find(row.TradeCode);
                if (latestRequests.TryGetValue(row.Id, out var request))
                {
                    row.LatestPlanName = request.PlanName;
                    row.LatestPlanCode = request.PlanCode;
                    row.LatestStatus = request.Status;
                    row.LatestAt = request.CreatedAt;
                }
            }

            var page = new AdminUsersPage
            {
                Trades = _trades.All,
                Trade = esnaf,
                Verified = dogrulama,
                State = durum,
                Query = q?.Trim(),
                Total = users.Count,
                VerifiedCount = users.Count(x => x.EmailConfirmed),
                UnverifiedCount = users.Count(x => !x.EmailConfirmed),
                PassiveCount = users.Count(x => !x.IsActive),
                NoTradeCount = users.Count(x => x.Trade == null),
                TradeCounts = users
                    .Where(x => x.Trade != null)
                    .GroupBy(x => x.Trade!.Code)
                    .ToDictionary(g => g.Key, g => g.Count(), StringComparer.OrdinalIgnoreCase),
                SmtpConfigured = !string.IsNullOrWhiteSpace(_configuration["Email:SmtpHost"]),
                CurrentUsername = User.Identity?.Name ?? ""
            };

            IEnumerable<AdminUserRow> filtered = users;
            if (string.Equals(esnaf, "yok", StringComparison.OrdinalIgnoreCase))
            {
                filtered = filtered.Where(x => x.Trade == null);
            }
            else if (!string.IsNullOrWhiteSpace(esnaf))
            {
                filtered = filtered.Where(x => string.Equals(x.Trade?.Code, esnaf, StringComparison.OrdinalIgnoreCase));
            }

            if (string.Equals(dogrulama, "evet", StringComparison.OrdinalIgnoreCase))
            {
                filtered = filtered.Where(x => x.EmailConfirmed);
            }
            else if (string.Equals(dogrulama, "hayir", StringComparison.OrdinalIgnoreCase))
            {
                filtered = filtered.Where(x => !x.EmailConfirmed);
            }

            if (string.Equals(durum, "aktif", StringComparison.OrdinalIgnoreCase))
            {
                filtered = filtered.Where(x => x.IsActive);
            }
            else if (string.Equals(durum, "pasif", StringComparison.OrdinalIgnoreCase))
            {
                filtered = filtered.Where(x => !x.IsActive);
            }

            if (!string.IsNullOrWhiteSpace(page.Query))
            {
                var term = page.Query;
                filtered = filtered.Where(x =>
                    Matches(x.Username, term)
                    || Matches(x.FullName, term)
                    || Matches(x.Email, term)
                    || Matches(x.Phone, term)
                    || Matches(x.BusinessName, term)
                    || Matches(x.Trade?.Name, term));
            }

            page.Users = filtered
                .OrderByDescending(x => x.CreatedAt)
                .ThenBy(x => x.Username)
                .ToList();

            page.Admins = await _context.Admins
                .AsNoTracking()
                .OrderBy(x => x.KullaniciAdi)
                .Select(x => new AdminAccountRow
                {
                    Id = x.Id,
                    Username = x.KullaniciAdi,
                    Role = string.IsNullOrWhiteSpace(x.Rol) ? AppRoles.Admin : x.Rol
                })
                .ToListAsync();

            return View(page);
        }

        [HttpPost]
        public async Task<IActionResult> Save(int id, string kullaniciAdi, string? sifre, string? fullName, string? email, string? phone, string? tradeCode, string? businessName)
        {
            kullaniciAdi = kullaniciAdi?.Trim() ?? string.Empty;
            fullName = string.IsNullOrWhiteSpace(fullName) ? kullaniciAdi : fullName.Trim();
            email = string.IsNullOrWhiteSpace(email) ? $"{kullaniciAdi}@caricep.local" : email.Trim();
            businessName = string.IsNullOrWhiteSpace(businessName) ? null : businessName.Trim();

            if (string.IsNullOrWhiteSpace(kullaniciAdi))
            {
                return Json(new { success = false, message = "Kullanıcı adı zorunludur." });
            }

            ITradeProfile? trade = null;
            if (!string.IsNullOrWhiteSpace(tradeCode))
            {
                trade = _trades.Find(tradeCode);
                if (trade == null)
                {
                    return Json(new { success = false, message = "Seçilen esnaf bulunamadı." });
                }
            }

            var sameUsername = await _context.Users
                .AnyAsync(x => (x.Username == kullaniciAdi || x.Email == email) && x.Id != id)
                || await _context.Admins.AnyAsync(x => x.KullaniciAdi == kullaniciAdi);

            if (sameUsername)
            {
                return Json(new { success = false, message = "Bu kullanıcı adı veya e-posta zaten kayıtlı." });
            }

            if (id == 0)
            {
                if (string.IsNullOrWhiteSpace(sifre))
                {
                    return Json(new { success = false, message = "Yeni kullanıcı için şifre zorunludur." });
                }

                if (sifre.Length < 8)
                {
                    return Json(new { success = false, message = "Şifre en az 8 karakter olmalıdır." });
                }

                var user = new User
                {
                    Username = kullaniciAdi,
                    FullName = fullName,
                    Email = email,
                    Phone = string.IsNullOrWhiteSpace(phone) ? null : phone.Trim(),
                    Role = AppRoles.User,
                    PasswordHash = PasswordHasher.HashPassword(sifre),
                    BusinessName = businessName,
                    EmailConfirmed = true,
                    CreatedAt = DateTime.Now,
                    IsActive = true
                };

                _context.Users.Add(user);
                await _context.SaveChangesAsync();

                if (trade != null)
                {
                    await ApplyTradeAsync(user, trade);
                }

                AddAuditLog("Kullanici", "Create", $"{kullaniciAdi} kullanıcısı oluşturuldu.", user.Id);
            }
            else
            {
                var user = await _context.Users.FindAsync(id);
                if (user == null)
                {
                    return Json(new { success = false, message = "Kullanıcı bulunamadı." });
                }

                user.Username = kullaniciAdi;
                user.FullName = fullName;
                user.Email = email;
                user.Phone = string.IsNullOrWhiteSpace(phone) ? null : phone.Trim();
                user.BusinessName = businessName;
                if (!string.IsNullOrWhiteSpace(sifre))
                {
                    if (sifre.Length < 8)
                    {
                        return Json(new { success = false, message = "Şifre en az 8 karakter olmalıdır." });
                    }

                    user.PasswordHash = PasswordHasher.HashPassword(sifre);
                }

                // Tek marka (Caricep) varken esnaf değişimi yapılmaz; eski hesapların grupları korunur.
                if (trade != null && _trades.All.Count > 1 && !string.Equals(user.TradeCode, trade.Code, StringComparison.OrdinalIgnoreCase))
                {
                    var previous = _trades.Find(user.TradeCode)?.Name ?? "esnafsız";
                    var added = await ApplyTradeAsync(user, trade);
                    AddAuditLog("Kullanici", "ChangeTrade", $"{user.Username}: {previous} -> {trade.Name}, {added} cari grubu eklendi.", user.Id);
                }

                AddAuditLog("Kullanici", "Update", $"{kullaniciAdi} kullanıcısı güncellendi.", user.Id);
            }

            await _context.SaveChangesAsync();
            return Json(new { success = true });
        }

        [HttpPost]
        public async Task<IActionResult> ChangeTrade(int id, string? tradeCode, string? back)
        {
            if (_trades.All.Count <= 1)
            {
                TempData["UsersMesaj"] = "Esnaf bölümleri kaldırıldı; tüm hesaplar Caricep genel defterini kullanıyor.";
                return RedirectBack(back);
            }

            var user = await _context.Users.FindAsync(id);
            var trade = _trades.Find(tradeCode);
            if (user == null || trade == null)
            {
                TempData["UsersHata"] = "Kullanıcı veya esnaf bulunamadı.";
                return RedirectBack(back);
            }

            if (string.Equals(user.TradeCode, trade.Code, StringComparison.OrdinalIgnoreCase))
            {
                var addedSame = await ApplyTradeAsync(user, trade);
                await _context.SaveChangesAsync();
                TempData["UsersMesaj"] = addedSame > 0
                    ? $"{user.Username} zaten {trade.Name}. Eksik {addedSame} cari grubu eklendi."
                    : $"{user.Username} zaten {trade.Name}.";
                return RedirectBack(back);
            }

            var previous = _trades.Find(user.TradeCode)?.Name ?? "esnafsız";
            var added = await ApplyTradeAsync(user, trade);
            AddAuditLog("Kullanici", "ChangeTrade", $"{user.Username}: {previous} -> {trade.Name}, {added} cari grubu eklendi.", user.Id);
            await _context.SaveChangesAsync();

            TempData["UsersMesaj"] = $"{user.Username} artık {trade.Name}. {added} yeni cari grubu eklendi, eski gruplar ve kayıtlar korundu.";
            return RedirectBack(back);
        }

        [HttpPost]
        public async Task<IActionResult> ConfirmEmail(int id, string? back)
        {
            var user = await _context.Users.FindAsync(id);
            if (user == null)
            {
                TempData["UsersHata"] = "Kullanıcı bulunamadı.";
                return RedirectBack(back);
            }

            user.EmailConfirmed = true;
            user.EmailVerificationTokenHash = null;
            user.EmailVerificationExpiresUtc = null;
            AddAuditLog("Kullanici", "ConfirmEmail", $"{user.Username} e-postası yönetici tarafından onaylandı.", user.Id);
            await _context.SaveChangesAsync();

            TempData["UsersMesaj"] = $"{user.Email} onaylandı. {user.Username} artık giriş yapabilir.";
            return RedirectBack(back);
        }

        [HttpPost]
        public async Task<IActionResult> ResendVerification(int id, string? back)
        {
            var user = await _context.Users.FindAsync(id);
            if (user == null)
            {
                TempData["UsersHata"] = "Kullanıcı bulunamadı.";
                return RedirectBack(back);
            }

            if (user.EmailConfirmed)
            {
                TempData["UsersMesaj"] = $"{user.Email} zaten doğrulanmış.";
                return RedirectBack(back);
            }

            var rawToken = VerificationToken.CreateRaw();
            user.EmailVerificationTokenHash = VerificationToken.Hash(rawToken);
            user.EmailVerificationExpiresUtc = DateTime.UtcNow.AddHours(24);
            AddAuditLog("Kullanici", "ResendVerification", $"{user.Username} için doğrulama e-postası yeniden gönderildi.", user.Id);
            await _context.SaveChangesAsync();

            var verifyUrl = $"{Request.Scheme}://{Request.Host}/eposta-dogrula?token={rawToken}";
            var send = await _email.SendAsync(new EmailMessage
            {
                To = user.Email,
                Subject = "Caricep e-posta doğrulama",
                Body = $"{user.FullName}, hesabını açmak için bu bağlantıyı 24 saat içinde aç:\n{verifyUrl}"
            }, verifyUrl);

            if (send.SentToInbox)
            {
                TempData["UsersMesaj"] = $"Doğrulama bağlantısı {user.Email} adresine gönderildi. 24 saat geçerli.";
            }
            else
            {
                TempData["UsersMesaj"] = $"E-posta sunucusu bağlı değil, bağlantı sıraya alındı. Aşağıdaki bağlantıyı {user.Username} ile paylaşabilirsin (24 saat geçerli).";
                if (!string.IsNullOrWhiteSpace(send.PreviewUrl))
                {
                    TempData["UsersPreviewUrl"] = send.PreviewUrl;
                }
            }

            return RedirectBack(back);
        }

        [HttpPost]
        public async Task<IActionResult> ToggleActive(int id, string? back)
        {
            var user = await _context.Users.FindAsync(id);
            if (user == null)
            {
                TempData["UsersHata"] = "Kullanıcı bulunamadı.";
                return RedirectBack(back);
            }

            user.IsActive = !user.IsActive;
            AddAuditLog("Kullanici", "ToggleActive", $"{user.Username} {(user.IsActive ? "aktif" : "pasif")} yapıldı.", user.Id);
            await _context.SaveChangesAsync();

            TempData["UsersMesaj"] = user.IsActive
                ? $"{user.Username} aktif yapıldı."
                : $"{user.Username} pasif olarak işaretlendi.";
            return RedirectBack(back);
        }

        [HttpPost]
        public async Task<IActionResult> ResetAnswers(int id, string? back)
        {
            var user = await _context.Users.FindAsync(id);
            var trade = _trades.Find(user?.TradeCode);
            if (user == null || trade == null)
            {
                TempData["UsersHata"] = "Esnafı seçilmemiş kullanıcının cevapları sıfırlanamaz.";
                return RedirectBack(back);
            }

            user.TradeAnswersJson = TradeAnswers.Write(TradeSelection.SampleAnswers(trade));
            AddAuditLog("Kullanici", "ResetAnswers", $"{user.Username} {trade.Name} cevapları örnek değerlere döndü.", user.Id);
            await _context.SaveChangesAsync();

            TempData["UsersMesaj"] = $"{user.Username} için {trade.Name} cevapları örnek değerlere döndü.";
            return RedirectBack(back);
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            var user = await _context.Users.FindAsync(id);
            if (user == null)
            {
                return Json(new { success = false, message = "Kullanıcı bulunamadı." });
            }

            if (string.Equals(user.Username, User.Identity?.Name, StringComparison.OrdinalIgnoreCase))
            {
                return Json(new { success = false, message = "Giriş yaptığınız kullanıcıyı silemezsiniz." });
            }

            var hasData = await _context.Cariler.AnyAsync(x => x.OwnerAdminId == id)
                || await _context.CariIslemler.AnyAsync(x => x.OwnerAdminId == id)
                || await _context.Giderler.AnyAsync(x => x.OwnerAdminId == id)
                || await _context.HazirUrunler.AnyAsync(x => x.OwnerAdminId == id)
                || await _context.AbonelikTalepleri.AnyAsync(x => x.UserId == id);

            if (hasData)
            {
                return Json(new { success = false, message = "Bu kullanıcıya ait cari, gider veya abonelik kaydı var. Silmek yerine pasif yapın." });
            }

            AddAuditLog("Kullanici", "Delete", $"{user.Username} kullanıcısı silindi.", user.Id);
            _context.Users.Remove(user);
            await _context.SaveChangesAsync();
            return Json(new { success = true });
        }

        private async Task<int> ApplyTradeAsync(User user, ITradeProfile trade)
        {
            user.TradeCode = trade.Code;
            user.BusinessType = trade.Name;

            var answers = TradeAnswers.Read(user.TradeAnswersJson);
            var samples = TradeSelection.SampleAnswers(trade);
            foreach (var question in trade.Questions)
            {
                if (!answers.ContainsKey(question.Key) && samples.TryGetValue(question.Key, out var sample))
                {
                    answers[question.Key] = sample;
                }
            }
            user.TradeAnswersJson = TradeAnswers.Write(answers);

            var existing = await _context.CariKategorileri
                .Where(x => x.OwnerAdminId == user.Id)
                .Select(x => x.Ad)
                .ToListAsync();

            var added = 0;
            foreach (var group in trade.Groups)
            {
                if (existing.Any(x => string.Equals(x?.Trim(), group, StringComparison.OrdinalIgnoreCase)))
                {
                    continue;
                }

                _context.CariKategorileri.Add(new CariKategori
                {
                    OwnerAdminId = user.Id,
                    Ad = group,
                    CreatedAt = DateTime.Now
                });
                added++;
            }

            return added;
        }

        private IActionResult RedirectBack(string? back)
        {
            if (!string.IsNullOrWhiteSpace(back)
                && Url.IsLocalUrl(back)
                && back.StartsWith("/Users", StringComparison.OrdinalIgnoreCase))
            {
                return Redirect(back);
            }

            return RedirectToAction(nameof(Index));
        }

        private static bool Matches(string? value, string term)
        {
            return !string.IsNullOrEmpty(value)
                && Turkish.CompareInfo.IndexOf(value, term, CompareOptions.IgnoreCase) >= 0;
        }

        private void AddAuditLog(string entityName, string actionType, string description, int? entityId = null)
        {
            _context.AuditLogs.Add(new AuditLog
            {
                OwnerAdminId = CurrentUserId,
                EntityName = entityName,
                ActionType = actionType,
                Description = description.Length > 500 ? description[..500] : description,
                EntityId = entityId,
                UserName = User.Identity?.Name,
                CreatedAt = DateTime.Now
            });
        }
    }

    public sealed class AdminUsersPage
    {
        public List<AdminUserRow> Users { get; set; } = new();
        public List<AdminAccountRow> Admins { get; set; } = new();
        public IReadOnlyList<ITradeProfile> Trades { get; set; } = Array.Empty<ITradeProfile>();
        public string? Trade { get; set; }
        public string? Verified { get; set; }
        public string? State { get; set; }
        public string? Query { get; set; }
        public int Total { get; set; }
        public int VerifiedCount { get; set; }
        public int UnverifiedCount { get; set; }
        public int PassiveCount { get; set; }
        public int NoTradeCount { get; set; }
        public Dictionary<string, int> TradeCounts { get; set; } = new(StringComparer.OrdinalIgnoreCase);
        public bool SmtpConfigured { get; set; }
        public string CurrentUsername { get; set; } = "";

        public bool HasFilter => !string.IsNullOrWhiteSpace(Trade)
            || !string.IsNullOrWhiteSpace(Verified)
            || !string.IsNullOrWhiteSpace(State)
            || !string.IsNullOrWhiteSpace(Query);
    }

    public sealed class AdminUserRow
    {
        public int Id { get; set; }
        public string Username { get; set; } = "";
        public string FullName { get; set; } = "";
        public string Email { get; set; } = "";
        public string? Phone { get; set; }
        public string? BusinessName { get; set; }
        public string? TradeCode { get; set; }
        public ITradeProfile? Trade { get; set; }
        public bool EmailConfirmed { get; set; }
        public DateTime? VerificationExpiresUtc { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? LastLogin { get; set; }
        public string? LatestPlanName { get; set; }
        public string? LatestPlanCode { get; set; }
        public string? LatestStatus { get; set; }
        public DateTime? LatestAt { get; set; }
    }

    public sealed class AdminAccountRow
    {
        public int Id { get; set; }
        public string Username { get; set; } = "";
        public string Role { get; set; } = AppRoles.Admin;
    }
}
