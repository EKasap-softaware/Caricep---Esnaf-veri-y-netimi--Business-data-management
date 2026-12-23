using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

// LiteLLM'in adresi ve şifresi (atölye docker-compose'u ve .env dosyası)
const string LiteLlmAdres = "http://localhost:4001";
var anahtar = Environment.GetEnvironmentVariable("LITELLM_MASTER_KEY") ?? "sk-atolye-1234";

// GÖREV (Adım 3): HttpClient oluştur.
//   BaseAddress = LiteLlmAdres
//   Authorization başlığı: "Bearer <anahtar>"
//   İpucu: http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", anahtar);
// TODO

Console.WriteLine("Soru sor (çıkmak için boş Enter):");
while (true)
{
    Console.Write("> ");
    var soru = Console.ReadLine();
    if (string.IsNullOrWhiteSpace(soru)) break;

    // GÖREV (Adım 3): İsteği hazırla. OpenAI formatı:
    //   { "model": "akilli", "messages": [ { "role": "user", "content": soru } ] }
    //   İpucu: anonim nesne -> new { model = "akilli", messages = new[] { new { role = "user", content = soru } } }

    // GÖREV (Adım 3): POST /v1/chat/completions  (PostAsJsonAsync)

    // GÖREV (Adım 3): Cevabı oku: choices[0].message.content
    //   İpucu: ReadFromJsonAsync<JsonElement>() ve GetProperty("choices")[0]...

    // GÖREV (Adım 4): system mesajı ekle (asistanın kişiliği).
    // GÖREV (Adım 6): usage.prompt_tokens ve usage.completion_tokens değerlerini yazdır.
    // GÖREV (Adım 7): Hata yönetimi (try/catch).
}
