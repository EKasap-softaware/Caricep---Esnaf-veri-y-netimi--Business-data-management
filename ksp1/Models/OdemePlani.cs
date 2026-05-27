using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ksp1.Models
{
    public class OdemePlani
    {
        [Key]
        public int Id { get; set; }

        public int CariId { get; set; }
        [ForeignKey("CariId")]
        public Cari? Cari { get; set; }

        public int OwnerAdminId { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal Tutar { get; set; }

        public DateTime VadeTarihi { get; set; }

        public string? Aciklama { get; set; }

        public bool Odendi { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}
