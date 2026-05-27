using System;
using System.ComponentModel.DataAnnotations;

namespace ksp1.Models
{
    public class HazirUrun
    {
        [Key]
        public int Id { get; set; }

        public int OwnerAdminId { get; set; }

        [Required]
        [MaxLength(120)]
        public string Ad { get; set; } = string.Empty;

        [MaxLength(30)]
        public string? VarsayilanBirim { get; set; }

        public DateTime KayitTarihi { get; set; } = DateTime.Now;
    }
}
