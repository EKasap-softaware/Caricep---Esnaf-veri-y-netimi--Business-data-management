# Lab 06 Çözüm

> Önce kendin dene. 15 dakika takılmadan buraya bakma.

Bu kodlar gerçek bir RabbitMQ üzerinde çalıştırılarak denendi.

## OdemeServisi/Program.cs (publisher)
```csharp
using System.Text;
using System.Text.Json;
using RabbitMQ.Client;

// Adım 1: fabrika, bağlantı, kanal
var factory = new ConnectionFactory
{
    HostName = "localhost",
    Port = 5673,
    UserName = "atolye",
    Password = "atolye123"
};
await using var connection = await factory.CreateConnectionAsync();
await using var channel = await connection.CreateChannelAsync();

// Adım 4: fanout exchange (durable: RabbitMQ yeniden başlasa da exchange kalır)
const string Exchange = "odeme-olaylari";
await channel.ExchangeDeclareAsync(exchange: Exchange, type: ExchangeType.Fanout, durable: true);

// Adım 6: kalıcı mesaj (diske yazılır)
var props = new BasicProperties { Persistent = true, ContentType = "application/json" };

Console.WriteLine("Ödeme servisi hazır. Bir tutar yaz ve Enter'a bas (çıkmak için boş Enter):");

while (true)
{
    var satir = Console.ReadLine();
    if (string.IsNullOrWhiteSpace(satir)) break;

    var olay = new OdemeTamamlandi(
        SiparisNo: Random.Shared.Next(1000, 9999),
        Tutar: decimal.Parse(satir),
        Email: "musteri@ornek.com");

    var json = JsonSerializer.Serialize(olay);
    var body = Encoding.UTF8.GetBytes(json);

    // Fanout routing key'e bakmaz, o yüzden boş.
    await channel.BasicPublishAsync(exchange: Exchange, routingKey: string.Empty,
        mandatory: false, basicProperties: props, body: body);

    Console.WriteLine($"[Ödeme] Yayınlandı: {json}");
}

public record OdemeTamamlandi(int SiparisNo, decimal Tutar, string Email);
```

## EmailServisi/Program.cs (consumer)

`SiparisServisi` aynıdır; sadece kuyruk adı `siparis-kuyrugu` ve yazdığı metin farklıdır.

```csharp
using System.Text;
using System.Text.Json;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

// Adım 1
var factory = new ConnectionFactory { HostName = "localhost", Port = 5673, UserName = "atolye", Password = "atolye123" };
await using var connection = await factory.CreateConnectionAsync();
await using var channel = await connection.CreateChannelAsync();

const string Exchange = "odeme-olaylari";
const string Kuyruk = "email-kuyrugu";

// Adım 4: exchange'i burada da tanımla. Kim önce açılırsa açılsın, exchange var olsun.
// (Aynı ayarlarla tekrar tanımlamak zararsızdır.)
await channel.ExchangeDeclareAsync(exchange: Exchange, type: ExchangeType.Fanout, durable: true);

// Adım 3 + 6: kalıcı kuyruk
await channel.QueueDeclareAsync(queue: Kuyruk, durable: true, exclusive: false, autoDelete: false);

// Adım 4: kuyruğu exchange'e bağla (binding)
await channel.QueueBindAsync(queue: Kuyruk, exchange: Exchange, routingKey: string.Empty);

// Adım 7: bir mesaj bitmeden yenisini verme
await channel.BasicQosAsync(prefetchSize: 0, prefetchCount: 1, global: false);

// Adım 3: consumer
var consumer = new AsyncEventingBasicConsumer(channel);
consumer.ReceivedAsync += async (_, ea) =>
{
    var json = Encoding.UTF8.GetString(ea.Body.ToArray());
    var olay = JsonSerializer.Deserialize<OdemeTamamlandi>(json)!;

    if (ea.Redelivered)
        Console.WriteLine("[EmailServisi] (Bu mesaj daha önce teslim edilmiş ama onaylanmamıştı, tekrar geldi)");

    await IsYap(olay);

    // Adım 5: ONAY. "İşledim, kuyruktan silebilirsin."
    await channel.BasicAckAsync(deliveryTag: ea.DeliveryTag, multiple: false);
};

await channel.BasicConsumeAsync(queue: Kuyruk, autoAck: false, consumer: consumer);

static async Task IsYap(OdemeTamamlandi olay)
{
    Console.WriteLine($"[EmailServisi] E-posta gönderiliyor: sipariş #{olay.SiparisNo}, {olay.Tutar} TL");
    await Task.Delay(2000);
    Console.WriteLine($"[EmailServisi] Bitti: #{olay.SiparisNo}");
}

Console.WriteLine("[EmailServisi] Dinliyorum. Çıkmak için Enter.");
Console.ReadLine();

public record OdemeTamamlandi(int SiparisNo, decimal Tutar, string Email);
```

## Bonus: dead-letter kuyruğu (EmailServisi)

Kuyruk tanımlama ve mesaj işleme kısımlarını bununla değiştir:

```csharp
// BONUS: hatalı mesajların gideceği kuyruk
const string HataliKuyruk = "email-hatali";
await channel.QueueDeclareAsync(queue: HataliKuyruk, durable: true, exclusive: false, autoDelete: false);

// Ana kuyruğa "reddedilen mesajı email-hatali'ye gönder" kuralı
var argumanlar = new Dictionary<string, object?>
{
    ["x-dead-letter-exchange"] = "",               // default exchange
    ["x-dead-letter-routing-key"] = HataliKuyruk   // default exchange'de routing key = kuyruk adı
};
await channel.QueueDeclareAsync(queue: Kuyruk, durable: true, exclusive: false, autoDelete: false,
    arguments: argumanlar);

// ... consumer.ReceivedAsync içinde:
    try
    {
        if (olay.Tutar > 10000)
            throw new InvalidOperationException("Bu tutar için e-posta şablonu yok");

        await IsYap(olay);
        await channel.BasicAckAsync(deliveryTag: ea.DeliveryTag, multiple: false);
    }
    catch (Exception ex)
    {
        Console.WriteLine($"[EmailServisi] HATA: {ex.Message}. Mesaj hatalı kuyruğuna gönderiliyor.");
        // requeue: false -> geri koyma, dead-letter'a gönder
        await channel.BasicNackAsync(deliveryTag: ea.DeliveryTag, multiple: false, requeue: false);
    }
```

Beklenen çıktı (500 TL ve 25000 TL gönderince):

```
[EmailServisi] E-posta gönderiliyor: sipariş #6845, 500 TL
[EmailServisi] Bitti: #6845
[EmailServisi] HATA: Bu tutar için e-posta şablonu yok. Mesaj hatalı kuyruğuna gönderiliyor.
```

Panelde: `email-hatali` → Ready: 1.

## Kendine anlat cevapları

1. Exchange mesajı yönlendirir ama saklamaz. Kuyruk saklar. Bağlı kuyruk yoksa exchange'e gelen mesaj kaybolur.
2. Default exchange mesajı routing key ile **aynı adı taşıyan tek kuyruğa** gönderir. Fanout bağlı **tüm** kuyruklara kopyalar.
3. RabbitMQ'nun kendisi. Mesaj kuyrukta "Unacked" bekler; consumer'ın bağlantısı koparsa (veya 30 dakikalık süre dolarsa) "Ready" olur ve tekrar verilir. Publisher bundan haberdar olmaz. Ödeme servisi faturanın kesildiğini öğrenmek istiyorsa fatura servisi ayrı bir olay yayınlar ("FaturaKesildi") ve ödeme servisi onu dinler.
4. Fanout'ta her servisin kendi kuyruğu vardır ve herkes kopya alır. Aynı kuyruğu iki consumer dinlerse mesajlar aralarında bölüşülür; bu, aynı işi hızlandırmak içindir.
