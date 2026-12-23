# Lab 07: LiteLLM

**Hedef:** Kendi kodundan bir AI modeline soru sormak. Bunu doğrudan Claude'a değil, LiteLLM üzerinden yapmak ve nedenini anlamak.

**Süre:** 1-1,5 saat · **Gerekenler:** Bir Anthropic API anahtarı. Atölye kök klasöründe `.env` dosyası (`.env.example`'dan kopyala, anahtarını yaz).

## Önce kavram

```
SoruSor (C#) ──"akilli"──► LiteLLM (localhost:4001) ──► Claude Sonnet
                                    │
                                    └── yarın: GPT, Gemini, yerel model... kod değişmez
```

LiteLLM bir **priz adaptörü**dür. Her AI şirketinin API'si farklıdır; LiteLLM hepsini **tek bir formatla** (OpenAI formatı) konuşturur. Ayrıca:
- Model değiştirmek **kod değil, ayar** değişikliğidir.
- Biri çökerse yedeğe geçer (fallback).
- Kim ne kadar harcadı, takip eder.
- Gerçek API anahtarın uygulamalara dağılmaz; uygulamalar sadece LiteLLM'in şifresini bilir.

---

## Adım 1: Config'i oku

`litellm-config.yaml` dosyasını aç. `model_name: akilli` bir **takma ad**. Kodun bu adı çağıracak; arkasında hangi modelin olduğunu bilmeyecek.

`os.environ/ANTHROPIC_API_KEY` = "değeri ortam değişkeninden al". Anahtar dosyaya yazılmaz.

## Adım 2: Başlat ve elle dene

```powershell
docker compose up -d litellm
docker compose logs -f litellm      # "Uvicorn running" görünce Ctrl+C
```

PowerShell'den bir soru gönder:

```powershell
$govde = '{"model":"akilli","messages":[{"role":"user","content":"Merhaba, 1 cümleyle kendini tanıt"}]}'
Invoke-RestMethod -Uri http://localhost:4001/v1/chat/completions -Method Post `
  -Headers @{ Authorization = "Bearer sk-atolye-1234" } -ContentType "application/json" -Body $govde
```

Dönen JSON'da `choices[0].message.content` cevabın kendisi; `usage` ise kaç token harcandığı.

## Adım 3: C#'tan sor

`SoruSor/Program.cs`'teki Adım 3 TODO'larını doldur. Mantık, Adım 2'de elle yaptığının aynısı:
1. HttpClient: adres + `Authorization: Bearer ...`
2. Gövde: `model` + `messages`
3. POST `/v1/chat/completions`
4. JSON'dan `choices[0].message.content`'i çıkar

```powershell
cd 07-litellm/SoruSor
dotnet run
```

## Adım 4: System prompt

`messages` dizisinin başına bir `system` mesajı ekle:

```csharp
new { role = "system", content = "Sen bir korsan kaptanısın. Her cevabı korsan gibi ver." }
```

Aynı soruyu sor. Cevap nasıl değişti? **System mesajı modelin kimliğini ve kurallarını belirler.** AiAsistan'da "Sen bir .NET eğitmenisin" yazan yer burası.

## Adım 5: Model değiştir (kod değiştirmeden)

`litellm-config.yaml`'a `hizli` adında Haiku modelini ekle. Sonra:

```powershell
docker compose restart litellm
```

Kodda `"akilli"`'yi `"hizli"` yap. Aynı soruyu sor. Hız ve cevap farkı var mı?

**Asıl ders:** Kodda sadece takma ad değişti. Yarın şirket "artık GPT kullanıyoruz" derse C#'a hiç dokunmadan sadece YAML değişir.

## Adım 6: Token ve maliyet

Cevaptaki `usage` alanını oku ve yazdır:

```csharp
var usage = json.GetProperty("usage");
Console.WriteLine($"(giriş: {usage.GetProperty("prompt_tokens")}, çıkış: {usage.GetProperty("completion_tokens")} token)");
```

Uzun bir system prompt yaz ve tekrar sor. Giriş token'ı arttı mı? **Her istekte gönderdiğin her şey ücretlidir.** Lab 08'de bu yüzden hafızayı dikkatli yöneteceğiz.

## Adım 7: Boz ve düzelt 🔨

1. Anahtarı yanlış yaz (`sk-yanlis`). Hangi HTTP kodu döndü? (401)
2. Model adını `"olmayan-model"` yap. Ne döndü? (400)
3. `docker compose stop litellm` ve sor. Ne hata aldın?

Bunları `try/catch` ile yakala ve kullanıcıya düzgün bir mesaj göster. İpucu: `yanit.EnsureSuccessStatusCode()` başarısızsa `HttpRequestException` fırlatır; `ex.StatusCode` sana kodu verir.

## Bitirdin mi? Kendine anlat

1. Neden doğrudan Claude'a değil de LiteLLM'e istek atıyoruz?
2. `system`, `user`, `assistant` rolleri ne demek?
3. Token nedir, neden önemli?

Takıldıysan: `COZUM.md`
