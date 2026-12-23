namespace ksp1.Services.Billing
{
    public sealed class PaymentPlan
    {
        public required string Code { get; init; }
        public required string Name { get; init; }
        public required string PriceLabel { get; init; }
        public required decimal Amount { get; init; }
        public required string Period { get; init; }
        public required string Summary { get; init; }
        public required IReadOnlyList<string> Points { get; init; }
        public bool Highlighted { get; init; }
    }

    public sealed class PaymentIntentResult
    {
        public bool Saved { get; init; }
        public string Message { get; init; } = "";
        public string Status { get; init; } = "";
    }

    public interface IPaymentGateway
    {
        bool IsLive { get; }
        string ProviderName { get; }
        IReadOnlyList<PaymentPlan> Plans { get; }
        Task<PaymentIntentResult> CreateIntentAsync(int userId, string planCode, string? note, CancellationToken cancellationToken = default);
    }
}
