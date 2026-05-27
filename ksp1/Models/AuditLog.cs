using System;
using System.ComponentModel.DataAnnotations;

namespace ksp1.Models
{
    public class AuditLog
    {
        [Key]
        public int Id { get; set; }

        public int OwnerAdminId { get; set; }

        [Required]
        [MaxLength(80)]
        public string EntityName { get; set; } = string.Empty;

        [Required]
        [MaxLength(20)]
        public string ActionType { get; set; } = string.Empty;

        public int? EntityId { get; set; }

        [Required]
        [MaxLength(500)]
        public string Description { get; set; } = string.Empty;

        [MaxLength(80)]
        public string? UserName { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}
