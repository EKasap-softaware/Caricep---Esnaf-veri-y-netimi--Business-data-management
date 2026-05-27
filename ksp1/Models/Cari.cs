using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ksp1.Models
{
    public class Cari
    {
        [Key] public int Id { get; set; }

        [Required] public string Tip { get; set; } = string.Empty; // "Lokanta", "Dukkan", "Tedarikci"

        [Required] public string Ad { get; set; } = string.Empty;

        public string? Telefon { get; set; }
        public string? Adres { get; set; }

        public int OwnerAdminId { get; set; }

        // Bakiye Takibi
        [Column(TypeName = "decimal(18,2)")] public decimal Borc { get; set; } = 0;   // Bize Borçlandıkları
        [Column(TypeName = "decimal(18,2)")] public decimal Alacak { get; set; } = 0; // Bizim Aldığımız Para

        public DateTime KayitTarihi { get; set; } = DateTime.Now;

        public List<CariIslem>? Islemler { get; set; }

        [NotMapped] public decimal Bakiye => Borc - Alacak;
    }
}
