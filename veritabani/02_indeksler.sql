/* CARICEP - HIZLANDIRMA INDEKSLERI
   Veri silmez, veri degistirmez. Tekrar calistirmak zararsizdir, var olan indeksi atlar.
   Indeks olusurken o tabloya kayit kisa sure bekler; sakin bir saatte ve yedek aldiktan sonra calistir. */
SET NOCOUNT ON;
SET ANSI_NULLS, ANSI_PADDING, ANSI_WARNINGS, ARITHABORT, CONCAT_NULL_YIELDS_NULL, QUOTED_IDENTIFIER ON;
SET NUMERIC_ROUNDABORT OFF;

DECLARE @istek TABLE (Sira int IDENTITY, Tablo sysname, Ad sysname, Kolonlar nvarchar(400));
INSERT @istek (Tablo, Ad, Kolonlar) VALUES
 (N'Cariler',      N'IX_Cariler_Owner_KayitTarihi',   N'(OwnerAdminId, KayitTarihi DESC) INCLUDE (Borc, Alacak)'),
 (N'CariIslemler', N'IX_CariIslemler_Owner_Tarih',    N'(OwnerAdminId, Tarih DESC, Id DESC) INCLUDE (CariId, IslemTuru, Tutar)'),
 (N'Giderler',     N'IX_Giderler_Owner_Tarih',        N'(OwnerAdminId, Tarih DESC) INCLUDE (Tutar)'),
 (N'AuditLogs',    N'IX_AuditLogs_Owner_CreatedAt',   N'(OwnerAdminId, CreatedAt DESC, Id DESC)'),
 (N'AuditLogs',    N'IX_AuditLogs_CreatedAt',         N'(CreatedAt DESC, Id DESC)');

-- Uygulama ile ayni sema: Users tablosunun bulundugu sema
DECLARE @sema sysname = (
    SELECT TOP (1) s.name FROM sys.tables t INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
    WHERE t.name = N'Users' ORDER BY CASE WHEN s.name = SCHEMA_NAME() THEN 0 ELSE 1 END);
IF @sema IS NULL
BEGIN
    RAISERROR(N'Users tablosu bulunamadi. Dogru veritabanini sectiginden emin ol.', 16, 1);
    RETURN;
END;

DECLARE @i int = 1, @tablo sysname, @ad sysname, @kolonlar nvarchar(400), @sql nvarchar(max), @nesne int;
WHILE EXISTS (SELECT 1 FROM @istek WHERE Sira = @i)
BEGIN
    SELECT @tablo = Tablo, @ad = Ad, @kolonlar = Kolonlar FROM @istek WHERE Sira = @i;
    SET @nesne = OBJECT_ID(QUOTENAME(@sema) + N'.' + QUOTENAME(@tablo), N'U');
    IF @nesne IS NULL
        PRINT N'ATLANDI (tablo yok): ' + @tablo;
    ELSE IF EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = @nesne AND name = @ad)
        PRINT N'ZATEN VAR: ' + @ad;
    ELSE
    BEGIN
        SET @sql = N'CREATE INDEX ' + QUOTENAME(@ad) + N' ON ' + QUOTENAME(@sema) + N'.' + QUOTENAME(@tablo) + N' ' + @kolonlar + N';';
        EXEC sys.sp_executesql @sql;
        PRINT N'OLUSTU: ' + @ad;
    END;
    SET @i += 1;
END;
