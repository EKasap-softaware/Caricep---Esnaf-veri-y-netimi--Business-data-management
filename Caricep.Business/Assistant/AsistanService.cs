using System.Globalization;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using ksp1.Models;
using Microsoft.EntityFrameworkCore;

namespace ksp1.Services.Assistant
{
    /// <summary>Langflow akışından dönen, kullanıcının ne istediğini anlatan JSON.</summary>
    public sealed class AsistanKomut
    {
        [JsonPropertyName("niyet")] public string Niyet { get; set; } = "";
        [JsonPropertyName("cari")] public string? Cari { get; set; }
        [JsonPropertyName("tutar")] public decimal? Tutar { get; set; }
        [JsonPropertyName("aciklama")] public string? Aciklama { get; set; }
        [JsonPropertyName("vade")] public string? Vade { get; set; }
        [JsonPropertyName("grup")] public string? Grup { get; set; }
        [JsonPropertyName("telefon")] public string? Telefon { get; set; }
        [JsonPropertyName("cevap")] public string? Cevap { get; set; }
    }

    /// <summary>Url ve Alanlar doluysa ekranda "Onayla" çıkar; kayıt ancak kullanıcı onaylayınca yapılır.</summary>
    public sealed record AsistanOnay(string Baslik, string Ozet, string Url, IReadOnlyDictionary<string, string> Alanlar);

    public sealed record AsistanCevap(string Mesaj, IReadOnlyList<AsistanOnay>? Onaylar = null, string? Link = null);

    /// <summary>
    /// Yazılı ya da sesli isteği yapay zekaya gönderir, dönen niyeti uygulamanın kurallarıyla cevaba çevirir.
    /// İki yol var: Asistan:LangflowUrl doluysa Langflow, değilse Asistan:AnthropicApiKey ile doğrudan Claude.
    /// Paylaşımlı hostingde Langflow kurulamadığı için canlıda ikinci yol kullanılır.
    /// Yapay zeka veritabanına ulaşmaz ve hiçbir şey kaydetmez: yalnızca cümleyi anlar.
    /// </summary>
    public sealed class AsistanService
    {
        public const int EnUzunMesaj = 500;
        private const decimal EnBuyukTutar = 100_000_000m;
        private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");
        private static readonly JsonSerializerOptions JsonOptions = new() { NumberHandling = JsonNumberHandling.AllowReadingFromString };

        // langflow/caricep-asistan.json akışındaki talimatın aynısı; birini değiştirirsen diğerini de değiştir.
        private static readonly Lazy<string> Talimat = new(() =>
        {
            using var reader = new StreamReader(typeof(AsistanService).Assembly.GetManifestResourceStream("asistan-talimat.txt")!);
            return reader.ReadToEnd();
        });

        private readonly Context _context;
        private readonly HttpClient _http;
        private readonly IConfiguration _configuration;
        private readonly ILogger<AsistanService> _logger;

        public AsistanService(Context context, HttpClient http, IConfiguration configuration, ILogger<AsistanService> logger)
        {
            _context = context;
            _http = http;
            _configuration = configuration;
            _logger = logger;
        }

        public static bool Hazir(IConfiguration configuration) =>
            LangflowVar(configuration) || !string.IsNullOrWhiteSpace(configuration["Asistan:AnthropicApiKey"]);

        private static bool LangflowVar(IConfiguration configuration) =>
            !string.IsNullOrWhiteSpace(configuration["Asistan:LangflowUrl"]) && !string.IsNullOrWhiteSpace(configuration["Asistan:FlowId"]);

        public async Task<AsistanCevap> SorAsync(int ownerId, string[] groups, string mesaj, CancellationToken ct = default)
        {
            AsistanKomut? komut;
            try
            {
                komut = KomutOku(LangflowVar(_configuration) ? await LangflowAsync(mesaj, ct) : await ClaudeAsync(mesaj, ct));
            }
            catch (Exception ex) when (ex is HttpRequestException or JsonException or KeyNotFoundException or InvalidOperationException
                || (ex is OperationCanceledException && !ct.IsCancellationRequested))
            {
                _logger.LogError(ex, "Yapay zeka cevap vermedi ya da cevabi okunamadi.");
                return new AsistanCevap("Asistana şu an ulaşamıyorum. Kaydını menüden elle yapabilirsin.");
            }

            return komut == null
                ? new AsistanCevap("Bunu anlayamadım. Örneğin \"Ahmet'e 500 lira veresiye yaz\" diyebilirsin.")
                : await CevaplaAsync(ownerId, groups, komut, ct);
        }

        private static string Girdi(string mesaj) => $"BUGÜN: {DateTime.Today:yyyy-MM-dd}\nMESAJ: {mesaj}";

        private async Task<string> ClaudeAsync(string mesaj, CancellationToken ct)
        {
            var url = (_configuration["Asistan:AnthropicUrl"] ?? "https://api.anthropic.com").TrimEnd('/') + "/v1/messages";
            using var request = new HttpRequestMessage(HttpMethod.Post, url)
            {
                Content = JsonContent.Create(new
                {
                    model = _configuration["Asistan:Model"] ?? "claude-haiku-5-5",
                    max_tokens = 1000,
                    system = Talimat.Value,
                    messages = new[] { new { role = "user", content = Girdi(mesaj) } }
                })
            };
            request.Headers.Add("x-api-key", _configuration["Asistan:AnthropicApiKey"]);
            request.Headers.Add("anthropic-version", "2023-06-01");

            // Uzunluğu belli tek parça gitsin; bazı ara sunucular parçalı (chunked) isteği kabul etmez.
            await request.Content.LoadIntoBufferAsync();
            using var response = await _http.SendAsync(request, ct);
            response.EnsureSuccessStatusCode();
            using var json = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(ct), cancellationToken: ct);
            return string.Concat(json.RootElement.GetProperty("content").EnumerateArray()
                .Where(x => x.GetProperty("type").GetString() == "text")
                .Select(x => x.GetProperty("text").GetString()));
        }

        private async Task<string> LangflowAsync(string mesaj, CancellationToken ct)
        {
            var url = _configuration["Asistan:LangflowUrl"]!.TrimEnd('/') + "/api/v1/run/" + Uri.EscapeDataString(_configuration["Asistan:FlowId"]!) + "?stream=false";
            using var request = new HttpRequestMessage(HttpMethod.Post, url)
            {
                Content = JsonContent.Create(new
                {
                    input_value = Girdi(mesaj),
                    input_type = "chat",
                    output_type = "chat",
                    // Her istek ayrı oturum: bir işletmenin mesajı başkasının sohbetine karışmaz.
                    session_id = Guid.NewGuid().ToString("N")
                })
            };
            var apiKey = _configuration["Asistan:ApiKey"];
            if (!string.IsNullOrWhiteSpace(apiKey))
            {
                request.Headers.Add("x-api-key", apiKey);
            }

            // Uzunluğu belli tek parça gitsin; bazı ara sunucular parçalı (chunked) isteği kabul etmez.
            await request.Content.LoadIntoBufferAsync();
            using var response = await _http.SendAsync(request, ct);
            response.EnsureSuccessStatusCode();
            using var json = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(ct), cancellationToken: ct);
            var output = json.RootElement.GetProperty("outputs").EnumerateArray().First().GetProperty("outputs").EnumerateArray().First();
            var message = output.GetProperty("results").GetProperty("message");
            return (message.TryGetProperty("text", out var text) ? text : message.GetProperty("data").GetProperty("text")).GetString() ?? "";
        }

        public static AsistanKomut? KomutOku(string text)
        {
            var start = text.IndexOf('{');
            var end = text.LastIndexOf('}');
            if (start < 0 || end <= start)
            {
                return null;
            }

            try
            {
                return JsonSerializer.Deserialize<AsistanKomut>(text[start..(end + 1)], JsonOptions);
            }
            catch (JsonException)
            {
                return null;
            }
        }

        public async Task<AsistanCevap> CevaplaAsync(int ownerId, string[] groups, AsistanKomut komut, CancellationToken ct = default)
        {
            switch (komut.Niyet)
            {
                case "satis":
                    return await IslemAsync(ownerId, komut, "Satis", "veresiye yazılacak", ct);
                case "tahsilat":
                    return await IslemAsync(ownerId, komut, "Tahsilat", "alındı olarak yazılacak", ct);
                case "alis":
                    return await IslemAsync(ownerId, komut, "Alis", "alış olarak yazılacak", ct);
                case "odeme":
                    return await IslemAsync(ownerId, komut, "Odeme", "ödendi olarak yazılacak", ct);
                case "gider":
                    return Gider(komut);
                case "yeni_cari":
                    return YeniCari(komut, groups);
                case "bakiye":
                    return await BakiyeAsync(ownerId, komut, ct);
                case "ozet":
                    return await OzetAsync(ownerId, ct);
                case "borclular":
                    return await BorclularAsync(ownerId, ct);
                case "sohbet" when !string.IsNullOrWhiteSpace(komut.Cevap):
                    return new AsistanCevap(Kisalt(komut.Cevap, 600)!);
                default:
                    return new AsistanCevap("Bunu yapamıyorum. Veresiye, tahsilat, alış, ödeme ve gider yazabilir, yeni hesap açabilir, bakiye söyleyebilirim.");
            }
        }

        private async Task<AsistanCevap> IslemAsync(int ownerId, AsistanKomut komut, string tur, string fiil, CancellationToken ct)
        {
            if (!GecerliTutar(komut.Tutar))
            {
                return new AsistanCevap("Tutarı anlayamadım. Kaç TL yazayım?");
            }

            var (cariler, hata) = await CariBulAsync(ownerId, komut.Cari, ct);
            if (hata != null)
            {
                return hata;
            }

            var tutar = decimal.Round(komut.Tutar!.Value, 2);
            var onaylar = cariler.Select(cari =>
            {
                var alanlar = new Dictionary<string, string>
                {
                    ["CariId"] = cari.Id.ToString(CultureInfo.InvariantCulture),
                    ["IslemTuru"] = tur,
                    ["Tutar"] = tutar.ToString(CultureInfo.InvariantCulture),
                    ["Aciklama"] = Kisalt(komut.Aciklama, 200) ?? "",
                    ["Tarih"] = DateTime.Now.ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture)
                };
                var vade = "";
                if (tur == "Alis" && DateTime.TryParseExact(komut.Vade, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var due))
                {
                    alanlar["VadeTarihi"] = due.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                    vade = ", vade " + due.ToString("d MMMM", Turkish);
                }

                var not = string.IsNullOrWhiteSpace(komut.Aciklama) ? "" : $" ({Kisalt(komut.Aciklama, 200)})";
                return new AsistanOnay($"{cari.Ad}: {Para(tutar)}", $"{Para(tutar)} {fiil}{vade}{not}.", "/Home/AddIslem", alanlar);
            }).ToList();

            return new AsistanCevap(onaylar.Count == 1 ? "Doğru anladıysam onayla, kaydedeyim." : "Birden fazla kişi buldum. Hangisi?", onaylar);
        }

        private static AsistanCevap Gider(AsistanKomut komut)
        {
            if (!GecerliTutar(komut.Tutar))
            {
                return new AsistanCevap("Giderin tutarını anlayamadım. Kaç TL yazayım?");
            }

            var tutar = decimal.Round(komut.Tutar!.Value, 2);
            var tur = Kisalt(komut.Aciklama, 80) ?? "Diğer";
            return new AsistanCevap("Doğru anladıysam onayla, kaydedeyim.", new[]
            {
                new AsistanOnay($"Gider: {Para(tutar)}", $"{Para(tutar)} \"{tur}\" gideri yazılacak.", "/Home/AddGider", new Dictionary<string, string>
                {
                    ["Tur"] = tur,
                    ["Aciklama"] = tur,
                    ["Tutar"] = tutar.ToString(CultureInfo.InvariantCulture),
                    ["Tarih"] = DateTime.Now.ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture)
                })
            });
        }

        private static AsistanCevap YeniCari(AsistanKomut komut, string[] groups)
        {
            var ad = Kisalt(komut.Cari, 100);
            if (ad == null)
            {
                return new AsistanCevap("Hesabı kimin adına açayım?");
            }

            var grup = groups[komut.Grup switch { "firma" => 1, "tedarikci" => 2, _ => 0 }];
            return new AsistanCevap("Doğru anladıysam onayla, hesabı açayım.", new[]
            {
                new AsistanOnay("Yeni hesap: " + ad, $"{ad}, \"{grup}\" grubuna eklenecek.", "/Home/SaveCari", new Dictionary<string, string>
                {
                    ["Id"] = "0",
                    ["Ad"] = ad,
                    ["Tip"] = grup,
                    ["Telefon"] = Kisalt(komut.Telefon, 20) ?? ""
                })
            });
        }

        private async Task<AsistanCevap> BakiyeAsync(int ownerId, AsistanKomut komut, CancellationToken ct)
        {
            var (cariler, hata) = await CariBulAsync(ownerId, komut.Cari, ct);
            if (hata != null)
            {
                return hata;
            }

            return new AsistanCevap(
                string.Join("\n", cariler.Select(x => x.Bakiye switch
                {
                    > 0 => $"{x.Ad} sana {Para(x.Bakiye)} borçlu.",
                    < 0 => $"{x.Ad} hesabına {Para(-x.Bakiye)} borcun var.",
                    _ => $"{x.Ad} ile hesabın kapalı."
                })),
                Link: cariler.Count == 1 ? "/Home/CariDetay/" + cariler[0].Id : null);
        }

        private async Task<AsistanCevap> OzetAsync(int ownerId, CancellationToken ct)
        {
            var today = DateTime.Today;
            var totals = await _context.CariIslemler.AsNoTracking()
                .Where(x => x.OwnerAdminId == ownerId && x.Tarih >= today && x.Tarih < today.AddDays(1))
                .GroupBy(x => x.IslemTuru)
                .Select(x => new { x.Key, Total = x.Sum(i => i.Tutar) })
                .ToDictionaryAsync(x => x.Key, x => x.Total, ct);
            return new AsistanCevap(
                $"Bugün {Para(totals.GetValueOrDefault("Satis"))} satış, {Para(totals.GetValueOrDefault("Tahsilat"))} tahsilat, " +
                $"{Para(totals.GetValueOrDefault("Alis"))} alış ve {Para(totals.GetValueOrDefault("Odeme"))} ödeme yazdın.",
                Link: "/Home/Raporlar");
        }

        private async Task<AsistanCevap> BorclularAsync(int ownerId, CancellationToken ct)
        {
            var list = await _context.Cariler.AsNoTracking()
                .Where(x => x.OwnerAdminId == ownerId && x.Borc > x.Alacak)
                .OrderByDescending(x => x.Borc - x.Alacak)
                .Take(5)
                .ToListAsync(ct);
            return new AsistanCevap(list.Count == 0
                ? "Sana borçlu kimse yok."
                : "Sana en çok borçlu olanlar:\n" + string.Join("\n", list.Select(x => $"{x.Ad}: {Para(x.Bakiye)}")));
        }

        private async Task<(List<Cari> Cariler, AsistanCevap? Hata)> CariBulAsync(int ownerId, string? ad, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(ad))
            {
                return (new(), new AsistanCevap("Hangi hesap için? İsmini söyle."));
            }

            var names = await _context.Cariler.AsNoTracking()
                .Where(x => x.OwnerAdminId == ownerId)
                .Select(x => new { x.Id, x.Ad })
                .ToListAsync(ct);
            var ids = Esles(names.Select(x => (x.Id, x.Ad)), ad).Take(4).ToList();
            if (ids.Count == 0)
            {
                return (new(), new AsistanCevap($"\"{Kisalt(ad, 100)}\" adında bir hesap bulamadım. \"{Kisalt(ad, 100)} için yeni hesap aç\" diyebilirsin."));
            }

            return (await _context.Cariler.AsNoTracking().Where(x => ids.Contains(x.Id)).OrderBy(x => x.Ad).ToListAsync(ct), null);
        }

        /// <summary>Birebir isim varsa yalnızca onu, yoksa aranan bütün kelimeleri kelime başında içerenleri döndürür.</summary>
        public static IReadOnlyList<int> Esles(IEnumerable<(int Id, string Ad)> cariler, string aranan)
        {
            var hedef = Sade(aranan);
            if (hedef.Length == 0)
            {
                return Array.Empty<int>();
            }

            var list = cariler.Select(x => (x.Id, Ad: Sade(x.Ad))).ToList();
            var tam = list.Where(x => x.Ad == hedef).Select(x => x.Id).ToList();
            if (tam.Count > 0)
            {
                return tam;
            }

            var kelimeler = hedef.Split(' ');
            return list
                .Where(x => kelimeler.All(k => x.Ad.Split(' ').Any(p => p.StartsWith(k, StringComparison.Ordinal))))
                .Select(x => x.Id)
                .ToList();
        }

        // "ÇAĞLAR", "caglar" ve "Çağlar" aynı sayılsın: sesle yazıda Türkçe harfler sık değişir.
        private static string Sade(string text)
        {
            var builder = new StringBuilder();
            foreach (var c in text.ToLower(Turkish).Normalize(NormalizationForm.FormD))
            {
                if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark)
                {
                    continue;
                }

                builder.Append(c == 'ı' ? 'i' : char.IsLetterOrDigit(c) ? c : ' ');
            }

            return string.Join(' ', builder.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries));
        }

        private static bool GecerliTutar(decimal? tutar) => tutar is > 0 and <= EnBuyukTutar;

        private static string Para(decimal value) => value.ToString("#,##0.##", Turkish) + " TL";

        private static string? Kisalt(string? text, int max)
        {
            text = text?.Trim();
            return string.IsNullOrEmpty(text) ? null : text.Length > max ? text[..max] : text;
        }
    }
}
