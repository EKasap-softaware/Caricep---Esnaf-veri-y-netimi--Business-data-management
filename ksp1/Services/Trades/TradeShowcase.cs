namespace ksp1.Services.Trades
{
    public sealed record ShowcasePain(string Icon, string Pain, string Fix);

    public sealed record ShowcaseStep(string Time, string Title, string Text);

    public sealed record ShowcaseEntry(string Name, string Note, string Amount, bool Owed);

    public sealed record ShowcaseLedger(string Group, string Caption, IReadOnlyList<ShowcaseEntry> Entries);

    public sealed record ShowcaseFaq(string Question, string Answer);

    public sealed record ShowcaseResult(string Key, string Label, bool Big = false);

    public sealed class TradeShowcase
    {
        public required string Code { get; init; }
        public required string Eyebrow { get; init; }
        public required string Headline { get; init; }
        public required string Highlight { get; init; }
        public required string Sub { get; init; }
        public required string MetaTitle { get; init; }
        public required string MetaDescription { get; init; }
        public required IReadOnlyList<string> HeroChips { get; init; }
        public required IReadOnlyList<ShowcasePain> Pains { get; init; }
        public required string CalcTitle { get; init; }
        public required string CalcNote { get; init; }
        public IReadOnlyList<TradeQuestion> CalcExtras { get; init; } = Array.Empty<TradeQuestion>();
        public required IReadOnlyList<ShowcaseResult> CalcResults { get; init; }
        public required IReadOnlyList<ShowcaseStep> Day { get; init; }
        public required IReadOnlyList<ShowcaseLedger> Ledgers { get; init; }
        public required IReadOnlyList<ShowcaseFaq> Faq { get; init; }
        public required string ClosingLine { get; init; }
    }

    public sealed record TradeLandingModel(ITradeProfile Profile, TradeShowcase Showcase, IReadOnlyList<ITradeProfile> All);

    public static class TradeShowcases
    {
        private static readonly IReadOnlyDictionary<string, TradeShowcase> ByCode = new Dictionary<string, TradeShowcase>(StringComparer.OrdinalIgnoreCase)
        {
            ["pastane"] = new TradeShowcase
            {
                Code = "pastane",
                Eyebrow = "Fırın ve pastane için",
                Headline = "Tepsi çıktı, bayat döndü.",
                Highlight = "Kâr ne kaldı?",
                Sub = "Sabah fırından çıkan tepsiyi, akşam dönen bayatı ve uncuya kalan borcu tek yerde tut. Günün sonunda gerçekten ne kazandığını bil.",
                MetaTitle = "Caricep Pastane | Tepsi kârı, bayat ve uncu borcu",
                MetaDescription = "Pastane ve fırınlar için cari defter: mahalle veresiyesi, kafe siparişleri, uncu borcu ve bayat düşülmüş günlük net kâr.",
                HeroChips = new[] { "Tepsi başı kâr", "Bayat payı", "Uncu borcu" },
                Pains = new[]
                {
                    new ShowcasePain("fa-bread-slice", "Akşama kalan bayat hesaba girmiyor, kâr kağıtta şişiyor.", "Bayat payını bir kez gir, her gün net kâr ondan sonra hesaplansın."),
                    new ShowcasePain("fa-book-open", "Mahallenin ekmek veresiyesi deftere dağınık yazılıyor.", "Her komşunun hesabı ayrı sayfa. Kim ne kadar ödedi, tek bakışta."),
                    new ShowcasePain("fa-mug-hot", "Kafe ve lokantalara giden siparişin parası geç geliyor.", "Sipariş müşterilerini ayrı grupta tut, vadesi gelene hatırlatma düşsün."),
                    new ShowcasePain("fa-wheat-awn", "Uncuya ne kadar borcun kaldığını ay sonunda öğreniyorsun.", "Uncu hesabı her alışta güncellenir, ödeme günü takvimde görünür.")
                },
                CalcTitle = "Günlük net kârını hesapla",
                CalcNote = "Tepsi kârı = satış − maliyet. Günlük net = çıkan tepsi × (1 − bayat) × tepsi kârı.",
                CalcResults = new[]
                {
                    new ShowcaseResult("gunlukNet", "Bayat düşülmüş günlük net", true),
                    new ShowcaseResult("tepsiKari", "Tepsi başı kâr"),
                    new ShowcaseResult("bayatTepsi", "Günde dönen bayat"),
                    new ShowcaseResult("aylikNet", "30 günde net")
                },
                Day = new[]
                {
                    new ShowcaseStep("05:30", "Fırın yanar", "Çıkan tepsi sayısını yaz. Uncudan gelen çuval kendiliğinden borca eklenir."),
                    new ShowcaseStep("08:00", "Mahalle gelir", "Veresiye ekmeği komşunun sayfasına iki dokunuşla işle."),
                    new ShowcaseStep("11:00", "Sipariş çıkar", "Kafeye giden tepsiyi sipariş hesabına yaz, vadesini seç."),
                    new ShowcaseStep("19:30", "Bayat döner", "Dönen tepsiyi düş, günün net kârını gör."),
                    new ShowcaseStep("21:00", "Kapanış", "Uncuya kalan borcu ve yarın tahsil edeceklerini gör.")
                },
                Ledgers = new[]
                {
                    new ShowcaseLedger("Mahalle", "Ekmek ve poğaça veresiyesi", new[]
                    {
                        new ShowcaseEntry("Ayşe Teyze", "12 ekmek, 4 poğaça", "340 TL", false),
                        new ShowcaseEntry("Kapıcı Hasan", "Haftalık ekmek", "210 TL", false),
                        new ShowcaseEntry("Berber Cem", "Ödedi", "0 TL", false)
                    }),
                    new ShowcaseLedger("Sipariş", "Kafe ve lokanta tepsileri", new[]
                    {
                        new ShowcaseEntry("Köşe Kafe", "6 tepsi börek", "1.680 TL", false),
                        new ShowcaseEntry("Lezzet Lokantası", "Günlük 40 ekmek", "2.400 TL", false)
                    }),
                    new ShowcaseLedger("Uncu", "Un, maya, yağ alışı", new[]
                    {
                        new ShowcaseEntry("Özkan Un", "10 çuval un", "8.500 TL", true),
                        new ShowcaseEntry("Maya Deposu", "Maya ve margarin", "1.950 TL", true)
                    })
                },
                Faq = new[]
                {
                    new ShowcaseFaq("Bayatı her gün girmem gerekir mi?", "Hayır. Ortalama bayat payını kayıtta bir kez girersin. İstediğin gün değiştirirsin."),
                    new ShowcaseFaq("Ekmek ve pasta aynı defterde olur mu?", "Olur. Ekmek, poğaça ve tepsi stok kalemleri hazır gelir, istediğini eklersin."),
                    new ShowcaseFaq("Kafe siparişlerinin vadesini takip eder mi?", "Evet. Sipariş grubundaki her hesaba ödeme günü koyarsın, gün gelince takvimde çıkar."),
                    new ShowcaseFaq("Telefondan kullanabilir miyim?", "Evet. Tezgahta telefondan yazarsın, akşam bilgisayardan bakarsın.")
                },
                ClosingLine = "Tepsi tepsi kâr, tek defterde."
            },
            ["kasap"] = new TradeShowcase
            {
                Code = "kasap",
                Eyebrow = "Kasap ve et satışı için",
                Headline = "100 kilo karkas aldın.",
                Highlight = "Kaç kilo et sattın?",
                Sub = "Randıman düşünce etin gerçek kilo maliyeti değişir. Tezgah veresiyesini, lokantaya kesilen eti ve besiciye borcunu aynı hesapta gör.",
                MetaTitle = "Caricep Kasap | Randıman, gerçek kg maliyeti ve besici borcu",
                MetaDescription = "Kasaplar için cari defter: randıman sonrası gerçek et maliyeti, kg başı kâr, lokanta hesapları ve besici borcu.",
                HeroChips = new[] { "Randıman", "Gerçek kg", "Besici borcu" },
                Pains = new[]
                {
                    new ShowcasePain("fa-scale-unbalanced", "Karkas fiyatına bakıp satıyorsun, kemik ve fire kârı yiyor.", "Randımanı gir, etin gerçek kilo maliyeti ve kg kârı hemen çıksın."),
                    new ShowcasePain("fa-utensils", "Lokantaya kesilen et ay sonuna kadar birikiyor.", "Lokanta hesaplarını ayrı grupta tut, kim ne kadar aldı, ne ödedi gör."),
                    new ShowcasePain("fa-cow", "Besiciye ve toptancıya borç kafada tutuluyor.", "Her karkas alışı besici hesabına işlenir, ödeme günü takvime düşer."),
                    new ShowcasePain("fa-receipt", "Tezgahta yazılan veresiye kaybolup gidiyor.", "Mahalle müşterisinin sayfası telefonda, tek dokunuşla yazılır.")
                },
                CalcTitle = "Etin gerçek kilo maliyeti",
                CalcNote = "Gerçek kg maliyeti = karkas fiyatı ÷ randıman. Kg kârı = tezgah fiyatı − gerçek maliyet.",
                CalcResults = new[]
                {
                    new ShowcaseResult("gercekMaliyet", "Randıman sonrası kg maliyeti", true),
                    new ShowcaseResult("kgKar", "Kg başı kâr"),
                    new ShowcaseResult("fireKg", "100 kiloda fire"),
                    new ShowcaseResult("marj", "Tezgah fiyatında kâr payı")
                },
                Day = new[]
                {
                    new ShowcaseStep("06:00", "Karkas gelir", "Alınan kiloyu ve fiyatı yaz. Besici borcu kendiliğinden artar."),
                    new ShowcaseStep("07:30", "Parçalama", "Randıman belli olur. Gerçek kilo maliyetin ekrana gelir."),
                    new ShowcaseStep("10:00", "Lokanta siparişi", "Kesilen kıymayı lokantanın hesabına işle."),
                    new ShowcaseStep("14:00", "Tezgah", "Mahalle veresiyesini müşterinin sayfasına yaz."),
                    new ShowcaseStep("20:00", "Kapanış", "Kim ne borçlu, besiciye ne kaldı, tek ekranda.")
                },
                Ledgers = new[]
                {
                    new ShowcaseLedger("Tezgah", "Mahalle veresiyesi", new[]
                    {
                        new ShowcaseEntry("Mehmet Bey", "2 kg kıyma", "840 TL", false),
                        new ShowcaseEntry("Fatma Hanım", "1,5 kg kuşbaşı", "690 TL", false),
                        new ShowcaseEntry("Okul Kantini", "Sucuk, kaşar", "1.120 TL", false)
                    }),
                    new ShowcaseLedger("Lokanta", "Kesilen et hesabı", new[]
                    {
                        new ShowcaseEntry("Kardeşler Lokantası", "18 kg kıyma", "7.560 TL", false),
                        new ShowcaseEntry("Köfteci Ali", "12 kg köftelik", "4.920 TL", false)
                    }),
                    new ShowcaseLedger("Besici", "Karkas ve toptancı", new[]
                    {
                        new ShowcaseEntry("Yayla Besi", "1 dana karkas", "38.600 TL", true),
                        new ShowcaseEntry("Et Toptan", "Kuzu, 2 adet", "9.400 TL", true)
                    })
                },
                Faq = new[]
                {
                    new ShowcaseFaq("Randıman nedir, nereden bileceğim?", "Aldığın karkastan kemik, yağ ve fire çıktıktan sonra kalan etin oranıdır. Çoğu karkasta %65 ile %78 arasındadır."),
                    new ShowcaseFaq("Dana ve kuzuyu ayrı tutabilir miyim?", "Evet. Karkas, kıyma, kuşbaşı gibi stok kalemleri hazır gelir, istediğini eklersin."),
                    new ShowcaseFaq("Lokantaların vadesini takip eder mi?", "Evet. Lokanta grubundaki her hesaba ödeme günü koyarsın, gelince hatırlatır."),
                    new ShowcaseFaq("Besiciye taksitli ödemeyi yazabilir miyim?", "Evet. Ödeme takviminde parça parça ödemeleri tarihleriyle girersin.")
                },
                ClosingLine = "Kilo kilo gerçek kâr."
            },
            ["market"] = new TradeShowcase
            {
                Code = "market",
                Eyebrow = "Market ve bakkal için",
                Headline = "Raf dolu, kasa dolu.",
                Highlight = "Marj nerede?",
                Sub = "Son kullanma, kırılan ve sayımda eksik çıkan mal kârından yer. Veresiye defterini, bayi hesabını ve toptancı ödemesini cebinde taşı.",
                MetaTitle = "Caricep Market | Veresiye defteri, raf kaybı ve toptancı ödemesi",
                MetaDescription = "Market ve bakkallar için cari defter: mahalle veresiyesi, bayi hesabı, toptancı ödemesi ve raf kaybı düşülmüş net marj.",
                HeroChips = new[] { "Net marj", "Raf kaybı", "Veresiye" },
                Pains = new[]
                {
                    new ShowcasePain("fa-book", "Veresiye defteri kalınlaştı, kimin ne borcu var bulunmuyor.", "Her müşterinin sayfası ayrı. Aramaya adını yaz, borcu gelsin."),
                    new ShowcasePain("fa-box-open", "SKT geçen ve kırılan mal marjı sessizce eritiyor.", "Raf kaybı oranını gir, gerçek marjın her ay ondan sonra çıksın."),
                    new ShowcasePain("fa-truck", "Toptancıların ödeme günleri birbirine karışıyor.", "Her toptancının vadesi takvimde. Hangi gün kime ne ödeyeceğin belli."),
                    new ShowcasePain("fa-layer-group", "Hangi reyon para kazandırıyor bilmiyorsun.", "Reyon başı ciroyu gör, rafı ona göre doldur.")
                },
                CalcTitle = "Raf kaybından sonra gerçek marjın",
                CalcNote = "Satış = alış × (1 + hedef marj). Net marj = (satış − alış − alış × raf kaybı) ÷ satış.",
                CalcExtras = new[]
                {
                    new TradeQuestion { Key = "aylikAlis", Label = "Aylık mal alışı", Unit = "TL", Placeholder = "400000", Hint = "Bir ayda toptancılardan aldığın mal." }
                },
                CalcResults = new[]
                {
                    new ShowcaseResult("netMarj", "Raf kaybı düşülmüş net marj", true),
                    new ShowcaseResult("kagitMarj", "Kağıttaki marj"),
                    new ShowcaseResult("kayipTutar", "Ayda rafta kaybolan"),
                    new ShowcaseResult("reyonCiro", "Reyon başı aylık ciro")
                },
                Day = new[]
                {
                    new ShowcaseStep("07:00", "Kepenk açılır", "Bugün ödenecek toptancılar ekranın başında."),
                    new ShowcaseStep("09:30", "Mal gelir", "Toptancı faturasını yaz, borç ve vade kendiliğinden kurulur."),
                    new ShowcaseStep("13:00", "Veresiye", "Mahalle müşterisinin alışını sayfasına işle."),
                    new ShowcaseStep("18:00", "Raf kontrolü", "SKT geçen ve kırılan malı düş."),
                    new ShowcaseStep("22:00", "Kapanış", "Günün satışı, açık veresiye ve yarının ödemeleri.")
                },
                Ledgers = new[]
                {
                    new ShowcaseLedger("Veresiye", "Mahalle defteri", new[]
                    {
                        new ShowcaseEntry("Kemal Amca", "Ay başı hesabı", "2.340 TL", false),
                        new ShowcaseEntry("3 numara Zeynep", "Süt, ekmek, deterjan", "615 TL", false),
                        new ShowcaseEntry("Apartman yönetimi", "Temizlik malzemesi", "1.080 TL", false)
                    }),
                    new ShowcaseLedger("Bayi", "Firma ve bayi hesabı", new[]
                    {
                        new ShowcaseEntry("Su bayisi", "40 damacana", "3.200 TL", true),
                        new ShowcaseEntry("Tüp bayisi", "Aylık cari", "1.750 TL", false)
                    }),
                    new ShowcaseLedger("Toptancı", "Mal alışı", new[]
                    {
                        new ShowcaseEntry("Güneş Gıda Toptan", "Bakliyat, yağ", "24.800 TL", true),
                        new ShowcaseEntry("İçecek Dağıtım", "Haftalık sevkiyat", "11.300 TL", true)
                    })
                },
                Faq = new[]
                {
                    new ShowcaseFaq("Raf kaybını nasıl bileceğim?", "Ay sonu sayımda eksik çıkan, SKT geçen ve kırılan malın alışa oranıdır. Çoğu markette %1 ile %3 arasıdır."),
                    new ShowcaseFaq("Veresiye müşterisine hatırlatma gider mi?", "Ödeme günü koyduğun hesaplar takvimde çıkar, kime hatırlatacağını görürsün."),
                    new ShowcaseFaq("Barkod okutmam gerekir mi?", "Hayır. Caricep bir kasa programı değil, cari defteridir. Kasa programınla yan yana çalışır."),
                    new ShowcaseFaq("İki kasiyer aynı anda yazabilir mi?", "Evet. Aynı hesaba telefondan ve bilgisayardan aynı anda girilebilir.")
                },
                ClosingLine = "Veresiye defteri cebinde."
            },
            ["manav"] = new TradeShowcase
            {
                Code = "manav",
                Eyebrow = "Manav ve pazarcı için",
                Headline = "Sabah halden aldın.",
                Highlight = "Akşam ne çürüdü?",
                Sub = "Çöpe giden kilo, sattığın kilonun maliyetini yükseltir. Hal borcunu, komşu tezgahı ve akşam veresiyesini aynı yerde tut.",
                MetaTitle = "Caricep Manav | Hal borcu, çürüme ve gerçek kilo kârı",
                MetaDescription = "Manavlar için cari defter: halden alınan kilo, çürüme sonrası gerçek maliyet, günlük net kâr ve hal borcu.",
                HeroChips = new[] { "Sabah kilosu", "Çürüme", "Hal borcu" },
                Pains = new[]
                {
                    new ShowcasePain("fa-apple-whole", "Akşam dökülen meyve sebze hesaba girmiyor.", "Çürüme payını gir, satılan kilonun gerçek maliyeti ona göre çıksın."),
                    new ShowcasePain("fa-warehouse", "Halden her sabah alış var, borç birikiyor.", "Hal hesabı her alışta güncellenir, ödeme günü önüne gelir."),
                    new ShowcasePain("fa-people-arrows", "Komşu tezgaha verilen kasalar unutuluyor.", "Pazarcı ve komşu tezgahı ayrı grupta tut, kasası kasasına."),
                    new ShowcasePain("fa-moon", "Akşam veresiye yazılan müşteriler karışıyor.", "Mahalle müşterisinin sayfası telefonda, anında yazılır.")
                },
                CalcTitle = "Çürümeden sonra günlük kârın",
                CalcNote = "Gerçek kg = hal fiyatı ÷ (1 − çürüme). Günlük net = sabah kilosu × (1 − çürüme) × (tezgah − gerçek kg).",
                CalcResults = new[]
                {
                    new ShowcaseResult("gunlukNet", "Çürüme düşülmüş günlük net", true),
                    new ShowcaseResult("gercekMaliyet", "Gerçek kg maliyeti"),
                    new ShowcaseResult("kgKar", "Kg başı kâr"),
                    new ShowcaseResult("curuyenKg", "Günde çöpe giden")
                },
                Day = new[]
                {
                    new ShowcaseStep("04:30", "Hal", "Aldığın kasaları ve fiyatı yaz. Hal borcu kendiliğinden artar."),
                    new ShowcaseStep("07:00", "Tezgah kurulur", "Sabah kilosu belli. Gerçek maliyetin hazır."),
                    new ShowcaseStep("12:00", "Komşu tezgah", "Verdiğin kasayı pazarcının hesabına işle."),
                    new ShowcaseStep("19:00", "Akşam veresiyesi", "Mahalle müşterisinin alışını sayfasına yaz."),
                    new ShowcaseStep("21:00", "Döküm", "Çürüyeni düş, günün net kârını ve hale kalan borcu gör.")
                },
                Ledgers = new[]
                {
                    new ShowcaseLedger("Mahalle", "Akşam veresiyesi", new[]
                    {
                        new ShowcaseEntry("Sevim Hanım", "Domates, biber, 4 kg", "180 TL", false),
                        new ShowcaseEntry("Öğretmen Murat", "Haftalık meyve", "420 TL", false),
                        new ShowcaseEntry("Köşedeki fırın", "Maydanoz, limon", "95 TL", false)
                    }),
                    new ShowcaseLedger("Pazarcı", "Komşu tezgah", new[]
                    {
                        new ShowcaseEntry("Pazarcı Recep", "6 kasa patates", "1.260 TL", false),
                        new ShowcaseEntry("Salı pazarı", "Tezgah payı", "600 TL", true)
                    }),
                    new ShowcaseLedger("Hal", "Sabah alışı", new[]
                    {
                        new ShowcaseEntry("Hal 14 numara", "Sebze, 18 kasa", "6.480 TL", true),
                        new ShowcaseEntry("Meyve komisyoncusu", "Elma, portakal", "3.900 TL", true)
                    })
                },
                Faq = new[]
                {
                    new ShowcaseFaq("Çürüme payını her gün mü gireceğim?", "Hayır. Ortalamayı bir kez girersin. Yaz ve kış farklıysa istediğin zaman değiştirirsin."),
                    new ShowcaseFaq("Kasa ile kilo karışmaz mı?", "Karışmaz. Sebze, meyve, hal kasası ve demet ayrı birimlerle hazır gelir."),
                    new ShowcaseFaq("Hale haftalık ödeme yapıyorum, yazabilir miyim?", "Evet. Ödeme takviminde haftalık ödemeleri tarihleriyle girersin."),
                    new ShowcaseFaq("Pazarcıya verdiğim kasayı nasıl takip ederim?", "Pazarcı grubunda her tezgahın sayfası var. Verdiğin kasayı ve aldığın parayı oraya yazarsın.")
                },
                ClosingLine = "Sabah hal, akşam hesap."
            },
            ["lokanta"] = new TradeShowcase
            {
                Code = "lokanta",
                Eyebrow = "Lokanta ve esnaf lokantası için",
                Headline = "Masalar doldu.",
                Highlight = "Mutfak ciroyu yedi mi?",
                Sub = "Masa, tur ve adisyonla kapasiteni gör. Açık adisyonları, firma yemeklerini ve mutfakçıya borcunu birbirine karıştırmadan tut.",
                MetaTitle = "Caricep Lokanta | Açık hesap, firma yemeği ve mutfak maliyeti",
                MetaDescription = "Lokantalar için cari defter: masa kapasitesi, doluluk, mutfak maliyeti oranı, açık hesaplar ve mutfakçı borcu.",
                HeroChips = new[] { "Kapasite", "Doluluk", "Mutfak %" },
                Pains = new[]
                {
                    new ShowcasePain("fa-file-invoice", "Açık adisyonlar kağıtta kalıyor, bazıları hiç ödenmiyor.", "Her açık hesap müşterinin sayfasında. Kim ne kadar yedi, ne ödedi belli."),
                    new ShowcasePain("fa-building", "Firmaya giden yemeklerin ay sonu faturası karışıyor.", "Firma hesaplarını ayrı grupta tut, ay sonu dökümü hazır olsun."),
                    new ShowcasePain("fa-fire-burner", "Mutfak maliyeti cironun ne kadarı, bilinmiyor.", "Mutfak hedefini gir, alışın satışa oranı her ay önüne gelsin."),
                    new ShowcasePain("fa-carrot", "Kasap, manav ve toptancıya borç dağılıyor.", "Mutfakçı hesapları tek grupta, ödeme günleri takvimde.")
                },
                CalcTitle = "Masa kapasiten ve mutfak bütçen",
                CalcNote = "Kapasite = masa × günlük tur × adisyon × 30. Mutfak bütçesi = aylık satış × mutfak hedefi.",
                CalcExtras = new[]
                {
                    new TradeQuestion { Key = "aylikSatis", Label = "Bu ayki satış", Unit = "TL", Placeholder = "81000", Hint = "Ay boyunca kasaya giren toplam adisyon." }
                },
                CalcResults = new[]
                {
                    new ShowcaseResult("kapasite", "Aylık masa kapasitesi", true),
                    new ShowcaseResult("doluluk", "Doluluk"),
                    new ShowcaseResult("mutfakButce", "Mutfağa ayırabileceğin"),
                    new ShowcaseResult("tamMutfak", "Tam dolulukta mutfak")
                },
                Day = new[]
                {
                    new ShowcaseStep("07:00", "Mutfak açılır", "Kasaptan ve manavdan gelen malı mutfakçı hesabına yaz."),
                    new ShowcaseStep("11:30", "Öğle turu", "Firmaya giden yemekleri firmanın hesabına işle."),
                    new ShowcaseStep("14:30", "Açık hesap", "Veresiye yiyen müşterinin adisyonunu sayfasına yaz."),
                    new ShowcaseStep("19:00", "Akşam turu", "Masalar ikinci kez döner, doluluk yükselir."),
                    new ShowcaseStep("23:00", "Kapanış", "Mutfak yüzdesi, açık hesaplar ve yarının ödemeleri.")
                },
                Ledgers = new[]
                {
                    new ShowcaseLedger("Açık hesap", "Müşteri adisyonları", new[]
                    {
                        new ShowcaseEntry("Avukat Selim", "Haftalık öğle", "1.350 TL", false),
                        new ShowcaseEntry("Taksi durağı", "8 porsiyon", "1.200 TL", false),
                        new ShowcaseEntry("Terzi Nuri", "Ödedi", "0 TL", false)
                    }),
                    new ShowcaseLedger("Firma", "Firma yemekleri", new[]
                    {
                        new ShowcaseEntry("Demir İnşaat", "22 kişi, 5 gün", "16.500 TL", false),
                        new ShowcaseEntry("Kuzey Lojistik", "Aylık cari", "9.800 TL", false)
                    }),
                    new ShowcaseLedger("Mutfakçı", "Et, sebze, kuru gıda", new[]
                    {
                        new ShowcaseEntry("Kasap Yılmaz", "Kıyma, kuşbaşı", "12.400 TL", true),
                        new ShowcaseEntry("Manav Hüseyin", "Haftalık sebze", "3.650 TL", true)
                    })
                },
                Faq = new[]
                {
                    new ShowcaseFaq("Mutfak maliyeti hedefi kaç olmalı?", "Çoğu esnaf lokantasında cironun %28 ile %35'i arasıdır. Kendi hedefini girersin."),
                    new ShowcaseFaq("Firma yemeklerini ay sonu tek kalemde görebilir miyim?", "Evet. Firmanın sayfasında ayın bütün yemekleri ve ödemeleri döküm olarak durur."),
                    new ShowcaseFaq("Adisyon programı yerine mi geçiyor?", "Hayır. Caricep açık hesabı, firmayı ve mutfakçı borcunu tutar. Adisyon programınla yan yana çalışır."),
                    new ShowcaseFaq("Garson da yazabilir mi?", "Aynı hesapla birden fazla telefondan girilebilir.")
                },
                ClosingLine = "Masadan mutfağa tek defter."
            }
        };

        public static TradeShowcase? Find(string? code)
        {
            return string.IsNullOrWhiteSpace(code) ? null : ByCode.TryGetValue(code.Trim(), out var value) ? value : null;
        }
    }
}
