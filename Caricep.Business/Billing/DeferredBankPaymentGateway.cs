using ksp1.Models;

namespace ksp1.Services.Billing
{
    public sealed class DeferredBankPaymentGateway : IPaymentGateway
    {
        private readonly Context _context;

        public DeferredBankPaymentGateway(Context context, IPlanCatalog catalog)
        {
            _context = context;
            Plans = catalog.All
                .Select(x => new PaymentPlan
                {
                    Code = x.Code,
                    Name = x.Name,
                    PriceLabel = x.PriceLabel,
                    Amount = x.Amount,
                    Period = x.Period,
                    Summary = x.Summary,
                    Points = x.Points,
                    Highlighted = x.Highlighted
                })
                .ToList();
        }

        public bool IsLive => false;

        public string ProviderName => "Banka anlaşması sonrası";

        public IReadOnlyList<PaymentPlan> Plans { get; }

        public async Task<PaymentIntentResult> CreateIntentAsync(int userId, string planCode, string? note, CancellationToken cancellationToken = default)
        {
            var plan = Plans.FirstOrDefault(x => string.Equals(x.Code, planCode, StringComparison.OrdinalIgnoreCase));
            if (plan == null)
            {
                return new PaymentIntentResult { Saved = false, Message = "Seçilen paket bulunamadı." };
            }

            var status = plan.Amount <= 0 ? SubscriptionStatuses.DenemeKaydi : SubscriptionStatuses.BankaAnlasmasiBekleniyor;
            _context.AbonelikTalepleri.Add(new AbonelikTalebi
            {
                UserId = userId,
                PlanCode = plan.Code,
                PlanName = plan.Name,
                Amount = plan.Amount,
                Status = status,
                Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim(),
                CreatedAt = DateTime.Now
            });
            await _context.SaveChangesAsync(cancellationToken);

            var message = plan.Amount <= 0
                ? "Ücretsiz paket kaydın alındı. Bu paket için tahsilat yok."
                : $"{plan.Name} talebin alındı. Kart çekilmedi; yönetici onaylayınca paket açılır, ödeme banka anlaşması sonrası başlar.";

            return new PaymentIntentResult
            {
                Saved = true,
                Status = status,
                Message = message
            };
        }
    }
}
