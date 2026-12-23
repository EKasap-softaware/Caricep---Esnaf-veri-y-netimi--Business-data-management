# Lab 10 Çözüm

> Önce kendin dene.

## AkisCagir/Program.cs
```csharp
using System.Net.Http.Json;
using System.Text.Json;

const string LangFlowAdres = "http://localhost:7861";
const string FlowId = "BURAYA-FLOW-ID";
const string ApiKey = "BURAYA-API-KEY";

using var http = new HttpClient { BaseAddress = new Uri(LangFlowAdres), Timeout = TimeSpan.FromSeconds(120) };
http.DefaultRequestHeaders.Add("x-api-key", ApiKey);

var oturumId = Guid.NewGuid().ToString("N");   // aynı sohbet için LangFlow geçmişi tutsun

Console.WriteLine("Akışa soru sor (çıkmak için boş Enter):");
while (true)
{
    Console.Write("> ");
    var soru = Console.ReadLine();
    if (string.IsNullOrWhiteSpace(soru)) break;

    var govde = new
    {
        input_value = soru,
        input_type = "chat",
        output_type = "chat",
        session_id = oturumId
    };

    var yanit = await http.PostAsJsonAsync($"/api/v1/run/{FlowId}", govde);
    if (!yanit.IsSuccessStatusCode)
    {
        Console.WriteLine($"Hata {(int)yanit.StatusCode}: {await yanit.Content.ReadAsStringAsync()}");
        continue;
    }

    var json = await yanit.Content.ReadFromJsonAsync<JsonElement>();
    try
    {
        var metin = json.GetProperty("outputs")[0]
                        .GetProperty("outputs")[0]
                        .GetProperty("results")
                        .GetProperty("message")
                        .GetProperty("text")
                        .GetString();
        Console.WriteLine(metin);
    }
    catch (Exception)
    {
        // Sürüm farkı nedeniyle yol farklıysa ham JSON'u göster, yolu oradan bul.
        Console.WriteLine("Beklenen alan bulunamadı. Ham cevap:");
        Console.WriteLine(json.ToString());
    }
}
```

## Sık hatalar

| Hata | Sebep |
| --- | --- |
| Akışta `Connection error` | API Base `localhost` yazılmış. Container içinden `http://litellm:4000/v1` olmalı. |
| `401` / `403` (C#'tan) | `x-api-key` eksik ya da yanlış. |
| `404` | Flow ID yanlış. |
| LiteLLM `400 model not found` | Model Name `akilli` değil. |
| Playground'da çalışıyor, C#'ta boş cevap | JSON yolu farklı. Ham JSON'u yazdır, `text` alanını bul. |

## Kendine anlat cevapları

1. Çok adımlı AI akışlarını hızlı denemek, görmek ve kodu derlemeden değiştirmek için işe yarar. Basit bir model çağrısı için gereksizdir.
2. LangFlow kendi container'ında çalışıyor; orada `localhost` LangFlow'un kendisidir. Aynı compose dosyasındaki servisler birbirine servis adıyla ulaşır. Senin bilgisayarından ise `localhost:4001` (port eşlemesi) ile ulaşırsın.
3. Retrieval-Augmented Generation: modele soruyla birlikte senin dokümanlarından bulunan ilgili parçaları vermek. Aşamalar: (1) dokümanları parçalayıp embedding'e çevirerek vektör veritabanına yüklemek, (2) her soruda en benzer parçaları bulup prompt'a eklemek.
