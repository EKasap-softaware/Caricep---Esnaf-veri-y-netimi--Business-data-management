# Lab 08 Çözüm

> Önce kendin dene. 15 dakika takılmadan buraya bakma.

Bu kod gerçek bir MongoDB ve sahte bir LLM ile çalıştırılarak denendi.

## HafizaYoneticisi.cs
```csharp
using MongoDB.Driver;

namespace HafizaliAsistan;

public class HafizaYoneticisi(LlmIstemcisi llm, IMongoCollection<UzunSureliBilgi> uzunSureli, string kullaniciId)
{
    private const string Sistem = "Sen yardımsever bir asistansın. Türkçe ve kısa cevap ver.";

    public const int PencereBoyutu = 6;

    private readonly List<LlmMesaj> _gecmis = new();
    private string? _ozet;

    public async Task<List<LlmMesaj>> BaglamKurAsync(string soru)
    {
        var sistem = Sistem;

        // Adım 6: ilgili uzun süreli bilgiler
        var bilgiler = await IlgiliBilgileriGetirAsync(soru);
        if (bilgiler.Count > 0)
            sistem += "\n\nKullanıcı hakkında bildiklerin:\n" + string.Join("\n", bilgiler.Select(b => "- " + b.Icerik));

        // Adım 4: özet
        if (_ozet is not null)
            sistem += "\n\nÖnceki konuşmanın özeti: " + _ozet;

        var mesajlar = new List<LlmMesaj> { new("system", sistem) };

        // Adım 2 + 3: sadece son PencereBoyutu mesaj
        mesajlar.AddRange(_gecmis.TakeLast(PencereBoyutu));

        mesajlar.Add(new("user", soru));
        return mesajlar;
    }

    public async Task KaydetAsync(string soru, string cevap)
    {
        // Adım 2
        _gecmis.Add(new("user", soru));
        _gecmis.Add(new("assistant", cevap));

        // Adım 4: pencere dışında çok mesaj biriktiyse özetle
        if (_gecmis.Count > PencereBoyutu * 2)
            await OzetleAsync();

        // Adım 5
        await BilgiCikarAsync(soru, cevap);
    }

    private async Task OzetleAsync()
    {
        var eskiSayisi = _gecmis.Count - PencereBoyutu;
        var eskiler = _gecmis.Take(eskiSayisi).ToList();

        var metin = string.Join("\n", eskiler.Select(m => $"{m.Rol}: {m.Icerik}"));
        var istek = new List<LlmMesaj>
        {
            new("system", "Konuşmaları özetleyen bir yardımcısın. Önemli bilgileri (isimler, tercihler, kararlar) mutlaka koru."),
            new("user", $"Önceki özet: {_ozet ?? "(yok)"}\n\nYeni mesajlar:\n{metin}\n\nBunları 2-3 cümlelik tek bir özette birleştir.")
        };

        var (ozet, _) = await llm.TamamlaAsync(istek, model: "hizli");
        _ozet = ozet.Trim();
        _gecmis.RemoveRange(0, eskiSayisi);
    }

    private async Task BilgiCikarAsync(string soru, string cevap)
    {
        var istek = new List<LlmMesaj>
        {
            new("system", "Kullanıcı hakkında kalıcı bilgileri (ad, şehir, meslek, tercihler, hedefler) çıkaran bir yardımcısın."),
            new("user",
                $"Kullanıcı: {soru}\nAsistan: {cevap}\n\n" +
                "Bu konuşmada kullanıcı hakkında kalıcı olarak hatırlanmaya değer bilgi var mı? " +
                "Her birini '- ' ile başlayan kısa tek bir cümle olarak yaz. Yoksa sadece YOK yaz.")
        };

        var (sonuc, _) = await llm.TamamlaAsync(istek, model: "hizli");

        var yeniler = sonuc.Split('\n')
            .Select(s => s.Trim())
            .Where(s => s.StartsWith("- "))
            .Select(s => s[2..].Trim())
            .Where(s => s.Length > 0);

        var mevcut = (await TumBilgilerAsync()).Select(b => b.Icerik).ToHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (var bilgi in yeniler)
        {
            if (mevcut.Contains(bilgi)) continue;   // aynısı varsa ekleme
            await uzunSureli.InsertOneAsync(new UzunSureliBilgi { KullaniciId = kullaniciId, Icerik = bilgi });
            mevcut.Add(bilgi);
            Console.WriteLine($"   [hafızaya eklendi] {bilgi}");
        }
    }

    private async Task<List<UzunSureliBilgi>> IlgiliBilgileriGetirAsync(string soru)
    {
        var hepsi = await TumBilgilerAsync();
        if (hepsi.Count < 10) return hepsi;   // az bilgi varsa hepsini ver

        var kelimeler = soru.ToLowerInvariant()
            .Split(' ', ',', '.', '?', '!')
            .Where(k => k.Length >= 4)
            .ToList();

        return hepsi
            .Select(b => new { Bilgi = b, Puan = kelimeler.Count(k => b.Icerik.ToLowerInvariant().Contains(k)) })
            .Where(x => x.Puan > 0)
            .OrderByDescending(x => x.Puan)
            .Take(5)
            .Select(x => x.Bilgi)
            .ToList();
    }

    public Task<List<UzunSureliBilgi>> TumBilgilerAsync()
        => uzunSureli.Find(b => b.KullaniciId == kullaniciId).ToListAsync();

    public string? Ozet => _ozet;
    public int GecmisMesajSayisi => _gecmis.Count;
}
```

## Beklenen davranış

| Adım | `modele giden` mesaj sayısı | Ne olur |
| --- | --- | --- |
| 1 (hafızasız) | Hep 2 | Adını hatırlamaz |
| 2 (tüm geçmiş) | 2, 4, 6, 8, 10... sürekli artar | Hatırlar ama token şişer |
| 3 (pencere) | En fazla 8 (system + 6 + soru) | Token sabit, eski bilgi unutulur |
| 4 (özet) | En fazla 8 | Token sabit, eski bilgi özette yaşar |
| 5-6 (uzun süreli) | En fazla 8 | Program kapanıp açılsa da adını bilir |

## Kendine anlat cevapları

1. Model durumsuzdur (stateless): her istek bağımsızdır. "Hafıza", her istekte modele yeniden gönderdiğimiz metindir.
2. Tüm geçmiş her istekte gönderildiği için token, maliyet ve gecikme sürekli artar; sonunda modelin okuyabileceği sınırı da aşar. Sliding window token'ı sabitler ama pencereden düşen bilgiyi tamamen unutturur. Özetleme bu kaybı azaltır.
3. Hem maliyet (her token ücretli) hem kalite: alakasız bilgi modelin dikkatini dağıtır. İlgili olanı seçmeye **retrieval** denir; gerçek sistemlerde embedding (anlamsal arama) ile yapılır.
