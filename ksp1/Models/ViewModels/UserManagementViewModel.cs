namespace ksp1.Models.ViewModels
{
    public class UserManagementViewModel
    {
        public int Id { get; set; }
        public string Username { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? Phone { get; set; }
        public string Role { get; set; } = "User";
        public string Source { get; set; } = "Users";
        public bool CanEdit { get; set; }
    }
}
