# Atölye: .NET + AI Öğrenme Laboratuvarı

Her konunun ayrı bir laboratuvarı var. Her lab'da:

- **README.md:** Ders. Önce kavram, sonra adım adım ne yapacağın, ipuçları, "boz ve düzelt" deneyleri ve sonunda "kendine anlat" soruları.
- **İskelet kod:** `TODO` yazan yerleri **sen** dolduracaksın.
- **COZUM.md:** Tam çözüm. 15 dakika takılmadan açma.

Kodlar ve çözümler derlenerek, RabbitMQ, MongoDB ve Docker lab'ları gerçek servislerle çalıştırılarak denendi.

## Lab'lar

| # | Konu | Neyi öğrenirsin | Süre | Gerekenler |
| --- | --- | --- | --- | --- |
| [01](01-docker/README.md) | Docker | build, run, logs, exec, rm; Dockerfile; root olmadan çalıştırma; compose | 1-2 sa | Docker Desktop |
| [02](02-git/README.md) | Git / GitHub | commit, branch, conflict çözme, push, Pull Request | 1 sa | Git, GitHub hesabı |
| [03](03-efcore/README.md) | EF Core | entity, DbContext, migration, CRUD, LINQ | 1,5-2 sa | `postgres` |
| [04](04-unit-test/README.md) | Unit Test | xUnit, AAA, Theory, Moq, testle bug yakalama | 1-1,5 sa | sadece .NET |
| [05](05-mongodb/README.md) | MongoDB | belge, CRUD, index, aggregation | 1,5 sa | `mongo` |
| [06](06-rabbitmq/README.md) | RabbitMQ | exchange türleri, fanout, ack, durable, prefetch, dead-letter | 2 sa | `rabbitmq` |
| [07](07-litellm/README.md) | LiteLLM | C#'tan AI modeline soru, model değiştirme, token | 1-1,5 sa | `litellm`, API anahtarı |
| [08](08-ai-memory/README.md) | AI Memory | sliding window, özetleme, uzun süreli hafıza, retrieval | 2 sa | `mongo` `litellm` |
| [09](09-cicd/README.md) | CI/CD | GitHub Actions, kırık testi engelleme, otomatik image | 1-1,5 sa | Lab 01, 02, 04 |
| [10](10-langflow/README.md) | LangFlow | görsel akış, LiteLLM'e bağlama, API olarak çağırma, RAG | 1,5 sa | `litellm` `langflow` |
| [11](11-claude-code/README.md) | Claude Code | Markdown, CLAUDE.md, Skill, MCP, Claude'u öğretmen yapmak | 1-1,5 sa | Claude Code, Node.js |

## Nereden başlamalıyım?

**Önerilen sıra:** 01 → 02 → 03 → 04 → 05 → 06 → 07 → 08 → 09 → 10 → 11

**Senin durumun:** RabbitMQ'yu izleyerek öğrendin, yazmadın. Taze olduğu için **önce Lab 06'yı yap** (Docker'dan sadece `docker compose up -d rabbitmq` komutunu bilmen yeterli). Sonra Lab 01'e dönüp sırayla devam et.

## Başlamadan önce (bir kez)

1. **Bu klasörü taşı.** Şu an `KSP2` projesinin içinde duruyor. `KSP2` bir Git deposu olduğu için Atölye'yi ayrı bir yere taşı: `C:\Users\emref\source\repos\Atolye`. (Lab 02'de Atölye'yi kendi Git deposu yapacaksın.)
2. Kurulu mu kontrol et:
   ```powershell
   dotnet --version     # 9.x veya üstü
   docker --version
   git --version
   ```
3. API anahtarı için (Lab 07'den itibaren):
   ```powershell
   Copy-Item .env.example .env      # sonra .env'e Anthropic anahtarını yaz
   ```

## Altyapı (docker-compose.yml)

Hepsini birden açmana gerek yok. Sadece lab'ın istediğini aç:

```powershell
docker compose up -d rabbitmq            # tek servis
docker compose up -d mongo litellm       # iki servis
docker compose ps                        # ne açık?
docker compose stop                      # hepsini durdur (veriler kalır)
```

| Servis | Senin bilgisayarından adres | Kullanıcı / şifre |
| --- | --- | --- |
| PostgreSQL | `localhost:15432` | atolye / atolye123 |
| MongoDB | `localhost:27018` | (şifresiz) |
| RabbitMQ | `localhost:5673` · panel http://localhost:15673 | atolye / atolye123 |
| LiteLLM | http://localhost:4001 | anahtar: `.env`'deki `LITELLM_MASTER_KEY` |
| LangFlow | http://localhost:7861 | ilk açılışta oluşturulur |

Portlar bilerek standart değil (15432, 27018, 5673...). Böylece **AiAsistan projenin container'larıyla çakışmaz**; ikisi aynı anda açık olabilir.

> Bu şifreler sadece kendi bilgisayarında öğrenmek içindir. Gerçek projede şifreler koda ya da compose dosyasına yazılmaz, `.env` veya bir sır yöneticisinden okunur (AiAsistan'da yapıldığı gibi).

## Nasıl çalışmalısın?

1. **Önce README'yi baştan sona oku**, sonra koda geç.
2. **TODO'ları kendin yaz.** Kopyala-yapıştır yapma; elle yazmak öğrenmenin yarısı.
3. **"Boz ve düzelt" adımlarını atlama.** Hata görmek, doğru kodu okumaktan çok daha fazla öğretir.
4. **Takılınca:** Önce hata mesajını oku → README'deki ipucuna bak → 15 dakika uğraş → hâlâ olmuyorsa COZUM.md.
5. **Her lab'ın sonunda "Kendine anlat" sorularını cevapla.** Anlatamıyorsan henüz öğrenmemişsindir.
6. **Her gün az ama düzenli.** Günde bir lab ya da yarım lab, haftada bir uzun oturumdan çok daha iyi.
