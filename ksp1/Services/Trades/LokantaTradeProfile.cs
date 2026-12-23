namespace ksp1.Services.Trades
{
    public sealed class LokantaTradeProfile : ITradeProfile
    {
        public string Code => "lokanta";
        public string Name => "Lokanta";
        public string Tagline => "Kapasite ve mutfak maliyeti";
        public string Accent => "#ea580c";
        public string Soft => "#fff7ed";
        public string Icon => "fa-utensils";
        public string Pitch => "Masa, günde kaç tur döndüğü ve adisyonla kapasite çıkar. Asıl kontrol mutfak maliyetinin ciroya oranıdır.";
        public string Formula => "Kapasite = masa × günlük tur × adisyon × 30. Mutfak maliyeti = bu ayki alış ÷ bu ayki satış.";
        public string Promise => "Açık adisyon ve mutfakçı borcu karışmasın.";
        public string Morning => "Kim açık, mutfak maliyeti kaç, mutfakçıya ne borçlusun.";
        public string PeopleLabel => "Açık hesap";
        public string FirmLabel => "Firma";
        public string SupplierLabel => "Mutfakçı";
        public string ExampleAmount => "%31";
        public string ExampleCaption => "Mutfak maliyeti";
        public string ExampleDetail => "Örnek: 12 masa, günde 2 tur, adisyon 150 TL, hedef %32.";
        public IReadOnlyList<string> Focus { get; } = new[] { "Kapasite", "Doluluk", "Mutfak %" };
        public IReadOnlyList<string> Groups { get; } = new[] { "Açık hesap", "Firma", "Mutfakçı" };
        public IReadOnlyList<string> Jobs { get; } = new[] { "Müşterinin açık hesabı", "Firma yemeği", "Et ve sebze borcu" };
        public IReadOnlyList<TradeQuestion> Questions { get; } = new[]
        {
            new TradeQuestion { Key = "masaSayisi", Label = "Kaç masan var?", Unit = "masa", Placeholder = "12", Hint = "Aynı anda oturan masa sayısı." },
            new TradeQuestion { Key = "gunlukTur", Label = "Günde kaç tur dönüyor?", Unit = "tur", Placeholder = "2", Hint = "Yalnız öğle ise 1, öğle ve akşam doluyorsa 2." },
            new TradeQuestion { Key = "ortalamaAdisyon", Label = "Ortalama adisyon", Unit = "TL", Placeholder = "150", Hint = "Bir masanın ortalama hesabı." },
            new TradeQuestion { Key = "mutfakHedef", Label = "Mutfak maliyeti hedefi", Unit = "%", Placeholder = "32", Hint = "Cironun yüzde kaçı tencereye gitmeli. Çoğu lokantada 28-35." }
        };
        public IReadOnlyList<TradeStockItem> StockItems { get; } = new[]
        {
            new TradeStockItem { Name = "Porsiyon", Unit = "Porsiyon" },
            new TradeStockItem { Name = "Adisyon", Unit = "Adet" },
            new TradeStockItem { Name = "Et", Unit = "Kg" },
            new TradeStockItem { Name = "Sebze", Unit = "Kg" },
            new TradeStockItem { Name = "İçecek", Unit = "Adet" }
        };

        public TradeInsight Calculate(TradeLedger ledger, IReadOnlyDictionary<string, decimal> answers)
        {
            var masa = TradeMath.Answer(answers, "masaSayisi");
            var tur = TradeMath.Answer(answers, "gunlukTur");
            if (tur == 0)
            {
                tur = 1;
            }

            var adisyon = TradeMath.Answer(answers, "ortalamaAdisyon");
            var hedef = TradeMath.Answer(answers, "mutfakHedef");
            var kapasite = masa * tur * adisyon * 30m;
            var doluluk = TradeMath.SafeDivide(ledger.AylikSatis, kapasite) * 100m;
            var mutfak = TradeMath.SafeDivide(ledger.AylikAlis, ledger.AylikSatis) * 100m;
            var kapak = TradeMath.SafeDivide(ledger.AylikSatis, adisyon);
            var porsiyon = TradeMath.SafeDivide(ledger.AylikAlis, kapak);

            return new TradeInsight
            {
                TradeName = Name,
                Headline = "Lokantada masa dolar, mutfak maliyeti ciroyu yer.",
                Formula = Formula,
                Morning = Morning,
                PeopleLabel = PeopleLabel,
                FirmLabel = FirmLabel,
                SupplierLabel = SupplierLabel,
                Metrics = new[]
                {
                    new TradeMetric { Label = "Aylık kapasite", Value = TradeMath.Money(kapasite), Hint = "Masa × günlük tur × adisyon × 30 gün. Her turda masa bir kez dolar." },
                    new TradeMetric { Label = "Doluluk", Value = TradeMath.Percent(doluluk), Hint = "Bu ayki satış, masa kapasitesine bölünür." },
                    new TradeMetric { Label = "Mutfak maliyeti", Value = TradeMath.Percent(mutfak), Hint = "Bu ayki mal alışının satışa oranı. Hedefin " + TradeMath.Percent(hedef) + "." },
                    new TradeMetric { Label = "Adisyon başı mutfak", Value = TradeMath.Money(porsiyon), Hint = "Mal alışının, satışı adisyona bölünce çıkan kapak sayısına yayılması." }
                }
            };
        }
    }
}
