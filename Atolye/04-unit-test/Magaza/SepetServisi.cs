namespace Magaza;

public record Urun(string Ad, decimal Fiyat, int Adet);

// Sözleşme: indirim oranını kim verir? (veritabanı, kampanya servisi... bilmiyoruz)
// Testte bunun SAHTESİNİ (mock) vereceğiz.
public interface IIndirimServisi
{
    int IndirimOraniGetir(string kuponKodu);   // yüzde olarak: 10 = %10
}

public class SepetServisi(IIndirimServisi indirimServisi)
{
    private readonly List<Urun> _urunler = new();

    public IReadOnlyList<Urun> Urunler => _urunler;

    public void Ekle(Urun urun)
    {
        if (urun.Adet <= 0)
            throw new ArgumentException("Adet en az 1 olmalı.");
        if (urun.Fiyat < 0)
            throw new ArgumentException("Fiyat negatif olamaz.");

        _urunler.Add(urun);
    }

    public decimal AraToplam() => _urunler.Sum(u => u.Fiyat * u.Adet);

    public decimal Toplam(string? kuponKodu = null)
    {
        var araToplam = AraToplam();

        if (string.IsNullOrWhiteSpace(kuponKodu))
            return araToplam;

        var oran = indirimServisi.IndirimOraniGetir(kuponKodu);
        return araToplam - araToplam * oran / 100;
        // DİKKAT: Bu metotta gizli bir hata var. Adım 6'da onu bir testle yakalayacaksın.
    }

    // 500 TL ve üzeri sepetlerde kargo bedava, altında 49,90 TL.
    public decimal Kargo() => AraToplam() >= 500 ? 0 : 49.90m;
}
