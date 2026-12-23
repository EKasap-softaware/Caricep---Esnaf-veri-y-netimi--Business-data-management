# Lab 01 Çözüm

> Önce kendin dene. 15 dakika takılmadan buraya bakma.

## Dockerfile

```dockerfile
# 1) Derleme aşaması
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY . .
RUN dotnet publish MerhabaApi.csproj -c Release -o /out

# 2) Çalıştırma aşaması
FROM mcr.microsoft.com/dotnet/aspnet:9.0
WORKDIR /app
COPY --from=build /out .
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "MerhabaApi.dll"]
```

Bu Dockerfile denendi: `/kimim` sayfası `"kullanici":"app"` döner, `docker exec merhaba id -u` sonucu `1654` olur. `USER` satırı olmadan sonuç `0` (root) çıkar.

## Boz-düzelt cevapları

1. **Nokta yok:** `docker build requires 1 argument`. Nokta, "dosyalar bu klasörde" demek.
2. **Aynı isim:** `Conflict. The container name "/merhaba" is already in use`. Önce `docker rm -f merhaba`.
3. **Yanlış port:** Uygulama içeride 8080'i dinliyor; sen 9999'a yönlendirdin, orada kimse yok.
4. **Yanlış dll:** Container açılır açılmaz kapanır. `docker ps` göstermez, `docker ps -a` "Exited" gösterir, `docker logs` "The application to execute does not exist" der. **Ders:** Container görünmüyorsa ilk iş `docker ps -a` + `docker logs`.

## Compose sorusu

`down` container'ları siler ama **volume'ler kalır**, yani veri durur. `down -v` volume'leri de siler, veri gider.

## Kendine anlat cevapları

1. Image tarif (değişmez), container o tariften çalışan kopya.
2. 18082 senin bilgisayarın, 8080 container'ın içi.
3. Uygulama ele geçirilirse saldırgan root yetkisi almasın diye.
