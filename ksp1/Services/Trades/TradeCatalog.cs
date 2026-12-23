namespace ksp1.Services.Trades
{
    /// <summary>
    /// Site artık tek marka: Caricep. Esnaf bölümleri (pastane, kasap, market, manav, lokanta)
    /// kaldırıldı; herkes genel cari defteri kullanır. Eski bölüm kodlarıyla kayıtlı hesaplar ve
    /// eski linkler (/kayit?esnaf=kasap gibi) otomatik olarak Caricep profiline düşer.
    /// </summary>
    public sealed class TradeCatalog : ITradeCatalog
    {
        private static readonly ITradeProfile Caricep = new GenelTradeProfile();

        // Eski bölümlerin grup adları: o bölümle açılmış hesapların carileri bu adlarla kayıtlı.
        private static readonly IReadOnlyDictionary<string, string[]> LegacyGroups =
            new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
            {
                ["pastane"] = new PastaneTradeProfile().Groups.ToArray(),
                ["kasap"] = new KasapTradeProfile().Groups.ToArray(),
                ["market"] = new MarketTradeProfile().Groups.ToArray(),
                ["manav"] = new ManavTradeProfile().Groups.ToArray(),
                ["lokanta"] = new LokantaTradeProfile().Groups.ToArray()
            };

        private readonly IReadOnlyList<ITradeProfile> _all = new[] { Caricep };

        public IReadOnlyList<ITradeProfile> All => _all;

        /// <summary>Her kod (boş, eski veya bilinmeyen) Caricep profilini döndürür.</summary>
        public ITradeProfile? Find(string? code)
        {
            return Caricep;
        }

        /// <summary>Hesabın kayıtlı bölüm koduna göre, eski grup adlarını koruyan profil.</summary>
        public static ITradeProfile ForAccount(string? tradeCode)
        {
            return !string.IsNullOrWhiteSpace(tradeCode) && LegacyGroups.TryGetValue(tradeCode, out var groups)
                ? new GenelTradeProfile(groups)
                : Caricep;
        }
    }
}
