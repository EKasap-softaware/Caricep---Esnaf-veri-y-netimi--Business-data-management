using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace HafizaliAsistan;

// Uzun süreli hafızadaki tek bir bilgi. Örn: "Kullanıcının adı Emre."
// MongoDB'de "hafizalar" koleksiyonunda durur; program kapansa da kaybolmaz.
public class UzunSureliBilgi
{
    [BsonId, BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }
    public string KullaniciId { get; set; } = null!;
    public string Icerik { get; set; } = null!;
    public DateTime Olusturulma { get; set; } = DateTime.UtcNow;
}
