using System.ComponentModel.DataAnnotations;

namespace ksp1.Models
{
    public class AbonelikTalebi
    {
        public int Id { get; set; }

        public int UserId { get; set; }

        [MaxLength(32)]
        public string PlanCode { get; set; } = string.Empty;

        [MaxLength(80)]
        public string PlanName { get; set; } = string.Empty;

        public decimal Amount { get; set; }

        [MaxLength(40)]
        public string Status { get; set; } = string.Empty;

        [MaxLength(400)]
        public string? Note { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}
