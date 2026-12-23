namespace ksp1.Services.Trades
{
    public sealed class PastaneTradeProfile : ITradeProfile
    {
        public string Code => "pastane";
        public string Name => "Pastane";
        public string Tagline => "Tepsi kârı ve bayat";
        public string Accent => "#a16207";
        public string Soft => "#fefce8";
        public string Icon => "fa-cake-candles";
        public string Pitch => "Tepsinin satışından içindeki un, maya, yağ ve şekeri düşer. Akşama kalan bayat payı ayrıca çıkar.";
        public string Formula => "Tepsi kârı = satış fiyatı − tepsi maliyeti. Günlük net = çıkan tepsi × (1 − bayat) × tepsi kârı.";
        public string Promise => "Ekmek veresiyesi ve uncu borcu aynı defterde.";
        public string Morning => "Sabah mahalleyi yaz. Akşam bayatı düş. Uncuya ne kaldığını gör.";
        public string PeopleLabel => "Mahalle";
        public string FirmLabel => "Sipariş";
        public string SupplierLabel => "Uncu";
        public string ExampleAmount => "4.180 TL";
        public string ExampleCaption => "Bayat düşülmüş günlük net";
        public string ExampleDetail => "Örnek: 40 tepsi, tanesi 280 TL, maliyeti 150 TL, bayat %8.";
        public IReadOnlyList<string> Focus { get; } = new[] { "Tepsi kârı", "Bayat", "Başabaş" };
        public IReadOnlyList<string> Groups { get; } = new[] { "Mahalle", "Sipariş", "Uncu" };
        public IReadOnlyList<string> Jobs { get; } = new[] { "Mahalle ekmek veresiyesi", "Kafe ve lokanta siparişi", "Uncuya borç" };
        public IReadOnlyList<TradeQuestion> Questions { get; } = new[]
        {
            new TradeQuestion { Key = "gunlukTepsi", Label = "Günde kaç tepsi çıkıyor?", Unit = "tepsi", Placeholder = "40", Hint = "Sabah tezgahtan çıkan tepsi adedi." },
            new TradeQuestion { Key = "tepsiSatis", Label = "Tepsi satış fiyatı", Unit = "TL", Placeholder = "280", Hint = "Müşteriye giden tepsinin fiyatı." },
            new TradeQuestion { Key = "tepsiMaliyet", Label = "Tepsinin malzeme maliyeti", Unit = "TL", Placeholder = "150", Hint = "O tepsideki un, maya, yağ, şeker ve süt." },
            new TradeQuestion { Key = "bayatOrani", Label = "Akşama kalan bayat payı", Unit = "%", Placeholder = "8", Hint = "Satılamayıp dönen tepsi oranı." }
        };
        public IReadOnlyList<TradeStockItem> StockItems { get; } = new[]
        {
            new TradeStockItem { Name = "Tepsi", Unit = "Tepsi" },
            new TradeStockItem { Name = "Ekmek", Unit = "Adet" },
            new TradeStockItem { Name = "Poğaça", Unit = "Adet" },
            new TradeStockItem { Name = "Un", Unit = "Kg" },
            new TradeStockItem { Name = "Maya", Unit = "Kg" },
            new TradeStockItem { Name = "Yağ", Unit = "Kg" }
        };

        public TradeInsight Calculate(TradeLedger ledger, IReadOnlyDictionary<string, decimal> answers)
        {
            var tepsi = TradeMath.Answer(answers, "gunlukTepsi");
            var satis = TradeMath.Answer(answers, "tepsiSatis");
            if (satis == 0)
            {
                satis = TradeMath.Answer(answers, "tepsiFiyati");
            }

            var maliyet = TradeMath.Answer(answers, "tepsiMaliyet");
            if (maliyet == 0)
            {
                maliyet = TradeMath.SafeDivide(TradeMath.Answer(answers, "unAylik"), tepsi * 30m);
            }

            var bayat = TradeMath.Ratio(answers, "bayatOrani");
            var tepsiKari = satis - maliyet;
            var gunlukNet = tepsi * (1m - bayat) * tepsiKari;
            var basabas = TradeMath.SafeDivide(ledger.AylikGider, tepsiKari);
            var hedef = gunlukNet * 30m;
            var tutturma = TradeMath.SafeDivide(ledger.AylikSatis, hedef) * 100m;

            return Pack(new[]
            {
                new TradeMetric { Label = "Tepsi başı kâr", Value = TradeMath.Money(tepsiKari), Hint = "Satış fiyatından malzeme maliyeti düşülür. İşçilik ve kira burada yoktur." },
                new TradeMetric { Label = "Bayat düşülmüş günlük net", Value = TradeMath.Money(gunlukNet), Hint = "Çıkan tepsiden akşama kalan pay çıkar, kalan tepsi kârla çarpılır." },
                new TradeMetric { Label = "Ayı çıkaran tepsi", Value = TradeMath.Number(basabas, "tepsi"), Hint = "Bu ayki gideri kapatmak için satılması gereken tepsi. Günde değil, ayda." },
                new TradeMetric { Label = "Hedefe göre bu ay", Value = TradeMath.Percent(tutturma), Hint = "Kasaya giren satış, bayat düşülmüş aylık hedefin neresinde." }
            });
        }

        private TradeInsight Pack(IReadOnlyList<TradeMetric> metrics) => new()
        {
            TradeName = Name,
            Headline = "Pastanede hesap tepsi tepsi yürür.",
            Formula = Formula,
            Morning = Morning,
            PeopleLabel = PeopleLabel,
            FirmLabel = FirmLabel,
            SupplierLabel = SupplierLabel,
            Metrics = metrics
        };
    }
}
