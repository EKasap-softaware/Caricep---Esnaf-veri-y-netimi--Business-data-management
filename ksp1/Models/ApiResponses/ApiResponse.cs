namespace ksp1.Models.ApiResponses
{
    public class ApiResponse<T>
    {
        public bool Success { get; set; }
        public string Message { get; set; } = "";
        public T? Data { get; set; }
        public int? StatusCode { get; set; }
    }

    public class LoginResponse
    {
        public int UserId { get; set; }
        public string Username { get; set; } = "";
        public string Email { get; set; } = "";
        public string FullName { get; set; } = "";
        public string? Phone { get; set; }
        public string? ProfileImage { get; set; }
        public string? BusinessType { get; set; }
        public string Role { get; set; } = "User";
        public DateTime CreatedAt { get; set; }
    }

    public class UserProfileResponse
    {
        public int Id { get; set; }
        public string Username { get; set; } = "";
        public string Email { get; set; } = "";
        public string FullName { get; set; } = "";
        public string? Phone { get; set; }
        public string? BusinessType { get; set; }
        public string Role { get; set; } = "User";
        public DateTime? LastLogin { get; set; }
        public bool IsActive { get; set; }
    }

    public class LedgerResponse
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public string Name { get; set; } = "";
        public string? Description { get; set; }
        public string? Color { get; set; }
        public DateTime CreatedAt { get; set; }
        public bool IsActive { get; set; }
        public int ContactCount { get; set; }
        public decimal TotalDebt { get; set; }
        public decimal TotalCredit { get; set; }
        public decimal NetBalance { get; set; }
    }

    public class ContactResponse
    {
        public int Id { get; set; }
        public int LedgerId { get; set; }
        public string Name { get; set; } = "";
        public string? Phone { get; set; }
        public string? Email { get; set; }
        public string? Address { get; set; }
        public decimal TotalDebt { get; set; }
        public decimal TotalCredit { get; set; }
        public decimal Balance { get; set; }
        public string BalanceStatus { get; set; } = "";
        public DateTime CreatedAt { get; set; }
        public DateTime? LastTransaction { get; set; }
    }

    public class TransactionResponse
    {
        public int Id { get; set; }
        public int LedgerId { get; set; }
        public int ContactId { get; set; }
        public string ContactName { get; set; } = "";
        public string Type { get; set; } = "";
        public string? Description { get; set; }
        public decimal Amount { get; set; }
        public DateTime TransactionDate { get; set; }
        public DateTime CreatedAt { get; set; }
        public string? ReferenceNumber { get; set; }
        public bool IsPaid { get; set; }
    }

    public class DashboardSummary
    {
        public int LedgerCount { get; set; }
        public int ContactCount { get; set; }
        public int TransactionCount { get; set; }
        public decimal TotalDebt { get; set; }
        public decimal TotalCredit { get; set; }
        public decimal NetBalance { get; set; }
        public List<LedgerResponse> Ledgers { get; set; } = new();
        public List<TransactionResponse> RecentTransactions { get; set; } = new();
    }
}
