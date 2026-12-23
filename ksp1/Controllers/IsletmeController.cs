using System.Globalization;
using System.Security.Claims;
using System.Text;
using ksp1.Models;
using ksp1.Security;
using ksp1.Services.Billing;
using ksp1.Services.Reports;
using ksp1.Services.Trades;
using ksp1.Ui;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ksp1.Controllers
{
    [Authorize]
    [AutoValidateAntiforgeryToken]
    public class IsletmeController : Controller
    {
        private const int HistoryRowLimit = 500;
        private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

        private readonly Context _context;
        private readonly IPlanGuard _planGuard;
        private readonly IPlanResolver _plans;
        private readonly IActiveTradeResolver _activeTrade;
        private readonly ReportBuilder _reports;

        public IsletmeController(Context context, IPlanGuard planGuard, IPlanResolver plans, IActiveTradeResolver activeTrade, ReportBuilder reports)
        {
            _context = context;
            _planGuard = planGuard;
            _plans = plans;
            _activeTrade = activeTrade;
            _reports = reports;
        }

        private int CurrentUserId => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;

        private IQueryable<Cari> ScopedCariler => _context.Cariler.Where(x => x.OwnerAdminId == CurrentUserId);

        [HttpGet("/isletme/cariler.csv")]
        public async Task<IActionResult> CarilerCsv(string? tip)
        {
            var decision = await _planGuard.CanUseAsync(User, PlanFeatures.ReportExport);
            if (!decision.Allowed)
            {
                return Upgrade(decision);
            }

            var groups = TradeUi.Groups((await _activeTrade.ResolveAsync(User, HttpContext))?.Profile);
            var query = ScopedCariler;
            if (!string.IsNullOrWhiteSpace(tip))
            {
                var index = TradeUi.GroupIndex(tip.Trim(), groups);
                var tips = index >= 0 ? TradeUi.TipsFor(groups, index) : new[] { tip.Trim() };
                query = query.Where(x => tips.Contains(x.Tip));
            }

            var list = await query.OrderBy(x => x.Tip).ThenBy(x => x.Ad).AsNoTracking().ToListAsync();
            var csv = new CsvBuilder("Grup", "Ad / Unvan", "Telefon", "Adres", "Borç", "Alacak", "Bakiye", "Durum", "Kayıt tarihi");
            foreach (var item in list)
            {
                var bakiye = item.Borc - item.Alacak;
                csv.Row(
                    TradeUi.MapTip(item.Tip, groups),
                    item.Ad,
                    item.Telefon,
                    item.Adres,
                    Amount(item.Borc),
                    Amount(item.Alacak),
                    Amount(bakiye),
                    bakiye > 0 ? "Borçlu" : bakiye < 0 ? "Alacaklı" : "Kapalı",
                    item.KayitTarihi.ToString("dd.MM.yyyy", Turkish));
            }

            AddAuditLog("Rapor", "Export", $"Cari listesi dışa aktarıldı ({list.Count} kayıt).");
            await _context.SaveChangesAsync();
            return csv.ToFile(this, "cariler-" + DateTime.Today.ToString("yyyy-MM-dd") + ".csv");
        }

        [HttpGet("/isletme/hareketler.csv")]
        public async Task<IActionResult> HareketlerCsv(int? yil, int? ay)
        {
            var decision = await _planGuard.CanUseAsync(User, PlanFeatures.ReportExport);
            if (!decision.Allowed)
            {
                return Upgrade(decision);
            }

            var today = DateTime.Today;
            var year = yil is >= 2000 and <= 2100 ? yil.Value : today.Year;
            var month = ay is >= 1 and <= 12 ? ay.Value : today.Month;
            var start = new DateTime(year, month, 1);
            var end = start.AddMonths(1);

            var groups = TradeUi.Groups((await _activeTrade.ResolveAsync(User, HttpContext))?.Profile);
            var rows = await _context.CariIslemler
                .Where(x => x.OwnerAdminId == CurrentUserId && x.Tarih >= start && x.Tarih < end)
                .Include(x => x.Cari)
                .OrderBy(x => x.Tarih)
                .ThenBy(x => x.Id)
                .AsNoTracking()
                .ToListAsync();

            var csv = new CsvBuilder("Tarih", "Cari", "Grup", "Hareket", "Ürün / açıklama", "Miktar", "Birim", "Birim fiyat", "Tutar", "Vade");
            foreach (var item in rows)
            {
                csv.Row(
                    item.Tarih.ToString("dd.MM.yyyy HH:mm", Turkish),
                    item.Cari?.Ad,
                    TradeUi.MapTip(item.Cari?.Tip, groups),
                    TradeUi.MovementLabel(item.IslemTuru),
                    TradeUi.Describe(item),
                    item.Miktar == 0 ? "" : item.Miktar.ToString("0.##", Turkish),
                    item.Birim,
                    item.BirimFiyat == 0 ? "" : Amount(item.BirimFiyat),
                    Amount(item.Tutar),
                    item.VadeTarihi?.ToString("dd.MM.yyyy", Turkish));
            }

            AddAuditLog("Rapor", "Export", $"{start:MM.yyyy} hareketleri dışa aktarıldı ({rows.Count} kayıt).");
            await _context.SaveChangesAsync();
            return csv.ToFile(this, $"hareketler-{year}-{month:00}.csv");
        }

        [HttpGet("/isletme/cariler.{format:regex(^(xlsx|pdf)$)}")]
        public async Task<IActionResult> Cariler(string format, string? tip, CancellationToken cancellationToken)
        {
            string[]? tips = null;
            if (!string.IsNullOrWhiteSpace(tip))
            {
                var groups = TradeUi.Groups((await _activeTrade.ResolveAsync(User, HttpContext))?.Profile);
                var index = TradeUi.GroupIndex(tip.Trim(), groups);
                tips = index >= 0 ? TradeUi.TipsFor(groups, index) : new[] { tip.Trim() };
            }

            return await ReportFileAsync(format, "cariler", async shop => await _reports.CarilerAsync(CurrentUserId, shop, tips, tip?.Trim(), cancellationToken));
        }

        [HttpGet("/isletme/hareketler.{format:regex(^(xlsx|pdf)$)}")]
        public Task<IActionResult> Hareketler(string format, int? yil, int? ay, CancellationToken cancellationToken) =>
            ReportFileAsync(format, "hareketler", async shop => await _reports.HareketlerAsync(CurrentUserId, shop, ReadMonth(yil, ay), cancellationToken));

        [HttpGet("/isletme/giderler.{format:regex(^(xlsx|pdf)$)}")]
        public Task<IActionResult> Giderler(string format, int? yil, int? ay, CancellationToken cancellationToken) =>
            ReportFileAsync(format, "giderler", async shop => await _reports.GiderlerAsync(CurrentUserId, shop, ReadMonth(yil, ay), cancellationToken));

        [HttpGet("/isletme/ekstre/{id:int}.{format:regex(^(xlsx|pdf)$)}")]
        public Task<IActionResult> Ekstre(int id, string format, CancellationToken cancellationToken) =>
            ReportFileAsync(format, "ekstre-" + id, shop => _reports.EkstreAsync(CurrentUserId, shop, id, cancellationToken));

        private static DateTime ReadMonth(int? yil, int? ay) => new(
            yil is >= 2000 and <= 2100 ? yil.Value : DateTime.Today.Year,
            ay is >= 1 and <= 12 ? ay.Value : DateTime.Today.Month,
            1);

        private async Task<IActionResult> ReportFileAsync(string format, string name, Func<string, Task<ReportTable?>> build)
        {
            var decision = await _planGuard.CanUseAsync(User, PlanFeatures.ReportExport);
            if (!decision.Allowed)
            {
                return Upgrade(decision);
            }

            var table = await build(await ShopNameAsync());
            if (table == null)
            {
                return NotFound();
            }

            AddAuditLog("Rapor", "Export", $"{table.Title} {format} olarak alındı ({table.Rows.Count} satır).");
            await _context.SaveChangesAsync();
            var fileName = $"{name}-{DateTime.Today:yyyy-MM-dd}.{format}";
            return format == "pdf"
                ? File(PdfExporter.Build(table), "application/pdf", fileName)
                : File(ExcelExporter.Build(table), ExcelExporter.ContentType, fileName);
        }

        [HttpGet("/isletme/hatirlat/{id:int}")]
        public async Task<IActionResult> Hatirlat(int id)
        {
            var decision = await _planGuard.CanUseAsync(User, PlanFeatures.Reminders);
            if (!decision.Allowed)
            {
                return Upgrade(decision);
            }

            var cari = await ScopedCariler.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
            if (cari == null)
            {
                return RedirectToAction("Index", "Home");
            }

            var reminder = await ksp1.Services.ReminderService.BuildAsync(_context, CurrentUserId, cari.Id);
            if (!reminder.Ok)
            {
                TempData["PlanMesaj"] = reminder.Message;
                return Redirect(TradeUi.ListUrl(cari.Tip));
            }

            ksp1.Services.ReminderService.LogSent(_context, CurrentUserId, User.Identity?.Name ?? "Sistem", cari.Id, cari.Ad, cari.Borc - cari.Alacak);
            await _context.SaveChangesAsync();
            return Redirect(reminder.WhatsAppUrl!);
        }

        [HttpGet("/isletme/islem-gecmisi")]
        public async Task<IActionResult> IslemGecmisi(string? q)
        {
            var effective = await _plans.ResolveAsync(User);
            var logs = IsAdmin ? _context.AuditLogs : _context.AuditLogs.Where(x => x.OwnerAdminId == CurrentUserId);
            var hiddenCount = 0;
            if (effective.AuditDays is int days)
            {
                var from = DateTime.Today.AddDays(-days);
                hiddenCount = await logs.CountAsync(x => x.CreatedAt < from);
                logs = logs.Where(x => x.CreatedAt >= from);
            }

            q = q?.Trim();
            if (!string.IsNullOrWhiteSpace(q))
            {
                logs = logs.Where(x => x.Description.Contains(q) || x.EntityName.Contains(q) || (x.UserName != null && x.UserName.Contains(q)));
            }

            var page = new AuditHistoryPage
            {
                Effective = effective,
                Query = q,
                HiddenCount = hiddenCount,
                RowLimit = HistoryRowLimit,
                Rows = await logs
                    .OrderByDescending(x => x.CreatedAt)
                    .ThenByDescending(x => x.Id)
                    .Take(HistoryRowLimit)
                    .AsNoTracking()
                    .ToListAsync()
            };
            return View(page);
        }

        private bool IsAdmin => User.IsInRole(AppRoles.Admin);

        private IActionResult Upgrade(PlanDecision decision)
        {
            TempData["OdemeMesaj"] = decision.Message;
            return Redirect(decision.UpgradeUrl);
        }

        private async Task<string> ShopNameAsync()
        {
            if (!string.Equals(User.FindFirstValue("AccountTable"), "Users", StringComparison.OrdinalIgnoreCase))
            {
                return User.Identity?.Name ?? "Caricep";
            }

            var row = await _context.Users.AsNoTracking()
                .Where(x => x.Id == CurrentUserId)
                .Select(x => new { x.BusinessName, x.FullName })
                .FirstOrDefaultAsync();
            if (!string.IsNullOrWhiteSpace(row?.BusinessName))
            {
                return row.BusinessName;
            }

            return !string.IsNullOrWhiteSpace(row?.FullName) ? row.FullName : "dükkanımız";
        }

        private void AddAuditLog(string entityName, string actionType, string description, int? entityId = null)
        {
            _context.AuditLogs.Add(new AuditLog
            {
                OwnerAdminId = CurrentUserId,
                EntityName = entityName,
                ActionType = actionType,
                Description = description.Length > 500 ? description[..500] : description,
                EntityId = entityId,
                UserName = User.Identity?.Name,
                CreatedAt = DateTime.Now
            });
        }

        private static string Amount(decimal value) => value.ToString("0.00", Turkish);

        private static string? WhatsAppPhone(string? raw)
        {
            var digits = new string((raw ?? "").Where(char.IsDigit).ToArray());
            if (digits.StartsWith("00"))
            {
                digits = digits[2..];
            }

            if (digits.Length == 11 && digits.StartsWith("05"))
            {
                return "9" + digits;
            }

            if (digits.Length == 10 && digits.StartsWith("5"))
            {
                return "90" + digits;
            }

            if (digits.Length == 12 && digits.StartsWith("905"))
            {
                return digits;
            }

            return null;
        }

        private sealed class CsvBuilder
        {
            private readonly StringBuilder _builder = new();

            public CsvBuilder(params string[] headers)
            {
                Row(headers);
            }

            public void Row(params string?[] cells)
            {
                _builder.AppendJoin(';', cells.Select(Escape)).Append("\r\n");
            }

            public FileContentResult ToFile(Controller controller, string fileName)
            {
                var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(_builder.ToString())).ToArray();
                return controller.File(bytes, "text/csv; charset=utf-8", fileName);
            }

            private static string Escape(string? value)
            {
                value ??= "";
                if (value.Length > 0 && "=+-@\t\r".Contains(value[0]) && !decimal.TryParse(value, NumberStyles.Number, Turkish, out _))
                {
                    value = "'" + value;
                }

                return value.IndexOfAny(new[] { ';', '"', '\n', '\r' }) >= 0
                    ? "\"" + value.Replace("\"", "\"\"") + "\""
                    : value;
            }
        }
    }

    public sealed class AuditHistoryPage
    {
        public required EffectivePlan Effective { get; init; }
        public string? Query { get; init; }
        public int HiddenCount { get; init; }
        public int RowLimit { get; init; }
        public List<AuditLog> Rows { get; init; } = new();
    }
}
