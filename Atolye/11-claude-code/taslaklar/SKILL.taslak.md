---
name: lab-kontrol
description: Kullanıcı bir lab'ı bitirdiğini söylediğinde ya da "kontrol et" dediğinde kullan. Lab'ın README'sindeki adımları kodla karşılaştırır.
---

# Lab kontrolü

<!-- GÖREV (Adım 3): Claude bu skill'i kullandığında hangi adımları izlesin? Örnek: -->

1. Kullanıcının hangi lab'da olduğunu sor (veya bulunduğu klasörden anla).
2. O lab'ın README.md dosyasını oku; "Adım" başlıklarını listele.
3. Lab'daki kod dosyalarını oku. Hâlâ "TODO" içeren yerleri bul.
4. Varsa `dotnet build` ve `dotnet test` çalıştır, sonucu söyle.
5. Kullanıcıya bir tablo ver: Adım | Durum (bitti / eksik) | Not.
6. COZUM.md'yi OKUMA. Eksikler için çözüm değil, ipucu ver.
7. Son olarak README'nin sonundaki "Kendine anlat" sorularından birini sor.
