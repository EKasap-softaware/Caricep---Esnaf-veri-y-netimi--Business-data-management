# Caricep

Esnaf ve küçük işletmeler için cari takip: müşteri, firma ve tedarikçi hesapları, veresiye ve tahsilat, giderler, ödeme takvimi, grafikler, Excel ve PDF.

| Klasör | İçerik |
|---|---|
| `ksp1` | Web sitesi ve mobil API |
| `Caricep.Business` | İş kuralları, raporlar, asistan |
| `Caricep.DataAccess` | Veritabanı |
| `Caricep.Entities` | Tablo sınıfları |
| `Caricep.Tests` | Testler |
| `flutter` | Mobil uygulama |
| `veritabani` | Veritabanı bakım dosyaları |
| `langflow` | Asistan kurulumu |

.NET 8 ve SQL Server gerekir. Bağlantı adresi `ksp1/appsettings.json` içindeki `ConnectionStrings:DefaultConnection` ayarındadır.
**Bu dosyayı gerçek şifreyle commit'leme.**

`dotnet test ksp1.sln` testleri çalıştırır.
