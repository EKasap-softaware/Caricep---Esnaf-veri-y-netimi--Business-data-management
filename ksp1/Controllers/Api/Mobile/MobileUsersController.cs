using ksp1.Models;
using ksp1.Models.ApiResponses;
using ksp1.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ksp1.Controllers.Api.Mobile
{
    [Authorize(Roles = AppRoles.Admin)]
    [Route("api/mobile/users")]
    public class MobileUsersController : MobileApiControllerBase
    {
        public MobileUsersController(Context context) : base(context)
        {
        }

        [HttpGet]
        public async Task<IActionResult> GetUsers()
        {
            var users = await Context.Admins
                .OrderBy(x => x.KullaniciAdi)
                .AsNoTracking()
                .Select(x => new MobileAdminUserResponse
                {
                    Id = x.Id,
                    Username = x.KullaniciAdi,
                    Role = string.IsNullOrWhiteSpace(x.Rol) ? AppRoles.User : x.Rol,
                    IsCurrentUser = x.Id == CurrentUserId
                })
                .ToListAsync();

            return Success(users);
        }

        [HttpPost]
        public async Task<IActionResult> CreateUser([FromBody] MobileSaveUserRequest request)
        {
            var username = request.Username?.Trim() ?? string.Empty;
            var role = NormalizeRole(request.Role);

            if (string.IsNullOrWhiteSpace(username))
            {
                return Failure("Kullanici adi zorunludur.");
            }

            if (role == null)
            {
                return Failure("Rol yalnizca Admin veya User olabilir.");
            }

            if (string.IsNullOrWhiteSpace(request.Password))
            {
                return Failure("Yeni kullanici icin sifre zorunludur.");
            }

            if (request.Password.Length < 8)
            {
                return Failure("Sifre en az 8 karakter olmalidir.");
            }

            var sameUsername = await Context.Admins.AnyAsync(x => x.KullaniciAdi == username);
            if (sameUsername)
            {
                return Failure("Bu kullanici adi zaten kayitli.");
            }

            var user = new Admin
            {
                KullaniciAdi = username,
                Rol = role,
                Sifre = PasswordHasher.HashPassword(request.Password)
            };

            Context.Admins.Add(user);
            AddAuditLog("Kullanici", "Create", $"{username} kullanicisi olusturuldu.");
            await Context.SaveChangesAsync();

            return Success(new MobileAdminUserResponse
            {
                Id = user.Id,
                Username = user.KullaniciAdi,
                Role = user.Rol,
                IsCurrentUser = user.Id == CurrentUserId
            }, "Kullanici olusturuldu.");
        }

        [HttpPut("{id:int}")]
        public async Task<IActionResult> UpdateUser(int id, [FromBody] MobileSaveUserRequest request)
        {
            var user = await Context.Admins.FindAsync(id);
            if (user == null)
            {
                return Failure("Kullanici bulunamadi.", StatusCodes.Status404NotFound);
            }

            var username = request.Username?.Trim() ?? string.Empty;
            var role = NormalizeRole(request.Role);

            if (string.IsNullOrWhiteSpace(username))
            {
                return Failure("Kullanici adi zorunludur.");
            }

            if (role == null)
            {
                return Failure("Rol yalnizca Admin veya User olabilir.");
            }

            var sameUsername = await Context.Admins.AnyAsync(x => x.KullaniciAdi == username && x.Id != id);
            if (sameUsername)
            {
                return Failure("Bu kullanici adi zaten kayitli.");
            }

            var adminCount = await Context.Admins.CountAsync(x => x.Rol == AppRoles.Admin);
            if (user.Rol == AppRoles.Admin && role != AppRoles.Admin && adminCount <= 1)
            {
                return Failure("Sistemde en az bir Admin kalmalidir.");
            }

            user.KullaniciAdi = username;
            user.Rol = role;

            if (!string.IsNullOrWhiteSpace(request.Password))
            {
                if (request.Password.Length < 8)
                {
                    return Failure("Sifre en az 8 karakter olmalidir.");
                }

                user.Sifre = PasswordHasher.HashPassword(request.Password);
            }

            AddAuditLog("Kullanici", "Update", $"{username} kullanicisi guncellendi.", user.Id);
            await Context.SaveChangesAsync();

            return Success(new MobileAdminUserResponse
            {
                Id = user.Id,
                Username = user.KullaniciAdi,
                Role = user.Rol,
                IsCurrentUser = user.Id == CurrentUserId
            }, "Kullanici guncellendi.");
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> DeleteUser(int id)
        {
            var user = await Context.Admins.FindAsync(id);
            if (user == null)
            {
                return Failure("Kullanici bulunamadi.", StatusCodes.Status404NotFound);
            }

            if (string.Equals(user.KullaniciAdi, CurrentUsername, StringComparison.OrdinalIgnoreCase))
            {
                return Failure("Giris yaptiginiz kullaniciyi silemezsiniz.");
            }

            var adminCount = await Context.Admins.CountAsync(x => x.Rol == AppRoles.Admin);
            if (user.Rol == AppRoles.Admin && adminCount <= 1)
            {
                return Failure("Sistemde en az bir Admin kalmalidir.");
            }

            var hasData = await Context.Cariler.AnyAsync(x => x.OwnerAdminId == id)
                || await Context.CariIslemler.AnyAsync(x => x.OwnerAdminId == id)
                || await Context.Giderler.AnyAsync(x => x.OwnerAdminId == id)
                || await Context.HazirUrunler.AnyAsync(x => x.OwnerAdminId == id);

            if (hasData)
            {
                return Failure("Bu kullaniciya ait veri oldugu icin once kayitlari tasimadan silemezsiniz.");
            }

            AddAuditLog("Kullanici", "Delete", $"{user.KullaniciAdi} kullanicisi silindi.", user.Id);
            Context.Admins.Remove(user);
            await Context.SaveChangesAsync();

            return Success("OK", "Kullanici silindi.");
        }

        private static string? NormalizeRole(string? role)
        {
            var value = role?.Trim();
            if (string.Equals(value, AppRoles.Admin, StringComparison.OrdinalIgnoreCase))
            {
                return AppRoles.Admin;
            }

            if (string.IsNullOrWhiteSpace(value) || string.Equals(value, AppRoles.User, StringComparison.OrdinalIgnoreCase))
            {
                return AppRoles.User;
            }

            return null;
        }
    }
}
