# Lab 05 Çözüm

> Önce kendin dene. 15 dakika takılmadan buraya bakma.

## Program.cs
```csharp
using MongoDB.Bson;
using MongoDB.Driver;
using NotDefteri;

// Adım 1: Bağlan
var client = new MongoClient("mongodb://localhost:27018");
var db = client.GetDatabase("atolye");
var notlar = db.GetCollection<Not>("notlar");

// Temiz başlangıç (her çalıştırmada aynı sonucu görmek için)
await notlar.DeleteManyAsync(_ => true);

// Adım 2: INSERT
await notlar.InsertManyAsync(new[]
{
    new Not { Baslik = "Sprint toplantısı", Icerik = "Pazartesi 10:00", Etiketler = ["is"], Onemli = true },
    new Not { Baslik = "Rapor teslimi", Icerik = "Cuma'ya kadar", Etiketler = ["is", "acil"], Onemli = true },
    new Not { Baslik = "Veri yapıları ödevi", Icerik = "Bölüm 4", Etiketler = ["okul"] },
    new Not { Baslik = "Süt, ekmek", Icerik = "Akşam al", Etiketler = ["alisveris"] },
    new Not { Baslik = "Doğum günü hediyesi", Icerik = "Kitap olabilir", Etiketler = ["alisveris"], Onemli = true },
});
Console.WriteLine("5 not eklendi.");

// Adım 3: FIND
var hepsi = await notlar.Find(_ => true).ToListAsync();
Console.WriteLine($"\nToplam not: {hepsi.Count}");

var onemliler = await notlar.Find(n => n.Onemli).ToListAsync();
Console.WriteLine("Önemliler: " + string.Join(", ", onemliler.Select(n => n.Baslik)));

var isNotlari = await notlar.Find(n => n.Etiketler.Contains("is")).ToListAsync();
Console.WriteLine("İş notları: " + string.Join(", ", isNotlari.Select(n => n.Baslik)));

var enYeni3 = await notlar.Find(_ => true).SortByDescending(n => n.Olusturulma).Limit(3).ToListAsync();
Console.WriteLine("En yeni 3: " + string.Join(", ", enYeni3.Select(n => n.Baslik)));

// Adım 4: UPDATE
var odev = hepsi.First(n => n.Baslik == "Veri yapıları ödevi");
await notlar.UpdateOneAsync(n => n.Id == odev.Id,
    Builders<Not>.Update.Set(n => n.Baslik, "Veri yapıları ödevi (Bölüm 4-5)"));
await notlar.UpdateOneAsync(n => n.Id == odev.Id,
    Builders<Not>.Update.Push(n => n.Etiketler, "acil"));
Console.WriteLine("\nÖdev notu güncellendi ve 'acil' etiketi eklendi.");

// Adım 5: DELETE
var silinen = await notlar.DeleteManyAsync(n => !n.Onemli && n.Etiketler.Contains("alisveris"));
Console.WriteLine($"Silinen not sayısı: {silinen.DeletedCount}");

// Adım 6: INDEX
await notlar.Indexes.CreateOneAsync(
    new CreateIndexModel<Not>(Builders<Not>.IndexKeys.Ascending(n => n.Etiketler)));
Console.WriteLine("Etiketler alanına index eklendi.");

// Adım 7: AGGREGATION (her etikette kaç not var?)
var gruplar = await notlar.Aggregate()
    .Unwind<Not, BsonDocument>(n => n.Etiketler)
    .Group(new BsonDocument { { "_id", "$Etiketler" }, { "sayi", new BsonDocument("$sum", 1) } })
    .Sort(new BsonDocument("sayi", -1))
    .ToListAsync();

Console.WriteLine("\nEtiket başına not sayısı:");
foreach (var g in gruplar)
    Console.WriteLine($"   {g["_id"]}: {g["sayi"]}");
```

## Boz-düzelt cevapları

1. **Mongo kapalı:** Sürücü ~30 saniye sunucu arar, sonra `TimeoutException: A timeout occurred after 30000ms selecting a server` verir.
2. **Yanlış port (27017):** AiAsistan'ın Mongo'su açıksa bağlantı **başarılı olur** ve notların oraya yazılır. Hata almadığın için fark etmezsin. Bu yüzden bağlantı adresleri koda gömülmez, ayar dosyasından (`appsettings.json`, ortam değişkeni) okunur ve her ortam için ayrı tutulur.
3. **Yeni alan:** Eski belgelerde o alan yoktur, C#'ta `null` gelir. Migration gerekmez. Avantajı esneklik, riski de bu: kodun eksik alanlara hazırlıklı olmalı.

## Kendine anlat cevapları

1. Koleksiyondaki belgelerin aynı alanlara sahip olması gerekmez. Avantaj: hızlı değişiklik, migration yok. Risk: veride tutarsızlık birikebilir; kontrolü kod yapmalı.
2. Sık aranan alanlar için "içindekiler" tutar; Mongo tüm koleksiyonu taramadan doğru belgelere gider.
3. Kullanıcı ve abonelik gibi ilişkili, tutarlı olması gereken veriler SQL'e uygundur. Sohbet mesajları ise çok sayıda, şekli değişebilen ve genelde bir oturum için toplu okunan kayıtlardır; Mongo'ya uygundur.
