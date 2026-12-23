namespace Kutuphane.Models;

// ÖRNEK: Bu sınıf hazır. Veritabanında "Yazarlar" tablosu olacak.
// Her özellik (property) bir kolon olur.
public class Yazar
{
    public int Id { get; set; }                     // "Id" adı = otomatik primary key
    public string Ad { get; set; } = null!;
    public List<Kitap> Kitaplar { get; set; } = new(); // Bir yazarın birden çok kitabı olur (1-N)
}
