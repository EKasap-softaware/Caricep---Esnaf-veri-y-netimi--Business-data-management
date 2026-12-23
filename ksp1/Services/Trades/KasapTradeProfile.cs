namespace ksp1.Services.Trades
{
    public sealed class KasapTradeProfile : ITradeProfile
    {
        public string Code => "kasap";
        public string Name => "Kasap";
        public string Tagline => "Randıman ve gerçek kilo";
        public string Accent => "#dc2626";
        public string Soft => "#fef2f2";
        public string Icon => "fa-drumstick-bite";
        public string Pitch => "Karkas kilosu tezgaha aynen çıkmaz. Randıman düşünce gerçek et maliyeti ve kilo başı kâr ayrı hesaplanır.";
        public string Formula => "Gerçek kg maliyeti = karkas alış fiyatı ÷ randıman. Kg kârı = tezgah fiyatı − gerçek kg maliyeti.";
        public string Promise => "Tezgah, lokanta ve besici tek hesapta.";
        public string Morning => "Kimi yazdın, besiciye ne borçlusun, kilo gerçekten kaça mal oldu.";
        public string PeopleLabel => "Tezgah";
        public string FirmLabel => "Lokanta";
        public string SupplierLabel => "Besici";
        public string ExampleAmount => "186 TL";
        public string ExampleCaption => "Randıman sonrası kg maliyeti";
        public string ExampleDetail => "Örnek: karkas 134 TL/kg, randıman %72, tezgah 420 TL/kg.";
        public IReadOnlyList<string> Focus { get; } = new[] { "Randıman", "Gerçek kg", "Fire kilosu" };
        public IReadOnlyList<string> Groups { get; } = new[] { "Tezgah", "Lokanta", "Besici" };
        public IReadOnlyList<string> Jobs { get; } = new[] { "Mahalle veresiyesi", "Lokantaya kesilen et", "Besici ve toptancı borcu" };
        public IReadOnlyList<TradeQuestion> Questions { get; } = new[]
        {
            new TradeQuestion { Key = "karkasKgFiyat", Label = "Karkas alış fiyatı", Unit = "TL/kg", Placeholder = "134", Hint = "Besiciden veya toptancıdan aldığın karkas kilosu." },
            new TradeQuestion { Key = "randiman", Label = "Et çıkış randımanı", Unit = "%", Placeholder = "72", Hint = "Kemik, yağ ve fire düşünce elde kalan et. Çoğu karkasta 65-78." },
            new TradeQuestion { Key = "tezgahKgFiyat", Label = "Tezgah satış kilosu", Unit = "TL/kg", Placeholder = "420", Hint = "Ortalama kıyma, kuşbaşı ve parça kilosu." }
        };
        public IReadOnlyList<TradeStockItem> StockItems { get; } = new[]
        {
            new TradeStockItem { Name = "Karkas", Unit = "Kg" },
            new TradeStockItem { Name = "Kıyma", Unit = "Kg" },
            new TradeStockItem { Name = "Kuşbaşı", Unit = "Kg" },
            new TradeStockItem { Name = "Kemik", Unit = "Kg" },
            new TradeStockItem { Name = "Kavurma", Unit = "Kg" }
        };

        public TradeInsight Calculate(TradeLedger ledger, IReadOnlyDictionary<string, decimal> answers)
        {
            var karkasFiyat = TradeMath.Answer(answers, "karkasKgFiyat");
            var randiman = TradeMath.Ratio(answers, "randiman");
            if (randiman == 0)
            {
                var eskiFire = TradeMath.Ratio(answers, "fireOrani");
                randiman = eskiFire == 0 ? 0 : 1m - eskiFire;
            }

            var tezgah = TradeMath.Answer(answers, "tezgahKgFiyat");
            if (tezgah == 0)
            {
                tezgah = TradeMath.Answer(answers, "kgFiyati");
            }

            var gercekMaliyet = TradeMath.SafeDivide(karkasFiyat, randiman);
            var kgKar = tezgah - gercekMaliyet;
            var alinanKg = TradeMath.SafeDivide(ledger.AylikAlis, karkasFiyat);
            var satilabilir = alinanKg * randiman;
            var fireKg = alinanKg - satilabilir;

            return Pack(new[]
            {
                new TradeMetric { Label = "Gerçek kg maliyeti", Value = TradeMath.Money(gercekMaliyet), Hint = "Karkas fiyatı randımana bölünür. 100 kilo alıp 72 kilo et çıkarıyorsan maliyet burada yükselir." },
                new TradeMetric { Label = "Kg başı kâr", Value = TradeMath.Money(kgKar), Hint = "Tezgah kilosundan gerçek et maliyeti düşülür." },
                new TradeMetric { Label = "Bu ay satılabilir et", Value = TradeMath.Number(satilabilir, "kg"), Hint = "Bu ayki et alış tutarı karkas fiyatına bölünür, randıman uygulanır." },
                new TradeMetric { Label = "Fire kilosu", Value = TradeMath.Number(fireKg, "kg"), Hint = "Alınan karkastan tezgahta satılamayan kemik ve fire." }
            });
        }

        private TradeInsight Pack(IReadOnlyList<TradeMetric> metrics) => new()
        {
            TradeName = Name,
            Headline = "Kasapta kilo, randımandan sonra okunur.",
            Formula = Formula,
            Morning = Morning,
            PeopleLabel = PeopleLabel,
            FirmLabel = FirmLabel,
            SupplierLabel = SupplierLabel,
            Metrics = metrics
        };
    }
}
