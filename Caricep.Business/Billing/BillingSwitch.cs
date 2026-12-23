namespace ksp1.Services.Billing
{
    /// <summary>
    /// Abonelik sisteminin ana şalteri. appsettings.json -> "Billing": { "Enabled": false }
    ///
    /// false (şu anki durum): Abonelik PASİF. Herkes ücretsiz ve sınırsız kullanır,
    ///   abonelik/fiyat sayfaları ve menüleri gizlenir, eski linkler panele yönlenir.
    ///   Abonelik kodu, paketler ve veritabanındaki talepler olduğu gibi durur.
    /// true: Eski paketli (ücretli) düzen aynen geri gelir. Kod değişikliği gerekmez.
    /// </summary>
    public static class BillingSwitch
    {
        public static bool Enabled { get; set; }
    }
}
