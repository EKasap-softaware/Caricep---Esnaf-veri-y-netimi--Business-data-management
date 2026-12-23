using System.Security.Claims;
using ksp1.Models;
using ksp1.Models.ApiResponses;
using ksp1.Security;
using ksp1.Services.Email;
using ksp1.Services.Trades;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace ksp1.Controllers.Api.Mobile
{
    [Route("api/mobile/auth")]
    public class MobileAuthController : MobileApiControllerBase
    {
        private readonly ITradeCatalog _trades;
        private readonly IEmailSender _email;

        public MobileAuthController(Context context, ITradeCatalog trades, IEmailSender email) : base(context)
        {
            _trades = trades;
            _email = email;
        }

        /// <summary>Kayit ekraninda secilecek esnaf turleri.</summary>
        [AllowAnonymous]
        [HttpGet("trades")]
        public IActionResult Trades()
        {
            return Success(_trades.All.Select(x => new MobileTradeResponse
            {
                Code = x.Code,
                Name = x.Name,
                Tagline = x.Tagline
            }).ToList());
        }

        /// <summary>Mobil uygulamadan ucretsiz hesap acma. Web /kayit ile ayni kurallar.</summary>
        [AllowAnonymous]
        [HttpPost("register")]
        [EnableRateLimiting("auth")]
        public async Task<IActionResult> Register([FromBody] MobileRegisterRequest request)
        {
            var username = request.Username?.Trim() ?? string.Empty;
            var fullName = request.FullName?.Trim() ?? string.Empty;
            var email = request.Email?.Trim() ?? string.Empty;
            var phone = request.Phone?.Trim() ?? string.Empty;
            var businessName = request.BusinessName?.Trim() ?? string.Empty;
            var password = request.Password ?? string.Empty;

            var trade = _trades.Find(request.TradeCode) ?? _trades.All.FirstOrDefault();
            if (trade == null)
            {
                return Failure("Esnaf turu bulunamadi.");
            }

            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(fullName)
                || string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(phone)
                || string.IsNullOrWhiteSpace(businessName))
            {
                return Failure("Dukkan adi, kullanici adi, ad soyad, e-posta ve telefon zorunludur.");
            }

            if (username.Length > 50 || fullName.Length > 100 || email.Length > 100 || businessName.Length > 120)
            {
                return Failure("Girilen bilgilerden biri cok uzun.");
            }

            if (!new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(email))
            {
                return Failure("Gecerli bir e-posta adresi girin.");
            }

            if (password.Length < 8)
            {
                return Failure("Sifre en az 8 karakter olmali.");
            }

            var exists = await Context.Admins.AnyAsync(x => x.KullaniciAdi == username)
                || await Context.Users.AnyAsync(x => x.Username == username || x.Email == email);
            if (exists)
            {
                return Failure("Bu kullanici adi veya e-posta zaten kayitli.");
            }

            // Esnaf sorulari mobilde sorulmaz; ornek degerlerle baslar, webden degistirilebilir.
            var answers = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
            foreach (var question in trade.Questions)
            {
                answers[question.Key] = TradeAnswers.TryParse(question.Placeholder, out var value) ? value : 0;
            }

            var rawToken = VerificationToken.CreateRaw();
            var user = new User
            {
                Username = username,
                FullName = fullName,
                Email = email,
                Phone = phone,
                PasswordHash = PasswordHasher.HashPassword(password),
                Role = AppRoles.User,
                BusinessType = trade.Name,
                BusinessName = businessName,
                TradeCode = trade.Code,
                TradeAnswersJson = TradeAnswers.Write(answers),
                EmailConfirmed = false,
                EmailVerificationTokenHash = VerificationToken.Hash(rawToken),
                EmailVerificationExpiresUtc = DateTime.UtcNow.AddHours(24),
                CreatedAt = DateTime.Now,
                IsActive = true
            };

            Context.Users.Add(user);
            await Context.SaveChangesAsync();
            foreach (var group in trade.Groups)
            {
                Context.CariKategorileri.Add(new CariKategori
                {
                    OwnerAdminId = user.Id,
                    Ad = group,
                    CreatedAt = DateTime.Now
                });
            }
            await Context.SaveChangesAsync();

            var verifyUrl = $"{Request.Scheme}://{Request.Host}/eposta-dogrula?token={rawToken}";
            var send = await _email.SendAsync(new EmailMessage
            {
                To = email,
                Subject = "Caricep e-posta dogrulama",
                Body = $"{fullName}, {trade.Name} hesabini acmak icin bu baglantiyi 24 saat icinde ac:\n{verifyUrl}"
            }, verifyUrl);

            if (send.SentToInbox)
            {
                return Success(new MobileRegisterResponse { RequiresEmailVerification = true },
                    "Hesap olusturuldu. E-posta adresine gelen baglanti ile hesabini dogrula, sonra giris yap.");
            }

            // E-posta sunucusu tanimli degilse (Email:SmtpHost bos) kullanici bekletilmez.
            user.EmailConfirmed = true;
            user.EmailVerificationTokenHash = null;
            user.EmailVerificationExpiresUtc = null;
            user.LastLogin = DateTime.Now;
            await Context.SaveChangesAsync();

            await SignInUserAsync(user);
            return Success(new MobileRegisterResponse
            {
                RequiresEmailVerification = false,
                Session = MobileApiSupport.MapSession(user)
            }, "Hesap olusturuldu.");
        }

        private async Task SignInUserAsync(User appUser)
        {
            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, appUser.Id.ToString()),
                new(ClaimTypes.Name, appUser.Username),
                new(ClaimTypes.Role, string.IsNullOrWhiteSpace(appUser.Role) ? AppRoles.User : appUser.Role),
                new("AccountTable", "Users")
            };

            if (!string.IsNullOrWhiteSpace(appUser.TradeCode))
            {
                claims.Add(new Claim("TradeCode", appUser.TradeCode));
            }

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(identity),
                new AuthenticationProperties
                {
                    IsPersistent = true,
                    ExpiresUtc = DateTimeOffset.UtcNow.AddDays(30)
                });
        }

        [AllowAnonymous]
        [HttpPost("login")]
        [EnableRateLimiting("auth")]
        public async Task<IActionResult> Login([FromBody] MobileLoginRequest request)
        {
            var username = request.Username?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(request.Password))
            {
                return Failure("Kullanici adi ve sifre zorunludur.");
            }

            var admin = await Context.Admins
                .FirstOrDefaultAsync(x => x.KullaniciAdi == username);

            var passwordResult = admin == null
                ? PasswordCheckResult.Failed
                : PasswordHasher.VerifyPassword(request.Password, admin.Sifre);

            User? appUser = null;
            if (admin == null || passwordResult == PasswordCheckResult.Failed)
            {
                appUser = await Context.Users
                    .FirstOrDefaultAsync(x => x.Username == username || x.Email == username);

                passwordResult = appUser == null
                    ? PasswordCheckResult.Failed
                    : PasswordHasher.VerifyPassword(request.Password, appUser.PasswordHash);
            }

            if ((admin == null && appUser == null) || passwordResult == PasswordCheckResult.Failed)
            {
                return Failure("Hatali kullanici adi veya sifre.", StatusCodes.Status401Unauthorized);
            }

            if (appUser != null && !appUser.EmailConfirmed)
            {
                return Failure("E-posta adresin henuz dogrulanmadi.", StatusCodes.Status403Forbidden);
            }

            if (appUser != null && !appUser.IsActive)
            {
                return Failure("Hesabin yonetici tarafindan pasife alindi.", StatusCodes.Status403Forbidden);
            }

            if (admin != null && passwordResult == PasswordCheckResult.SuccessRehashNeeded)
            {
                admin.Sifre = PasswordHasher.HashPassword(request.Password);
                await Context.SaveChangesAsync();
            }

            if (appUser != null && passwordResult == PasswordCheckResult.SuccessRehashNeeded)
            {
                appUser.PasswordHash = PasswordHasher.HashPassword(request.Password);
            }

            if (appUser != null)
            {
                appUser.LastLogin = DateTime.Now;
                await Context.SaveChangesAsync();
            }

            var userId = admin?.Id ?? appUser!.Id;
            var usernameForClaim = admin?.KullaniciAdi ?? appUser!.Username;
            var role = admin == null
                ? (string.IsNullOrWhiteSpace(appUser!.Role) ? AppRoles.User : appUser.Role)
                : (string.IsNullOrWhiteSpace(admin.Rol) ? AppRoles.Admin : admin.Rol);
            var accountTable = admin == null ? "Users" : "Admins";

            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, userId.ToString()),
                new(ClaimTypes.Name, usernameForClaim),
                new(ClaimTypes.Role, role),
                new("AccountTable", accountTable)
            };

            if (!string.IsNullOrWhiteSpace(appUser?.TradeCode))
            {
                claims.Add(new Claim("TradeCode", appUser.TradeCode));
            }

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var authProperties = new AuthenticationProperties
            {
                IsPersistent = true,
                ExpiresUtc = DateTimeOffset.UtcNow.AddDays(30)
            };

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(identity),
                authProperties);

            return Success(
                admin == null ? MobileApiSupport.MapSession(appUser!) : MobileApiSupport.MapSession(admin),
                "Giris basarili.");
        }

        [HttpPost("logout")]
        public async Task<IActionResult> Logout()
        {
            AddAuditLog("Oturum", "Logout", $"{CurrentUsername} cikis yapti.");
            await Context.SaveChangesAsync();
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return Success("OK", "Cikis yapildi.");
        }

        [HttpGet("me")]
        public async Task<IActionResult> Me()
        {
            var accountTable = User.FindFirstValue("AccountTable");
            if (string.Equals(accountTable, "Users", StringComparison.OrdinalIgnoreCase))
            {
                var appUser = await Context.Users
                    .AsNoTracking()
                    .FirstOrDefaultAsync(x => x.Id == CurrentUserId);

                if (appUser == null)
                {
                    return Failure("Kullanici bulunamadi.", StatusCodes.Status404NotFound);
                }

                return Success(MobileApiSupport.MapSession(appUser));
            }

            var admin = await Context.Admins
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == CurrentUserId);

            if (admin == null)
            {
                return Failure("Kullanici bulunamadi.", StatusCodes.Status404NotFound);
            }

            return Success(MobileApiSupport.MapSession(admin));
        }
    }
}
