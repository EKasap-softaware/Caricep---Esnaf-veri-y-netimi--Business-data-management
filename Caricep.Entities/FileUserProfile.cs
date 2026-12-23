namespace ksp1.Models
{
    public class FileUserProfile
    {
        public int UserId { get; set; }
        public string AccountTable { get; set; } = string.Empty;
        public string Username { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? Phone { get; set; }
        public string? BusinessType { get; set; }
        public DateTime UpdatedAt { get; set; } = DateTime.Now;
    }
}
