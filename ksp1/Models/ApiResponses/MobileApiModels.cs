namespace ksp1.Models.ApiResponses
{
    public class MobileLoginRequest
    {
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
    }

    public class MobileSessionResponse
    {
        public int UserId { get; set; }
        public string Username { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public string AccountTable { get; set; } = string.Empty;
    }

    public class MobileReadyProductResponse
    {
        public string Name { get; set; } = string.Empty;
        public string Unit { get; set; } = "Adet";
    }

    public class MobileDashboardResponse
    {
        public decimal BireyselAlacak { get; set; }
        public decimal KurumsalAlacak { get; set; }
        public decimal TedarikciBorc { get; set; }
        public int ToplamCari { get; set; }
        public decimal ToplamAlacak { get; set; }
        public decimal NetDurum { get; set; }
        public List<MobileTransactionListItemResponse> SonIslemler { get; set; } = new();
        public List<MobileAuditLogResponse> SonCrudIslemleri { get; set; } = new();
        public List<MobilePaymentItemResponse> YaklasanOdemeler { get; set; } = new();
    }

    public class MobileAuditLogResponse
    {
        public int Id { get; set; }
        public string EntityName { get; set; } = string.Empty;
        public string ActionType { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string? UserName { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class MobileCariListItemResponse
    {
        public int Id { get; set; }
        public string Tip { get; set; } = string.Empty;
        public string Ad { get; set; } = string.Empty;
        public string? Telefon { get; set; }
        public string? Adres { get; set; }
        public decimal Borc { get; set; }
        public decimal Alacak { get; set; }
        public decimal Bakiye { get; set; }
        public DateTime KayitTarihi { get; set; }
    }

    public class MobileCariDetailResponse
    {
        public MobileCariListItemResponse Cari { get; set; } = new();
        public List<MobileTransactionDetailResponse> Islemler { get; set; } = new();
        public List<MobileReadyProductResponse> HazirKalemler { get; set; } = new();
        public List<string> Birimler { get; set; } = new();
    }

    public class MobileSaveCariRequest
    {
        public string Tip { get; set; } = string.Empty;
        public string Ad { get; set; } = string.Empty;
        public string? Telefon { get; set; }
        public string? Adres { get; set; }
    }

    public class MobileSaveCategoryRequest
    {
        public string Ad { get; set; } = string.Empty;
    }

    public class MobileTransactionListItemResponse
    {
        public int Id { get; set; }
        public int CariId { get; set; }
        public string CariAd { get; set; } = string.Empty;
        public string IslemTuru { get; set; } = string.Empty;
        public string DisplayText { get; set; } = string.Empty;
        public decimal Tutar { get; set; }
        public DateTime Tarih { get; set; }
    }

    public class MobileTransactionDetailResponse
    {
        public int Id { get; set; }
        public int CariId { get; set; }
        public string IslemTuru { get; set; } = string.Empty;
        public string? UrunCinsi { get; set; }
        public string? Birim { get; set; }
        public decimal Miktar { get; set; }
        public decimal BirimFiyat { get; set; }
        public decimal Tutar { get; set; }
        public string? Aciklama { get; set; }
        public DateTime? VadeTarihi { get; set; }
        public DateTime Tarih { get; set; }
        public decimal RunningBalance { get; set; }
    }

    public class MobileSaveTransactionRequest
    {
        public string IslemTuru { get; set; } = string.Empty;
        public string? UrunCinsi { get; set; }
        public string? Birim { get; set; }
        public decimal Miktar { get; set; }
        public decimal BirimFiyat { get; set; }
        public decimal Tutar { get; set; }
        public string? Aciklama { get; set; }
        public DateTime? VadeTarihi { get; set; }
        public DateTime Tarih { get; set; }
    }

    public class MobileBulkSaleRequest
    {
        public DateTime Tarih { get; set; }
        public List<MobileBulkSaleItemRequest> Items { get; set; } = new();
    }

    public class MobileBulkSaleItemRequest
    {
        public string UrunCinsi { get; set; } = string.Empty;
        public string? Birim { get; set; }
        public decimal Miktar { get; set; }
        public decimal BirimFiyat { get; set; }
        public decimal Tutar { get; set; }
    }

    public class MobileReadyProductCreateRequest
    {
        public string Name { get; set; } = string.Empty;
        public string? Unit { get; set; }
    }

    public class MobileExpenseResponse
    {
        public int Id { get; set; }
        public string Tur { get; set; } = string.Empty;
        public string Aciklama { get; set; } = string.Empty;
        public decimal Tutar { get; set; }
        public DateTime Tarih { get; set; }
    }

    public class MobileExpenseSummaryResponse
    {
        public decimal Gunluk { get; set; }
        public decimal Aylik { get; set; }
        public decimal Yillik { get; set; }
        public List<MobileExpenseResponse> Giderler { get; set; } = new();
    }

    public class MobileSaveExpenseRequest
    {
        public string Tur { get; set; } = string.Empty;
        public string Aciklama { get; set; } = string.Empty;
        public decimal Tutar { get; set; }
        public DateTime Tarih { get; set; }
    }

    public class MobilePaymentCalendarResponse
    {
        public int Year { get; set; }
        public int Month { get; set; }
        public string MonthLabel { get; set; } = string.Empty;
        public decimal PlannedThisMonthTotal { get; set; }
        public decimal PaidThisMonthTotal { get; set; }
        public decimal OverdueTotal { get; set; }
        public decimal UpcomingWeekTotal { get; set; }
        public List<MobilePaymentItemResponse> Events { get; set; } = new();
        public List<MobilePaymentItemResponse> UpcomingPayments { get; set; } = new();
        public List<MobilePaymentItemResponse> OverduePayments { get; set; } = new();
        public List<MobilePaymentItemResponse> RecentPayments { get; set; } = new();
    }

    public class MobilePaymentItemResponse
    {
        public int Id { get; set; }
        public int CariId { get; set; }
        public string CariAd { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Detail { get; set; } = string.Empty;
        public DateTime Date { get; set; }
        public decimal Amount { get; set; }
        public string EventType { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
    }

    public class MobileCategoryReportResponse
    {
        public int ToplamCariSayisi { get; set; }
        public decimal ToplamBorc { get; set; }
        public decimal ToplamAlacak { get; set; }
        public decimal NetBakiye { get; set; }
        public List<MobileCategoryReportGroupResponse> Kategoriler { get; set; } = new();
    }

    public class MobileCategoryReportGroupResponse
    {
        public string Kategori { get; set; } = string.Empty;
        public int CariSayisi { get; set; }
        public decimal ToplamBorc { get; set; }
        public decimal ToplamAlacak { get; set; }
        public decimal NetBakiye { get; set; }
        public List<MobileCariListItemResponse> Cariler { get; set; } = new();
    }

    public class MobileAdminUserResponse
    {
        public int Id { get; set; }
        public string Username { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public bool IsCurrentUser { get; set; }
    }

    public class MobileSaveUserRequest
    {
        public string Username { get; set; } = string.Empty;
        public string Role { get; set; } = "User";
        public string? Password { get; set; }
    }

    public class MobileRegisterRequest
    {
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public string BusinessName { get; set; } = string.Empty;
        public string TradeCode { get; set; } = string.Empty;
    }

    public class MobileRegisterResponse
    {
        /// <summary>true ise e-posta dogrulanana kadar giris yapilamaz.</summary>
        public bool RequiresEmailVerification { get; set; }
        /// <summary>Dogrulama gerekmiyorsa oturum acilmis kullanici.</summary>
        public MobileSessionResponse? Session { get; set; }
    }

    public class MobileReminderResponse
    {
        public string Phone { get; set; } = string.Empty;
        public string Text { get; set; } = string.Empty;
        public string WhatsAppUrl { get; set; } = string.Empty;
    }

    public class MobileTradeResponse
    {
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Tagline { get; set; } = string.Empty;
    }
}
