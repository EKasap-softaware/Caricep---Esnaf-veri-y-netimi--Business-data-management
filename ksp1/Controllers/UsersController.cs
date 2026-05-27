using ksp1.Models;
using ksp1.Models.ViewModels;
using ksp1.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace ksp1.Controllers
{
    [Authorize(Roles = "Admin")]
    [AutoValidateAntiforgeryToken]
    public class UsersController : Controller
    {
        private readonly Context _context;

        public UsersController(Context context)
        {
            _context = context;
        }

        private int CurrentUserId
        {
            get
            {
                var value = User.FindFirstValue(ClaimTypes.NameIdentifier);
                return int.TryParse(value, out var id) ? id : 0;
            }
        }

        public async Task<IActionResult> Index()
        {
            ViewBag.CurrentUsername = User.Identity?.Name;
            var normalUsers = await _context.Users
                .OrderBy(x => x.Username)
                .AsNoTracking()
                .ToListAsync();

            var adminUsers = await _context.Admins
                .OrderBy(x => x.KullaniciAdi)
                .AsNoTracking()
                .ToListAsync();

            var users = adminUsers
                .Select(x => new UserManagementViewModel
                {
                    Id = x.Id,
                    Username = x.KullaniciAdi,
                    FullName = x.KullaniciAdi,
                    Email = "-",
                    Role = string.IsNullOrWhiteSpace(x.Rol) ? AppRoles.Admin : x.Rol,
                    Source = "Admins",
                    CanEdit = false
                })
                .Concat(normalUsers.Select(x => new UserManagementViewModel
                {
                    Id = x.Id,
                    Username = x.Username,
                    FullName = x.FullName,
                    Email = x.Email,
                    Phone = x.Phone,
                    Role = x.Role,
                    Source = "Users",
                    CanEdit = true
                }))
                .OrderByDescending(x => x.Source == "Admins")
                .ThenBy(x => x.Username)
                .ToList();

            return View(users);
        }

        [HttpPost]
        public async Task<IActionResult> Save(int id, string kullaniciAdi, string rol, string? sifre, string? fullName, string? email, string? phone)
        {
            kullaniciAdi = kullaniciAdi?.Trim() ?? string.Empty;
            fullName = string.IsNullOrWhiteSpace(fullName) ? kullaniciAdi : fullName.Trim();
            email = string.IsNullOrWhiteSpace(email) ? $"{kullaniciAdi}@caricep.local" : email.Trim();
            rol = "User";

            if (string.IsNullOrWhiteSpace(kullaniciAdi))
            {
                return Json(new { success = false, message = "Kullanici adi zorunludur." });
            }

            if (rol != "Admin" && rol != "User")
            {
                return Json(new { success = false, message = "Rol yalnizca Admin veya User olabilir." });
            }

            var sameUsername = await _context.Users
                .FirstOrDefaultAsync(x => (x.Username == kullaniciAdi || x.Email == email) && x.Id != id);

            if (sameUsername != null)
            {
                return Json(new { success = false, message = "Bu kullanici adi zaten kayitli." });
            }

            if (id == 0)
            {
                if (string.IsNullOrWhiteSpace(sifre))
                {
                    return Json(new { success = false, message = "Yeni kullanici icin sifre zorunludur." });
                }

                if (sifre.Length < 8)
                {
                    return Json(new { success = false, message = "Sifre en az 8 karakter olmalidir." });
                }

                _context.Users.Add(new User
                {
                    Username = kullaniciAdi,
                    FullName = fullName,
                    Email = email,
                    Phone = string.IsNullOrWhiteSpace(phone) ? null : phone.Trim(),
                    Role = AppRoles.User,
                    PasswordHash = PasswordHasher.HashPassword(sifre),
                    CreatedAt = DateTime.Now,
                    IsActive = true
                });

                AddAuditLog("Kullanici", "Create", $"{kullaniciAdi} kullanicisi olusturuldu.");
            }
            else
            {
                var user = await _context.Users.FindAsync(id);
                if (user == null)
                {
                    return Json(new { success = false, message = "Kullanici bulunamadi." });
                }

                user.Username = kullaniciAdi;
                user.FullName = fullName;
                user.Email = email;
                user.Phone = string.IsNullOrWhiteSpace(phone) ? null : phone.Trim();
                if (!string.IsNullOrWhiteSpace(sifre))
                {
                    if (sifre.Length < 8)
                    {
                        return Json(new { success = false, message = "Sifre en az 8 karakter olmalidir." });
                    }

                    user.PasswordHash = PasswordHasher.HashPassword(sifre);
                }

                AddAuditLog("Kullanici", "Update", $"{kullaniciAdi} kullanicisi guncellendi.", user.Id);
            }

            await _context.SaveChangesAsync();
            return Json(new { success = true });
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            var user = await _context.Users.FindAsync(id);
            if (user == null)
            {
                return Json(new { success = false, message = "Kullanici bulunamadi." });
            }

            if (string.Equals(user.Username, User.Identity?.Name, StringComparison.OrdinalIgnoreCase))
            {
                return Json(new { success = false, message = "Giris yaptiginiz kullaniciyi silemezsiniz." });
            }

            var hasData = await _context.Cariler.AnyAsync(x => x.OwnerAdminId == id)
                || await _context.CariIslemler.AnyAsync(x => x.OwnerAdminId == id)
                || await _context.Giderler.AnyAsync(x => x.OwnerAdminId == id)
                || await _context.HazirUrunler.AnyAsync(x => x.OwnerAdminId == id);

            if (hasData)
            {
                return Json(new { success = false, message = "Bu kullaniciya ait veri oldugu icin once kayitlari tasimadan silemezsiniz." });
            }

            AddAuditLog("Kullanici", "Delete", $"{user.Username} kullanicisi silindi.", user.Id);
            _context.Users.Remove(user);
            await _context.SaveChangesAsync();
            return Json(new { success = true });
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
    }
}
