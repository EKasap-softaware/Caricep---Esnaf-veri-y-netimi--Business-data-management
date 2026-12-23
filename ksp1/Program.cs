using ksp1.Models;
using ksp1.Models.ApiResponses;
using ksp1.Hubs;
using ksp1.Infrastructure;
using ksp1.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);
var secureCookiePolicy = builder.Environment.IsDevelopment()
    ? CookieSecurePolicy.SameAsRequest
    : CookieSecurePolicy.Always;
builder.Services.AddHttpClient();
builder.Services.AddSignalR();
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("auth", context =>
    {
        var key = context.Connection.RemoteIpAddress?.ToString()
            ?? context.Request.Headers.Host.ToString()
            ?? "anonymous";

        return RateLimitPartition.GetFixedWindowLimiter(key, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 8,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0,
            AutoReplenishment = true
        });
    });

    // Yapay zeka her istekte para yazar: arka arkaya 20 istek, sonra 2 dakikada bir yeni hak (günde en çok ~740).
    options.AddPolicy("asistan", context => RateLimitPartition.GetTokenBucketLimiter(
        context.User.FindFirst("AccountTable")?.Value + ":" + context.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value,
        _ => new TokenBucketRateLimiterOptions { TokenLimit = 20, TokensPerPeriod = 1, ReplenishmentPeriod = TimeSpan.FromMinutes(2), QueueLimit = 0, AutoReplenishment = true }));
});

builder.Services.AddControllersWithViews(options => options.ModelBinderProviders.Insert(0, new DecimalBinderProvider()))
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNamingPolicy = null;
        options.JsonSerializerOptions.WriteIndented = true;
    });

builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromHours(12);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = secureCookiePolicy;
});

// Abonelik şalteri: false = abonelik pasif, herkes ücretsiz ve sınırsız (bkz. Services/Billing/BillingSwitch.cs)
ksp1.Services.Billing.BillingSwitch.Enabled = builder.Configuration.GetValue<bool>("Billing:Enabled");

var defaultConnection = builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(defaultConnection))
{
    throw new InvalidOperationException("ConnectionStrings:DefaultConnection ayarlanmadan uygulama baslatilamaz.");
}

using (var schemaLog = LoggerFactory.Create(logging => logging.AddConsole()))
{
    SchemaGuard.Apply(defaultConnection, schemaLog.CreateLogger("SchemaGuard"));
}

builder.Services.AddDbContextPool<Context>(options =>
    options.UseSqlServer(defaultConnection));

builder.Services.AddSingleton<IRabbitMqPublisher, RabbitMqPublisher>();
builder.Services.AddHostedService<VeriBakimService>();
builder.Services.AddScoped<ksp1.Services.Reports.ReportBuilder>();
builder.Services.AddScoped<ksp1.Services.Assistant.AsistanAbonelik>();
builder.Services.AddHttpClient<ksp1.Services.Assistant.AsistanService>(client => client.Timeout = TimeSpan.FromSeconds(45));
builder.Services.AddSingleton<IAdminMessageStore, FileAdminMessageStore>();
builder.Services.AddScoped<IRealtimeEventService, RealtimeEventService>();
builder.Services.AddSingleton<ksp1.Services.Trades.ITradeCatalog, ksp1.Services.Trades.TradeCatalog>();
builder.Services.AddScoped<ksp1.Services.Trades.IActiveTradeResolver, ksp1.Services.Trades.ActiveTradeResolver>();
builder.Services.AddSingleton<ksp1.Services.Email.IEmailSender, ksp1.Services.Email.ConfigurableEmailSender>();
builder.Services.AddScoped<ksp1.Services.Billing.IPaymentGateway, ksp1.Services.Billing.DeferredBankPaymentGateway>();
builder.Services.AddSingleton<ksp1.Services.Billing.IPlanCatalog, ksp1.Services.Billing.PlanCatalog>();
builder.Services.AddScoped<ksp1.Services.Billing.IPlanResolver, ksp1.Services.Billing.PlanResolver>();
builder.Services.AddScoped<ksp1.Services.Billing.IPlanGuard, ksp1.Services.Billing.PlanGuard>();
builder.Services.AddAntiforgery(options =>
{
    options.HeaderName = "RequestVerificationToken";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = secureCookiePolicy;
});

builder.Services.AddCors(options =>
{
    options.AddPolicy("CaricepCors", policyBuilder =>
    {
        var configuredOrigins = builder.Configuration
            .GetSection("Security:AllowedCorsOrigins")
            .Get<string[]>()?
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .ToArray() ?? Array.Empty<string>();

        if (configuredOrigins.Length > 0)
        {
            policyBuilder
                .WithOrigins(configuredOrigins)
                .AllowAnyMethod()
                .AllowAnyHeader()
                .AllowCredentials();
        }
        else
        {
            policyBuilder
                .WithOrigins("https://caricep.com.tr", "https://www.caricep.com.tr")
                .AllowAnyMethod()
                .AllowAnyHeader()
                .AllowCredentials();
        }
    });
});

var keysFolder = Path.Combine(builder.Environment.ContentRootPath, "App_Data", "Keys");
Directory.CreateDirectory(keysFolder);

builder.Services.AddDataProtection()
    .PersistKeysToFileSystem(new DirectoryInfo(keysFolder))
    .SetApplicationName("Caricep");

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "Caricep.MobileAuth";
        options.Cookie.Path = "/";
        options.LoginPath = "/giris";
        options.AccessDeniedPath = "/giris";
        options.ExpireTimeSpan = TimeSpan.FromDays(30);
        options.SlidingExpiration = true;
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.SecurePolicy = secureCookiePolicy;
        options.Events.OnRedirectToLogin = context =>
        {
            if (context.Request.Path.StartsWithSegments("/api"))
            {
                return WriteApiErrorAsync(
                    context.Response,
                    StatusCodes.Status401Unauthorized,
                    "Oturum suresi doldu. Lutfen tekrar giris yapin.");
            }

            context.Response.Redirect(context.RedirectUri);
            return Task.CompletedTask;
        };
        options.Events.OnRedirectToAccessDenied = context =>
        {
            if (context.Request.Path.StartsWithSegments("/api"))
            {
                return WriteApiErrorAsync(
                    context.Response,
                    StatusCodes.Status403Forbidden,
                    "Bu islem icin yetkiniz yok.");
            }

            context.Response.Redirect(context.RedirectUri);
            return Task.CompletedTask;
        };
    });

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.UseStaticFiles();

app.UseRouting();

app.Use(async (context, next) =>
{
    var path = context.Request.Path.Value;

    if (string.Equals(path, "/Login/Login", StringComparison.OrdinalIgnoreCase))
    {
        context.Response.Redirect("/giris", permanent: true);
        return;
    }

    if (string.Equals(path, "/Login/Register", StringComparison.OrdinalIgnoreCase))
    {
        context.Response.Redirect("/kayit", permanent: true);
        return;
    }

    if (path?.StartsWith("/Login/", StringComparison.OrdinalIgnoreCase) == true)
    {
        context.Response.StatusCode = StatusCodes.Status404NotFound;
        return;
    }

    await next();
});

app.Use(async (context, next) =>
{
    context.Response.Headers.TryAdd("X-Content-Type-Options", "nosniff");
    context.Response.Headers.TryAdd("X-Frame-Options", "DENY");
    context.Response.Headers.TryAdd("Referrer-Policy", "strict-origin-when-cross-origin");
    context.Response.Headers.TryAdd("Permissions-Policy", "camera=(), microphone=(self), geolocation=()");
    if (context.Request.Path.StartsWithSegments("/giris") || context.Request.Path.StartsWithSegments("/kayit"))
    {
        context.Response.Headers.TryAdd("Cache-Control", "no-store, no-cache, max-age=0");
        context.Response.Headers.TryAdd("Pragma", "no-cache");
    }

    if (!context.Response.Headers.ContainsKey("Content-Security-Policy"))
    {
        context.Response.Headers.Append(
            "Content-Security-Policy",
            "default-src 'self'; " +
            "script-src 'self' 'unsafe-inline' https://code.jquery.com https://cdn.jsdelivr.net https://cdnjs.cloudflare.com; " +
            "style-src 'self' 'unsafe-inline' https://cdn.jsdelivr.net https://cdnjs.cloudflare.com https://fonts.googleapis.com; " +
            "font-src 'self' https://fonts.gstatic.com https://cdnjs.cloudflare.com data:; " +
            "img-src 'self' data: blob:; " +
            "connect-src 'self' wss: https://caricep.com.tr https://www.caricep.com.tr; " +
            "frame-ancestors 'none'; " +
            "base-uri 'self'; " +
            "form-action 'self'");
    }

    await next();
});
app.UseCors("CaricepCors");
app.UseSession();
app.UseAuthentication();
app.UseRateLimiter();
app.UseAuthorization();

app.MapControllers();
app.MapHub<AppEventHub>("/hubs/app-events");
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Marketing}/{action=Index}/{id?}");

app.Run();

static Task WriteApiErrorAsync(HttpResponse response, int statusCode, string message)
{
    response.StatusCode = statusCode;
    response.ContentType = "application/json; charset=utf-8";

    var body = JsonSerializer.Serialize(new ApiResponse<object?>
    {
        Success = false,
        Message = message,
        Data = null,
        StatusCode = statusCode
    }, new JsonSerializerOptions
    {
        PropertyNamingPolicy = null
    });

    return response.WriteAsync(body);
}
