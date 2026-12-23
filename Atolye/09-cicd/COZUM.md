# Lab 09 Çözüm

> Önce kendin dene.

## .github/workflows/ci.yml
```yaml
name: CI

on:
  push:
    branches: [main]
  pull_request:
    branches: [main]

jobs:
  test:
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@v4

      - uses: actions/setup-dotnet@v4
        with:
          dotnet-version: '9.0.x'

      - name: Unit testleri çalıştır
        run: dotnet test 04-unit-test/Magaza.Tests

  docker:
    needs: test                                  # testler geçmezse başlamaz
    runs-on: ubuntu-latest
    permissions:
      contents: read
      packages: write                            # ghcr.io'ya yazma izni
    steps:
      - uses: actions/checkout@v4

      - name: Image build et
        run: docker build -t merhaba-api 01-docker/MerhabaApi

      # Bonus: sadece main'e push olunca GitHub Container Registry'ye gönder
      - name: ghcr.io'ya giriş
        if: github.ref == 'refs/heads/main' && github.event_name == 'push'
        uses: docker/login-action@v3
        with:
          registry: ghcr.io
          username: ${{ github.actor }}
          password: ${{ secrets.GITHUB_TOKEN }}

      - name: Image'ı yükle
        if: github.ref == 'refs/heads/main' && github.event_name == 'push'
        run: |
          IMAGE=ghcr.io/$(echo "${{ github.repository_owner }}" | tr '[:upper:]' '[:lower:]')/merhaba-api
          docker tag merhaba-api $IMAGE:latest
          docker tag merhaba-api $IMAGE:${{ github.sha }}
          docker push $IMAGE:latest
          docker push $IMAGE:${{ github.sha }}
```

Not: ghcr.io image adları küçük harf olmalı; `tr` komutu kullanıcı adını küçültür.

## Sık hatalar

- **Workflow hiç çalışmadı:** Dosya `.github/workflows/` altında değil ya da uzantısı `.yml` değil.
- **`Invalid workflow file`:** Girinti hatası. Tab kullanmış olabilirsin.
- **`MSB1009: Project file does not exist`:** `dotnet test` yolu yanlış. Yollar repo köküne göredir.
- **Docker job'unda `failed to read dockerfile`:** Lab 01'in Dockerfile'ı henüz TODO'larla dolu. Önce Lab 01'i bitir.

## Kendine anlat cevapları

1. CI: her değişiklikte otomatik derle ve test et. CD: testler geçerse otomatik paketle ve yayına al.
2. Job'lar varsayılan olarak paralel çalışır. `needs: test`, docker job'unu test job'u **başarıyla** bitene kadar bekletir.
3. Hayır. CI sadece "kırmızı" der; birleştirmeyi engelleyen branch korumasıdır. İkisi birlikte işe yarar.
