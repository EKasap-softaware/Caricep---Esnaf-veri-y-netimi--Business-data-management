using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ksp1.Models
{
    public class CariIslem
    {
        [Key] public int Id { get; set; }

        public int CariId { get; set; }
        [ForeignKey("CariId")] public Cari? Cari { get; set; }

        public int OwnerAdminId { get; set; }

        // Türler: "Satis" (Et Satışı), "BorcEkle" (Manuel Borç), "Tahsilat" (Para Alma), "Alis" (Stok), "Odeme" (Para Verme)
        [Required] public string IslemTuru { get; set; } = string.Empty;

        public string? UrunCinsi { get; set; } // "Dana Kıyma" veya "Eski Bakiye"
        public string? Birim { get; set; }

        [Column(TypeName = "decimal(18,2)")] public decimal Miktar { get; set; } = 0; // Kilo (Manuelde 0 olabilir)
        [Column(TypeName = "decimal(18,2)")] public decimal BirimFiyat { get; set; } = 0; // (Manuelde 0 olabilir)

        [Column(TypeName = "decimal(18,2)")] public decimal Tutar { get; set; } = 0; // Ana Para

        public string? Aciklama { get; set; }
        public DateTime? VadeTarihi { get; set; }
        public DateTime Tarih { get; set; } = DateTime.Now;
    }
}
