using Microsoft.Data.SqlClient;

namespace ksp1.Services
{
    public static class SchemaGuard
    {
        public static string Apply(string connectionString, ILogger logger)
        {
            using var connection = new SqlConnection(connectionString);
            connection.Open();

            var defaultSchema = Scalar(connection, "SELECT SCHEMA_NAME()") ?? "dbo";
            var usersSchema = FindTableSchema(connection, "Users", defaultSchema);
            if (string.IsNullOrWhiteSpace(usersSchema))
            {
                throw new InvalidOperationException("Users tablosu bulunamadi. Hicbir tablo silinmedi.");
            }

            logger.LogInformation("Varsayilan sema {DefaultSchema}. Users tablosu {UsersSchema} semasinda.", defaultSchema, usersSchema);

            var subscriptionSchema = FindTableSchema(connection, "AbonelikTalepleri", defaultSchema);
            if (subscriptionSchema != null
                && !string.Equals(subscriptionSchema, usersSchema, StringComparison.OrdinalIgnoreCase))
            {
                try
                {
                    Execute(
                        connection,
                        $"ALTER SCHEMA {Quote(usersSchema)} TRANSFER {Quote(subscriptionSchema)}.{Quote("AbonelikTalepleri")}");
                    logger.LogInformation(
                        "AbonelikTalepleri {From} semasindan {To} semasina tasindi. Satir silinmedi.",
                        subscriptionSchema,
                        usersSchema);
                    subscriptionSchema = usersSchema;
                }
                catch (SqlException ex)
                {
                    logger.LogWarning(ex, "AbonelikTalepleri tasinamadi. Tablo {Schema} semasinda birakildi, satir silinmedi.", subscriptionSchema);
                }
            }

            EnsureColumn(connection, usersSchema, "Users", "EmailConfirmed", "bit NOT NULL CONSTRAINT DF_Users_EmailConfirmed DEFAULT (1)");
            EnsureColumn(connection, usersSchema, "Users", "EmailVerificationTokenHash", "nvarchar(128) NULL");
            EnsureColumn(connection, usersSchema, "Users", "EmailVerificationExpiresUtc", "datetime2 NULL");
            EnsureColumn(connection, usersSchema, "Users", "TradeCode", "nvarchar(32) NULL");
            EnsureColumn(connection, usersSchema, "Users", "BusinessName", "nvarchar(120) NULL");
            EnsureColumn(connection, usersSchema, "Users", "TradeAnswersJson", "nvarchar(max) NULL");
            EnsureColumn(connection, usersSchema, "Users", "LegacyPlanAccess", "bit NOT NULL CONSTRAINT DF_Users_LegacyPlanAccess DEFAULT (1)");

            if (FindTableSchema(connection, "AbonelikTalepleri", usersSchema) == null)
            {
                Execute(connection, $"""
                    CREATE TABLE {Quote(usersSchema)}.{Quote("AbonelikTalepleri")}
                    (
                        Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_AbonelikTalepleri PRIMARY KEY,
                        UserId int NOT NULL,
                        PlanCode nvarchar(32) NOT NULL,
                        PlanName nvarchar(80) NOT NULL,
                        Amount decimal(18,2) NOT NULL,
                        Status nvarchar(40) NOT NULL,
                        Note nvarchar(400) NULL,
                        CreatedAt datetime2 NOT NULL
                    );
                    CREATE INDEX IX_AbonelikTalepleri_UserId ON {Quote(usersSchema)}.{Quote("AbonelikTalepleri")}(UserId);
                    """);
            }

            if (!IndexExists(connection, usersSchema, "Users", "IX_Users_TradeCode"))
            {
                Execute(connection, $"CREATE INDEX IX_Users_TradeCode ON {Quote(usersSchema)}.{Quote("Users")}(TradeCode)");
            }

            BackfillTradeGroups(connection, usersSchema);
            DatabaseSchema.Use(usersSchema, subscriptionSchema ?? usersSchema);
            logger.LogInformation("Sema kontrolu tamam. Mevcut satirlar silinmedi.");
            return usersSchema;
        }

        private static void BackfillTradeGroups(SqlConnection connection, string schema)
        {
            if (FindTableSchema(connection, "CariKategorileri", schema) == null)
            {
                return;
            }

            Execute(connection, $"""
                INSERT INTO {Quote(schema)}.{Quote("CariKategorileri")} (Ad, OwnerAdminId, CreatedAt)
                SELECT g.Ad, u.Id, SYSUTCDATETIME()
                FROM {Quote(schema)}.{Quote("Users")} u
                INNER JOIN (VALUES
                    (N'pastane', N'Mahalle'),
                    (N'pastane', N'Sipariş'),
                    (N'pastane', N'Uncu'),
                    (N'kasap', N'Tezgah'),
                    (N'kasap', N'Lokanta'),
                    (N'kasap', N'Besici'),
                    (N'market', N'Veresiye'),
                    (N'market', N'Bayi'),
                    (N'market', N'Toptancı'),
                    (N'manav', N'Mahalle'),
                    (N'manav', N'Pazarcı'),
                    (N'manav', N'Hal'),
                    (N'lokanta', N'Açık hesap'),
                    (N'lokanta', N'Firma'),
                    (N'lokanta', N'Mutfakçı')
                ) g(TradeCode, Ad) ON g.TradeCode = u.TradeCode
                WHERE NOT EXISTS (
                    SELECT 1 FROM {Quote(schema)}.{Quote("CariKategorileri")} c
                    WHERE c.OwnerAdminId = u.Id AND c.Ad = g.Ad);
                """);
        }

        private static void EnsureColumn(SqlConnection connection, string schema, string table, string column, string definition)
        {
            if (ColumnExists(connection, schema, table, column))
            {
                return;
            }

            Execute(connection, $"ALTER TABLE {Quote(schema)}.{Quote(table)} ADD {Quote(column)} {definition}");
        }

        private static bool ColumnExists(SqlConnection connection, string schema, string table, string column)
        {
            const string sql = """
                SELECT 1
                FROM sys.columns c
                INNER JOIN sys.tables t ON t.object_id = c.object_id
                INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
                WHERE s.name = @schema AND t.name = @table AND c.name = @column
                """;
            using var command = new SqlCommand(sql, connection);
            command.Parameters.AddWithValue("@schema", schema);
            command.Parameters.AddWithValue("@table", table);
            command.Parameters.AddWithValue("@column", column);
            return command.ExecuteScalar() != null;
        }

        private static bool IndexExists(SqlConnection connection, string schema, string table, string index)
        {
            const string sql = """
                SELECT 1
                FROM sys.indexes i
                INNER JOIN sys.tables t ON t.object_id = i.object_id
                INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
                WHERE s.name = @schema AND t.name = @table AND i.name = @index
                """;
            using var command = new SqlCommand(sql, connection);
            command.Parameters.AddWithValue("@schema", schema);
            command.Parameters.AddWithValue("@table", table);
            command.Parameters.AddWithValue("@index", index);
            return command.ExecuteScalar() != null;
        }

        private static string? FindTableSchema(SqlConnection connection, string table, string preferredSchema)
        {
            const string sql = """
                SELECT s.name
                FROM sys.tables t
                INNER JOIN sys.schemas s ON s.schema_id = t.schema_id
                WHERE t.name = @table
                """;
            using var command = new SqlCommand(sql, connection);
            command.Parameters.AddWithValue("@table", table);
            using var reader = command.ExecuteReader();
            var names = new List<string>();
            while (reader.Read())
            {
                names.Add(reader.GetString(0));
            }

            return names.FirstOrDefault(x => string.Equals(x, preferredSchema, StringComparison.OrdinalIgnoreCase))
                ?? names.FirstOrDefault();
        }

        private static string? Scalar(SqlConnection connection, string sql)
        {
            using var command = new SqlCommand(sql, connection);
            return command.ExecuteScalar() as string;
        }

        private static void Execute(SqlConnection connection, string sql)
        {
            using var command = new SqlCommand(sql, connection);
            command.ExecuteNonQuery();
        }

        private static string Quote(string identifier)
        {
            return "[" + identifier.Replace("]", "]]", StringComparison.Ordinal) + "]";
        }
    }
}
