using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace NotDefteri;

// MongoDB'de "notlar" koleksiyonundaki bir BELGE (document).
// SQL'deki gibi sabit tablo yok: bir nota yeni bir alan eklemek için migration gerekmez.
public class Not
{
    [BsonId]                                    // MongoDB'nin _id alanı
    [BsonRepresentation(BsonType.ObjectId)]     // string olarak tut, Mongo'da ObjectId olarak sakla
    public string? Id { get; set; }

    public string Baslik { get; set; } = null!;
    public string Icerik { get; set; } = null!;
    public List<string> Etiketler { get; set; } = new();   // dizi: SQL'de ayrı tablo gerekirdi!
    public bool Onemli { get; set; }
    public DateTime Olusturulma { get; set; } = DateTime.UtcNow;
}
