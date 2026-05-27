using ksp1.Models;
using ksp1.Security;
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

        public LoginController(Context context)
        {
            _context = context;
        }

        [HttpGet("/giris")]
        [AllowAnonymous]
        public IActionResult Login(string? returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectToAction("Index", "Home");
            }

            ViewData["ReturnUrl"] = returnUrl;
            return View();
        }

        [HttpGet("/kayit")]
        [AllowAnonymous]
        public IActionResult Register()
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectToAction("Index", "Home");
            }

            return View();
        }

        [HttpPost("/kayit")]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        [EnableRateLimiting("auth")]
        public async Task<IActionResult> Register(string kullaniciAdi, string sifre, string sifreTekrar, string? fullName, string? email, string? phone)
        {
            kullaniciAdi = kullaniciAdi?.Trim() ?? string.Empty;
            fullName = fullName?.Trim();
            email = email?.Trim();
            phone = phone?.Trim();

            if (string.IsNullOrWhiteSpace(kullaniciAdi)
                || string.IsNullOrWhiteSpace(sifre)
                || string.IsNullOrWhiteSpace(fullName)
                || string.IsNullOrWhiteSpace(email)
                || string.IsNullOrWhiteSpace(phone))
            {
                ViewBag.Hata = "Kullanici adi, ad soyad, e-posta, telefon ve sifre zorunludur.";
                return View();
            }

            if (sifre.Length < 8)
            {
                ViewBag.Hata = "Sifre en az 8 karakter olmalidir.";
                return View();
            }

            if (sifre != sifreTekrar)
            {
                ViewBag.Hata = "Sifreler eslesmiyor.";
                return View();
            }

            var exists = await _context.Admins.AnyAsync(x => x.KullaniciAdi == kullaniciAdi)
                || await _context.Users.AnyAsync(x => x.Username == kullaniciAdi || x.Email == email);
            if (exists)
            {
                ViewBag.Hata = "Bu kullanici adi veya e-posta zaten kayitli.";
                return View();
            }

            _context.Users.Add(new User
            {
                Username = kullaniciAdi,
                FullName = fullName,
                Email = email,
                Phone = phone,
                PasswordHash = PasswordHasher.HashPassword(sifre),
                Role = AppRoles.User,
                CreatedAt = DateTime.Now,
                IsActive = true
            });

            await _context.SaveChangesAsync();
            TempData["Basari"] = "Kayit olusturuldu. Kullanici olarak giris yapabilirsiniz.";

            return Redirect("/giris");
        }

        [HttpPost("/giris")]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        [EnableRateLimiting("auth")]
        public async Task<IActionResult> GirisYap(Admin model, string? returnUrl = null)
        {
            if (model == null || string.IsNullOrWhiteSpace(model.KullaniciAdi) || string.IsNullOrWhiteSpace(model.Sifre))
            {
                ViewBag.Hata = "Lutfen kullanici adi ve sifre giriniz.";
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
                ViewBag.Hata = "Hatali kullanici adi veya sifre.";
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
