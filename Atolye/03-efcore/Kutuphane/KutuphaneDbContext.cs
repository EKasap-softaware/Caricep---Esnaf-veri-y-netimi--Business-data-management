using Kutuphane.Models;
using Microsoft.EntityFrameworkCore;

namespace Kutuphane;

// DbContext = veritabanının C#'taki temsilcisi ("depocu").
public class KutuphaneDbContext : DbContext
{
    // GÖREV (Adım 2a): İki tablo tanımla.
    // İpucu: public DbSet<Yazar> Yazarlar => Set<Yazar>();
    // TODO: Yazarlar
    // TODO: Kitaplar

    // GÖREV (Adım 2b): Hangi veritabanına bağlanacağını söyle.
    // İpucu: OnConfiguring metodunu override et ve options.UseNpgsql("...") çağır.
    // Bağlantı cümlesi (atölyenin docker-compose'undaki postgres):
    //   "Host=localhost;Port=15432;Database=atolye;Username=atolye;Password=atolye123"
    // TODO

    // GÖREV (Adım 2c, isteğe bağlı): Kurallar koy.
    // İpucu: OnModelCreating içinde mb.Entity<Kitap>().Property(k => k.Baslik).HasMaxLength(200);
}
