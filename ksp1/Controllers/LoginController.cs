using ksp1.Models;
using ksp1.Security;
using ksp1.Services.Email;
using ksp1.Services.Trades;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace ksp1.Controllers
{
    public class LoginController : Controller
    {
        private readonly Context _context;
        private readonly ITradeCatalog _trades;
        private readonly IEmailSender _email;

        public LoginController(Context context, ITradeCatalog trades, IEmailSender email)
        {
            _context = context;
            _trades = trades;
            _email = email;
        }

        [HttpGet("/giris")]
        [AllowAnonymous]
        public IActionResult Login(string? returnUrl = null, string? esnaf = null)
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectToAction("Index", "Home");
            }

            PrepareLogin(esnaf, returnUrl);
            return View();
        }

        private void PrepareLogin(string? esnaf, string? returnUrl, string? userName = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            ViewBag.Trades = _trades.All;
            ViewBag.SelectedTrade = (_trades.Find(esnaf) ?? _trades.Find(TradeSelection.Read(HttpContext)))?.Code;
            ViewBag.FormUser = userName;
        }

        private async Task<string?> ResolveLoginTradeAsync(User? appUser, ITradeProfile? chosen)
        {
            if (appUser == null)
            {
                return chosen?.Code;
            }

            var own = _trades.Find(appUser.TradeCode);
            if (own != null)
            {
                return own.Code;
            }

            if (chosen == null)
            {
                return null;
            }

            if (string.IsNullOrWhiteSpace(appUser.TradeCode))
            {
                appUser.TradeCode = chosen.Code;
                var existing = await _context.CariKategorileri
                    .Where(x => x.OwnerAdminId == appUser.Id)
                    .Select(x => x.Ad)
                    .ToListAsync();
                var known = new HashSet<string>(existing.Select(x => x.Trim()), StringComparer.OrdinalIgnoreCase);
                foreach (var group in chosen.Groups)
                {
                    if (known.Add(group))
                    {
                        _context.CariKategorileri.Add(new CariKategori
                        {
                            OwnerAdminId = appUser.Id,
                            Ad = group,
                            CreatedAt = DateTime.Now
                        });
                    }
                }
            }

            return chosen.Code;
        }

        [HttpGet("/kayit")]
        [AllowAnonymous]
        public IActionResult Register(string? esnaf = null)
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectToAction("Index", "Home");
            }

            ViewBag.Trades = _trades.All;
            ViewBag.SelectedTrade = (_trades.Find(esnaf) ?? _trades.Find(TradeSelection.Read(HttpContext)))?.Code;
            return View();
        }

        [HttpPost("/kayit")]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        [EnableRateLimiting("auth")]
        public async Task<IActionResult> Register(
            string kullaniciAdi,
            string sifre,
            string sifreTekrar,
            string? fullName,
            string? email,
            string? phone,
            string? tradeCode,
            string? businessName,
            Dictionary<string, string>? answers)
        {
            kullaniciAdi = kullaniciAdi?.Trim() ?? string.Empty;
            fullName = fullName?.Trim();
            email = email?.Trim();
            phone = phone?.Trim();
            businessName = businessName?.Trim();
            ViewBag.Trades = _trades.All;
            ViewBag.SelectedTrade = tradeCode;
            ViewBag.FormName = fullName;
            ViewBag.FormUser = kullaniciAdi;
            ViewBag.FormEmail = email;
            ViewBag.FormPhone = phone;
            ViewBag.FormBusiness = businessName;

            var trade = _trades.Find(tradeCode);
            if (trade == null)
            {
                ViewBag.Hata = "Kayıt şu an açılamadı, lütfen tekrar dene.";
                return View();
            }

            if (string.IsNullOrWhiteSpace(kullaniciAdi)
                || string.IsNullOrWhiteSpace(sifre)
                || string.IsNullOrWhiteSpace(fullName)
                || string.IsNullOrWhiteSpace(email)
                || string.IsNullOrWhiteSpace(phone)
                || string.IsNullOrWhiteSpace(businessName))
            {
                ViewBag.Hata = "İşletme adı, kullanıcı adı, ad soyad, e-posta, telefon ve şifre zorunludur.";
                return View();
            }

            if (sifre.Length < 8)
            {
                ViewBag.Hata = "Şifre en az 8 karakter olmalı.";
                return View();
            }

            if (sifre != sifreTekrar)
            {
                ViewBag.Hata = "Şifreler eşleşmiyor.";
                return View();
            }

            var parsedAnswers = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
            foreach (var question in trade.Questions)
            {
                answers ??= new Dictionary<string, string>();
                answers.TryGetValue(question.Key, out var raw);
                if (string.IsNullOrWhiteSpace(raw))
                {
                    // Kayıt formunda soru yok: örnek değerle başla, panelden değiştirilebilir.
                    raw = question.Placeholder;
                }

                if (!TradeAnswers.TryParse(raw, out var value) || value < 0)
                {
                    ViewBag.Hata = question.Label + " için sıfır veya daha büyük bir sayı gir.";
                    return View();
                }

                if (question.Unit == "%" && value > 100)
                {
                    ViewBag.Hata = question.Label + " 0 ile 100 arasında olmalı.";
                    return View();
                }

                parsedAnswers[question.Key] = value;
            }

            var exists = await _context.Admins.AnyAsync(x => x.KullaniciAdi == kullaniciAdi)
                || await _context.Users.AnyAsync(x => x.Username == kullaniciAdi || x.Email == email);
            if (exists)
            {
                ViewBag.Hata = "Bu kullanıcı adı veya e-posta zaten kayıtlı.";
                return View();
            }

            var rawToken = VerificationToken.CreateRaw();
            var user = new User
            {
                Username = kullaniciAdi,
                FullName = fullName,
                Email = email,
                Phone = phone,
                PasswordHash = PasswordHasher.HashPassword(sifre),
                Role = AppRoles.User,
                BusinessType = trade.Name,
                BusinessName = businessName,
                TradeCode = trade.Code,
                TradeAnswersJson = TradeAnswers.Write(parsedAnswers),
                EmailConfirmed = false,
                EmailVerificationTokenHash = VerificationToken.Hash(rawToken),
                EmailVerificationExpiresUtc = DateTime.UtcNow.AddHours(24),
                CreatedAt = DateTime.Now,
                IsActive = true
            };

            _context.Users.Add(user);
            await _context.SaveChangesAsync();
            foreach (var group in trade.Groups)
            {
                _context.CariKategorileri.Add(new CariKategori
                {
                    OwnerAdminId = user.Id,
                    Ad = group,
                    CreatedAt = DateTime.Now
                });
            }
            await _context.SaveChangesAsync();

            var verifyUrl = $"{Request.Scheme}://{Request.Host}/eposta-dogrula?token={rawToken}";
            var send = await _email.SendAsync(new EmailMessage
            {
                To = email,
                Subject = "Caricep e-posta doğrulama",
                Body = $"{fullName}, {trade.Name} hesabını açmak için bu bağlantıyı 24 saat içinde aç:\n{verifyUrl}"
            }, verifyUrl);

            TradeSelection.Remember(HttpContext, trade.Code);
            ViewData["Trade"] = trade;
            ViewBag.Email = email;
            ViewBag.PreviewUrl = send.PreviewUrl;
            ViewBag.SentToInbox = send.SentToInbox;
            return View("EmailPending");
        }

        [HttpGet("/eposta-dogrula")]
        [AllowAnonymous]
        public async Task<IActionResult> VerifyEmail(string? token)
        {
            if (string.IsNullOrWhiteSpace(token))
            {
                ViewBag.Hata = "Doğrulama bağlantısı eksik.";
                return View("EmailResult");
            }

            var hash = VerificationToken.Hash(token);
            var user = await _context.Users.FirstOrDefaultAsync(x => x.EmailVerificationTokenHash == hash);
            if (user == null || user.EmailVerificationExpiresUtc == null || user.EmailVerificationExpiresUtc < DateTime.UtcNow)
            {
                ViewBag.Hata = "Bağlantının süresi dolmuş ya da daha önce kullanılmış. Giriş ekranından yeniden iste.";
                return View("EmailResult");
            }

            user.EmailConfirmed = true;
            user.EmailVerificationTokenHash = null;
            user.EmailVerificationExpiresUtc = null;
            await _context.SaveChangesAsync();
            TempData["Basari"] = "E-posta doğrulandı. Artık giriş yapabilirsin.";
            return Redirect("/giris");
        }

        [HttpPost("/eposta-yeniden")]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        [EnableRateLimiting("auth")]
        public async Task<IActionResult> ResendEmail(string? email)
        {
            email = email?.Trim();
            var user = string.IsNullOrWhiteSpace(email)
                ? null
                : await _context.Users.FirstOrDefaultAsync(x => x.Email == email && !x.EmailConfirmed);

            if (user != null)
            {
                var rawToken = VerificationToken.CreateRaw();
                user.EmailVerificationTokenHash = VerificationToken.Hash(rawToken);
                user.EmailVerificationExpiresUtc = DateTime.UtcNow.AddHours(24);
                await _context.SaveChangesAsync();
                var verifyUrl = $"{Request.Scheme}://{Request.Host}/eposta-dogrula?token={rawToken}";
                var send = await _email.SendAsync(new EmailMessage
                {
                    To = user.Email,
                    Subject = "Caricep e-posta doğrulama",
                    Body = $"{user.FullName}, hesabını açmak için bu bağlantıyı 24 saat içinde aç:\n{verifyUrl}"
                }, verifyUrl);
                ViewBag.Email = user.Email;
                ViewBag.PreviewUrl = send.PreviewUrl;
                ViewBag.SentToInbox = send.SentToInbox;
                return View("EmailPending");
            }

            TempData["Basari"] = "Bu adres kayıtlı ve doğrulanmamışsa yeni bağlantı gönderildi.";
            return Redirect("/giris");
        }

        [HttpPost("/giris")]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        [EnableRateLimiting("auth")]
        public async Task<IActionResult> GirisYap(Admin model, string? returnUrl = null, string? esnaf = null, bool? beniHatirla = null)
        {
            PrepareLogin(esnaf, returnUrl, model?.KullaniciAdi);
            var chosen = _trades.Find(esnaf);

            if (model == null || string.IsNullOrWhiteSpace(model.KullaniciAdi) || string.IsNullOrWhiteSpace(model.Sifre))
            {
                ViewBag.Hata = "Lütfen kullanıcı adı ve şifre gir.";
                return View("Login");
            }

            var admin = await _context.Admins
                .FirstOrDefaultAsync(x => x.KullaniciAdi == model.KullaniciAdi);

            var passwordResult = admin == null
                ? PasswordCheckResult.Failed
                : PasswordHasher.VerifyPassword(model.Sifre, admin.Sifre);

            User? appUser = null;
            if (admin == null || passwordResult == PasswordCheckResult.Failed)
            {
                appUser = await _context.Users.FirstOrDefaultAsync(x => x.Username == model.KullaniciAdi || x.Email == model.KullaniciAdi);
                passwordResult = appUser == null
                    ? PasswordCheckResult.Failed
                    : PasswordHasher.VerifyPassword(model.Sifre, appUser.PasswordHash);
            }

            if ((admin == null && appUser == null) || passwordResult == PasswordCheckResult.Failed)
            {
                ViewBag.Hata = "Hatalı kullanıcı adı veya şifre.";
                return View("Login");
            }

            if (appUser != null && !appUser.EmailConfirmed)
            {
                ViewBag.Hata = "E-posta adresin henüz doğrulanmadı.";
                ViewBag.PendingEmail = appUser.Email;
                return View("Login");
            }

            if (appUser != null && !appUser.IsActive)
            {
                ViewBag.Hata = "Hesabın yönetici tarafından pasife alındı. Destek için bize yaz.";
                return View("Login");
            }

            if (admin != null && passwordResult == PasswordCheckResult.SuccessRehashNeeded)
            {
                admin.Sifre = PasswordHasher.HashPassword(model.Sifre);
                await _context.SaveChangesAsync();
            }

            if (appUser != null && passwordResult == PasswordCheckResult.SuccessRehashNeeded)
            {
                appUser.PasswordHash = PasswordHasher.HashPassword(model.Sifre);
            }

            var tradeCode = await ResolveLoginTradeAsync(appUser, chosen);

            if (appUser != null)
            {
                appUser.LastLogin = DateTime.Now;
                await _context.SaveChangesAsync();
            }

            var userId = admin?.Id ?? appUser!.Id;
            var userName = admin?.KullaniciAdi ?? appUser!.Username;
            var role = admin == null ? AppRoles.User : (string.IsNullOrWhiteSpace(admin.Rol) ? AppRoles.Admin : admin.Rol);
            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, userId.ToString()),
                new(ClaimTypes.Name, userName),
                new(ClaimTypes.Role, role),
                new("AccountTable", admin == null ? "Users" : "Admins")
            };

            if (!string.IsNullOrWhiteSpace(appUser?.TradeCode))
            {
                claims.Add(new Claim("TradeCode", appUser.TradeCode));
            }

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var persistent = beniHatirla ?? true;
            var authProperties = new AuthenticationProperties
            {
                IsPersistent = persistent,
                ExpiresUtc = persistent ? DateTimeOffset.UtcNow.AddDays(30) : null
            };

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(identity),
                authProperties);

            if (tradeCode != null)
            {
                TradeSelection.Remember(HttpContext, tradeCode);
            }

            if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }

            return RedirectToAction("Index", "Home");
        }

        [Authorize]
        [HttpPost("/cikis")]
        public async Task<IActionResult> CikisYap()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return Redirect("/giris");
        }
    }
}
