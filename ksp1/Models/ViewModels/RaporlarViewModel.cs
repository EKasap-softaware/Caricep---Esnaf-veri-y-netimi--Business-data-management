namespace ksp1.Models.ViewModels
{
    public class RaporlarViewModel
    {
        public int ToplamCariSayisi { get; set; }
        public decimal ToplamBorc { get; set; }
        public decimal ToplamAlacak { get; set; }
        public decimal NetBakiye { get; set; }
        public List<DonemIslemRaporuViewModel> GunlukIslemRaporu { get; set; } = new();
        public List<DonemIslemRaporuViewModel> AylikIslemRaporu { get; set; } = new();
        public List<KategoriRaporuViewModel> Kategoriler { get; set; } = new();
    }

    public class KategoriRaporuViewModel
    {
        public string Kategori { get; set; } = string.Empty;
        public int CariSayisi { get; set; }
        public decimal ToplamBorc { get; set; }
        public decimal ToplamAlacak { get; set; }
        public decimal NetBakiye { get; set; }
        public decimal GunlukSatis { get; set; }
        public decimal GunlukAlis { get; set; }
        public decimal AylikSatis { get; set; }
        public decimal AylikAlis { get; set; }
        public List<CariRaporSatiriViewModel> Cariler { get; set; } = new();
    }

    public class DonemIslemRaporuViewModel
    {
        public string Donem { get; set; } = string.Empty;
        public decimal Satis { get; set; }
        public decimal Alis { get; set; }
        public decimal Tahsilat { get; set; }
        public decimal Odeme { get; set; }
    }

    public class CariRaporSatiriViewModel
    {
        public int Id { get; set; }
        public string Ad { get; set; } = string.Empty;
        public string? Telefon { get; set; }
        public string? Adres { get; set; }
        public decimal Borc { get; set; }
        public decimal Alacak { get; set; }
        public decimal Bakiye { get; set; }
    }

    public class HazirKalemSecenekViewModel
    {
        public string Ad { get; set; } = string.Empty;
        public string? VarsayilanBirim { get; set; }
    }
}
