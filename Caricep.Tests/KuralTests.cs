using ksp1.Models;
using ksp1.Security;
using ksp1.Services;

namespace Caricep.Tests;

public class KuralTests
{
    [Theory]
    [InlineData("Satis", 100, 0)]
    [InlineData("BorcEkle", 100, 0)]
    [InlineData("Odeme", 100, 0)]
    [InlineData("Tahsilat", 0, 100)]
    [InlineData("Alis", 0, 100)]
    [InlineData("OdemePlani", 0, 0)]
    public void Bakiye_dogru_tarafa_yazilir_ve_geri_alinir(string tur, decimal borc, decimal alacak)
    {
        var cari = new Cari();
        var islem = new CariIslem { IslemTuru = tur, Tutar = 100 };
        MobileApiSupport.ApplyBalance(cari, islem);
        Assert.Equal((borc, alacak), (cari.Borc, cari.Alacak));
        MobileApiSupport.ReverseBalance(cari, islem);
        Assert.Equal((0m, 0m), (cari.Borc, cari.Alacak));
    }

    [Theory]
    [InlineData("0532 111 22 33", "905321112233")]
    [InlineData("+90 532 111 22 33", "905321112233")]
    [InlineData("0212 111 22 33", null)]
    [InlineData(null, null)]
    public void WhatsApp_numarasi(string? girilen, string? beklenen) => Assert.Equal(beklenen, ReminderService.WhatsAppPhone(girilen));

    [Fact]
    public void Sifre_dogrulama()
    {
        var hash = PasswordHasher.HashPassword("Deneme12345");
        Assert.Equal(PasswordCheckResult.Success, PasswordHasher.VerifyPassword("Deneme12345", hash));
        Assert.Equal(PasswordCheckResult.Failed, PasswordHasher.VerifyPassword("yanlis", hash));
    }
}
