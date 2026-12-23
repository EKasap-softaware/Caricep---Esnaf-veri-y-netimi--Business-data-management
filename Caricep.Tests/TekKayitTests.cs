using System.Security.Claims;
using System.Text;
using ksp1.Infrastructure;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Routing;

namespace Caricep.Tests;

public class TekKayitTests
{
    private int _kayit;

    private async Task<IActionResult?> Gonder(string user, string body, bool basarili = true)
    {
        var http = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim(ClaimTypes.NameIdentifier, user) }, "test"))
        };
        http.Request.Path = "/Home/AddIslem";
        http.Request.ContentType = "application/json";
        http.Request.Body = new MemoryStream(Encoding.UTF8.GetBytes(body));
        var action = new ActionContext(http, new RouteData(), new ActionDescriptor());
        var filters = new List<IFilterMetadata>();
        var context = new ResourceExecutingContext(action, filters, new List<IValueProviderFactory>());
        IActionResult? result = null;
        await new TekKayitAttribute().OnResourceExecutionAsync(context, async () =>
        {
            Interlocked.Increment(ref _kayit);
            await Task.Delay(50);
            result = new JsonResult(new { success = basarili });
            return new ResourceExecutedContext(action, filters) { Result = result };
        });
        return context.Result ?? result;
    }

    [Fact]
    public async Task Ayni_anda_10_kez_basinca_tek_kayit_olusur()
    {
        var body = Guid.NewGuid().ToString();
        var results = await Task.WhenAll(Enumerable.Range(0, 10).Select(_ => Gonder("1", body)));
        Assert.Equal(1, _kayit);
        Assert.All(results, x => Assert.IsType<JsonResult>(x));
    }

    [Fact]
    public async Task Farkli_kullanici_veya_farkli_tutar_engellenmez()
    {
        var body = Guid.NewGuid().ToString();
        await Gonder("1", body);
        await Gonder("2", body);
        await Gonder("1", body + "0");
        Assert.Equal(3, _kayit);
    }

    [Fact]
    public async Task Basarisiz_istek_hemen_tekrar_denenebilir()
    {
        var body = Guid.NewGuid().ToString();
        await Gonder("1", body, basarili: false);
        await Gonder("1", body);
        Assert.Equal(2, _kayit);
    }
}
