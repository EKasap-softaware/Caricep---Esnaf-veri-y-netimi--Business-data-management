using System.Security.Claims;
using ksp1.Models;
using ksp1.Models.ApiResponses;
using ksp1.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ksp1.Controllers.Api.Mobile
{
    [ApiController]
    [Authorize]
    public abstract class MobileApiControllerBase : ControllerBase
    {
        protected MobileApiControllerBase(Context context)
        {
            Context = context;
        }

        protected Context Context { get; }

        protected int CurrentUserId
        {
            get
            {
                var value = User.FindFirstValue(ClaimTypes.NameIdentifier);
                return int.TryParse(value, out var id) ? id : 0;
            }
        }

        protected string CurrentUsername => User.Identity?.Name ?? "Sistem";

        protected bool IsAdmin => User.IsInRole(AppRoles.Admin);

        protected IQueryable<Cari> ScopedCariler => Context.Cariler.Where(x => x.OwnerAdminId == CurrentUserId);

        protected IQueryable<CariIslem> ScopedCariIslemler => Context.CariIslemler.Where(x => x.OwnerAdminId == CurrentUserId);

        protected IQueryable<Gider> ScopedGiderler => Context.Giderler.Where(x => x.OwnerAdminId == CurrentUserId);

        protected IQueryable<HazirUrun> ScopedHazirUrunler => Context.HazirUrunler.Where(x => x.OwnerAdminId == CurrentUserId);

        protected IQueryable<AuditLog> ScopedAuditLogs => Context.AuditLogs.Where(x => x.OwnerAdminId == CurrentUserId);

        protected IQueryable<Cari> VisibleCariler => ScopedCariler;

        protected IQueryable<CariIslem> VisibleCariIslemler => ScopedCariIslemler;

        protected IQueryable<AuditLog> VisibleAuditLogs => IsAdmin ? Context.AuditLogs : ScopedAuditLogs;

        protected IQueryable<CariKategori> ScopedCariKategorileri => Context.CariKategorileri.Where(x => x.OwnerAdminId == CurrentUserId);

        /// <summary>
        /// Hesabın 3 cari grubu (web ile aynı): yeni hesaplarda Müşteriler/Firmalar/Tedarikçiler,
        /// eski esnaf bölümüyle açılmış hesaplarda o bölümün grup adları.
        /// </summary>
        protected async Task<string[]> AccountGroupsAsync()
        {
            string? tradeCode = null;
            if (string.Equals(User.FindFirstValue("AccountTable"), "Users", StringComparison.OrdinalIgnoreCase))
            {
                tradeCode = await Context.Users.AsNoTracking()
                    .Where(x => x.Id == CurrentUserId)
                    .Select(x => x.TradeCode)
                    .FirstOrDefaultAsync();
            }

            return ksp1.Ui.TradeUi.Groups(ksp1.Services.Trades.TradeCatalog.ForAccount(tradeCode));
        }

        protected Task<Cari?> FindOwnedCariAsync(int id)
        {
            return ScopedCariler.FirstOrDefaultAsync(x => x.Id == id);
        }

        protected Task<CariIslem?> FindOwnedTransactionAsync(int id)
        {
            return ScopedCariIslemler.FirstOrDefaultAsync(x => x.Id == id);
        }

        protected Task<Gider?> FindOwnedExpenseAsync(int id)
        {
            return ScopedGiderler.FirstOrDefaultAsync(x => x.Id == id);
        }

        protected IActionResult Success<T>(T data, string message = "Islem basarili.")
        {
            return Ok(new ApiResponse<T>
            {
                Success = true,
                Message = message,
                Data = data,
                StatusCode = StatusCodes.Status200OK
            });
        }

        protected IActionResult Failure(string message, int statusCode = StatusCodes.Status400BadRequest)
        {
            return StatusCode(statusCode, new ApiResponse<object?>
            {
                Success = false,
                Message = message,
                Data = null,
                StatusCode = statusCode
            });
        }

        protected void AddAuditLog(string entityName, string actionType, string description, int? entityId = null)
        {
            Context.AuditLogs.Add(new AuditLog
            {
                OwnerAdminId = CurrentUserId,
                EntityName = entityName,
                ActionType = actionType,
                Description = description,
                EntityId = entityId,
                UserName = CurrentUsername,
                CreatedAt = DateTime.Now
            });
        }
    }
}
