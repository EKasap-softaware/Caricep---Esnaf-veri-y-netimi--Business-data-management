using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace HafizaliAsistan;

public record LlmMesaj(string Rol, string Icerik);   // Rol: system | user | assistant

// HAZIR: Lab 07'de yazdığının toparlanmış hâli. Bu lab'ın konusu hafıza, o yüzden bu dosyaya dokunmana gerek yok.
public class LlmIstemcisi
{
    private readonly HttpClient _http;

    public LlmIstemcisi(string adres, string anahtar)
    {
        _http = new HttpClient { BaseAddress = new Uri(adres), Timeout = TimeSpan.FromSeconds(90) };
        _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", anahtar);
    }

    // Cevabı ve modele giden token sayısını döner (hafıza büyüdükçe bu sayının nasıl arttığını göreceksin).
    public async Task<(string Cevap, int GirisToken)> TamamlaAsync(IEnumerable<LlmMesaj> mesajlar, string model = "akilli")
    {
        var istek = new
        {
            model,
            messages = mesajlar.Select(m => new { role = m.Rol, content = m.Icerik })
        };

        var yanit = await _http.PostAsJsonAsync("/v1/chat/completions", istek);
        yanit.EnsureSuccessStatusCode();

        var json = await yanit.Content.ReadFromJsonAsync<JsonElement>();
        var cevap = json.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString() ?? "";
        var giris = json.GetProperty("usage").GetProperty("prompt_tokens").GetInt32();
        return (cevap, giris);
    }
}
