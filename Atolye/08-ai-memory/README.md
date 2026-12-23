# Lab 08: AI Memory (kısa ve uzun süreli hafıza)

**Hedef:** Balık hafızalı bir modele hatırlamayı öğretmek. Kısa süreli hafıza (bu sohbet), özetleme ve uzun süreli hafıza (sohbetler arası, MongoDB'de).

**Süre:** 2 saat · **Gerekenler:** Lab 05 (MongoDB) ve Lab 07 (LiteLLM) bitmiş olmalı. `docker compose up -d mongo litellm`

## Önce kavram

Model **hiçbir şey hatırlamaz.** Her istek sıfırdan başlar. "Hafıza", senin her istekte modele tekrar gönderdiğin metindir. Hafıza yönetimi şu soruya cevaptır: **Sınırlı yere (ve paraya) en faydalı bilgiyi nasıl sığdırırım?**

| Katman | Ne tutar | Ne kadar yaşar | Nerede |
| --- | --- | --- | --- |
| Kısa süreli | Bu sohbetin son mesajları | Program kapanana kadar | `List<LlmMesaj>` (bellek) |
| Özet | Pencereden düşen eski mesajların kısa hâli | Program kapanana kadar | `string` |
| Uzun süreli | "Adı Emre, .NET öğreniyor" gibi kalıcı bilgiler | Kalıcı | MongoDB `hafizalar` |

Dosyalar: `LlmIstemcisi.cs` ve `Program.cs` **hazır.** Sen sadece `HafizaYoneticisi.cs`'i dolduracaksın.

---

## Adım 1: Hafızasız model (sorunu gör)

Hiçbir şey değiştirmeden çalıştır:

```powershell
cd 08-ai-memory/HafizaliAsistan
dotnet run
```

```
Sen: Benim adım Emre ve kırmızıyı severim.
Sen: Benim adım ne?
```

Bilemiyor. Her soru tek başına gidiyor (`modele giden: 2 mesaj`).

## Adım 2: Tüm geçmişi gönder

`KaydetAsync`'te soru ve cevabı `_gecmis`'e ekle. `BaglamKurAsync`'te `_gecmis`'i mesajlara ekle.

Aynı denemeyi yap: artık hatırlıyor. Ama **token sayısını izle:** her soruda büyüyor. 100 mesajlık sohbette her soru için 100 mesaj gönderirsin, para da ona göre gider.

## Adım 3: Kayan pencere (sliding window)

Sadece son `PencereBoyutu` (6) mesajı gönder: `_gecmis.TakeLast(PencereBoyutu)`.

Test: Adını söyle, sonra 4-5 alakasız soru sor, sonra "adım ne?" de. **Unuttu.** Token artık sabit ama eski bilgi kayboldu.

## Adım 4: Özetleme

Pencereden düşen mesajları çöpe atmak yerine **ucuz modelle ("hizli") özetle**:

1. `KaydetAsync`'te `_gecmis.Count > PencereBoyutu * 2` ise
2. Pencerenin dışında kalanları (`_gecmis.Take(_gecmis.Count - PencereBoyutu)`) al
3. "hizli" modele gönder: "Önceki özet: ... Yeni mesajlar: ... Bunları 2-3 cümlelik tek bir özette birleştir."
4. Sonucu `_ozet`'e yaz, eski mesajları `_gecmis`'ten sil (`RemoveRange`)
5. `BaglamKurAsync`'te `_ozet` varsa system mesajının sonuna ekle

Adım 3'teki testi tekrar yap. `/ozet` komutuyla özete bak. Artık hem token sınırlı hem adını hatırlıyor.

## Adım 5: Uzun süreli hafıza

Programı kapatıp açınca her şey gidiyor. Kalıcı bilgiyi MongoDB'ye yaz:

`BilgiCikarAsync`'i doldur. Her cevaptan sonra "hizli" modele sor: "Bu konuşmada kullanıcı hakkında kalıcı bilgi var mı?" Çıkan her `- ...` satırını `UzunSureliBilgi` olarak kaydet. Aynı cümle zaten varsa ekleme.

Test:
1. "Adım Emre, Konya'da yaşıyorum, .NET öğreniyorum." de
2. `/hafiza` yaz: bilgiler orada mı?
3. Programı kapat, tekrar aç, `/hafiza`: hâlâ orada. (MongoDB'de)

**Ama henüz kullanmıyorsun!** Kayıtlı ama modele gitmiyor. Sıradaki adım bu.

## Adım 6: İlgili bilgiyi getir (retrieval)

Her istekte **tüm** bilgileri göndermek yine pahalı. Sadece soruyla **ilgili** olanları gönder.

`IlgiliBilgileriGetirAsync`'i doldur. Basit yöntem: sorudaki 4+ harfli kelimelerden biri bilgide geçiyorsa ilgilidir. Bilgi sayısı 10'dan azsa hepsini döndür.

`BaglamKurAsync`'te bu bilgileri system mesajına "Kullanıcı hakkında bildiklerin:" başlığıyla ekle.

Test: Programı kapat, aç, "Ben neredeyim ve ne öğreniyorum?" diye sor.

**Gerçek sistemlerde:** Kelime eşleştirme yerine **embedding** kullanılır. Metin bir sayı dizisine çevrilir; anlamca yakın cümlelerin sayıları da yakın olur ("araba" ile "otomobil" eşleşir). MongoDB Atlas Vector Search, pgvector, Qdrant bu işi yapar. Basit yöntemi anlayınca embedding'e geçmek kolay.

## Bitirdin mi? Kendine anlat

1. Model neden hatırlamaz, "hafıza" aslında nedir?
2. Tüm geçmişi göndermenin sorunu ne? Sliding window neyi çözer, neyi bozar?
3. Uzun süreli hafızada neden "tüm bilgiler" değil "ilgili bilgiler" gönderilir?

Takıldıysan: `COZUM.md`
