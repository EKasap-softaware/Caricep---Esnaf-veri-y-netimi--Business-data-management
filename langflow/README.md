# Asistan

Kullanıcı yazar ya da konuşur, yapay zeka cümleyi anlar, Caricep onay kartı gösterir.
**Kaydı yapay zeka değil, kullanıcı onaylayınca Caricep yapar.** Müşteri listesi yapay zekaya gönderilmez, yalnızca yazılan cümle gider.

## Bilgisayarında: Langflow

Docker Desktop açıkken, `KSP2` klasöründe:

```
powershell -ExecutionPolicy Bypass -File langflow\kur.ps1
```

API anahtarını sorar, gerisini kendisi yapar. Akışı görmek ve değiştirmek için: http://localhost:7870
Kapatmak için: `docker compose -f langflow\docker-compose.yml down`

## Canlıda: paylaşımlı hosting

Paylaşımlı hostinge Langflow kurulamaz. Sunucudaki `appsettings.json` içine yalnızca şunu ekle, asistan Claude'a doğrudan bağlanır:

```json
"Asistan": {
  "AnthropicApiKey": "ANAHTARIN",
  "AylikTutar": 1545,
  "OdemeBilgisi": "Ad Soyad, TR00 ... Açıklamaya e-postanı yaz."
}
```

Asistan ücretlidir: üye ister, parası gelince **Yönetim > Asistan üyeleri** sayfasından onaylarsın, 30 gün açılır.

Bu ayar yoksa menüde Asistan görünmez. Aynı talimatı kullanır: `Caricep.Business/Assistant/talimat.txt`.
Langflow'da talimatı değiştirirsen bu dosyayı da değiştir.

İleride VPS alırsan `LangflowUrl`, `FlowId` ve `ApiKey` ayarlarını gir; o zaman Langflow kullanılır.

# RabbitMQ (isteğe bağlı)

Paylaşımlı hostinge RabbitMQ kurulamaz. CloudAMQP gibi bir bulut hizmetinden aldığın adresi yaz:

```json
"RabbitMQ": { "Uri": "amqps://kullanici:sifre@sunucu/vhost" }
```

Hosting 5671 portuna çıkışa izin vermeli. Ayar yoksa uygulama normal çalışır.
