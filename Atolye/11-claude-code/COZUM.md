# Lab 11 Çözüm

## Örnek CLAUDE.md

```markdown
# Atölye

Emre'nin .NET + AI öğrenme atölyesi. Her numaralı klasör bir lab; her lab'da README.md (ders), iskelet kod (TODO'lar) ve COZUM.md var.

## Klasörler
- 01-docker: Dockerfile ve temel komutlar
- 02-git: Git ve GitHub
- 03-efcore: EF Core + PostgreSQL (Kutuphane)
- 04-unit-test: xUnit + Moq (Magaza)
- 05-mongodb: MongoDB.Driver (NotDefteri)
- 06-rabbitmq: Publisher + 2 consumer, fanout exchange
- 07-litellm: LiteLLM üzerinden Claude'a soru
- 08-ai-memory: Kısa/uzun süreli hafıza
- 09-cicd: GitHub Actions
- 10-langflow: Görsel AI akışları
- 11-claude-code: CLAUDE.md, Skills, MCP

## Komutlar
- Altyapı: `docker compose up -d <servis>` (postgres, mongo, rabbitmq, litellm, langflow)
- Portlar: postgres 15432, mongo 27018, rabbitmq 5673 (panel 15673), litellm 4001, langflow 7861
- Test: `dotnet test 04-unit-test/Magaza.Tests`

## Benimle nasıl çalış
- Ben öğreniyorum. Kodu doğrudan yazma; önce ipucu ver, ben deneyeyim.
- Ben açıkça "çözümü göster" demedikçe COZUM.md dosyalarını okuma.
- Bir hata gördüğümde önce hatanın ne anlama geldiğini açıkla, sonra nereye bakacağımı söyle.
- Her yeni kavramda "bu olmasaydı ne olurdu?" sorusunu cevapla.
- Türkçe konuş, kısa tut.
```

## Kendine anlat cevapları

1. CLAUDE.md her oturumda otomatik okunur; kısa, genel proje bilgisi ve kurallar içindir. Skill sadece ilgili iş geldiğinde yüklenir; uzun, adım adım ve özel bir işin tarifidir.
2. Claude'u veritabanı, GitHub, tarayıcı gibi dış sistemlere standart bir yolla bağlar. Salt-okunur bağlamak, Claude'un yanlışlıkla veri silmesini ya da değiştirmesini engeller.
3. Kod yazdırırsan proje ilerler ama sen öğrenmezsin. Öğretmen olarak kullanırsan yavaş ilerler ama her adımı sen yaparsın; bilgi kalıcı olur.
