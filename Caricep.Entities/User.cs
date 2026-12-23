using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace ksp1.Models
{
    /// <summary>
    /// SaaS sistemi için kullanıcı modeli - Herkesin profili
    /// </summary>
    public class User
    {
        [Key]
        public int Id { get; set; }

        // *** TEMEL BİLGİLER ***
        [Required(ErrorMessage = "Kullanıcı adı zorunlu")]
        [StringLength(50)]
        public string Username { get; set; } = string.Empty;

        [Required(ErrorMessage = "Email zorunlu")]
        [EmailAddress(ErrorMessage = "Geçerli bir email girin")]
        [StringLength(100)]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Şifre zorunlu")]
        [StringLength(255)]
        public string PasswordHash { get; set; } = string.Empty;

        [Required(ErrorMessage = "Ad-Soyad zorunlu")]
        [StringLength(100)]
        public string FullName { get; set; } = string.Empty;

        // *** KULLANIŞLI ALANLAR ***
        public string? Phone { get; set; }
        public string? ProfileImage { get; set; } // Profil resmi URL'i

        // *** MUHASEBESİ ***
        public string? BusinessType { get; set; } = "Perakende"; // Perakende, Toptan, Hizmet, vs

        [StringLength(32)]
        public string? TradeCode { get; set; }

        [StringLength(120)]
        public string? BusinessName { get; set; }

        public string? TradeAnswersJson { get; set; }

        public bool EmailConfirmed { get; set; } = true;

        [StringLength(128)]
        public string? EmailVerificationTokenHash { get; set; }

        public DateTime? EmailVerificationExpiresUtc { get; set; }

        public bool LegacyPlanAccess { get; set; }

        [Required]
        [StringLength(20)]
        public string Role { get; set; } = "User"; // User, Admin

        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public DateTime? LastLogin { get; set; }
        public bool IsActive { get; set; } = true;

        // *** İLİŞKİLER ***
   // Cari/İlişkiler
    }
}
