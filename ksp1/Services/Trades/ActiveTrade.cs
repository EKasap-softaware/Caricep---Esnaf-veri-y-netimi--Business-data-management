using System.Security.Claims;
using ksp1.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace ksp1.Services.Trades
{
    public sealed record ActiveTrade(ITradeProfile Profile, IReadOnlyDictionary<string, decimal> Answers, bool IsPreview);

    public interface IActiveTradeResolver
    {
        Task<ActiveTrade?> ResolveAsync(ClaimsPrincipal user, HttpContext httpContext);
    }

    public static class TradeSelection
    {
        public const string Cookie = "caricep_trade";

        public static string? Read(HttpContext httpContext)
        {
            return httpContext.Request.Cookies.TryGetValue(Cookie, out var value) ? value : null;
        }

        public static void Remember(HttpContext httpContext, string code)
        {
            httpContext.Response.Cookies.Append(Cookie, code, new CookieOptions
            {
                HttpOnly = true,
                IsEssential = true,
                SameSite = SameSiteMode.Lax,
                Secure = httpContext.Request.IsHttps,
                Expires = DateTimeOffset.UtcNow.AddYears(1)
            });
        }

        public static IReadOnlyDictionary<string, decimal> SampleAnswers(ITradeProfile profile)
        {
            var answers = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
            foreach (var question in profile.Questions)
            {
                if (TradeAnswers.TryParse(question.Placeholder, out var value))
                {
                    answers[question.Key] = value;
                }
            }

            return answers;
        }
    }

    public sealed class ActiveTradeResolver : IActiveTradeResolver
    {
        private const string DefaultPreviewCode = "genel";

        private readonly Context _context;
        private readonly ITradeCatalog _catalog;
        private ActiveTrade? _cached;
        private bool _resolved;

        public ActiveTradeResolver(Context context, ITradeCatalog catalog)
        {
            _context = context;
            _catalog = catalog;
        }

        public async Task<ActiveTrade?> ResolveAsync(ClaimsPrincipal user, HttpContext httpContext)
        {
            if (_resolved)
            {
                return _cached;
            }

            _cached = await ResolveCoreAsync(user, httpContext);
            _resolved = true;
            return _cached;
        }

        private async Task<ActiveTrade?> ResolveCoreAsync(ClaimsPrincipal user, HttpContext httpContext)
        {
            if (user.Identity?.IsAuthenticated != true)
            {
                return null;
            }

            var isUserAccount = string.Equals(user.FindFirstValue("AccountTable"), "Users", StringComparison.OrdinalIgnoreCase);
            if (isUserAccount && int.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
            {
                var row = await _context.Users.AsNoTracking()
                    .Where(x => x.Id == userId)
                    .Select(x => new { x.TradeCode, x.TradeAnswersJson })
                    .FirstOrDefaultAsync();

                // Tek marka: herkes Caricep profili. Eski bölümle açılan hesaplar kendi grup adlarını korur.
                var own = TradeCatalog.ForAccount(row?.TradeCode);
                return new ActiveTrade(own, TradeAnswers.Read(row?.TradeAnswersJson), false);
            }

            var preview = _catalog.Find(TradeSelection.Read(httpContext)) ?? _catalog.Find(DefaultPreviewCode);
            return preview == null ? null : new ActiveTrade(preview, TradeSelection.SampleAnswers(preview), true);
        }
    }
}
