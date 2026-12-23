using Kutuphane;
using Kutuphane.Models;
using Microsoft.EntityFrameworkCore;

using var db = new KutuphaneDbContext();

Console.WriteLine("Kütüphane uygulaması başladı.");

// GÖREV (Adım 4): CREATE. Bir yazar ve ona ait 2 kitap ekle, SaveChangesAsync çağır.

// GÖREV (Adım 5): READ. Tüm kitapları, yazar adlarıyla birlikte ekrana yaz.
//   İpucu: Include(k => k.Yazar)

// GÖREV (Adım 6): UPDATE ve DELETE. Bir kitabın sayfa sayısını değiştir; başka birini sil.

// GÖREV (Adım 7): LINQ sorguları (README'deki 4 soru).

Console.WriteLine("Bitti.");
