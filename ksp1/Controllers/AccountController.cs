using System.Security.Claims;
using System.Text.Json;
using ksp1.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ksp1.Controllers
{
    [Authorize]
    [AutoValidateAntiforgeryToken]
    public class AccountController : Controller
    {
        private readonly Context _context;
        private readonly string _profileFilePath;
        private static readonly SemaphoreSlim ProfileLock = new(1, 1);
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNamingPolicy = null,
            WriteIndented = true
        };

        public AccountController(Context context, IWebHostEnvironment environment)
        {
            _context = context;
            var folder = Path.Combine(environment.ContentRootPath, "App_Data", "UserProfiles");
            Directory.CreateDirectory(folder);
            _profileFilePath = Path.Combine(folder, "profiles.json");
        }

        private int CurrentUserId
        {
            get
            {
                var value = User.FindFirstValue(ClaimTypes.NameIdentifier);
                return int.TryParse(value, out var id) ? id : 0;
            }
        }

        private bool IsAdminAccount => User.IsInRole("Admin");

        [HttpGet]
        public async Task<IActionResult> Profile()
        {
            if (IsAdminAccount)
            {
                var admin = await _context.Admins.AsNoTracking().FirstOrDefaultAsync(x => x.Id == CurrentUserId);
                if (admin == null)
                {
                    return RedirectToAction("Index", "Home");
                }

                ViewBag.IsAdminProfile = true;
                ViewBag.Info = "Admin hesabi Admins tablosunda tutulur. Telefon bilgisi normal kullanici profillerinde saklanir.";
                return View(new User
                {
                    Id = admin.Id,
                    Username = admin.KullaniciAdi,
                    FullName = admin.KullaniciAdi,
                    Email = $"{admin.KullaniciAdi}@caricep.local",
                    Role = admin.Rol,
                    IsActive = true
                });
            }

            var user = await _context.Users.AsNoTracking().FirstOrDefaultAsync(x => x.Id == CurrentUserId);
            if (user != null)
            {
                return View(user);
            }

            var legacyUser = await _context.Admins.AsNoTracking().FirstOrDefaultAsync(x => x.Id == CurrentUserId && x.Rol != "Admin");
            if (legacyUser == null)
            {
                return RedirectToAction("Index", "Home");
            }

            var fileProfile = await GetFileProfileAsync("Admins", legacyUser.Id);
            ViewBag.Info = "Bu hesap eski kullanici kaydi oldugu icin telefon bilgisi veritabanina dokunmadan dosyada saklanir.";
            return View(new User
            {
                Id = legacyUser.Id,
                Username = legacyUser.KullaniciAdi,
                FullName = string.IsNullOrWhiteSpace(fileProfile?.FullName) ? legacyUser.KullaniciAdi : fileProfile.FullName,
                Email = string.IsNullOrWhiteSpace(fileProfile?.Email) ? $"{legacyUser.KullaniciAdi}@caricep.local" : fileProfile.Email,
                Phone = fileProfile?.Phone,
                BusinessType = fileProfile?.BusinessType,
                Role = legacyUser.Rol,
                IsActive = true
            });
        }

        [HttpPost]
        public async Task<IActionResult> UpdateProfile(string fullName, string email, string? phone, string? businessType)
        {
            if (IsAdminAccount)
            {
                TempData["ProfileInfo"] = "Admin hesaplari Admins tablosunda tutuldugu icin profil telefonu kaydedilmedi.";
                return RedirectToAction(nameof(Profile));
            }

            fullName = fullName?.Trim() ?? string.Empty;
            email = email?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(fullName) || string.IsNullOrWhiteSpace(email))
            {
                TempData["ProfileError"] = "Ad soyad ve e-posta zorunludur.";
                return RedirectToAction(nameof(Profile));
            }

            var user = await _context.Users.FirstOrDefaultAsync(x => x.Id == CurrentUserId);
            if (user != null)
            {
                var emailExists = await _context.Users.AnyAsync(x => x.Id != CurrentUserId && x.Email == email);
                if (emailExists)
                {
                    TempData["ProfileError"] = "Bu e-posta baska bir kullanici tarafindan kullaniliyor.";
                    return RedirectToAction(nameof(Profile));
                }

                user.FullName = fullName;
                user.Email = email;
                user.Phone = string.IsNullOrWhiteSpace(phone) ? null : phone.Trim();
                user.BusinessType = string.IsNullOrWhiteSpace(businessType) ? null : businessType.Trim();
                await _context.SaveChangesAsync();

                TempData["ProfileSuccess"] = "Profil bilgilerin kaydedildi.";
                return RedirectToAction(nameof(Profile));
            }

            var legacyUser = await _context.Admins.AsNoTracking().FirstOrDefaultAsync(x => x.Id == CurrentUserId && x.Rol != "Admin");
            if (legacyUser == null)
            {
                return RedirectToAction("Index", "Home");
            }

            await SaveFileProfileAsync(new FileUserProfile
            {
                UserId = legacyUser.Id,
                AccountTable = "Admins",
                Username = legacyUser.KullaniciAdi,
                FullName = fullName,
                Email = email,
                Phone = string.IsNullOrWhiteSpace(phone) ? null : phone.Trim(),
                BusinessType = string.IsNullOrWhiteSpace(businessType) ? null : businessType.Trim(),
                UpdatedAt = DateTime.Now
            });

            TempData["ProfileSuccess"] = "Profil bilgilerin kaydedildi.";
            return RedirectToAction(nameof(Profile));
        }

        private async Task<FileUserProfile?> GetFileProfileAsync(string accountTable, int userId)
        {
            var profiles = await ReadProfilesAsync();
            return profiles.FirstOrDefault(x => x.AccountTable == accountTable && x.UserId == userId);
        }

        private async Task SaveFileProfileAsync(FileUserProfile profile)
        {
            await ProfileLock.WaitAsync();
            try
            {
                var profiles = await ReadProfilesUnsafeAsync();
                profiles.RemoveAll(x => x.AccountTable == profile.AccountTable && x.UserId == profile.UserId);
                profiles.Add(profile);
                await using var stream = System.IO.File.Create(_profileFilePath);
                await JsonSerializer.SerializeAsync(stream, profiles.OrderBy(x => x.Username).ToList(), JsonOptions);
            }
            finally
            {
                ProfileLock.Release();
            }
        }

        private async Task<List<FileUserProfile>> ReadProfilesAsync()
        {
            await ProfileLock.WaitAsync();
            try
            {
                return await ReadProfilesUnsafeAsync();
            }
            finally
            {
                ProfileLock.Release();
            }
        }

        private async Task<List<FileUserProfile>> ReadProfilesUnsafeAsync()
        {
            if (!System.IO.File.Exists(_profileFilePath))
            {
                return new List<FileUserProfile>();
            }

            await using var stream = System.IO.File.OpenRead(_profileFilePath);
            return await JsonSerializer.DeserializeAsync<List<FileUserProfile>>(stream, JsonOptions)
                ?? new List<FileUserProfile>();
        }
    }
}
