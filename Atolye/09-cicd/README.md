# Lab 09: CI/CD (GitHub Actions)

**Hedef:** Kodu GitHub'a gönderdiğin anda testlerin otomatik çalışması; testler kırılırsa kodun `main`'e girememesi; testler geçerse Docker image'ının otomatik üretilmesi.

**Süre:** 1-1,5 saat · **Gerekenler:** Lab 02 (atölye GitHub'da), Lab 04 (testler), Lab 01 (Dockerfile) bitmiş olmalı.

## Önce kavram

**CI/CD = otomatik kontrol bandı.**

```
git push ──► GitHub Actions ──► kodu çek ──► .NET kur ──► dotnet test ──┬─ ✅ ──► Docker image build ──► (yayına al)
                                                                       └─ ❌ ──► dur, PR'ı birleştirme!
```

- **CI (Continuous Integration):** Her değişiklikte derle ve test et.
- **CD (Continuous Delivery/Deployment):** Testler geçerse paketle ve yayına al.

| Kavram | Anlamı |
| --- | --- |
| Workflow | `.github/workflows/*.yml` dosyası; bir bant |
| Trigger (`on:`) | Ne zaman çalışır (push, pull_request, elle) |
| Job | Bir makinede çalışan adımlar grubu |
| Step | Tek bir komut (`run:`) ya da hazır bir eylem (`uses:`) |
| Runner | Job'u çalıştıran makine (`ubuntu-latest`) |

---

## Adım 1: YAML'ı tanı

YAML'da **girinti her şeydir.** Tab değil, boşluk kullan. Bir boşluk kayması tüm dosyayı bozar.

```yaml
anahtar: deger
liste:
  - birinci
  - ikinci
nesne:
  alt_anahtar: deger
```

`docker-compose.yml` de YAML'dı. Aynı kurallar.

## Adım 2: İlk workflow

`ci.taslak.yml`'yi doldur. Sonra:

```powershell
mkdir .github\workflows        # atölye kök klasöründe
copy 09-cicd\ci.taslak.yml .github\workflows\ci.yml
git add .github
git commit -m "ci: testleri otomatik çalıştır"
git push
```

GitHub'da repona git → **Actions** sekmesi. Workflow'un çalıştığını, sarı → yeşil olduğunu izle. Tıkla, her adımın çıktısını gör. `dotnet test` çıktısı tıpkı senin bilgisayarındaki gibi.

## Adım 3: Bilerek kır 🔨

```powershell
git switch -c deneme/kirik-test
```

`04-unit-test/Magaza.Tests/SepetServisiTests.cs`'de bir testin beklenen değerini yanlış yap. Commit, push, GitHub'da **Pull Request** aç.

PR sayfasında testlerin çalıştığını ve ❌ kırmızı olduğunu gör. "Details" ile hangi testin neden kırıldığını oku.

## Adım 4: main'i koru

Şu an kırmızı PR'ı yine de birleştirebilirsin. Bunu engelle:

GitHub → **Settings → Branches → Add branch ruleset** (veya "Add rule"):
- Hedef: `main`
- ✅ Require a pull request before merging
- ✅ Require status checks to pass → `test` job'unu seç

PR'a dön: **Merge** butonu artık kilitli. Testi düzelt, push et, yeşil olunca kilit açılır.

**İşte CI'ın asıl gücü:** Kırık kod `main`'e fiziksel olarak giremez.

## Adım 5: CD'nin ilk adımı, Docker image

Workflow'a ikinci bir job ekle: `needs: test` ile testlerden sonra çalışsın, Lab 01'deki `MerhabaApi`'nin image'ını build etsin:

```yaml
  docker:
    needs: test
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@v4
      - run: docker build -t merhaba-api 01-docker/MerhabaApi
```

Actions'ta iki job'u ve aralarındaki oku gör.

## Adım 6 (bonus): Image'ı GitHub'a yükle

`COZUM.md`'deki tam workflow, image'ı **GitHub Container Registry**'ye (ghcr.io) gönderir. Sadece `main`'de çalışır, PR'larda çalışmaz. Repo sayfanın sağında **Packages** altında image'ını göreceksin. Sunucu bu image'ı çekip çalıştırabilir; buna **deploy** denir.

## Bitirdin mi? Kendine anlat

1. CI ile CD farkı ne?
2. `needs: test` ne işe yarar?
3. Branch koruması olmasaydı CI tek başına yeterli olur muydu?

Takıldıysan: `COZUM.md`
