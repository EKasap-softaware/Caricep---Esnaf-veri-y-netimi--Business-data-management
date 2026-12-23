using System.Collections.Concurrent;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace ksp1.Infrastructure
{
    /// <summary>
    /// Çift kayıt önlemi. Aynı kullanıcı aynı bilgiyi 5 saniye içinde tekrar gönderirse (butona iki kez
    /// basma, internet yavaşken tekrar deneme) ikinci istek çalıştırılmaz, birincinin cevabı döner.
    /// Birinci istek başarısızsa kayıt tutulmaz, kullanıcı hemen tekrar deneyebilir.
    /// Bellekte çalışır: site birden fazla sunucuya bölünürse ortak bir depo (Redis gibi) gerekir.
    /// </summary>
    [AttributeUsage(AttributeTargets.Method)]
    public sealed class TekKayitAttribute : Attribute, IAsyncResourceFilter
    {
        public static readonly TimeSpan Pencere = TimeSpan.FromSeconds(5);

        private static readonly ConcurrentDictionary<string, Kayit> Kayitlar = new(StringComparer.Ordinal);
        private static long _sonTemizlik;

        private sealed class Kayit
        {
            public TaskCompletionSource<IActionResult?> Sonuc { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
            public DateTime? BitisUtc { get; set; }
        }

        public async Task OnResourceExecutionAsync(ResourceExecutingContext context, ResourceExecutionDelegate next)
        {
            var key = await AnahtarAsync(context.HttpContext);
            Temizle();

            while (true)
            {
                var yeni = new Kayit();
                var mevcut = Kayitlar.GetOrAdd(key, yeni);
                if (ReferenceEquals(mevcut, yeni))
                {
                    await CalistirAsync(key, yeni, next);
                    return;
                }

                if (mevcut.BitisUtc is DateTime bitis && DateTime.UtcNow - bitis > Pencere)
                {
                    Kayitlar.TryRemove(new KeyValuePair<string, Kayit>(key, mevcut));
                    continue;
                }

                var sonuc = await mevcut.Sonuc.Task.WaitAsync(context.HttpContext.RequestAborted);
                if (sonuc != null)
                {
                    context.HttpContext.Response.Headers["X-Tekrar-Istek"] = "1";
                    context.Result = sonuc;
                    return;
                }
            }
        }

        private static async Task CalistirAsync(string key, Kayit kayit, ResourceExecutionDelegate next)
        {
            IActionResult? sonuc = null;
            try
            {
                var executed = await next();
                if (executed.Exception == null && Basarili(executed.Result))
                {
                    sonuc = executed.Result;
                }
            }
            finally
            {
                kayit.BitisUtc = DateTime.UtcNow;
                if (sonuc == null)
                {
                    Kayitlar.TryRemove(new KeyValuePair<string, Kayit>(key, kayit));
                }

                kayit.Sonuc.TrySetResult(sonuc);
            }
        }

        private static bool Basarili(IActionResult? result) => result switch
        {
            JsonResult json => json.Value?.GetType().GetProperty("success")?.GetValue(json.Value) is not false,
            ObjectResult obj => (obj.StatusCode ?? 200) < 400,
            RedirectResult or RedirectToActionResult or LocalRedirectResult => true,
            _ => false
        };

        private static async Task<string> AnahtarAsync(HttpContext http)
        {
            var request = http.Request;
            var text = new StringBuilder();
            void Ekle(string? value) => text.Append(value?.Length ?? -1).Append(':').Append(value).Append('|');

            Ekle(http.User.FindFirstValue("AccountTable"));
            Ekle(http.User.FindFirstValue(ClaimTypes.NameIdentifier));
            Ekle(request.Path.Value?.ToLowerInvariant());

            if (request.HasFormContentType)
            {
                var form = await request.ReadFormAsync(http.RequestAborted);
                foreach (var field in form.Where(x => x.Key != "__RequestVerificationToken").OrderBy(x => x.Key, StringComparer.Ordinal))
                {
                    Ekle(field.Key);
                    Ekle(field.Value.ToString());
                }
            }
            else
            {
                request.EnableBuffering();
                using var reader = new StreamReader(request.Body, Encoding.UTF8, leaveOpen: true);
                Ekle(await reader.ReadToEndAsync(http.RequestAborted));
                request.Body.Position = 0;
            }

            return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text.ToString())));
        }

        private static void Temizle()
        {
            var now = DateTime.UtcNow;
            var last = Interlocked.Read(ref _sonTemizlik);
            if (now.Ticks - last < TimeSpan.TicksPerMinute || Interlocked.CompareExchange(ref _sonTemizlik, now.Ticks, last) != last)
            {
                return;
            }

            foreach (var item in Kayitlar)
            {
                if (item.Value.BitisUtc is DateTime bitis && now - bitis > Pencere)
                {
                    Kayitlar.TryRemove(item);
                }
            }
        }
    }
}
