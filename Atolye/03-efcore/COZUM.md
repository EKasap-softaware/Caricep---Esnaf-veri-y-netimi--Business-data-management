# Lab 03 Çözüm

> Önce kendin dene. 15 dakika takılmadan buraya bakma.

## Models/Kitap.cs
```csharp
namespace Kutuphane.Models;

public class Kitap
{
    public int Id { get; set; }
    public string Baslik { get; set; } = null!;
    public int SayfaSayisi { get; set; }
    public int YayinYili { get; set; }

    public int YazarId { get; set; }            // foreign key
    public Yazar Yazar { get; set; } = null!;   // navigation property
}
```

## KutuphaneDbContext.cs
```csharp
using Kutuphane.Models;
using Microsoft.EntityFrameworkCore;

namespace Kutuphane;

public class KutuphaneDbContext : DbContext
{
    public DbSet<Yazar> Yazarlar => Set<Yazar>();
    public DbSet<Kitap> Kitaplar => Set<Kitap>();

    protected override void OnConfiguring(DbContextOptionsBuilder options)
        => options.UseNpgsql("Host=localhost;Port=15432;Database=atolye;Username=atolye;Password=atolye123");

    protected override void OnModelCreating(ModelBuilder mb)
    {
        mb.Entity<Kitap>().Property(k => k.Baslik).HasMaxLength(200);
        mb.Entity<Yazar>().Property(y => y.Ad).HasMaxLength(100);
    }
}
```

## Program.cs
```csharp
using Kutuphane;
using Kutuphane.Models;
using Microsoft.EntityFrameworkCore;

using var db = new KutuphaneDbContext();

// Adım 4: CREATE
var sabahattin = new Yazar { Ad = "Sabahattin Ali" };
sabahattin.Kitaplar.Add(new Kitap { Baslik = "Kürk Mantolu Madonna", SayfaSayisi = 160, YayinYili = 1943 });
sabahattin.Kitaplar.Add(new Kitap { Baslik = "İçimizdeki Şeytan", SayfaSayisi = 256, YayinYili = 1940 });

var oguz = new Yazar { Ad = "Oğuz Atay" };
oguz.Kitaplar.Add(new Kitap { Baslik = "Tutunamayanlar", SayfaSayisi = 724, YayinYili = 1972 });

var orhan = new Yazar { Ad = "Orhan Pamuk" };
orhan.Kitaplar.Add(new Kitap { Baslik = "Benim Adım Kırmızı", SayfaSayisi = 472, YayinYili = 1998 });
orhan.Kitaplar.Add(new Kitap { Baslik = "Cevdet Bey ve Oğulları", SayfaSayisi = 600, YayinYili = 1982 });

db.Yazarlar.AddRange(sabahattin, oguz, orhan);
await db.SaveChangesAsync();
Console.WriteLine("Kayıtlar eklendi.");

// Adım 5: READ
var kitaplar = await db.Kitaplar.Include(k => k.Yazar).ToListAsync();
foreach (var k in kitaplar)
    Console.WriteLine($"{k.Baslik} - {k.Yazar.Ad} ({k.YayinYili})");

// Adım 6: UPDATE
var madonna = await db.Kitaplar.FirstOrDefaultAsync(k => k.Baslik == "Kürk Mantolu Madonna");
if (madonna is not null)
{
    madonna.SayfaSayisi = 176;          // sadece değiştir, EF farkı bulur
    await db.SaveChangesAsync();
}

// Adım 6: DELETE
var silinecek = await db.Kitaplar.FirstOrDefaultAsync(k => k.Baslik == "İçimizdeki Şeytan");
if (silinecek is not null)
{
    db.Kitaplar.Remove(silinecek);
    await db.SaveChangesAsync();
}

// Adım 7: LINQ
Console.WriteLine("\n1) 200 sayfadan uzunlar:");
var uzunlar = await db.Kitaplar
    .Where(k => k.SayfaSayisi > 200)
    .OrderByDescending(k => k.SayfaSayisi)
    .ToListAsync();
uzunlar.ForEach(k => Console.WriteLine($"   {k.Baslik}: {k.SayfaSayisi}"));

Console.WriteLine("\n2) 1950'den önce yayımlananlar:");
var eskiler = await db.Kitaplar
    .Where(k => k.YayinYili < 1950)
    .Select(k => k.Baslik)
    .ToListAsync();
eskiler.ForEach(b => Console.WriteLine($"   {b}"));

Console.WriteLine("\n3) Yazar başına kitap sayısı:");
var sayilar = await db.Yazarlar
    .Select(y => new { y.Ad, Sayi = y.Kitaplar.Count })
    .ToListAsync();
sayilar.ForEach(s => Console.WriteLine($"   {s.Ad}: {s.Sayi}"));

Console.WriteLine("\n4) En uzun kitap:");
var enUzun = await db.Kitaplar.OrderByDescending(k => k.SayfaSayisi).FirstOrDefaultAsync();
Console.WriteLine($"   {enUzun?.Baslik} ({enUzun?.SayfaSayisi} sayfa)");
```

## Boz-düzelt cevapları

1. **Postgres kapalı:** `Failed to connect to 127.0.0.1:15432`. Veritabanına ulaşılamıyor; `docker compose up -d postgres`.
2. **Yanlış şifre:** `password authentication failed for user "atolye"`.
3. **SaveChanges yok:** Kayıt eklenmez. EF değişiklikleri bellekte tutar, sen söyleyince yazar.

## Kendine anlat cevapları

1. Sınıflarını değiştirdiğinde veritabanı bunu kendiliğinden bilmez. Migration, değişikliği tarif eden bir plan dosyasıdır; `database update` bu planı veritabanında uygular. Plan dosyaları Git'e girer, böylece ekipteki herkesin veritabanı aynı olur.
2. İlişkili tabloyu (kitabın yazarı) aynı sorguda getirir. Yoksa `k.Yazar` boş kalır.
3. `ToListAsync()`'ten önce yazılan `Where` SQL'e çevrilir; veritabanı sadece istenen satırları gönderir. Sonra yazılırsa **tüm tablo** belleğe gelir, sonra C# filtreler. Büyük tablolarda çok yavaştır.
