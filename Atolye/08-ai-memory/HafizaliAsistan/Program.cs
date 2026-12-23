using HafizaliAsistan;
using MongoDB.Driver;

// HAZIR: Sohbet döngüsü. Asıl işi HafizaYoneticisi yapıyor.
var anahtar = Environment.GetEnvironmentVariable("LITELLM_MASTER_KEY") ?? "sk-atolye-1234";
var llm = new LlmIstemcisi("http://localhost:4001", anahtar);

var mongo = new MongoClient("mongodb://localhost:27018").GetDatabase("atolye");
var hafizalar = mongo.GetCollection<UzunSureliBilgi>("hafizalar");

var hafiza = new HafizaYoneticisi(llm, hafizalar, kullaniciId: "emre");

Console.WriteLine("Hafızalı asistan. Komutlar: /hafiza  /ozet  /cikis");
while (true)
{
    Console.Write("\nSen: ");
    var soru = Console.ReadLine();
    if (string.IsNullOrWhiteSpace(soru) || soru == "/cikis") break;

    if (soru == "/hafiza")
    {
        var bilgiler = await hafiza.TumBilgilerAsync();
        Console.WriteLine(bilgiler.Count == 0 ? "(uzun süreli hafıza boş)" : string.Join("\n", bilgiler.Select(b => "- " + b.Icerik)));
        continue;
    }
    if (soru == "/ozet")
    {
        Console.WriteLine($"Özet: {hafiza.Ozet ?? "(yok)"} | Kısa süreli hafızada {hafiza.GecmisMesajSayisi} mesaj");
        continue;
    }

    var mesajlar = await hafiza.BaglamKurAsync(soru);
    var (cevap, girisToken) = await llm.TamamlaAsync(mesajlar);

    Console.WriteLine($"Asistan: {cevap}");
    Console.WriteLine($"   (modele giden: {mesajlar.Count} mesaj, {girisToken} token)");

    await hafiza.KaydetAsync(soru, cevap);
}
