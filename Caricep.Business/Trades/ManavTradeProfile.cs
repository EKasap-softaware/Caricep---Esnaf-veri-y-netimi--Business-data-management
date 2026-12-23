namespace ksp1.Services.Trades
{
    public sealed class ManavTradeProfile : ITradeProfile
    {
        public string Code => "manav";
        public string Name => "Manav";
        public string Tagline => "Sabah kilosu ve çürüme";
        public string Accent => "#16a34a";
        public string Soft => "#f0fdf4";
        public string Icon => "fa-apple-whole";
        public string Pitch => "Halden alınan kilonun bir kısmı akşama çürür. Satan kilonun maliyeti, çöpe giden payı da taşır.";
        public string Formula => "Gerçek kg maliyeti = hal fiyatı ÷ (1 − çürüme). Günlük net = satılan kg × (tezgah fiyatı − gerçek maliyet).";
        public string Promise => "Sabah hal, akşam çürüme, hale borcun.";
        public string Morning => "Kasayı yaz. Akşam döküleni düş. Hale ne kaldığını gör.";
        public string PeopleLabel => "Mahalle";
        public string FirmLabel => "Pazarcı";
        public string SupplierLabel => "Hal";
        public string ExampleAmount => "6 TL";
        public string ExampleCaption => "Çürüme sonrası kg kârı";
        public string ExampleDetail => "Örnek: sabah 180 kg, hal 18 TL, çürüme %12, tezgah 28 TL.";
        public IReadOnlyList<string> Focus { get; } = new[] { "Sabah kilosu", "Çürüme", "Gerçek kg" };
        public IReadOnlyList<string> Groups { get; } = new[] { "Mahalle", "Pazarcı", "Hal" };
        public IReadOnlyList<string> Jobs { get; } = new[] { "Akşam veresiyesi", "Komşu tezgah", "Hale borcu" };
        public IReadOnlyList<TradeQuestion> Questions { get; } = new[]
        {
            new TradeQuestion { Key = "gunlukKg", Label = "Sabah hale giren kilo", Unit = "kg", Placeholder = "180", Hint = "O gün tezgaha inen yaş meyve ve sebze." },
            new TradeQuestion { Key = "halKgFiyat", Label = "Hal alış kilosu", Unit = "TL/kg", Placeholder = "18", Hint = "Sabah kasasının ortalama kilosu." },
            new TradeQuestion { Key = "curumeOrani", Label = "Akşama çürüyen pay", Unit = "%", Placeholder = "12", Hint = "Satılamayıp dökülen kilo oranı." },
            new TradeQuestion { Key = "tezgahKgFiyat", Label = "Tezgah satış kilosu", Unit = "TL/kg", Placeholder = "28", Hint = "Müşteriye verdiğin ortalama kilo." }
        };
        public IReadOnlyList<TradeStockItem> StockItems { get; } = new[]
        {
            new TradeStockItem { Name = "Sebze", Unit = "Kg" },
            new TradeStockItem { Name = "Meyve", Unit = "Kg" },
            new TradeStockItem { Name = "Hal kasası", Unit = "Kasa" },
            new TradeStockItem { Name = "Demet", Unit = "Adet" }
        };

        public TradeInsight Calculate(TradeLedger ledger, IReadOnlyDictionary<string, decimal> answers)
        {
            var sabah = TradeMath.Answer(answers, "gunlukKg");
            var hal = TradeMath.Answer(answers, "halKgFiyat");
            var curume = TradeMath.Ratio(answers, "curumeOrani");
            var tezgah = TradeMath.Answer(answers, "tezgahKgFiyat");
            var satilan = sabah * (1m - curume);
            var gercekMaliyet = TradeMath.SafeDivide(hal, 1m - curume);
            var kgKar = tezgah - gercekMaliyet;
            var gunlukNet = satilan * kgKar;
            var ayCurume = ledger.AylikAlis * curume;

            return new TradeInsight
            {
                TradeName = Name,
                Headline = "Manavda çöpe giden kilo, satılan kilonun maliyetini yükseltir.",
                Formula = Formula,
                Morning = Morning,
                PeopleLabel = PeopleLabel,
                FirmLabel = FirmLabel,
                SupplierLabel = SupplierLabel,
                Metrics = new[]
                {
                    new TradeMetric { Label = "Gerçek kg maliyeti", Value = TradeMath.Money(gercekMaliyet), Hint = "Hal fiyatı, çürümeden sonra elde kalan kiloya yayılır." },
                    new TradeMetric { Label = "Kg başı kâr", Value = TradeMath.Money(kgKar), Hint = "Tezgah kilosundan gerçek maliyet düşülür." },
                    new TradeMetric { Label = "Günlük net", Value = TradeMath.Money(gunlukNet), Hint = "Sabah alınan kilodan çürüme çıkar, kalan kilo kârla çarpılır." },
                    new TradeMetric { Label = "Bu ayki çürüme", Value = TradeMath.Money(ayCurume), Hint = "Bu ay deftere giren hal alışının çürüme payı." }
                }
            };
        }
    }
}
