# Lab 03: Entity Framework Core

**Hedef:** SQL yazmadan, C# sınıflarıyla veritabanında tablo oluşturmak, kayıt eklemek, okumak, güncellemek, silmek ve sorgulamak.

**Süre:** 1,5-2 saat · **Gerekenler:** Docker'da postgres açık: `docker compose up -d postgres` (atölye kök klasöründe).

## Önce kavram

| Kavram | Benzetme | Açıklama |
| --- | --- | --- |
| Entity (`Kitap.cs`) | Defterdeki sayfa düzeni | Bir C# sınıfı = bir tablo. Bir nesne = bir satır |
| DbContext | Depocu | "Kaydet, getir, sil" dediğin aracı |
| Migration | Tadilat planı | Sınıflarını değiştirince veritabanını aynı hâle getiren adımlar |
| LINQ | Soru sorma dili | `Where`, `OrderBy` gibi C# komutları; EF bunları SQL'e çevirir |

**Önemli:** `SaveChangesAsync()` demedikçe hiçbir şey veritabanına yazılmaz.

---

## Adım 0: Bir kez kur

```powershell
dotnet tool install --global dotnet-ef
dotnet ef --version
```

## Adım 1: Kitap entity'si

`Models/Kitap.cs` dosyasını doldur. `Yazar.cs`'e bakarak örnek al.

**Neden hem `YazarId` hem `Yazar` var?** `YazarId` veritabanında saklanan sayıdır. `Yazar` ise kodda `kitap.Yazar.Ad` diyebilmen için var; EF onu `YazarId`'ye bakarak doldurur.

## Adım 2: DbContext

`KutuphaneDbContext.cs` içindeki TODO'ları doldur. Sonra:

```powershell
cd 03-efcore/Kutuphane
dotnet build
```

Hata yoksa devam.

## Adım 3: Migration ile tabloları oluştur

```powershell
dotnet ef migrations add IlkKurulum
```

Bir `Migrations` klasörü oluştu. İçindeki `..._IlkKurulum.cs` dosyasını aç: `CreateTable("Yazarlar", ...)` görmelisin. **Bu senin yerine yazılmış SQL planıdır.**

```powershell
dotnet ef database update
```

Artık tablolar Postgres'te var. Kontrol et:

```powershell
docker compose exec postgres psql -U atolye -d atolye -c "\dt"
```

## Adım 4: CREATE

`Program.cs`'te:

```csharp
var yazar = new Yazar { Ad = "Sabahattin Ali" };
yazar.Kitaplar.Add(new Kitap { Baslik = "Kürk Mantolu Madonna", SayfaSayisi = 160, YayinYili = 1943 });
// ikinci kitabı sen ekle
db.Yazarlar.Add(yazar);
await db.SaveChangesAsync();
```

`dotnet run` ile çalıştır. İki kez çalıştırırsan ne olur? (Kayıtlar çiftlenir, normal.)

## Adım 5: READ

```csharp
var kitaplar = await db.Kitaplar.Include(k => k.Yazar).ToListAsync();
foreach (var k in kitaplar)
    Console.WriteLine($"{k.Baslik} - {k.Yazar.Ad}");
```

🔨 **Boz:** `Include`'u sil, çalıştır. Ne oldu? (Cevap: `k.Yazar` null gelir, hata alırsın. EF ilişkili veriyi sen istemedikçe getirmez.)

## Adım 6: UPDATE ve DELETE

- Bir kitabı `FirstOrDefaultAsync(k => k.Baslik == "...")` ile bul, `SayfaSayisi`'nı değiştir, `SaveChangesAsync`.
- Başka birini bul, `db.Kitaplar.Remove(kitap)`, `SaveChangesAsync`.

Dikkat: Update için özel bir komut yok. Nesneyi değiştirmen yeterli; EF farkı kendisi bulur (**change tracking**).

## Adım 7: LINQ alıştırması

Önce 3-4 yazar ve 6-8 kitap ekle. Sonra şu soruları LINQ ile cevapla:

1. 200 sayfadan uzun kitaplar, sayfa sayısına göre büyükten küçüğe.
2. 1950'den önce yayımlanan kitapların sadece başlıkları (`Select`).
3. Her yazarın kaç kitabı var? (`Select(y => new { y.Ad, Sayi = y.Kitaplar.Count })`)
4. En uzun kitap hangisi?

## Adım 8: Şemayı değiştir (migration'ın asıl gücü)

`Kitap`'a `public string? Isbn { get; set; }` ekle.

```powershell
dotnet ef migrations add IsbnEklendi
dotnet ef database update
```

Yeni migration dosyasını aç: sadece `AddColumn` var. Eski veriler silinmedi!

## Boz ve düzelt 🔨

1. Postgres'i kapat (`docker compose stop postgres`) ve `dotnet run` yap. Hata mesajını oku.
2. Bağlantı cümlesinde şifreyi yanlış yaz. Ne hata verdi?
3. `SaveChangesAsync`'i sil. Kayıt eklendi mi?

## Bitirdin mi? Kendine anlat

1. Migration neden var, `database update` ne yapar?
2. `Include` ne işe yarar?
3. `ToListAsync()`'ten **önce** `Where` yazmakla **sonra** yazmak arasındaki fark ne?

Takıldıysan: `COZUM.md`
