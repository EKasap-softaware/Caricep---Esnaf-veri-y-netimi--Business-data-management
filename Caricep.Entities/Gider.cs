using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ksp1.Models
{
    public class Gider
    {
        [Key] public int Id { get; set; }
        public int OwnerAdminId { get; set; }
        [Required] public string Tur { get; set; } = string.Empty;
        [Required] public string Aciklama { get; set; } = string.Empty;
        [Column(TypeName = "decimal(18,2)")] public decimal Tutar { get; set; }
        public DateTime Tarih { get; set; } = DateTime.Now;
    }
}
