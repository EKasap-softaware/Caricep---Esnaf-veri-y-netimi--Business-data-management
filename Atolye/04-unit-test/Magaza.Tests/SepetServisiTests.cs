using FluentAssertions;
using Moq;

namespace Magaza.Tests;

public class SepetServisiTests
{
    // ÖRNEK TEST: Nasıl yazıldığını gör, diğerlerini buna benzeterek yaz.
    [Fact]
    public void AraToplam_IkiUrun_FiyatCarpiAdetToplanir()
    {
        // Arrange (hazırla)
        var indirim = new Mock<IIndirimServisi>();
        var sepet = new SepetServisi(indirim.Object);
        sepet.Ekle(new Urun("Kalem", 10m, 3));   // 30
        sepet.Ekle(new Urun("Defter", 25m, 2));  // 50

        // Act (çalıştır)
        var sonuc = sepet.AraToplam();

        // Assert (doğrula)
        sonuc.Should().Be(80m);
    }

    // GÖREV (Adım 2): Adet 0 olan ürün eklenince ArgumentException fırlatılmalı.
    //   İpucu: var islem = () => sepet.Ekle(...);  islem.Should().Throw<ArgumentException>();

    // GÖREV (Adım 3): Kargo için [Theory] yaz.
    //   499.99 -> 49.90 , 500 -> 0 , 1000 -> 0
    //   İpucu: [Theory] [InlineData(499.99, 49.90)] ... public void Kargo_...(double araToplam, double beklenen)
    //   (InlineData decimal kabul etmez; double alıp (decimal) ile çevir)

    // GÖREV (Adım 4): Kupon kodu verilince indirim uygulanmalı.
    //   indirim.Setup(x => x.IndirimOraniGetir("YUZDE10")).Returns(10);
    //   100 TL'lik sepet -> 90 TL

    // GÖREV (Adım 5): Kupon kodu VERİLMEZSE indirim servisi HİÇ çağrılmamalı.
    //   İpucu: indirim.Verify(x => x.IndirimOraniGetir(It.IsAny<string>()), Times.Never);

    // GÖREV (Adım 6): Hata avı! İndirim oranı 150 gelirse toplam ne olur? Ne olmalı?
}
