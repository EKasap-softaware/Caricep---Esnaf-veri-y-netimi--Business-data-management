# Asistan (Langflow) kurulumu

Kullanıcı yazar ya da konuşur, Langflow cümleyi anlar, Caricep onay kartı gösterir.
**Kaydı yapay zeka değil, kullanıcı onaylayınca Caricep yapar.** Müşteri listesi yapay zekaya gönderilmez, yalnızca yazılan cümle gider.

Langflow, paylaşımlı hostingde çalışmaz. Kendi bilgisayarında dene, canlı için küçük bir VPS'e kur.

## 1. Langflow'u aç

`Atolye` klasöründe: `docker compose up -d langflow`, sonra http://localhost:7861

## 2. Akışı yükle

1. **Import** ile `caricep-asistan.json` dosyasını seç.
2. **Language Model** kutusunda modeli ve API anahtarını seç. Akış `claude-haiku-5-5` ile gelir, başka bir model de seçebilirsin.
3. **Playground**'da dene: `BUGÜN: 2026-12-23 MESAJ: Ahmet'e 500 lira yaz`. Cevap `{"niyet":"satis",...}` olmalı.
4. **Settings > Langflow API Keys** bölümünden bir anahtar oluştur.

## 3. Caricep'e tanıt

`appsettings.json` içine ekle:

```json
"Asistan": {
  "LangflowUrl": "http://localhost:7861",
  "FlowId": "caricep-asistan",
  "ApiKey": "LANGFLOW-ANAHTARIN"
}
```

Uygulamayı yeniden başlat, menüde **Asistan** görünür. Bu ayar yoksa menü gizli kalır.

Canlıda `LangflowUrl` mutlaka `https://` olsun ve Langflow'da giriş zorunlu olsun (`LANGFLOW_AUTO_LOGIN=False`).

# RabbitMQ (paylaşımlı hosting)

Hostinge RabbitMQ kurulamaz. CloudAMQP gibi bir bulut hizmetinden aldığın adresi yaz:

```json
"RabbitMQ": { "Uri": "amqps://kullanici:sifre@sunucu/vhost" }
```

Hosting 5671 portuna çıkışa izin vermeli. Ayar yoksa ya da bağlanamazsa uygulama normal çalışır.
