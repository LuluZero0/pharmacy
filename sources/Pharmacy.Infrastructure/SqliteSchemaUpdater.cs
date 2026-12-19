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
        }
        finally
        {
            await db.Database.CloseConnectionAsync();
        }
    }
}
