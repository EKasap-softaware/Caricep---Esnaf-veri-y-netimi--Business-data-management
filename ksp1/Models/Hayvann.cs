using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ksp1.Models
{
    public class Hayvann
    {
        [Key] public int Id { get; set; }

        public int? CariId { get; set; }
        [ForeignKey("CariId")] public Cari? Cari { get; set; }

        public string? IsimSoyisim { get; set; }

        [Required] public string Cins { get; set; } = string.Empty;
        public string? Koy { get; set; }
        public string KullanimAmaci { get; set; } = "Ticaret";

        [Column(TypeName = "decimal(18,2)")] public decimal Kilo { get; set; }
        [Column(TypeName = "decimal(18,2)")] public decimal AlisFiyati { get; set; }
        [Column(TypeName = "decimal(18,2)")] public decimal SatisFiyati { get; set; }

        public DateTime Tarih { get; set; } = DateTime.Now;
        public string? Notlar { get; set; }
        public DateTime KayitTarihi { get; set; } = DateTime.Now;
    }
}