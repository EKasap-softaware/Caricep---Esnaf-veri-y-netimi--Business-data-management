# Lab 01: Docker

**Hedef:** Bir uygulamayı kutuya (image) koymak, çalıştırmak, içine bakmak ve silmek. Sonunda `docker compose` ile birden fazla kutuyu yönetmek.

**Süre:** 1-2 saat · **Gerekenler:** Docker Desktop açık olmalı.

## Önce kavram (2 dakika)

| Kavram | Benzetme | Açıklama |
| --- | --- | --- |
| Image | Yemek tarifi | Uygulama + ihtiyacı olan her şey, donmuş hâlde |
| Container | Pişmiş yemek | Image'ın çalışan kopyası. Bir tariften 10 yemek pişirebilirsin |
| Dockerfile | Tarif kartı | Image'ın nasıl hazırlanacağını yazan dosya |
| Port eşleme `-p 18080:8080` | Kapı numarası | Sol: senin bilgisayarın · Sağ: container'ın içi |

---

## Adım 1: Hazır bir image çalıştır

Kendi image'ını yapmadan önce, hazır bir tane kullan:

```powershell
docker run -d -p 18081:80 --name ilk-container nginx
```

Tarayıcıda `http://localhost:18081` aç. Bir web sunucusu görmelisin.

**Kendine sor:** `-d` olmasaydı ne olurdu? (Dene: terminal kilitlenir, `Ctrl+C` ile çık.)

Temizle: `docker rm -f ilk-container`

## Adım 2: Beş temel komut

```powershell
docker run -d -p 18081:80 --name web nginx   # çalıştır
docker ps                                    # çalışanları listele
docker logs web                              # ne yazdı?
docker exec web id -u                        # içinde komut çalıştır (0 = root!)
docker exec -it web sh                       # içine gir (çıkmak için: exit)
docker rm -f web                             # sil
```

İçine girdiğinde `ls /`, `cat /etc/os-release` yaz. Senin Windows'un değil, küçük bir Linux görüyorsun.

## Adım 3: Kendi Dockerfile'ını yaz

`MerhabaApi/Dockerfile` dosyasını aç. TODO'ları doldur.

İpuçları:
- `COPY . .` → bulunduğun klasördeki her şeyi container'a kopyalar
- `RUN dotnet publish MerhabaApi.csproj -c Release -o /out` → derleyip `/out` klasörüne koyar
- `COPY --from=build /out .` → ilk aşamadaki `/out`'u ikinci aşamaya taşır
- `ENTRYPOINT ["dotnet", "MerhabaApi.dll"]` → container açılınca çalışacak komut

Neden iki aşama? Derleme araçları (SDK) çok büyük; son image'a sadece çalıştırmak için gerekenleri taşıyoruz. `docker images` ile boyutlara bak: `merhaba-api` yaklaşık 330 MB çıkmalı, SDK image'ı bunun kat kat büyüğü.

## Adım 4: Build et ve çalıştır

```powershell
cd 01-docker/MerhabaApi
docker build -t merhaba-api .
docker images                          # merhaba-api listede mi? Boyutu ne?
docker run -d -p 18082:8080 --name merhaba merhaba-api
```

`http://localhost:18082` ve `http://localhost:18082/kimim` aç.

✅ **Kontrol:** `/kimim` sayfasındaki `Makine` değeri, `docker ps`'teki CONTAINER ID ile aynı mı?

## Adım 5: Root olmaktan kurtul (güvenlik)

```powershell
docker exec merhaba id -u
```

Sonuç `0` ise uygulaman **root** olarak çalışıyor. Bu tehlikeli: uygulama ele geçirilirse container'da her şey yapılabilir.

Düzeltme: Dockerfile'da `ENTRYPOINT`'ten önce şu satırı ekle:

```dockerfile
USER $APP_UID
```

(.NET'in resmi image'larında hazır bir normal kullanıcı vardır; `APP_UID` onun numarasıdır.)

Sonra:
```powershell
docker rm -f merhaba
docker build -t merhaba-api .
docker run -d -p 18082:8080 --name merhaba merhaba-api
docker exec merhaba id -u      # artık 0 değil (1654 = .NET image'larındaki "app" kullanıcısı)
```

## Adım 6: Boz ve düzelt 🔨

Her birini dene, hatayı oku, düzelt:

1. `docker build -t merhaba-api` yaz (sondaki **nokta** olmadan). Ne hata verdi?
2. Aynı isimle ikinci kez `docker run ... --name merhaba ...` çalıştır. Ne oldu? Neden?
3. `-p 18082:9999` ile çalıştır. Sayfa açılıyor mu? Neden açılmıyor?
4. Dockerfile'da `ENTRYPOINT`'teki dll adını yanlış yaz. `docker ps` container'ı gösteriyor mu? `docker ps -a` ve `docker logs merhaba` ne diyor?

## Adım 7: Docker Compose

Tek tek `docker run` yazmak yerine, atölyenin kök klasöründeki `docker-compose.yml` dosyasını incele. Sonra:

```powershell
cd ..\..            # Atolye kök klasörü
docker compose up -d rabbitmq mongo
docker compose ps
docker compose logs rabbitmq
docker compose down
```

**Soru:** `docker compose down`'dan sonra tekrar `up` dersen Mongo'daki veriler durur mu? (İpucu: dosyadaki `volumes:` kısmı.) `docker compose down -v` ne yapar?

## Bitirdin mi? Kendine anlat

Şu 3 soruyu sesli ya da yazılı cevapla:
1. Image ile container farkı ne?
2. `-p 18082:8080`'de hangi sayı neyin?
3. Container'ı neden root olmadan çalıştırırız?

Takıldıysan: `COZUM.md`
