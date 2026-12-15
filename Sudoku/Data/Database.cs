using Microsoft.Data.Sqlite;

namespace Sudoku.Data;

/// <summary>Путь к файлу БД, открытие соединения и создание таблиц.</summary>
public static class Database
{
    // %LOCALAPPDATA%\Sudoku\sudoku.db
    public static string DirectoryPath { get; } = System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Sudoku");

    public static string FilePath { get; } = System.IO.Path.Combine(DirectoryPath, "sudoku.db");

    public static string ConnectionString => $"Data Source={FilePath}";

    /// <summary>Открывает соединение и включает внешние ключи.</summary>
    public static SqliteConnection Open()
    {
        var c = new SqliteConnection(ConnectionString);
        c.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "PRAGMA foreign_keys = ON;";
        cmd.ExecuteNonQuery();
        return c;
    }

    /// <summary>Создаёт папку и таблицы. Если файл повреждён - переименовывает его
    /// и создаёт новую пустую базу.</summary>
    public static void Init()
    {
        System.IO.Directory.CreateDirectory(DirectoryPath);
        try
        {
            CreateSchema();
        }
        catch (SqliteException)
        {
            SqliteConnection.ClearAllPools();
            if (System.IO.File.Exists(FilePath))
                System.IO.File.Move(FilePath,
                    FilePath + ".corrupt-" + DateTime.Now.ToString("yyyyMMddHHmmss"));
            CreateSchema();
        }
    }

    private static void CreateSchema()
    {
        using var c = Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = @"
            CREATE TABLE IF NOT EXISTS CustomLevels (
                Id          INTEGER PRIMARY KEY AUTOINCREMENT,
                Name        TEXT    NOT NULL,
                Givens      TEXT    NOT NULL,
                Solution    TEXT    NOT NULL,
                Difficulty  INTEGER NOT NULL,
                CreatedAt   TEXT    NOT NULL
            );

            CREATE TABLE IF NOT EXISTS Games (
                Id             INTEGER PRIMARY KEY AUTOINCREMENT,
                PlayedAt       TEXT    NOT NULL,
                Difficulty     INTEGER NOT NULL,
                IsCustom       INTEGER NOT NULL DEFAULT 0,
                CustomLevelId  INTEGER REFERENCES CustomLevels(Id) ON DELETE SET NULL,
                IsWin          INTEGER NOT NULL,
                DurationSec    INTEGER NOT NULL,
                Score          INTEGER NOT NULL,
                Mistakes       INTEGER NOT NULL,
                HintsUsed      INTEGER NOT NULL
            );

            CREATE INDEX IF NOT EXISTS IX_Games_Diff_Win ON Games (Difficulty, IsWin);

            CREATE TABLE IF NOT EXISTS SavedGame (
                Id                INTEGER PRIMARY KEY CHECK (Id = 1),
                Difficulty        INTEGER NOT NULL,
                CustomLevelId     INTEGER REFERENCES CustomLevels(Id) ON DELETE SET NULL,
                IsCustom          INTEGER NOT NULL DEFAULT 0,
                Givens            TEXT    NOT NULL,
                Solution          TEXT    NOT NULL,
                Cells             TEXT    NOT NULL,
                Notes             TEXT    NOT NULL,
                UndoStack         TEXT    NOT NULL,
                ElapsedSec        INTEGER NOT NULL,
                SecSinceLastMove  INTEGER NOT NULL,
                Mistakes          INTEGER NOT NULL,
                HintsUsed         INTEGER NOT NULL,
                Score             INTEGER NOT NULL
            );";
        cmd.ExecuteNonQuery();
    }
}
