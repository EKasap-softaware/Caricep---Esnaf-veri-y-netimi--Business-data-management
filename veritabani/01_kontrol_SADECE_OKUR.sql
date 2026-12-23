/* CARICEP - KONTROL. Sadece okur, hicbir seyi degistirmez.
   Tablolarin dbo disinda bir semadaysa asagidaki "dbo." kisimlarini kendi semanla degistir. */

-- 1) Bakiyesi hareketleriyle tutmayan cariler (bos gelmesi beklenir)
SELECT c.Id, c.OwnerAdminId, c.Ad, c.Borc, h.OlmasiGerekenBorc, c.Alacak, h.OlmasiGerekenAlacak
FROM dbo.Cariler c
OUTER APPLY (
    SELECT
        ISNULL(SUM(CASE WHEN i.IslemTuru IN (N'Satis', N'BorcEkle', N'Odeme') THEN i.Tutar END), 0) AS OlmasiGerekenBorc,
        ISNULL(SUM(CASE WHEN i.IslemTuru IN (N'Tahsilat', N'Alis') THEN i.Tutar END), 0) AS OlmasiGerekenAlacak
    FROM dbo.CariIslemler i WHERE i.CariId = c.Id
) h
WHERE c.Borc <> h.OlmasiGerekenBorc OR c.Alacak <> h.OlmasiGerekenAlacak
ORDER BY c.OwnerAdminId, c.Id;

-- 2) Ayni numarayi paylasan yonetici ve kullanici hesaplari (bos gelmesi beklenir).
--    Satir gelirse bu iki hesap ayni cari, hareket ve giderleri gorur.
SELECT a.Id, a.KullaniciAdi AS YoneticiHesabi, u.Username AS KullaniciHesabi,
       (SELECT COUNT(*) FROM dbo.Cariler c WHERE c.OwnerAdminId = a.Id) AS OrtakCariSayisi
FROM dbo.Admins a
INNER JOIN dbo.Users u ON u.Id = a.Id
ORDER BY a.Id;
