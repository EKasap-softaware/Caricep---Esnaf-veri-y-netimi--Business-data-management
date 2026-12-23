# Lab 02: Git ve GitHub

**Hedef:** Kayıt almak (commit), dal açmak (branch), birleştirmek (merge), çakışma (conflict) çözmek ve GitHub'a göndermek.

**Süre:** 1 saat · **Gerekenler:** Git kurulu (`git --version`), bir GitHub hesabı.

## Önce kavram

Git bir **oyun kayıt sistemi** gibidir:
- **commit** = kayıt noktası. İstediğin an geri dönebilirsin.
- **branch** = paralel evren. Ana hikâyeyi bozmadan bir şey denersin.
- **merge** = paralel evreni ana hikâyeye eklemek.
- **GitHub** = kayıtlarının bulut yedeği ve ekip çalışması yeri.

Bir dosya üç yerden geçer:

```
düzenlediğin dosya ──git add──► sahne (staging) ──git commit──► kalıcı geçmiş ──git push──► GitHub
```

---

## Adım 0: Atölyeyi Git deposu yap

Bu lab, **atölyenin kendisini** Git ile yönetmeyi öğretir.

```powershell
cd <Atolye klasörü>
git init
git status          # her şey "untracked" (izlenmiyor)
```

`.gitignore` dosyasını aç. `bin/`, `obj/`, `.env` neden burada? (Cevap: derleme çıktıları ve sırlar Git'e girmez.)

```powershell
git add .
git commit -m "chore: atölye iskeleti"
git log --oneline
```

## Adım 1: Küçük commit'ler

`02-git/hikaye.txt` dosyası oluştur, içine bir cümle yaz.

```powershell
git status          # kırmızı: değişti ama sahnede değil
git add 02-git/hikaye.txt
git status          # yeşil: sahnede
git commit -m "feat: hikayenin ilk cümlesi"
```

İkinci bir cümle ekle. Bu sefer commit atmadan önce `git diff` yaz. Ne gösteriyor?

## Adım 2: Branch aç

```powershell
git switch -c ozellik/mutlu-son
```

`hikaye.txt`'nin **son satırını** "Ve sonsuza dek mutlu yaşadılar." yap, commit at.

```powershell
git switch main         # (veya master) ana dala dön
```

`hikaye.txt`'yi aç. Son satır değişmemiş! Çünkü değişiklik diğer evrende.

## Adım 3: Çakışma (conflict) yarat ve çöz 🔨

Hâlâ `main`'desin. Aynı **son satırı** bu sefer "Ve herkes ağladı." yap, commit at.

Şimdi iki evren aynı satırı farklı değiştirdi:

```powershell
git merge ozellik/mutlu-son
```

Git "CONFLICT" diyecek. `hikaye.txt`'yi aç:

```
<<<<<<< HEAD
Ve herkes ağladı.
=======
Ve sonsuza dek mutlu yaşadılar.
>>>>>>> ozellik/mutlu-son
```

- Üst kısım: senin bulunduğun dal (main)
- Alt kısım: birleştirmeye çalıştığın dal

İşaretleri (`<<<<<<<`, `=======`, `>>>>>>>`) silip istediğin son hâli bırak. Sonra:

```powershell
git add 02-git/hikaye.txt
git commit -m "merge: mutlu son birleştirildi"
git log --oneline --graph
```

Grafikte iki çizginin birleştiğini görmelisin.

## Adım 4: Geri alma

| Durum | Komut |
| --- | --- |
| Dosyayı bozdum, henüz `add` yapmadım | `git restore dosya.txt` |
| `add` yaptım, sahneden çıkarmak istiyorum | `git restore --staged dosya.txt` |
| Commit attım, geri almak istiyorum (güvenli yol) | `git revert <commit-id>` |
| Yarım işi kenara koy | `git stash`, sonra `git stash pop` |

Her birini `hikaye.txt` üzerinde bir kez dene.

## Adım 5: GitHub'a gönder

1. GitHub'da **boş** bir repo aç: `atolye` (README ekleme).
2. GitHub'ın verdiği komutlar:

```powershell
git remote add origin https://github.com/<kullanici-adin>/atolye.git
git branch -M main
git push -u origin main
```

3. GitHub sayfasını yenile. `.env` dosyası **yok** değil mi? Olmamalı.

## Adım 6: Pull Request akışı

Gerçek ekiplerde `main`'e doğrudan yazılmaz:

```powershell
git switch -c ozellik/ikinci-bolum
# hikaye.txt'ye yeni bir paragraf ekle, commit at
git push -u origin ozellik/ikinci-bolum
```

GitHub'da "Compare & pull request" butonuna bas, PR aç, sonra "Merge" de. Bilgisayarında:

```powershell
git switch main
git pull
```

## Commit mesajı kuralı

`tür: kısa açıklama` → `feat:` yeni özellik, `fix:` hata düzeltme, `test:`, `docs:`, `chore:`, `refactor:`

## Bitirdin mi? Kendine anlat

1. `git add` ile `git commit` farkı ne?
2. Conflict neden olur, nasıl çözülür?
3. `.env` neden Git'e girmemeli?

Cevaplar: `COZUM.md`
