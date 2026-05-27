using System;

namespace ksp1.Models
{
    public class AdminMessage
    {
        public string Id { get; set; } = Guid.NewGuid().ToString("N");
        public int SenderUserId { get; set; }
        public string SenderUserName { get; set; } = string.Empty;
        public string Subject { get; set; } = string.Empty;
        public string Body { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public bool IsRead { get; set; }
        public DateTime? ReadAt { get; set; }
        public bool IsFromAdmin { get; set; }
        public int? RecipientUserId { get; set; }
        public string? RecipientUserName { get; set; }
        public bool IsBroadcast { get; set; }
    }
}
