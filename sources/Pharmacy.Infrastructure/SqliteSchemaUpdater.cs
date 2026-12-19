namespace Pharmacy.Infrastructure;

using Microsoft.EntityFrameworkCore;

/// <summary>Обновляет схему существующей локальной базы SQLite в режиме разработки.</summary>
public static class SqliteSchemaUpdater
{
    public static async Task UpdateAsync(PharmacyDbContext db, CancellationToken cancellationToken = default)
    {
        await db.Database.OpenConnectionAsync(cancellationToken);
        try
        {
            await using var command = db.Database.GetDbConnection().CreateCommand();
            command.CommandText = "PRAGMA table_info(\"Products\")";
            var hasPhotoKey = false;
            await using (var reader = await command.ExecuteReaderAsync(cancellationToken))
            {
                while (await reader.ReadAsync(cancellationToken))
                {
                    hasPhotoKey |= string.Equals(reader.GetString(1), "PhotoKey", StringComparison.OrdinalIgnoreCase);
                }
            }

            if (!hasPhotoKey)
            {
                command.CommandText = "ALTER TABLE \"Products\" ADD COLUMN \"PhotoKey\" TEXT NULL";
                await command.ExecuteNonQueryAsync(cancellationToken);
            }

            command.CommandText = """
                CREATE TABLE IF NOT EXISTS "ProductImages" (
                    "ProductId" INTEGER NOT NULL CONSTRAINT "PK_ProductImages" PRIMARY KEY,
                    "Data" BLOB NOT NULL,
                    CONSTRAINT "FK_ProductImages_Products_ProductId" FOREIGN KEY ("ProductId")
                    REFERENCES "Products" ("Id") ON DELETE CASCADE
                )
                """;
            await command.ExecuteNonQueryAsync(cancellationToken);

            command.CommandText = "PRAGMA table_info(\"Reservations\")";
            var hasTrackingCode = false;
            await using (var reader = await command.ExecuteReaderAsync(cancellationToken))
            {
                while (await reader.ReadAsync(cancellationToken))
                {
                    hasTrackingCode |= string.Equals(reader.GetString(1), "TrackingCode", StringComparison.OrdinalIgnoreCase);
                }
            }

            if (!hasTrackingCode)
            {
                command.CommandText = "ALTER TABLE \"Reservations\" ADD COLUMN \"TrackingCode\" TEXT NULL";
                await command.ExecuteNonQueryAsync(cancellationToken);
            }

            command.CommandText = "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_Reservations_TrackingCode\" ON \"Reservations\" (\"TrackingCode\")";
            await command.ExecuteNonQueryAsync(cancellationToken);

            command.CommandText = """
                CREATE TABLE IF NOT EXISTS "StockAdjustments" (
                    "Id" INTEGER NOT NULL CONSTRAINT "PK_StockAdjustments" PRIMARY KEY AUTOINCREMENT,
                    "BatchId" INTEGER NOT NULL,
                    "PreviousQuantity" INTEGER NOT NULL,
                    "NewQuantity" INTEGER NOT NULL,
                    "Reason" TEXT NOT NULL,
                    "EmployeeId" TEXT NOT NULL,
                    "ChangedAtUtc" TEXT NOT NULL,
                    CONSTRAINT "FK_StockAdjustments_Batches_BatchId" FOREIGN KEY ("BatchId")
                    REFERENCES "Batches" ("Id") ON DELETE RESTRICT,
                    CONSTRAINT "FK_StockAdjustments_AspNetUsers_EmployeeId" FOREIGN KEY ("EmployeeId")
                    REFERENCES "AspNetUsers" ("Id") ON DELETE RESTRICT
                )
                """;
            await command.ExecuteNonQueryAsync(cancellationToken);
            command.CommandText = "CREATE INDEX IF NOT EXISTS \"IX_StockAdjustments_BatchId\" ON \"StockAdjustments\" (\"BatchId\")";
            await command.ExecuteNonQueryAsync(cancellationToken);
            command.CommandText = "CREATE INDEX IF NOT EXISTS \"IX_StockAdjustments_EmployeeId\" ON \"StockAdjustments\" (\"EmployeeId\")";
            await command.ExecuteNonQueryAsync(cancellationToken);
        }
        finally
        {
            await db.Database.CloseConnectionAsync();
        }
    }
}
