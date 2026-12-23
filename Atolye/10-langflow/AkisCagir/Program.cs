using System.Net.Http.Json;
using System.Text.Json;

// LangFlow'da kurduğun akışı C#'tan çağırır.
const string LangFlowAdres = "http://localhost:7861";

// GÖREV (Adım 5): Bu iki değeri LangFlow arayüzünden al.
//   FlowId:  akışı aç -> sağ üstte "Share" / "API access" -> URL'deki /run/ sonrasındaki kimlik
//   ApiKey:  Ayarlar (Settings) -> "Langflow API Keys" -> Yeni anahtar
const string FlowId = "BURAYA-FLOW-ID";
const string ApiKey = "BURAYA-API-KEY";

// GÖREV (Adım 5): HttpClient oluştur, "x-api-key" başlığını ekle.
// TODO

Console.WriteLine("Akışa soru sor (çıkmak için boş Enter):");
while (true)
{
    Console.Write("> ");
    var soru = Console.ReadLine();
    if (string.IsNullOrWhiteSpace(soru)) break;

    // GÖREV (Adım 5): POST /api/v1/run/{FlowId}
    //   Gövde: { "input_value": soru, "input_type": "chat", "output_type": "chat" }
    // GÖREV (Adım 5): Cevabı oku. Yol genelde:
    //   outputs[0].outputs[0].results.message.text
    //   (Emin değilsen önce ham JSON'u yazdır ve yolu kendin bul.)
}
