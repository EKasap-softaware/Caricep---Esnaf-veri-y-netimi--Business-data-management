# Lab 11: Claude Code, CLAUDE.md, Skills, MCP ve Markdown

**Hedef:** Claude Code'u kod yazdıran bir makine olarak değil, **öğretmen ve yardımcı** olarak kullanmak. Ona projeyi tanıtmak (CLAUDE.md), tekrar eden işler için tarif vermek (Skill) ve dış sistemlere bağlamak (MCP).

**Süre:** 1-1,5 saat · **Gerekenler:** Claude Code kurulu (`claude --version`), Node.js (`npx --version`), Lab 05'teki Mongo açık.

## Önce kavram

| Kavram | Benzetme | Ne zaman okunur |
| --- | --- | --- |
| **Markdown (.md)** | Biçimli not yazma dili | Bu atölyedeki tüm README'ler Markdown |
| **CLAUDE.md** | Yeni çalışana bırakılan "proje böyle çalışır" notu | **Her** oturumun başında |
| **Skill** | "Şu işi hep böyle yap" tarif kartı | Sadece o iş gerektiğinde |
| **MCP** | Claude'u dış sistemlere bağlayan kablo (USB-C gibi standart) | Claude bir aracı kullanmak istediğinde |

---

## Adım 1: Markdown

Şu an okuduğun dosya Markdown. Bir editörde (VS Code) **ham** hâlini aç ve şunları bul:

| Yazdığın | Görünen |
| --- | --- |
| `# Başlık`, `## Alt başlık` | Başlıklar |
| `**kalın**`, `*italik*` | Vurgu |
| `- madde`, `1. madde` | Listeler |
| `` `kod` `` | Satır içi kod |
| Üç backtick + dil adı | Kod bloğu |
| `\| a \| b \|` satırları | Tablo |
| `[metin](adres)` | Bağlantı |

**Alıştırma:** `11-claude-code/notlarim.md` adında bir dosya aç. Şimdiye kadar öğrendiğin 3 şeyi bir başlık, bir liste, bir tablo ve bir kod bloğuyla yaz. VS Code'da `Ctrl+Shift+V` ile önizle.

## Adım 2: CLAUDE.md ile Claude'u öğretmene çevir

`taslaklar/CLAUDE.taslak.md` dosyasını doldur. **En önemli bölüm "Benimle nasıl çalış"**: Claude'un sana kod yazmak yerine öğretmesini burada istersin.

Atölye **kök klasörüne** `CLAUDE.md` olarak kaydet. Sonra:

```powershell
cd <Atolye klasörü>
claude
```

Dene: "Lab 06'daki Adım 4'te takıldım, exchange'i nasıl tanımlarım?" Kodu doğrudan mı verdi, yoksa ipucu mu? CLAUDE.md'deki kuralları değiştirip farkı gör.

İpucu: Claude Code'da `/init` komutu projeyi tarayıp bir CLAUDE.md taslağı üretir. Önce kendin yaz, sonra `/init` ile karşılaştır.

## Adım 3: İlk Skill'in

Skill bir klasördür; içinde `SKILL.md` dosyası olur. Üstteki `description` satırı Claude'a **bu skill'i ne zaman kullanacağını** söyler.

```powershell
mkdir .claude\skills\lab-kontrol           # atölye kök klasöründe
copy 11-claude-code\taslaklar\SKILL.taslak.md .claude\skills\lab-kontrol\SKILL.md
```

Claude'u yeniden aç ve Lab 04 klasöründeyken "lab'ı bitirdim, kontrol et" de. Ya da doğrudan `/lab-kontrol` yaz.

Skill'i istediğin gibi değiştir: belki her kontrolden sonra "Kendine anlat" sorularını sormasını istersin.

**CLAUDE.md ile Skill farkı:** CLAUDE.md her oturumda okunur (her satırı token harcar). Skill sadece gerektiğinde yüklenir. Uzun ve özel talimatlar skill'e, kısa ve genel kurallar CLAUDE.md'ye.

## Adım 4: MCP, yani Claude'u MongoDB'ye bağlamak

Lab 05'teki notlarını Claude'un doğrudan sorgulayabilmesini sağla:

```powershell
claude mcp add mongodb -- npx -y mongodb-mcp-server --connectionString mongodb://localhost:27018 --readOnly
```

Windows'ta `npx` doğrudan çalışmazsa başına `cmd /c` ekle:

```powershell
claude mcp add mongodb -- cmd /c npx -y mongodb-mcp-server --connectionString mongodb://localhost:27018 --readOnly
```

Claude'u aç, `/mcp` ile bağlantıyı gör. Sonra sor:
- "atolye veritabanında hangi koleksiyonlar var?"
- "notlar koleksiyonunda 'is' etiketli kaç not var?"

Claude sorguyu **kendisi** yazıp çalıştırıyor. `--readOnly` sayesinde sadece okuyabilir, silemez. **Güvenlik kuralı:** MCP sunucularını gerçek/üretim veritabanına değil, yerel kopyaya bağla ve mümkünse salt-okunur ver.

**Ekip için:** `claude mcp add --scope project ...` dersen ayar kök klasördeki `.mcp.json` dosyasına yazılır ve Git ile paylaşılır. `taslaklar/mcp.taslak.json` bu dosyanın örneğidir.

Paket adları ve parametreler zamanla değişebilir; çalışmazsa paketin GitHub sayfasındaki README'ye bak.

## Adım 5: Claude'u doğru kullanmak

Aynı soruyu iki şekilde sor, farkı gör:

| Kötü (öğrenmezsin) | İyi (öğrenirsin) |
| --- | --- |
| "Lab 03'ü yap" | "Lab 03 Adım 4'te Include'u neden kullanıyoruz? Ben yazayım, sen kontrol et." |
| "Hatayı düzelt" | "Bu hata ne anlama geliyor? Düzeltmeyi ben yapacağım." |
| "Kodu yaz" | "Bu metodu yazmadan önce adımları madde madde söyle." |

Faydalı komutlar: `/clear` (sıfırdan başla), `/compact` (uzun sohbeti özetle), `/mcp`, `/memory` (CLAUDE.md'yi düzenle), `Shift+Tab` (plan modu: önce plan, sonra kod).

## Bitirdin mi? Kendine anlat

1. CLAUDE.md ile Skill arasındaki fark ne?
2. MCP ne işe yarar? Neden salt-okunur bağladık?
3. Claude'u öğretmen olarak kullanmak ile kod yazdırmak arasındaki fark ne?

Takıldıysan: `COZUM.md`
