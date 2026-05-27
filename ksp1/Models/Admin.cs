using System.ComponentModel.DataAnnotations;

namespace ksp1.Models
{
    public class Admin
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "Kullanıcı adı zorunlu")]
        [StringLength(50)]
        public string KullaniciAdi { get; set; } = string.Empty;

        [Required(ErrorMessage = "Şifre zorunlu")]
        [StringLength(200)]
        public string Sifre { get; set; } = string.Empty;

        public string Rol { get; set; } = "Admin";
    }
}
