# Lab 07 Çözüm

> Önce kendin dene. 15 dakika takılmadan buraya bakma.

## litellm-config.yaml (Adım 5 sonrası)

```yaml
model_list:
  - model_name: akilli
    litellm_params:
      model: anthropic/claude-sonnet-5-5
      api_key: os.environ/ANTHROPIC_API_KEY

  - model_name: hizli
    litellm_params:
      model: anthropic/claude-haiku-5-5
      api_key: os.environ/ANTHROPIC_API_KEY

general_settings:
  master_key: os.environ/LITELLM_MASTER_KEY
```

Model adları zamanla değişir. Hata alırsan LiteLLM ve Anthropic dokümanından güncel adı kontrol et.

## SoruSor/Program.cs
```csharp
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

const string LiteLlmAdres = "http://localhost:4001";
var anahtar = Environment.GetEnvironmentVariable("LITELLM_MASTER_KEY") ?? "sk-atolye-1234";

// Adım 3: HttpClient
using var http = new HttpClient
{
    BaseAddress = new Uri(LiteLlmAdres),
    Timeout = TimeSpan.FromSeconds(60)
};
http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", anahtar);

const string Model = "akilli";   // Adım 5: "hizli" yapıp dene
const string SistemPrompt = "Sen sabırlı bir yazılım eğitmenisin. Türkçe, kısa ve örnekli cevap ver.";

Console.WriteLine($"Model: {Model}. Soru sor (çıkmak için boş Enter):");
while (true)
{
    Console.Write("> ");
    var soru = Console.ReadLine();
    if (string.IsNullOrWhiteSpace(soru)) break;

    // Adım 3 + 4: istek gövdesi (system + user)
    var istek = new
    {
        model = Model,
        messages = new[]
        {
            new { role = "system", content = SistemPrompt },
            new { role = "user", content = soru }
        }
    };

    try
    {
        var yanit = await http.PostAsJsonAsync("/v1/chat/completions", istek);
        yanit.EnsureSuccessStatusCode();

        var json = await yanit.Content.ReadFromJsonAsync<JsonElement>();
        var cevap = json.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString();
        Console.WriteLine(cevap);

        // Adım 6: token kullanımı
        var usage = json.GetProperty("usage");
        Console.WriteLine($"(giriş: {usage.GetProperty("prompt_tokens")}, çıkış: {usage.GetProperty("completion_tokens")} token)\n");
    }
    // Adım 7: hata yönetimi
    catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.Unauthorized)
    {
        Console.WriteLine("Anahtar yanlış (401). .env içindeki LITELLM_MASTER_KEY'i kontrol et.");
    }
    catch (HttpRequestException ex) when (ex.StatusCode is not null)
    {
        Console.WriteLine($"LiteLLM hata döndü: {(int)ex.StatusCode} {ex.StatusCode}. Model adı doğru mu?");
    }
    catch (HttpRequestException)
    {
        Console.WriteLine("LiteLLM'e ulaşılamadı. Çalışıyor mu? (docker compose up -d litellm)");
    }
    catch (TaskCanceledException)
    {
        Console.WriteLine("Cevap 60 saniyede gelmedi (zaman aşımı).");
    }
}
```

## Kendine anlat cevapları

1. Tek format, tek adres. Modeli değiştirmek kod değil ayar işi olur; yedeğe geçme, maliyet takibi ve anahtar güvenliği tek yerden yönetilir.
2. `system`: modelin kimliği ve kuralları. `user`: kullanıcının mesajı. `assistant`: modelin önceki cevapları (Lab 08'de sohbet geçmişini bununla vereceğiz).
3. Metnin model için küçük parçalara bölünmüş hâli (kabaca bir kelime 1-2 token). Hem ücret token başına ödenir hem de modelin bir seferde okuyabileceği token sayısı sınırlıdır.
