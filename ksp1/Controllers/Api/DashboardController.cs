using ksp1.Models;
using ksp1.Models.ApiResponses;
using ksp1.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace ksp1.Controllers.Api
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class DashboardController : ControllerBase
    {
        private readonly Context _context;

        public DashboardController(Context context)
        {
            _context = context;
        }

   
        private int GetCurrentUserId()
        {
            var value = User.FindFirstValue(ClaimTypes.NameIdentifier);
            return int.TryParse(value, out var userId) ? userId : 0;
        }

        private bool CanAccessUser(int userId)
        {
            return User.IsInRole(AppRoles.Admin) || GetCurrentUserId() == userId;
        }
    }
}
