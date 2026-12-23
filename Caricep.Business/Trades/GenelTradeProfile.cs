namespace ksp1.Services.Trades
{
    /// <summary>
    /// Herhangi bir sektöre bağlı olmayan, herkesin kullanabileceği genel cari defter:
    /// serbest çalışan, hizmet işletmesi, atölye, toptancı, ofis, usta, emlakçı vb.
    /// </summary>
    public sealed class GenelTradeProfile : ITradeProfile
    {
        public static readonly string[] DefaultGroups = { "Müşteriler", "Firmalar", "Tedarikçiler" };

        public GenelTradeProfile()
            : this(DefaultGroups)
        {
        }

        /// <summary>
        /// Eski esnaf profilleriyle (pastane, kasap...) açılmış hesaplar kendi grup adlarını
        /// (ör. Tezgah, Lokanta, Besici) korusun diye gruplar dışarıdan verilebilir.
        /// </summary>
        public GenelTradeProfile(IReadOnlyList<string> groups)
        {
            Groups = groups.Count >= 3 ? groups : DefaultGroups;
        }

        public string Code => "genel";
        public string Name => "Caricep";
        public string Tagline => "Her iş için alacak, borç ve kâr";
        public string Accent => "#0f766e";
        public string Soft => "#e6f4f1";
        public string Icon => "fa-briefcase";
        public string Pitch => "Sektörün ne olursa olsun: müşteriden alacağın, tedarikçiye borcun, giderin ve ödeme günlerin tek defterde.";
        public string Formula => "Net kâr = satış − alış − gider. Net marj = net kâr ÷ satış. Nakit durumu = alacak − borç.";
        public string Promise => "Serbest çalışan, usta, atölye, ofis, hizmet işletmesi; herkes için cari defter.";
        public string Morning => "Kimden ne alacaksın, kime ne ödeyeceksin, bu ay ne kazandın.";
        public string PeopleLabel => "Müşteri";
        public string FirmLabel => "Firma";
        public string SupplierLabel => "Tedarikçi";
        public string ExampleAmount => "%22,5";
        public string ExampleCaption => "Bu ayın net marjı";
        public string ExampleDetail => "Örnek: 200.000 TL satış, 130.000 TL alış, 25.000 TL gider.";
        public IReadOnlyList<string> Focus { get; } = new[] { "Net kâr", "Alacak", "Ödeme günleri" };
        public IReadOnlyList<string> Groups { get; }
        public IReadOnlyList<string> Jobs { get; } = new[] { "Veresiye ve açık hesap", "Kurumsal müşteri hesabı", "Tedarikçi borcu ve vadesi" };
        public IReadOnlyList<TradeQuestion> Questions { get; } = new[]
        {
            new TradeQuestion { Key = "hedefMarj", Label = "Hedef kâr marjı", Unit = "%", Placeholder = "20", Hint = "Satıştan, alış ve giderler düştükten sonra kalmasını istediğin pay." }
        };
        public IReadOnlyList<TradeStockItem> StockItems { get; } = new[]
        {
            new TradeStockItem { Name = "Ürün", Unit = "Adet" },
            new TradeStockItem { Name = "Hizmet", Unit = "Saat" },
            new TradeStockItem { Name = "Malzeme", Unit = "Adet" },
            new TradeStockItem { Name = "Paket", Unit = "Paket" }
        };

        public TradeInsight Calculate(TradeLedger ledger, IReadOnlyDictionary<string, decimal> answers)
        {
            var hedef = TradeMath.Answer(answers, "hedefMarj");
            var netKar = ledger.AylikSatis - ledger.AylikAlis - ledger.AylikGider;
            var netMarj = TradeMath.SafeDivide(netKar, ledger.AylikSatis) * 100m;
            var nakit = ledger.MusteriAlacak - ledger.TedarikciBorc;

            return new TradeInsight
            {
                TradeName = Name,
                Headline = "Kâr, alacağın tahsil edilince gerçek olur.",
                Formula = Formula,
                Morning = Morning,
                PeopleLabel = PeopleLabel,
                FirmLabel = FirmLabel,
                SupplierLabel = SupplierLabel,
                Metrics = new[]
                {
                    new TradeMetric { Label = "Bu ay net kâr", Value = TradeMath.Money(netKar), Hint = "Bu ayki satış − alış − gider." },
                    new TradeMetric { Label = "Net marj", Value = TradeMath.Percent(netMarj), Hint = "Net kârın satışa oranı." },
                    new TradeMetric { Label = "Hedefe fark", Value = TradeMath.Percent(netMarj - hedef), Hint = "Net marj eksi hedef. Eksi ise hedefin altındasın." },
                    new TradeMetric { Label = "Alacak − borç", Value = TradeMath.Money(nakit), Hint = "Herkes ödese elinde kalacak fark." }
                }
            };
        }
    }
}
