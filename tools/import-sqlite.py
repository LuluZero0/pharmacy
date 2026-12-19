"""Copy a read-only SQLite database into an empty, migrated PostgreSQL database.

Requires psycopg 3. Connection parameters come from standard PG* environment variables.
"""
from __future__ import annotations

import argparse
import datetime as dt
import sqlite3
from pathlib import Path

import psycopg
from psycopg import sql

TABLES = (
    "AspNetRoles", "AspNetUsers", "AspNetRoleClaims", "AspNetUserClaims",
    "AspNetUserLogins", "AspNetUserRoles", "AspNetUserTokens",
    "Products", "ProductImages", "Batches", "Reservations", "Allocations", "Dispenses",
)


def convert(value, kind):
    if value is None:
        return None
    if kind == "boolean":
        if value not in (0, 1):
            raise ValueError("Invalid SQLite boolean")
        return bool(value)
    if kind in ("integer", "bigint"):
        return int(value)
    if kind == "date":
        return dt.date.fromisoformat(str(value)[:10])
    if kind == "timestamp with time zone":
        value = dt.datetime.fromisoformat(str(value).replace("Z", "+00:00"))
        return value.replace(tzinfo=dt.timezone.utc) if value.tzinfo is None else value.astimezone(dt.timezone.utc)
    if kind in ("text", "character varying", "character"):
        return str(value)
    if kind == "bytea":
        return bytes(value)
    raise ValueError(f"Unsupported PostgreSQL column type: {kind}")


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("source", type=Path)
    parser.add_argument("--confirm-database", required=True, help="Name of the empty destination database")
    args = parser.parse_args()
    source_path = args.source.resolve(strict=True)
    source = sqlite3.connect(source_path.as_uri() + "?mode=ro", uri=True)
    try:
        source.execute("BEGIN")
        with psycopg.connect() as target:
            with target.cursor() as cursor:
                cursor.execute("SELECT current_database()")
                if cursor.fetchone()[0] != args.confirm_database:
                    raise ValueError("Destination database name does not match --confirm-database")
                cursor.execute(sql.SQL("LOCK TABLE {} IN SHARE ROW EXCLUSIVE MODE").format(
                    sql.SQL(", ").join(map(sql.Identifier, TABLES))))
                for table in TABLES:
                    cursor.execute(sql.SQL("SELECT count(*) FROM {}").format(sql.Identifier(table)))
                    if cursor.fetchone()[0]:
                        raise ValueError(f"Destination table {table} is not empty")

                counts = {}
                for table in TABLES:
                    source_columns = [row[1] for row in source.execute(f'PRAGMA table_info("{table}")')]
                    if not source_columns:
                        if table == "ProductImages":
                            counts[table] = 0
                            continue
                        raise ValueError(f"Source table {table} is missing")
                    cursor.execute("""
                        SELECT column_name, data_type, is_nullable, column_default
                        FROM information_schema.columns
                        WHERE table_schema = 'public' AND table_name = %s
                        ORDER BY ordinal_position
                    """, (table,))
                    target_columns = cursor.fetchall()
                    types = {name: kind for name, kind, _, _ in target_columns}
                    if any(name not in types for name in source_columns):
                        raise ValueError(f"Source columns missing from destination table {table}")
                    if any(name not in source_columns and nullable == "NO" and default is None
                           for name, _, nullable, default in target_columns):
                        raise ValueError(f"Required destination columns missing in source table {table}")
                    columns = sql.SQL(", ").join(map(sql.Identifier, source_columns))
                    select = sql.SQL("SELECT {} FROM {}").format(columns, sql.Identifier(table)).as_string()
                    insert = sql.SQL("INSERT INTO {} ({}) VALUES ({})").format(
                        sql.Identifier(table), columns, sql.SQL(", ").join(sql.Placeholder() for _ in source_columns))
                    count = 0
                    for row in source.execute(select):
                        cursor.execute(insert, tuple(convert(value, types[name]) for name, value in zip(source_columns, row)))
                        count += 1
                    cursor.execute(sql.SQL("SELECT count(*) FROM {}").format(sql.Identifier(table)))
                    if cursor.fetchone()[0] != count:
                        raise ValueError(f"Row count mismatch in {table}")
                    counts[table] = count

                for table in ("AspNetRoleClaims", "AspNetUserClaims", "Products", "Batches",
                              "Reservations", "Allocations", "Dispenses"):
                    cursor.execute("SELECT pg_get_serial_sequence(%s, 'Id')", (f'"{table}"',))
                    sequence = cursor.fetchone()[0]
                    if sequence:
                        cursor.execute(sql.SQL('SELECT COALESCE(MAX("Id"), 1) FROM {}').format(sql.Identifier(table)))
                        maximum = cursor.fetchone()[0]
                        cursor.execute("SELECT setval(%s::regclass, %s, %s)", (sequence, maximum, counts[table] > 0))
            # The connection context commits only after all tables have been checked.
        for table, count in counts.items():
            print(f"{table}: {count}")
    finally:
        source.close()


if __name__ == "__main__":
    main()
