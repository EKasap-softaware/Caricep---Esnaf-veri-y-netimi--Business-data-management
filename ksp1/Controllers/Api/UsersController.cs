using ksp1.Models;
using ksp1.Models.ApiResponses;
using ksp1.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ksp1.Controllers.Api
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = AppRoles.Admin)]
    public class UsersController : ControllerBase
    {
        private readonly Context _context;

        public UsersController(Context context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<ApiResponse<List<UserProfileResponse>>> GetUsers()
        {
            var users = await _context.Users
                .OrderByDescending(u => u.CreatedAt)
                .Select(u => new UserProfileResponse
                {
                    Id = u.Id,
                    Username = u.Username,
                    Email = u.Email,
                    FullName = u.FullName,
                    Phone = u.Phone,
                    BusinessType = u.BusinessType,
                    Role = u.Role,
                    LastLogin = u.LastLogin,
                    IsActive = u.IsActive
                })
                .ToListAsync();

            return new ApiResponse<List<UserProfileResponse>>
            {
                Success = true,
                Message = "Başarılı",
                Data = users,
                StatusCode = 200
            };
        }

        [HttpPut("{userId}/access")]
        public async Task<ApiResponse<UserProfileResponse>> UpdateAccess(int userId, [FromBody] UpdateUserAccessRequest request)
        {
            var user = await _context.Users.FindAsync(userId);
            if (user == null)
            {
                return new ApiResponse<UserProfileResponse>
                {
                    Success = false,
                    Message = "Kullanıcı bulunamadı",
                    StatusCode = 404
                };
            }

            if (!string.IsNullOrWhiteSpace(request.Role))
            {
                var role = request.Role.Trim();
                if (role != AppRoles.Admin && role != AppRoles.User)
                {
                    return new ApiResponse<UserProfileResponse>
                    {
                        Success = false,
                        Message = "Rol sadece Admin veya User olabilir",
                        StatusCode = 400
                    };
                }

                user.Role = role;
            }

            user.IsActive = request.IsActive ?? user.IsActive;
            await _context.SaveChangesAsync();

            return new ApiResponse<UserProfileResponse>
            {
                Success = true,
                Message = "Kullanıcı erişimi güncellendi",
                Data = new UserProfileResponse
                {
                    Id = user.Id,
                    Username = user.Username,
                    Email = user.Email,
                    FullName = user.FullName,
                    Phone = user.Phone,
                    BusinessType = user.BusinessType,
                    Role = user.Role,
                    LastLogin = user.LastLogin,
                    IsActive = user.IsActive
                },
                StatusCode = 200
            };
        }
    }

    public class UpdateUserAccessRequest
    {
        public string? Role { get; set; }
        public bool? IsActive { get; set; }
    }
}
