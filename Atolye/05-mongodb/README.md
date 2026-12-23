# Lab 05: MongoDB

**Hedef:** Belge (document) tabanlı veritabanını tanımak: ekle, bul, güncelle, sil, index ve gruplama. Hem komut satırından hem C#'tan.

**Süre:** 1,5 saat · **Gerekenler:** `docker compose up -d mongo` (atölye kök klasöründe).

## Önce kavram

| SQL (Lab 03) | MongoDB |
| --- | --- |
| Tablo | Koleksiyon |
| Satır | Belge (JSON gibi) |
| Sabit kolonlar, migration | Esnek: her belge farklı alanlara sahip olabilir |
| Etiketler için ayrı tablo + JOIN | Etiketler belgenin **içinde** bir dizi |

**Ne zaman hangisi?** İlişkileri güçlü, tutarlılığı kritik veri (kullanıcı, ödeme) → SQL. Şekli değişken, bir kerede okunan veri (sohbet mesajları, notlar, loglar) → MongoDB. AiAsistan projende kullanıcılar Postgres'te, mesajlar Mongo'da. Sebebi bu.

---

## Adım 0: mongosh ile elle dene (C#'tan önce)

```powershell
docker compose exec mongo mongosh
```

Açılan kabukta:

```javascript
use atolye
db.deneme.insertOne({ ad: "Emre", dil: "C#", seviye: 2 })
db.deneme.insertOne({ ad: "Ayşe", hobiler: ["satranç", "koşu"] })   // farklı alanlar! sorun yok
db.deneme.find()
db.deneme.find({ dil: "C#" })
db.deneme.updateOne({ ad: "Emre" }, { $set: { seviye: 3 } })
db.deneme.find({ seviye: { $gt: 2 } })                            // $gt = büyüktür
db.deneme.deleteOne({ ad: "Ayşe" })
exit
```

**Dikkat et:** İkinci belgede `dil` alanı yok, `hobiler` var. SQL'de bu imkânsız olurdu.

## Adım 1: C#'tan bağlan

`NotDefteri/Not.cs` dosyasını oku (hazır). Sonra `Program.cs`'teki Adım 1'i yaz:

```csharp
var client = new MongoClient("mongodb://localhost:27018");
var db = client.GetDatabase("atolye");
var notlar = db.GetCollection<Not>("notlar");
```

Koleksiyonu oluşturmana gerek yok; ilk kayıtta kendiliğinden oluşur.

## Adım 2: INSERT

5 not ekle, `InsertManyAsync(new[] { ... })`. Çalıştırınca (`dotnet run`) her notun `Id`'si dolar. Mongo üretti.

## Adım 3: FIND

```csharp
var hepsi = await notlar.Find(_ => true).ToListAsync();
var onemliler = await notlar.Find(n => n.Onemli).ToListAsync();
```

"is" etiketlileri sen yaz. Bonus: `.SortByDescending(n => n.Olusturulma).Limit(3)` ile en yeni 3 not.

## Adım 4: UPDATE

```csharp
var guncelleme = Builders<Not>.Update.Set(n => n.Baslik, "Yeni başlık");
await notlar.UpdateOneAsync(n => n.Id == birNot.Id, guncelleme);
```

Etiket eklemek için `Update.Push(n => n.Etiketler, "acil")`. SQL'de bu bir INSERT olurdu; burada belgenin içindeki diziye ekliyorsun.

## Adım 5: DELETE

`DeleteManyAsync(n => !n.Onemli && n.Etiketler.Contains("alisveris"))`. Kaç belge silindi? (`sonuc.DeletedCount`)

## Adım 6: INDEX

Index olmadan Mongo her sorguda **bütün** koleksiyonu tarar. Kitabın sonundaki dizin gibi:

```csharp
await notlar.Indexes.CreateOneAsync(
    new CreateIndexModel<Not>(Builders<Not>.IndexKeys.Ascending(n => n.Etiketler)));
```

mongosh'ta kontrol et: `db.notlar.getIndexes()`

## Adım 7: AGGREGATION (gruplama)

SQL'deki `GROUP BY`'ın karşılığı. Önce mongosh'ta dene:

```javascript
db.notlar.aggregate([
  { $unwind: "$Etiketler" },                              // her etiketi ayrı satır yap
  { $group: { _id: "$Etiketler", sayi: { $sum: 1 } } },   // etikete göre say
  { $sort: { sayi: -1 } }
])
```

Sonra C#'ta yazmayı dene (ipucu `COZUM.md`'de).

## Boz ve düzelt 🔨

1. `docker compose stop mongo` ve `dotnet run`. Ne kadar bekledi, ne hata verdi? (İpucu: 30 sn zaman aşımı.)
2. Port'u 27017 yap. AiAsistan'ın Mongo'su açıksa **yanlış veritabanına** bağlanırsın; hata bile almazsın! Neden tehlikeli?
3. `Not.cs`'e yeni bir alan ekle (`public string? Renk`), çalıştır. Eski belgeler ne oldu? (Hiçbir şey: alan `null` gelir. Migration yok!)

## Bitirdin mi? Kendine anlat

1. MongoDB'de "şema esnek" ne demek? Avantajı ve riski ne?
2. Index ne işe yarar?
3. AiAsistan'da mesajlar neden Mongo'da, kullanıcılar neden Postgres'te?

Takıldıysan: `COZUM.md`
