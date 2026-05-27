using System.Security.Claims;
using ksp1.Models;
using ksp1.Models.ApiResponses;
using ksp1.Security;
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
        public MobileAuthController(Context context) : base(context)
        {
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

            if (admin == null || passwordResult == PasswordCheckResult.Failed)
            {
                return Failure("Hatali kullanici adi veya sifre.", StatusCodes.Status401Unauthorized);
            }

            if (passwordResult == PasswordCheckResult.SuccessRehashNeeded)
            {
                admin.Sifre = PasswordHasher.HashPassword(request.Password);
                await Context.SaveChangesAsync();
            }

            var role = string.IsNullOrWhiteSpace(admin.Rol) ? AppRoles.User : admin.Rol;
            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, admin.Id.ToString()),
                new(ClaimTypes.Name, admin.KullaniciAdi),
                new(ClaimTypes.Role, role)
            };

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

            return Success(MobileApiSupport.MapSession(admin), "Giris basarili.");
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
