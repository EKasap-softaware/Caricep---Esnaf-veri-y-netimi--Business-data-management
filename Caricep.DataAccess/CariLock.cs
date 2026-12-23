using ksp1.Models;
using Microsoft.EntityFrameworkCore;

namespace ksp1.Services
{
    public static class CariLock
    {
        /// <summary>
        /// Cari satırını açık olan transaction bitene kadar kilitler. Aynı cariye aynı anda gelen
        /// işlemler sıraya girer; böylece biri diğerinin bakiyesini ezemez. Diğer cariler etkilenmez.
        /// Bakiyeyi değiştiren her işlemde, cari ve hareket OKUNMADAN ÖNCE çağrılmalıdır.
        /// </summary>
        public static Task LockCariAsync(this Context context, int ownerId, int cariId, CancellationToken cancellationToken = default)
        {
            if (!context.Database.IsSqlServer())
            {
                return Task.CompletedTask;
            }

            if (context.Database.CurrentTransaction == null)
            {
                throw new InvalidOperationException("LockCariAsync bir transaction icinde cagrilmalidir.");
            }

            var entity = context.Model.FindEntityType(typeof(Cari))!;
            var schema = (entity.GetSchema() ?? "dbo").Replace("]", "]]");
            var table = entity.GetTableName()!.Replace("]", "]]");
            var sql = "SELECT 1 FROM [" + schema + "].[" + table + "] WITH (UPDLOCK, ROWLOCK) WHERE Id = {0} AND OwnerAdminId = {1}";
            return context.Database.ExecuteSqlRawAsync(sql, new object[] { cariId, ownerId }, cancellationToken);
        }
    }
}
