/* 02_indeksler.sql ile eklenenleri kaldirir. Veriye dokunmaz. */
SET NOCOUNT ON;
DECLARE @sql nvarchar(max) = N'';
SELECT @sql += N'DROP INDEX ' + QUOTENAME(i.name) + N' ON ' + QUOTENAME(s.name) + N'.' + QUOTENAME(t.name) + N';'
FROM sys.indexes i
INNER JOIN sys.tables t ON t.object_id = i.object_id
INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
WHERE i.name IN (N'IX_Cariler_Owner_KayitTarihi', N'IX_CariIslemler_Owner_Tarih', N'IX_Giderler_Owner_Tarih',
                 N'IX_AuditLogs_Owner_CreatedAt', N'IX_AuditLogs_CreatedAt');
EXEC sys.sp_executesql @sql;
