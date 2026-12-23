# Lab 10: LangFlow

**Hedef:** AI akışlarını kod yazmadan, kutuları birbirine bağlayarak kurmak; akışı LiteLLM'e bağlamak ve C#'tan bir API gibi çağırmak.

**Süre:** 1,5 saat · **Gerekenler:** Lab 07 (LiteLLM çalışıyor). `docker compose up -d litellm langflow`. LangFlow'un ilk açılışı 1-2 dakika sürebilir.

## Önce kavram

LangFlow, AI için **Lego**'dur. Her kutu bir iş yapar; kutuları oklarla birbirine bağlarsın:

```
[Chat Input] ──► [Prompt] ──► [Model] ──► [Chat Output]
   soru          şablon        LLM          cevap
```

**Ne zaman kullanılır?**
- Bir AI fikrini kod yazmadan dakikalar içinde denemek
- Çok adımlı akışları görerek kurmak (doküman arama + model + araç kullanımı)
- Prompt'u değiştirmek için C# kodunu yeniden derlememek

**Ne zaman gerekmez?** Basit "soru sor, cevap al" için LangFlow fazladır; Lab 07'deki gibi doğrudan LiteLLM'i çağırmak daha sadedir.

---

## Adım 1: Arayüzü tanı

`http://localhost:7861` aç. **New Flow → Blank Flow** (veya "Basic Prompting" şablonu).

Soldaki panelde bileşen kategorilerine göz at: Inputs, Outputs, Prompts, Models, Vector Stores, Agents...

## Adım 2: Modeli LiteLLM'e bağla

Bir **OpenAI** model bileşeni sürükle (LiteLLM OpenAI dilini konuştuğu için "OpenAI" bileşeni işe yarar). Ayarları:

| Alan | Değer | Neden |
| --- | --- | --- |
| Model Name | `akilli` | LiteLLM'deki takma ad |
| OpenAI API Base | `http://litellm:4000/v1` | **localhost değil!** İki container aynı compose ağında; birbirine **servis adıyla** ulaşır |
| OpenAI API Key | `sk-atolye-1234` | LiteLLM'in master key'i |

Model adı listede yoksa alanı elle yazılabilir yapman gerekebilir (alanın yanındaki ayar ikonu). LangFlow sürümleri arasında arayüz biraz farklı olabilir.

## Adım 3: İlk akış

Bağla: **Chat Input → Prompt → OpenAI → Chat Output**

Prompt kutusuna şunu yaz:

```
Sen bir yemek şefisin. Kullanıcının elindeki malzemelerle yapılabilecek 1 tarif öner.
Malzemeler: {soru}
```

`{soru}` yazınca Prompt kutusunda yeni bir giriş noktası belirir; Chat Input'u ona bağla.

Sağ üstteki **Playground** ile dene: "yumurta, domates, biber".

🔨 **Boz:** API Base'i `http://localhost:4000/v1` yap. Hata alırsın. Neden? (LangFlow container'ının içinde "localhost", LangFlow'un kendisidir. Lab 01'deki port konusunu hatırla.)

## Adım 4: Akışı kaydet (Git'e)

Akış LangFlow'un kendi veritabanında duruyor. Container silinirse gider. Bu yüzden:

Akış menüsü → **Export** → JSON'u `10-langflow/akislar/sef.json` olarak kaydet → `git add` ve `commit`.

Akış da kod gibi versiyonlanır.

## Adım 5: C#'tan çağır

1. Ayarlardan (Settings → **Langflow API Keys**) bir API anahtarı oluştur.
2. Akışın **API / Share** penceresini aç; flow ID'yi ve örnek isteği gör.
3. `AkisCagir/Program.cs`'teki TODO'ları doldur.

```powershell
cd 10-langflow/AkisCagir
dotnet run
```

**İpucu:** Cevap JSON'u iç içe ve uzun. Önce ham hâlini yazdır (`Console.WriteLine(await yanit.Content.ReadAsStringAsync())`), metnin yolunu kendin bul. Sürümden sürüme küçük farklar olabilir.

**Asıl ders:** Prompt'u LangFlow'da değiştir ("şef" yerine "diyetisyen" yap), kaydet. C# programını **yeniden başlatmadan** tekrar sor. Davranış değişti! İş mantığı kodda, AI akışı LangFlow'da.

## Adım 6 (bonus): RAG, yani kendi dokümanlarından cevap

**Vector Store RAG** şablonunu aç. İki akış var:
1. **Yükleme:** Dosya → parçalara böl → embedding → vektör veritabanı
2. **Soru:** Soru → benzer parçaları bul → prompt'a koy → model → cevap

Atölyenin README'lerinden birini yükle, ona sorular sor ("RabbitMQ lab'ında ack nedir?").

⚠️ Embedding için ayrı bir sağlayıcı gerekir (Anthropic embedding sunmaz). Seçenekler: OpenAI API anahtarı ya da bilgisayarındaki **Ollama** (`ollama pull nomic-embed-text`) ile ücretsiz, yerel embedding.

## Bitirdin mi? Kendine anlat

1. LangFlow ne zaman işe yarar, ne zaman gereksizdir?
2. Neden `localhost:4000` değil de `litellm:4000`?
3. RAG nedir, iki aşaması ne?

Takıldıysan: `COZUM.md`
