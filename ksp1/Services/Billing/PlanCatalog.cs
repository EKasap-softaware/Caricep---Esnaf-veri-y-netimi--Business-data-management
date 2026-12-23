namespace ksp1.Services.Billing
{
    public static class PlanFeatures
    {
        public const string ReportExport = "rapor-disa-aktar";
        public const string Reminders = "whatsapp-hatirlatma";
        public const string MultiUser = "coklu-kullanici";
        public const string MultiBranch = "coklu-sube";
        public const string EInvoice = "e-fatura";
        public const string PublicApi = "api";
        public const string PrioritySupport = "oncelikli-destek";
    }

    public sealed record PlanFeatureInfo(string Key, string Label, string Description, bool Ready);

    public sealed class PlanDefinition
    {
        public required string Code { get; init; }
        public required string Name { get; init; }
        public required int Rank { get; init; }
        public required string Audience { get; init; }
        public required string PriceLabel { get; init; }
        public required decimal Amount { get; init; }
        public required string Period { get; init; }
        public required string Summary { get; init; }
        public required IReadOnlyList<string> Points { get; init; }
        public int? MaxCari { get; init; }
        public int MaxUsers { get; init; } = 1;
        public int? MaxBranches { get; init; } = 1;
        public int? AuditDays { get; init; }
        public required string Support { get; init; }
        public IReadOnlySet<string> Features { get; init; } = new HashSet<string>();
        public bool Highlighted { get; init; }

        public bool Has(string feature) => Features.Contains(feature);
    }

    public interface IPlanCatalog
    {
        IReadOnlyList<PlanDefinition> All { get; }
        IReadOnlyList<PlanFeatureInfo> FeatureInfo { get; }
        PlanDefinition Free { get; }
        PlanDefinition Top { get; }
        /// <summary>Abonelik pasifken herkese verilen sınırsız ücretsiz paket.</summary>
        PlanDefinition FreeForAll { get; }
        PlanDefinition? Find(string? code);
        PlanDefinition? CheapestWith(string feature);
        PlanDefinition? CheapestAbove(int cariCount);
    }

    public sealed class PlanCatalog : IPlanCatalog
    {
        public const string FreeCode = "deneme";
        public const string EsnafCode = "dukkan";
        public const string IsletmeCode = "zincir";
        public const string KurumsalCode = "kurumsal";

        public PlanCatalog()
        {
            All = new[]
            {
                new PlanDefinition
                {
                    Code = FreeCode,
                    Name = "Ücretsiz",
                    Rank = 0,
                    Audience = "Yeni başlayan, tek tezgah",
                    PriceLabel = "0 TL",
                    Amount = 0,
                    Period = "12 ay",
                    Summary = "Defteri denemek için. Kart istenmez.",
                    Points = new[] { "100 cariye kadar", "Cari, gider, ödeme takvimi, rapor ekranı", "Mobil uygulama", "Son 7 günün işlem geçmişi" },
                    MaxCari = 100,
                    AuditDays = 7,
                    Support = "E-posta"
                },
                new PlanDefinition
                {
                    Code = EsnafCode,
                    Name = "Esnaf",
                    Rank = 1,
                    Audience = "Tek dükkan, tek kullanıcı",
                    PriceLabel = "299 TL",
                    Amount = 299,
                    Period = "ay",
                    Summary = "Mahalle esnafı için tam defter.",
                    Points = new[] { "1.000 cariye kadar", "Excel'e (CSV) dışa aktarma", "WhatsApp ile borç hatırlatma", "Son 30 günün işlem geçmişi" },
                    MaxCari = 1000,
                    AuditDays = 30,
                    Support = "E-posta",
                    Features = new HashSet<string> { PlanFeatures.ReportExport, PlanFeatures.Reminders },
                    Highlighted = true
                },
                new PlanDefinition
                {
                    Code = IsletmeCode,
                    Name = "İşletme",
                    Rank = 2,
                    Audience = "Birkaç çalışan, 2-3 şube",
                    PriceLabel = "699 TL",
                    Amount = 699,
                    Period = "ay",
                    Summary = "Çalışanı ve şubesi olan işletme için.",
                    Points = new[] { "5.000 cariye kadar", "5 kullanıcı, 3 şube", "Son 1 yılın işlem geçmişi", "Öncelikli destek" },
                    MaxCari = 5000,
                    MaxUsers = 5,
                    MaxBranches = 3,
                    AuditDays = 365,
                    Support = "Öncelikli",
                    Features = new HashSet<string> { PlanFeatures.ReportExport, PlanFeatures.Reminders, PlanFeatures.MultiUser, PlanFeatures.MultiBranch, PlanFeatures.PrioritySupport }
                },
                new PlanDefinition
                {
                    Code = KurumsalCode,
                    Name = "Kurumsal",
                    Rank = 3,
                    Audience = "Çok şube, çok kullanıcı",
                    PriceLabel = "1.499 TL",
                    Amount = 1499,
                    Period = "ay",
                    Summary = "Zincir ve toptan çalışan firmalar için.",
                    Points = new[] { "Sınırsız cari ve şube", "25 kullanıcı", "Tüm işlem geçmişi", "E-fatura hazırlığı, API", "Telefonla öncelikli destek" },
                    MaxCari = null,
                    MaxUsers = 25,
                    MaxBranches = null,
                    AuditDays = null,
                    Support = "Öncelikli + telefon",
                    Features = new HashSet<string>
                    {
                        PlanFeatures.ReportExport, PlanFeatures.Reminders, PlanFeatures.MultiUser, PlanFeatures.MultiBranch,
                        PlanFeatures.EInvoice, PlanFeatures.PublicApi, PlanFeatures.PrioritySupport
                    }
                }
            };

            FeatureInfo = new[]
            {
                new PlanFeatureInfo(PlanFeatures.ReportExport, "Excel'e dışa aktarma", "Cari listesini ve aylık hareketleri CSV olarak indir, Excel'de aç.", true),
                new PlanFeatureInfo(PlanFeatures.Reminders, "WhatsApp hatırlatma", "Borcu olan müşteriye tek tıkla hazır mesajla hatırlatma gönder.", true),
                new PlanFeatureInfo(PlanFeatures.MultiUser, "Çalışan hesapları", "Kasiyer ve çalışanlar kendi şifresiyle aynı deftere yazar.", false),
                new PlanFeatureInfo(PlanFeatures.MultiBranch, "Şube ayrımı", "Her şubenin defteri ayrı, toplamı tek ekranda.", false),
                new PlanFeatureInfo(PlanFeatures.EInvoice, "E-fatura hazırlığı", "Firma carilerinde vergi bilgisi ve fatura aktarımına hazır kayıt.", false),
                new PlanFeatureInfo(PlanFeatures.PublicApi, "API erişimi", "Kendi yazılımın veya muhasebecinle veri paylaşımı.", false),
                new PlanFeatureInfo(PlanFeatures.PrioritySupport, "Öncelikli destek", "Talebin sıranın önüne alınır.", true)
            };

            FreeForAll = new PlanDefinition
            {
                Code = "ucretsiz",
                Name = "Ücretsiz",
                Rank = 0,
                Audience = "Herkes",
                PriceLabel = "0 TL",
                Amount = 0,
                Period = "süresiz",
                Summary = "Tüm cari takip özellikleri ücretsiz.",
                Points = new[] { "Sınırsız cari", "Excel'e (CSV) dışa aktarma", "WhatsApp ile borç hatırlatma", "Tüm işlem geçmişi" },
                MaxCari = null,
                MaxUsers = 25,
                MaxBranches = null,
                AuditDays = null,
                Support = "E-posta",
                Features = new HashSet<string>
                {
                    PlanFeatures.ReportExport, PlanFeatures.Reminders, PlanFeatures.MultiUser, PlanFeatures.MultiBranch,
                    PlanFeatures.EInvoice, PlanFeatures.PublicApi, PlanFeatures.PrioritySupport
                }
            };

            Free = All[0];
            Top = All[^1];
        }

        public IReadOnlyList<PlanDefinition> All { get; }

        public IReadOnlyList<PlanFeatureInfo> FeatureInfo { get; }

        public PlanDefinition Free { get; }

        public PlanDefinition Top { get; }

        public PlanDefinition FreeForAll { get; }

        public PlanDefinition? Find(string? code)
        {
            return string.IsNullOrWhiteSpace(code)
                ? null
                : All.FirstOrDefault(x => string.Equals(x.Code, code.Trim(), StringComparison.OrdinalIgnoreCase));
        }

        public PlanDefinition? CheapestWith(string feature)
        {
            return All.OrderBy(x => x.Rank).FirstOrDefault(x => x.Has(feature));
        }

        public PlanDefinition? CheapestAbove(int cariCount)
        {
            return All.OrderBy(x => x.Rank).FirstOrDefault(x => x.MaxCari == null || x.MaxCari > cariCount);
        }
    }
}
