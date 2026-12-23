// Bu lab'da kod yazmayacaksın; bu küçük API'yi Docker'a koyacaksın.
// Uygulama 8080 portunu dinler.
var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.MapGet("/", () => "Merhaba! Docker container'ının içinden cevap veriyorum.");

// Kim olarak çalışıyorum? (root mu, normal kullanıcı mı)
app.MapGet("/kimim", () => new
{
    Kullanici = Environment.UserName,
    Makine = Environment.MachineName,   // container'da bu, container ID'sidir
    Zaman = DateTime.UtcNow
});

app.Run("http://0.0.0.0:8080");
