using MongoDB.Driver;

namespace HafizaliAsistan;

// Bu lab'ın kalbi. Modele HER istekte "hatırlaması gerekenleri" bu sınıf hazırlar.
public class HafizaYoneticisi(LlmIstemcisi llm, IMongoCollection<UzunSureliBilgi> uzunSureli, string kullaniciId)
{
    private const string Sistem = "Sen yardımsever bir asistansın. Türkçe ve kısa cevap ver.";

    public const int PencereBoyutu = 6;   // kısa süreli hafızada en fazla kaç mesaj tutulsun?

    private readonly List<LlmMesaj> _gecmis = new();   // KISA SÜRELİ hafıza (sadece bu oturum)
    private string? _ozet;                              // eski mesajların özeti

    // Her soru gelince çağrılır: modele gönderilecek mesaj listesini kurar.
    public Task<List<LlmMesaj>> BaglamKurAsync(string soru)
    {
        var mesajlar = new List<LlmMesaj> { new("system", Sistem) };

        // GÖREV (Adım 2): Geçmişi ekle -> mesajlar.AddRange(_gecmis);
        // GÖREV (Adım 3): Geçmişin TAMAMI değil, sadece son PencereBoyutu mesaj eklensin.
        //   İpucu: _gecmis.TakeLast(PencereBoyutu)
        // GÖREV (Adım 4): _ozet doluysa system mesajına "Önceki konuşmanın özeti: ..." diye ekle.
        // GÖREV (Adım 6): İlgili uzun süreli bilgileri system mesajına ekle (IlgiliBilgileriGetirAsync).

        mesajlar.Add(new("user", soru));
        return Task.FromResult(mesajlar);
    }

    // Her cevaptan sonra çağrılır.
    public Task KaydetAsync(string soru, string cevap)
    {
        // GÖREV (Adım 2): Soru ve cevabı _gecmis'e ekle (user ve assistant rolleriyle).
        // GÖREV (Adım 4): _gecmis.Count > PencereBoyutu * 2 olunca ÖZETLE:
        //   - pencerenin dışında kalan eski mesajları al
        //   - "hizli" modele "bunu 2-3 cümleyle özetle" de (eski _ozet'i de ver)
        //   - sonucu _ozet'e yaz, eski mesajları _gecmis'ten sil
        // GÖREV (Adım 5): Uzun süreli bilgi çıkar ve MongoDB'ye kaydet (BilgiCikarAsync).
        return Task.CompletedTask;
    }

    // GÖREV (Adım 5): Son soru-cevaptan kullanıcı hakkında kalıcı bilgi çıkar.
    //   "hizli" modele şunu sor: "Bu konuşmada kullanıcı hakkında kalıcı olarak hatırlanmaya değer
    //   bilgi var mı? Her birini '- ' ile başlayan tek satır olarak yaz. Yoksa sadece YOK yaz."
    //   '- ' ile başlayan her satırı UzunSureliBilgi olarak kaydet (aynısı zaten varsa kaydetme).
    private Task BilgiCikarAsync(string soru, string cevap) => Task.CompletedTask;

    // GÖREV (Adım 6): Soruyla İLGİLİ bilgileri getir.
    //   Basit yöntem: sorudaki kelimeler (4+ harf) bilginin içinde geçiyorsa ilgilidir.
    //   Bilgi sayısı azsa (10'dan az) hepsini döndürmek de olur.
    private Task<List<UzunSureliBilgi>> IlgiliBilgileriGetirAsync(string soru)
        => Task.FromResult(new List<UzunSureliBilgi>());

    // /hafiza komutu için: kayıtlı tüm uzun süreli bilgiler
    public Task<List<UzunSureliBilgi>> TumBilgilerAsync()
        => uzunSureli.Find(b => b.KullaniciId == kullaniciId).ToListAsync();

    public string? Ozet => _ozet;
    public int GecmisMesajSayisi => _gecmis.Count;
}
