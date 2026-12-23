using ClosedXML.Excel;
using ksp1.Infrastructure;
using ksp1.Models;
using ksp1.Services.Assistant;
using ksp1.Services.Reports;

namespace Caricep.Tests;

public class AsistanVeRaporTests
{
    private static readonly (int, string)[] Cariler = { (1, "Ahmet Şahin"), (2, "Ahmet Usta"), (3, "Hüseyin Çağlar"), (4, "Işık Kafe"), (5, "Ahmet") };

    [Theory]
    [InlineData("huseyin", new[] { 3 })]
    [InlineData("ÇAĞLAR", new[] { 3 })]
    [InlineData("isik kafe", new[] { 4 })]
    [InlineData("Ahmet Usta", new[] { 2 })]
    [InlineData("Ahmet", new[] { 5 })]
    [InlineData("met", new int[0])]
    [InlineData("?", new int[0])]
    public void Isim_eslesir(string aranan, int[] beklenen) => Assert.Equal(beklenen, AsistanService.Esles(Cariler, aranan));

    [Fact]
    public void Komut_kod_blogu_icinden_de_okunur()
    {
        var komut = AsistanService.KomutOku("```json\n{\"niyet\":\"satis\",\"cari\":\"Ahmet\",\"tutar\":\"500.5\"}\n```");
        Assert.Equal(("satis", "Ahmet", 500.5m), (komut!.Niyet, komut.Cari, komut.Tutar!.Value));
        Assert.Null(AsistanService.KomutOku("anlamadım"));
        Assert.Null(AsistanService.KomutOku("{bozuk}"));
    }

    [Theory]
    [InlineData("12.50", "12.5")]
    [InlineData("12,50", "12.5")]
    [InlineData("1.250,75", "1250.75")]
    [InlineData("500", "500")]
    public void Tutar_dilden_bagimsiz_okunur(string girilen, string beklenen)
    {
        Assert.True(DecimalBinder.TryRead(girilen, out var value));
        Assert.Equal(decimal.Parse(beklenen, System.Globalization.CultureInfo.InvariantCulture), value);
    }

    [Fact]
    public void Excel_ve_pdf_olusur_formul_calismaz()
    {
        var table = new ReportTable
        {
            Title = "Deneme", ShopName = "Işık Çığ Şöğü",
            Columns = new ReportColumn[] { new("Ad"), new("Tutar", ColumnKind.Money), new("Tarih", ColumnKind.Date) }
        };
        table.Rows.Add(new object?[] { "=1+1", 1250.5m, new DateTime(2026, 12, 23) });
        using var book = new XLWorkbook(new MemoryStream(ExcelExporter.Build(table)));
        var cell = book.Worksheet(1).CellsUsed().Single(x => x.GetString() == "=1+1");
        Assert.False(cell.HasFormula);
        Assert.Equal(1250.5, cell.CellRight().GetDouble());
        Assert.StartsWith("%PDF", System.Text.Encoding.ASCII.GetString(PdfExporter.Build(table), 0, 4));
    }
}

public class AsistanTalimatTests
{
    [Fact]
    public void Langflow_akisi_ve_dogrudan_baglanti_ayni_talimati_kullanir()
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(root!.FullName, "ksp1.sln")))
        {
            root = root.Parent;
        }

        string Read(params string[] path) => File.ReadAllText(Path.Combine(path.Prepend(root.FullName).ToArray()));
        using var flow = System.Text.Json.JsonDocument.Parse(Read("langflow", "caricep-asistan.json"));
        var prompt = flow.RootElement.GetProperty("data").GetProperty("nodes").EnumerateArray()
            .Select(x => x.GetProperty("data"))
            .Single(x => x.GetProperty("type").GetString() == "LanguageModelComponent")
            .GetProperty("node").GetProperty("template").GetProperty("system_message").GetProperty("value").GetString()!;
        static string Normal(string text) => text.Replace("\r\n", "\n").Trim();
        Assert.Equal(Normal(Read("Caricep.Business", "Assistant", "talimat.txt")), Normal(prompt));
    }
}
