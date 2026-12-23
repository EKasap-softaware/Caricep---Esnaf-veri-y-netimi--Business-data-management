using MongoDB.Driver;
using NotDefteri;

// GÖREV (Adım 1): Bağlan.
//   Adres: "mongodb://localhost:27018"
//   İpucu: new MongoClient(adres) -> GetDatabase("atolye") -> GetCollection<Not>("notlar")
// TODO

Console.WriteLine("Not defteri başladı.");

// GÖREV (Adım 2): INSERT. 5 not ekle (InsertManyAsync). Farklı etiketler ver: "is", "okul", "alisveris"...

// GÖREV (Adım 3): FIND.
//   a) Tüm notlar
//   b) Sadece önemli olanlar
//   c) "is" etiketine sahip olanlar   İpucu: Find(n => n.Etiketler.Contains("is"))

// GÖREV (Adım 4): UPDATE.
//   a) Bir notun başlığını değiştir:  Builders<Not>.Update.Set(...)
//   b) Bir nota yeni etiket ekle:     Builders<Not>.Update.Push(...)

// GÖREV (Adım 5): DELETE. Önemli olmayan ve "alisveris" etiketli notları sil (DeleteManyAsync).

// GÖREV (Adım 6): INDEX. Etiketler alanına index ekle.

// GÖREV (Adım 7): AGGREGATION. Her etikette kaç not var?

Console.WriteLine("Bitti.");
