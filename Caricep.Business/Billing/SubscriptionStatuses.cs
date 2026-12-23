namespace ksp1.Services.Billing
{
    public static class SubscriptionStatuses
    {
        public const string DenemeKaydi = "DenemeKaydi";
        public const string BankaAnlasmasiBekleniyor = "BankaAnlasmasiBekleniyor";
        public const string Onaylandi = "Onaylandi";
        public const string Reddedildi = "Reddedildi";
        public const string IptalEdildi = "IptalEdildi";

        public static IReadOnlyList<string> All { get; } = new[]
        {
            DenemeKaydi,
            BankaAnlasmasiBekleniyor,
            Onaylandi,
            Reddedildi,
            IptalEdildi
        };

        public static bool IsPending(string? status)
        {
            return string.Equals(status, DenemeKaydi, StringComparison.OrdinalIgnoreCase)
                || string.Equals(status, BankaAnlasmasiBekleniyor, StringComparison.OrdinalIgnoreCase);
        }

        public static bool IsClosed(string? status)
        {
            return string.Equals(status, Reddedildi, StringComparison.OrdinalIgnoreCase)
                || string.Equals(status, IptalEdildi, StringComparison.OrdinalIgnoreCase);
        }

        public static string Label(string? status)
        {
            return status switch
            {
                DenemeKaydi => "Deneme kaydı",
                BankaAnlasmasiBekleniyor => "Banka bekleniyor",
                Onaylandi => "Onaylandı",
                Reddedildi => "Reddedildi",
                IptalEdildi => "İptal edildi",
                null or "" => "Talep yok",
                _ => status
            };
        }

        public static string Tone(string? status)
        {
            return status switch
            {
                DenemeKaydi => "info",
                BankaAnlasmasiBekleniyor => "warn",
                Onaylandi => "ok",
                Reddedildi => "bad",
                IptalEdildi => "muted",
                _ => "muted"
            };
        }
    }
}
