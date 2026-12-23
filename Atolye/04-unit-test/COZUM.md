# Lab 04 Çözüm

> Önce kendin dene. 15 dakika takılmadan buraya bakma.

## SepetServisiTests.cs (tüm testler)
```csharp
using FluentAssertions;
using Moq;

namespace Magaza.Tests;

public class SepetServisiTests
{
    [Fact]
    public void AraToplam_IkiUrun_FiyatCarpiAdetToplanir()
    {
        var indirim = new Mock<IIndirimServisi>();
        var sepet = new SepetServisi(indirim.Object);
        sepet.Ekle(new Urun("Kalem", 10m, 3));
        sepet.Ekle(new Urun("Defter", 25m, 2));

        var sonuc = sepet.AraToplam();

        sonuc.Should().Be(80m);
    }

    // Adım 2
    [Fact]
    public void Ekle_AdetSifir_HataFirlatir()
    {
        var sepet = new SepetServisi(new Mock<IIndirimServisi>().Object);

        var islem = () => sepet.Ekle(new Urun("Kalem", 10m, 0));

        islem.Should().Throw<ArgumentException>();
        sepet.Urunler.Should().BeEmpty();
    }

    // Adım 3
    [Theory]
    [InlineData(499.99, 49.90)]
    [InlineData(500, 0)]
    [InlineData(1000, 0)]
    public void Kargo_SinirDegerleri_DogruUcret(double araToplam, double beklenen)
    {
        var sepet = new SepetServisi(new Mock<IIndirimServisi>().Object);
        sepet.Ekle(new Urun("Ürün", (decimal)araToplam, 1));

        sepet.Kargo().Should().Be((decimal)beklenen);
    }

    // Adım 4
    [Fact]
    public void Toplam_YuzdeOnKupon_IndirimUygulanir()
    {
        var indirim = new Mock<IIndirimServisi>();
        indirim.Setup(x => x.IndirimOraniGetir("YUZDE10")).Returns(10);
        var sepet = new SepetServisi(indirim.Object);
        sepet.Ekle(new Urun("Kitap", 100m, 1));

        var sonuc = sepet.Toplam("YUZDE10");

        sonuc.Should().Be(90m);
    }

    // Adım 5
    [Fact]
    public void Toplam_KuponYok_IndirimServisiCagrilmaz()
    {
        var indirim = new Mock<IIndirimServisi>();
        var sepet = new SepetServisi(indirim.Object);
        sepet.Ekle(new Urun("Kitap", 100m, 1));

        var sonuc = sepet.Toplam();

        sonuc.Should().Be(100m);
        indirim.Verify(x => x.IndirimOraniGetir(It.IsAny<string>()), Times.Never);
    }

    // Adım 6: hata avı
    [Fact]
    public void Toplam_IndirimYuzdeYuzuGecerse_SifirOlur()
    {
        var indirim = new Mock<IIndirimServisi>();
        indirim.Setup(x => x.IndirimOraniGetir("HATALI")).Returns(150);
        var sepet = new SepetServisi(indirim.Object);
        sepet.Ekle(new Urun("Kitap", 100m, 1));

        var sonuc = sepet.Toplam("HATALI");

        sonuc.Should().Be(0m);   // düzeltmeden önce -50 gelir
    }
}
```

## Adım 6: Hata ve düzeltme

Kupon servisi 150 dönerse: `100 - 100 * 150 / 100 = -50`. Müşteriye para ödüyoruz! Düzeltilmeden önce test şunu söyler:

```
Expected sonuc to be 0M, but found -50M (difference of -50).
```

`SepetServisi.Toplam` içinde düzeltme:

```csharp
var oran = indirimServisi.IndirimOraniGetir(kuponKodu);
oran = Math.Clamp(oran, 0, 100);   // oran 0-100 dışına çıkamaz
return araToplam - araToplam * oran / 100;
```

## Kendine anlat cevapları

1. Arrange (hazırla), Act (çalıştır), Assert (doğrula). Her test bu üç bölümle okunur.
2. Gerçek bağımlılık (veritabanı, API, ödeme sistemi) yavaştır, para tutar, internet ister ve her seferinde farklı sonuç verebilir. Mock ile sadece **kendi kodumuzu** test ederiz, milisaniyede ve her seferinde aynı sonuçla.
3. Önce kırmızı test, hatanın gerçekten var olduğunu kanıtlar. Düzeltince yeşile dönmesi, düzeltmenin işe yaradığını kanıtlar. Test kalıcı kaldığı için o hata bir daha geri gelemez.
