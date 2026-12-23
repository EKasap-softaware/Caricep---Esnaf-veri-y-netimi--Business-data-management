// PUBLISHER: Ödeme servisi. Ödeme bitince "OdemeTamamlandi" olayını yayınlar.
// Kimin dinlediğini BİLMEZ ve kimseyi BEKLEMEZ.
using System.Text;
using System.Text.Json;
using RabbitMQ.Client;

// GÖREV (Adım 1): Bağlantı fabrikası.
//   HostName = "localhost", Port = 5673, UserName = "atolye", Password = "atolye123"
// TODO: var factory = new ConnectionFactory { ... };

// GÖREV (Adım 1): Bağlantı (pahalı, bir kez açılır) ve kanal (hafif, işlemler bunun üzerinden).
// TODO: await using var connection = await factory.CreateConnectionAsync();
// TODO: await using var channel = await connection.CreateChannelAsync();

// GÖREV (Adım 2): Önce DEFAULT exchange ile "deneme-kuyrugu"na mesaj gönder.
// GÖREV (Adım 4): Sonra bunu FANOUT exchange'e ("odeme-olaylari") çevir.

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
    var body = Encoding.UTF8.GetBytes(json);   // RabbitMQ byte taşır, metin değil

    // TODO: mesajı yayınla (BasicPublishAsync)

    Console.WriteLine($"[Ödeme] Yayınlandı: {json}");
}

// Mesajın şekli. Gerçek projelerde bu, servislerin ortak kullandığı ayrı bir projede durur.
public record OdemeTamamlandi(int SiparisNo, decimal Tutar, string Email);
