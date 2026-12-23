# Lab 02 Çözüm

## Adım 1: `git diff` ne gösteriyor?
Son commit'ten beri değişen satırları: `+` eklenen, `-` silinen.

## Kendine anlat cevapları
1. `add` değişikliği bir sonraki kayda **hazırlar** (sahneye koyar). `commit` sahnedekileri **kalıcı kayda** çevirir. Böylece 5 dosya değiştirip sadece 2'sini commit'leyebilirsin.
2. İki dal aynı dosyanın aynı satırını farklı değiştirince Git hangisinin doğru olduğunu bilemez. Dosyayı açar, işaretleri silip doğru hâli bırakırsın, `add` + `commit` yaparsın.
3. İçinde şifre ve API anahtarı var. GitHub'a giden şey geçmişte kalır; silsen bile eski commit'lerden bulunabilir. Yanlışlıkla gönderdiysen **anahtarı hemen iptal edip yenisini üret.**

## Sık hatalar
- `fatal: not a git repository` → `git init` yapılmamış ya da yanlış klasördesin.
- `rejected ... fetch first` → GitHub'da senin bilgisayarında olmayan commit var. Önce `git pull`, sonra `git push`.
- `main` yerine `master` → Eski Git sürümleri ana dala `master` der. `git branch -M main` ile adını değiştirebilirsin.
