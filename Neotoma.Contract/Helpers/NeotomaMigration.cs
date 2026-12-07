using System.Collections.Frozen;
using Nestor.Db.Models;

namespace Neotoma.Contract.Helpers;

public static class NeotomaMigration
{
    public static readonly FrozenDictionary<string, SqlQuery> Migrations;

    static NeotomaMigration()
    {
        Migrations = new Dictionary<string, SqlQuery>
        {
            {
                "0000_00_00_04_01",
                @"CREATE TABLE IF NOT EXISTS FileObjects (
    Id   TEXT PRIMARY KEY NOT NULL,
    Path TEXT NOT NULL CHECK(length(Path) <= 1000),
    Description TEXT NOT NULL CHECK(length(Description) <= 10000),
    Data BLOB NOT NULL
);"
            },
            {
                "2026_12_07_00_00",
                "ALTER TABLE FileObjects ADD COLUMN Hash TEXT NOT NULL DEFAULT '';"
            },
        }.ToFrozenDictionary();
    }
}
