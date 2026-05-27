using System.ComponentModel.DataAnnotations;

namespace ksp1.Models
{
    public class CariKategori
    {
        [Key] public int Id { get; set; }

        [Required] public string Ad { get; set; } = string.Empty;

        public int OwnerAdminId { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}
