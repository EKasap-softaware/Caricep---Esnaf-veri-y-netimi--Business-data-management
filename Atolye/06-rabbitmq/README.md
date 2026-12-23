# Lab 06: RabbitMQ

**Hedef:** Servislerin birbirini beklemeden haberleşmesi. Ödeme servisi "ödeme tamamlandı" der; sipariş ve e-posta servisleri bunu duyup kendi işlerini yapar.

**Süre:** 2 saat · **Gerekenler:** `docker compose up -d rabbitmq` (atölye kök klasöründe). Panel: http://localhost:15673 (kullanıcı `atolye`, şifre `atolye123`).

## Önce kavram: yol haritası

```
OdemeServisi ──► [Exchange: odeme-olaylari] ──┬─(binding)─► [siparis-kuyrugu] ──► SiparisServisi
  (publisher)       postacı, SAKLAMAZ          └─(binding)─► [email-kuyrugu]   ──► EmailServisi
                                                              posta kutusu, SAKLAR     (consumer)
```

| Kavram | Görevi |
| --- | --- |
| **Connection** | RabbitMQ'ya açılan TCP bağlantısı. Pahalıdır; uygulama başına **bir** tane açılır. |
| **Channel** | Bağlantının içindeki hafif yol. Tüm işlemler (tanımla, gönder, dinle) kanaldan yapılır. |
| **Exchange** | Mesajı alır, **hangi kuyruklara** gideceğine karar verir. Kendisi mesaj tutmaz. |
| **Queue** | Mesajı consumer alana kadar **saklar**. |
| **Binding** | "Bu exchange'e gelen mesajlar bu kuyruğa da gitsin" kuralı. |
| **Ack** | Consumer'ın RabbitMQ'ya "işledim, silebilirsin" demesi. |

**Exchange türleri:**

| Tür | Mesaj nereye gider? |
| --- | --- |
| Default (isimsiz) | Routing key ile **aynı isimdeki tek kuyruğa** |
| Direct | Routing key'i birebir eşleşen kuyruklara |
| **Fanout** | Bağlı **tüm** kuyruklara (routing key'e bakmaz) |
| Topic | Desene uyan kuyruklara (`siparis.*`) |

---

## Adım 1: Bağlan (üç projede de aynı)

```csharp
var factory = new ConnectionFactory
{
    HostName = "localhost", Port = 5673, UserName = "atolye", Password = "atolye123"
};
await using var connection = await factory.CreateConnectionAsync();
await using var channel = await connection.CreateChannelAsync();
```

`OdemeServisi/Program.cs`'e yaz ve `dotnet run`. Panelde **Connections** sekmesinde bağlantını gör.

## Adım 2: Default exchange ile ilk mesaj

`OdemeServisi`'nde, döngüden **önce** kuyruğu tanımla:

```csharp
await channel.QueueDeclareAsync(queue: "deneme-kuyrugu", durable: false, exclusive: false, autoDelete: false);
```

Döngünün içinde gönder:

```csharp
await channel.BasicPublishAsync(exchange: "", routingKey: "deneme-kuyrugu", body: body);
```

`exchange: ""` = default exchange. Routing key = kuyruğun adı.

Çalıştır, 3 tutar gir. Panelde **Queues → deneme-kuyrugu**: `Ready: 3`. Mesajlar orada, kimse almadı, **bekliyor.** İşte kuyruğun işi bu.

## Adım 3: İlk consumer

`EmailServisi/Program.cs`'te bağlan, aynı `deneme-kuyrugu`'nu tanımla, sonra:

```csharp
var consumer = new AsyncEventingBasicConsumer(channel);
consumer.ReceivedAsync += async (_, ea) =>
{
    var json = Encoding.UTF8.GetString(ea.Body.ToArray());
    var olay = JsonSerializer.Deserialize<OdemeTamamlandi>(json)!;
    await IsYap(olay);
    await channel.BasicAckAsync(deliveryTag: ea.DeliveryTag, multiple: false);
};
await channel.BasicConsumeAsync(queue: "deneme-kuyrugu", autoAck: false, consumer: consumer);
```

Çalıştır. Bekleyen 3 mesajı **sırayla** işlediğini gör. Panelde `Ready: 0`.

**Önemli gözlem:** Ödeme servisi mesajları gönderirken e-posta servisi **kapalıydı**. Mesajlar kaybolmadı, kuyrukta bekledi. Servisler aynı anda ayakta olmak zorunda değil.

## Adım 4: Fanout, yani bir olayı herkese duyurmak

Şimdi gerçek senaryo. Bir ödeme olunca **hem** sipariş **hem** e-posta servisi haberdar olmalı.

**OdemeServisi:** kuyruk tanımlamayı sil, yerine exchange tanımla ve ona gönder:

```csharp
await channel.ExchangeDeclareAsync(exchange: "odeme-olaylari", type: ExchangeType.Fanout, durable: true);
// döngüde:
await channel.BasicPublishAsync(exchange: "odeme-olaylari", routingKey: "", body: body);
```

Dikkat: Publisher artık **hiçbir kuyruğu bilmiyor.** Sadece "ödeme oldu" diye bağırıyor.

**SiparisServisi ve EmailServisi:** Her biri **kendi kuyruğunu** tanımlar ve exchange'e bağlar:

```csharp
await channel.ExchangeDeclareAsync(exchange: "odeme-olaylari", type: ExchangeType.Fanout, durable: true);
await channel.QueueDeclareAsync(queue: "email-kuyrugu", durable: true, exclusive: false, autoDelete: false);
await channel.QueueBindAsync(queue: "email-kuyrugu", exchange: "odeme-olaylari", routingKey: "");
```

Üç terminal aç, önce iki consumer'ı, sonra ödemeyi çalıştır. İki tutar girince şunu görmelisin:

```
[SiparisServisi] Sipariş oluşturuluyor: sipariş #2443, 150 TL
[EmailServisi]   E-posta gönderiliyor: sipariş #2443, 150 TL
[SiparisServisi] Sipariş oluşturuluyor: sipariş #6231, 9000 TL
[EmailServisi]   E-posta gönderiliyor: sipariş #6231, 9000 TL
```

Her mesajın **iki kopyası** var, her servise bir tane. Yeni bir "FaturaServisi" eklemek istersen ödeme servisine **dokunmazsın**: yeni servis kendi kuyruğunu açar, bağlanır, o kadar.

🔨 **Deney:** Consumer'ları kapat, `rabbitmqctl` ile ya da panelden `email-kuyrugu` ve `siparis-kuyrugu`'nu sil. Sadece ödeme servisini çalıştırıp mesaj gönder. Sonra consumer'ları aç. Mesajlar geldi mi? **Gelmez!** Fanout, o an bağlı kuyruk yoksa mesajı **çöpe atar.** Exchange saklamaz, saklayan kuyruktur.

## Adım 5: Ack deneyi (en önemli adım)

`EmailServisi`'nde `BasicAckAsync` satırını **yorum satırı yap.** Çalıştır, bir ödeme gönder.

Panelde `email-kuyrugu`'na bak:

| Durum | Ready | Unacked |
| --- | --- | --- |
| Ack yokken, consumer açık | 0 | **1** |
| Consumer'ı kapattıktan sonra | **1** | 0 |

Ack satırını geri aç ve consumer'ı tekrar çalıştır:

```
[EmailServisi] (Bu mesaj daha önce teslim edilmiş ama onaylanmamıştı, tekrar geldi)
[EmailServisi] E-posta gönderiliyor: sipariş #3417, 777 TL
```

(Bu satırı görmek için consumer'a `if (ea.Redelivered) Console.WriteLine(...)` ekle.)

**Ne öğrendin:**
- Ack, RabbitMQ ile **consumer** arasındadır. Ödeme servisi bundan hiç haberdar olmaz.
- Onay gelmezse mesajı tekrar gönderen **publisher değil, RabbitMQ'dur.** Mesaj kuyrukta bekler ve başka bir consumer'a verilir.
- Consumer hiç kapanmadan 30 dakika ack göndermezse RabbitMQ kanalı kapatır ve mesajı yine kuyruğa geri koyar (varsayılan `consumer_timeout`).
- Bu yüzden bir mesaj **iki kez** gelebilir. Consumer'ı buna hazırlıklı yaz (aynı sipariş için iki e-posta atma!). Buna **idempotency** denir.

## Adım 6: RabbitMQ yeniden başlarsa ne olur?

Consumer'ları kapat, birkaç ödeme gönder (kuyruklarda mesaj birikir). Sonra:

```powershell
docker compose restart rabbitmq
```

Panelde kuyruklara bak. Mesajlar duruyor mu?

- Kuyruk `durable: true` **ve** mesaj kalıcı (`Persistent = true`) ise durur.
- İkisinden biri eksikse kaybolur.

Kalıcı mesaj göndermek için `OdemeServisi`'nde:

```csharp
var props = new BasicProperties { Persistent = true };
await channel.BasicPublishAsync(exchange: "odeme-olaylari", routingKey: "", mandatory: false, basicProperties: props, body: body);
```

## Adım 7: Aynı kuyruğu iki kişi dinlerse (iş bölüşümü)

`EmailServisi`'ni **iki ayrı terminalde** çalıştır. 6 ödeme gönder. Ne oldu?

İki e-posta servisi mesajları **paylaştı** (biri 1-3-5'i, diğeri 2-4-6'yı aldı). Bu, fanout'tan farklı bir şey:

| | Fanout (Adım 4) | Aynı kuyruk, iki consumer (Adım 7) |
| --- | --- | --- |
| Kuyruk sayısı | Her servisin kendi kuyruğu | Tek kuyruk |
| Sonuç | Herkes **kopya** alır | Mesajlar **bölüşülür** |
| Ne zaman? | Farklı servisler aynı olayı duymalı | Aynı iş çok fazla, hızlanmak için işçi ekle |

Şimdi consumer'lara şunu ekle:

```csharp
await channel.BasicQosAsync(prefetchSize: 0, prefetchCount: 1, global: false);
```

Bu, "elindeki iş bitmeden sana yenisini vermeyeceğim" demektir. Yavaş bir işçinin önüne iş yığılmaz, boşta olan alır.

## Adım 8 (bonus): Hatalı mesajlar için dead-letter kuyruğu

Bir mesaj hep hata veriyorsa (örneğin bozuk veri) sonsuza kadar dönmemeli. Ayrı bir "hatalı" kuyruğuna atılmalı.

`COZUM.md`'deki bonus kodunu dene: 10.000 TL üstü tutarlarda e-posta servisi hata verir ve mesaj `email-hatali` kuyruğuna gider.

🔨 İlk çalıştırmada şu hatayı alacaksın:

```
PRECONDITION_FAILED - inequivalent arg 'x-dead-letter-exchange' for queue 'email-kuyrugu'
```

Sebebi: `email-kuyrugu` zaten var ve farklı ayarlarla oluşturulmuştu. **Var olan bir kuyruğun ayarı değiştirilemez.** Panelden kuyruğu sil (Queues → email-kuyrugu → Delete) ve tekrar çalıştır.

## Bitirdin mi? Kendine anlat

1. Exchange ile kuyruk farkı ne? Hangisi mesajı saklar?
2. Default exchange ile fanout farkı ne?
3. Ack gelmezse mesajı kim tekrar gönderir? Ödeme servisi faturanın kesildiğini nasıl öğrenir?
4. Fanout ile "aynı kuyruğu iki consumer dinler" arasındaki fark ne?

Takıldıysan: `COZUM.md`
