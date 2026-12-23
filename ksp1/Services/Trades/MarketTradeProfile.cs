namespace ksp1.Services.Trades
{
    public sealed class MarketTradeProfile : ITradeProfile
    {
        public string Code => "market";
        public string Name => "Market";
        public string Tagline => "Reyon, marj ve raf kaybı";
        public string Accent => "#2563eb";
        public string Soft => "#eff6ff";
        public string Icon => "fa-basket-shopping";
        public string Pitch => "Satış ile alış arasındaki marj yetmez. Son kullanma, dökülen ve sayım eksiği raf kaybı olarak ayrıca düşülür.";
        public string Formula => "Net marj = (satış − alış − alış × raf kaybı) ÷ satış. Reyon başı ciro = satış ÷ reyon sayısı.";
        public string Promise => "Veresiye defteri ve toptancı ödemesi cebinde.";
        public string Morning => "Kimde ne kaldı, toptancıya ne zaman ödeyeceksin, rafta ne kayboldu.";
        public string PeopleLabel => "Veresiye";
        public string FirmLabel => "Bayi";
        public string SupplierLabel => "Toptancı";
        public string ExampleAmount => "%14,2";
        public string ExampleCaption => "Raf kaybı düşülmüş marj";
        public string ExampleDetail => "Örnek: 8 reyon, hedef %18, raf kaybı %2.";
        public IReadOnlyList<string> Focus { get; } = new[] { "Net marj", "Raf kaybı", "Reyon başı" };
        public IReadOnlyList<string> Groups { get; } = new[] { "Veresiye", "Bayi", "Toptancı" };
        public IReadOnlyList<string> Jobs { get; } = new[] { "Mahalle veresiye defteri", "Bayi ve firma hesabı", "Toptancı ödemesi" };
        public IReadOnlyList<TradeQuestion> Questions { get; } = new[]
        {
            new TradeQuestion { Key = "reyonSayisi", Label = "Kaç reyonun var?", Unit = "reyon", Placeholder = "8", Hint = "Bakliyat, içecek, temizlik gibi ayrı duran raflar." },
            new TradeQuestion { Key = "hedefMarj", Label = "Hedef kar marjı", Unit = "%", Placeholder = "18", Hint = "Alışın üstüne koymak istediğin pay." },
            new TradeQuestion { Key = "rafKaybi", Label = "Raf kaybı", Unit = "%", Placeholder = "2", Hint = "SKT, kırılan ve sayımda eksik çıkan mal. Alışın yüzdesi." }
        };
        public IReadOnlyList<TradeStockItem> StockItems { get; } = new[]
        {
            new TradeStockItem { Name = "Koli", Unit = "Koli" },
            new TradeStockItem { Name = "Adet", Unit = "Adet" },
            new TradeStockItem { Name = "Paket", Unit = "Paket" },
            new TradeStockItem { Name = "Şişe", Unit = "Adet" }
        };

        public TradeInsight Calculate(TradeLedger ledger, IReadOnlyDictionary<string, decimal> answers)
        {
            var reyon = TradeMath.Answer(answers, "reyonSayisi");
            var hedef = TradeMath.Answer(answers, "hedefMarj");
            var kayip = TradeMath.Ratio(answers, "rafKaybi");
            var kayipTutar = ledger.AylikAlis * kayip;
            var netMarj = TradeMath.SafeDivide(ledger.AylikSatis - ledger.AylikAlis - kayipTutar, ledger.AylikSatis) * 100m;
            var reyonCiro = TradeMath.SafeDivide(ledger.AylikSatis, reyon);
            var fark = netMarj - hedef;

            return new TradeInsight
            {
                TradeName = Name,
                Headline = "Markette kâr, rafta kalan maldan sonra belli olur.",
                Formula = Formula,
                Morning = Morning,
                PeopleLabel = PeopleLabel,
                FirmLabel = FirmLabel,
                SupplierLabel = SupplierLabel,
                Metrics = new[]
                {
                    new TradeMetric { Label = "Raf kaybı", Value = TradeMath.Money(kayipTutar), Hint = "Bu ayki alış × raf kaybı oranı." },
                    new TradeMetric { Label = "Net marj", Value = TradeMath.Percent(netMarj), Hint = "Satıştan alış ve raf kaybı düşünce kalan oran." },
                    new TradeMetric { Label = "Hedefe fark", Value = TradeMath.Percent(fark), Hint = "Net marj eksi hedef. Eksi ise hedefin altındasın." },
                    new TradeMetric { Label = "Reyon başı ciro", Value = TradeMath.Money(reyonCiro), Hint = "Bu ayki satış, reyon sayısına bölünür." }
                }
            };
        }
    }
}
