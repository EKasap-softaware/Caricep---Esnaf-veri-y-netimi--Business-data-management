# Lab 04: Unit Test

**Hedef:** Kodunun doğru çalıştığını otomatik kanıtlayan testler yazmak, sahte nesne (mock) kullanmak ve bir hatayı testle yakalamak.

**Süre:** 1-1,5 saat · **Gerekenler:** Sadece .NET. Docker gerekmez.

## Önce kavram

Unit test bir **kalite kontrolcüdür**: "Bu metoda şunu verirsem şunu döndürmeli" der ve bunu her seferinde otomatik kontrol eder.

Her test 3 bölümdür (**AAA**):
- **Arrange:** Hazırla (nesneleri oluştur)
- **Act:** Çalıştır (test ettiğin metodu çağır)
- **Assert:** Doğrula (sonuç beklediğin gibi mi?)

**Mock nedir?** `SepetServisi` bir `IIndirimServisi`'ne ihtiyaç duyuyor. Gerçeği belki bir veritabanına bağlanıyor. Testte veritabanı istemeyiz; **sahte** bir tane veririz ve ona "YUZDE10 sorulursa 10 de" diye öğretiriz. Bu, **Moq** kütüphanesinin işi.

---

## Adım 0: Çalıştır

```powershell
cd 04-unit-test/Magaza.Tests
dotnet test
```

1 test geçmeli (yeşil). `Magaza/SepetServisi.cs` dosyasını oku; ne yaptığını anla.

## Adım 1: Örnek testi boz 🔨

`SepetServisiTests.cs`'deki örnek testte `Be(80m)`'i `Be(81m)` yap. `dotnet test`. Hata mesajını oku: "Expected sonuc to be 81, but found 80". Geri düzelt.

**Ders:** Test kırmızıya dönünce, mesaj sana **ne beklendiğini ve ne geldiğini** söyler.

## Adım 2: Hata fırlatma testi

Adet 0 olan ürün eklenirse `ArgumentException` fırlatılmalı. Testi yaz.

## Adım 3: Theory (bir test, birden çok girdi)

Kargo kuralı: 500 TL ve üstü bedava, altı 49,90 TL. Sınırları test et: 499,99 / 500 / 1000.

**Neden sınır değerleri?** Hatalar en çok sınırlarda olur (`>` yerine `>=` yazmak gibi).

## Adım 4: Mock ile indirim

```csharp
var indirim = new Mock<IIndirimServisi>();
indirim.Setup(x => x.IndirimOraniGetir("YUZDE10")).Returns(10);
var sepet = new SepetServisi(indirim.Object);
```

100 TL'lik bir sepet `Toplam("YUZDE10")` için 90 dönmeli.

## Adım 5: "Çağrılmadı" testi

Kupon kodu verilmezse indirim servisine hiç gidilmemeli (gereksiz veritabanı çağrısı olmasın). `Verify(..., Times.Never)` kullan.

## Adım 6: Hata avı 🐛

`SepetServisi.Toplam` metodunda gizli bir hata var. Kupon sistemi yanlışlıkla %150 indirim dönerse ne olur?

1. **Önce testi yaz:** "İndirim %100'den büyükse toplam 0 olmalı, negatif olmamalı."
2. `dotnet test` → kırmızı. Hatayı **kanıtladın**.
3. Şimdi `SepetServisi.cs`'i düzelt.
4. `dotnet test` → yeşil.

Bu sıra (önce kırmızı test, sonra düzeltme) profesyonellerin bug düzeltme yöntemidir. O hata bir daha asla geri gelemez, çünkü test bekçilik yapar.

## Adım 7 (bonus): Coverage

```powershell
dotnet test --collect:"XPlat Code Coverage"
```

`TestResults` klasöründe bir rapor oluşur. Kodun yüzde kaçı testlerle kapsanıyor?

## Bitirdin mi? Kendine anlat

1. AAA nedir?
2. Mock'u neden kullanırız? Olmasaydı ne olurdu?
3. Bir bug bulunca neden önce test yazarız?

Takıldıysan: `COZUM.md`
