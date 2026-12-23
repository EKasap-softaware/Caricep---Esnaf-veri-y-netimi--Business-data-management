// CONSUMER: SiparisServisi. Kuyruktaki mesajları alır ve işler.
using System.Text;
using System.Text.Json;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

// GÖREV (Adım 1): Fabrika, bağlantı, kanal (OdemeServisi'ndekiyle aynı).
// TODO

// GÖREV (Adım 3): Kuyruğu tanımla (QueueDeclareAsync). Adı: "siparis-kuyrugu"
//   (Adım 2-3'te önce "deneme-kuyrugu"nu dinle, Adım 4'te kendi kuyruğuna geç.)
// GÖREV (Adım 4): Exchange'i tanımla ve kuyruğu ona bağla (QueueBindAsync).
// GÖREV (Adım 7): Aynı anda kaç mesaj alacağını sınırla (BasicQosAsync).
// TODO

// GÖREV (Adım 3): Consumer oluştur, gelen mesajı işle, ONAY (ack) gönder.
//   var consumer = new AsyncEventingBasicConsumer(channel);
//   consumer.ReceivedAsync += async (_, ea) => { ... };
//   await channel.BasicConsumeAsync(queue: "...", autoAck: false, consumer: consumer);
// TODO

// İş simülasyonu: mesajı alınca bunu çağır.
static async Task IsYap(OdemeTamamlandi olay)
{
    Console.WriteLine($"[SiparisServisi] Sipariş oluşturuluyor: sipariş #{olay.SiparisNo}, {olay.Tutar} TL");
    await Task.Delay(2000);   // gerçek iş 2 saniye sürüyormuş gibi
    Console.WriteLine($"[SiparisServisi] Bitti: #{olay.SiparisNo}");
}

Console.WriteLine("[SiparisServisi] Dinliyorum. Çıkmak için Enter.");
Console.ReadLine();

public record OdemeTamamlandi(int SiparisNo, decimal Tutar, string Email);
