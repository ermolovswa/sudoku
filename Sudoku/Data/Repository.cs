using System.Globalization;
using Microsoft.Data.Sqlite;
using Sudoku.Models;

namespace Sudoku.Data;

/// <summary>Все операции с базой данных SQLite: партии, уровни, сохранённая партия.</summary>
public sealed class Repository
{
    // ---------- вспомогательное ----------
    private static string ToDb(DateTime dt) => dt.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture);

    private static DateTime FromDb(string s) =>
        DateTime.Parse(s, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind).ToLocalTime();

    private static void P(SqliteCommand cmd, string name, object? value) =>
        cmd.Parameters.AddWithValue(name, value ?? DBNull.Value);

    // ---------- партии и статистика ----------

    /// <summary>Записывает результат партии и удаляет сохранённую партию (одна транзакция).</summary>
    public void AddGameAndClearSaved(GameRecord g)
    {
        using var c = Database.Open();
        using var tx = c.BeginTransaction();

        using (var cmd = c.CreateCommand())
        {
            cmd.Transaction = tx;
            cmd.CommandText = @"
                INSERT INTO Games (PlayedAt, Difficulty, IsCustom, CustomLevelId, IsWin,
                                   DurationSec, Score, Mistakes, HintsUsed)
                VALUES ($at, $diff, $custom, $lvl, $win, $dur, $score, $mis, $hints);";
            P(cmd, "$at", ToDb(g.PlayedAt));
            P(cmd, "$diff", (int)g.Difficulty);
            P(cmd, "$custom", g.IsCustom ? 1 : 0);
            P(cmd, "$lvl", g.CustomLevelId);
            P(cmd, "$win", g.IsWin ? 1 : 0);
            P(cmd, "$dur", g.DurationSec);
            P(cmd, "$score", g.Score);
            P(cmd, "$mis", g.Mistakes);
            P(cmd, "$hints", g.HintsUsed);
            cmd.ExecuteNonQuery();
        }

        using (var del = c.CreateCommand())
        {
            del.Transaction = tx;
            del.CommandText = "DELETE FROM SavedGame WHERE Id = 1;";
            del.ExecuteNonQuery();
        }

        tx.Commit();
    }

    public List<GameRecord> GetGames()
    {
        var list = new List<GameRecord>();
        using var c = Database.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = @"
            SELECT Id, PlayedAt, Difficulty, IsCustom, CustomLevelId, IsWin,
                   DurationSec, Score, Mistakes, HintsUsed
            FROM Games ORDER BY PlayedAt DESC;";
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            list.Add(new GameRecord(
                r.GetInt32(0), FromDb(r.GetString(1)), (Difficulty)r.GetInt32(2),
                r.GetInt32(3) == 1, r.IsDBNull(4) ? null : r.GetInt32(4),
                r.GetInt32(5) == 1, r.GetInt32(6), r.GetInt32(7), r.GetInt32(8), r.GetInt32(9)));
        }
        return list;
    }

    /// <summary>Сводка: число партий, побед, суммарное время и очки (агрегатный SQL-запрос).</summary>
    public StatsSummary GetSummary()
    {
        using var c = Database.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = @"
            SELECT COUNT(*),
                   COALESCE(SUM(IsWin), 0),
                   COALESCE(SUM(DurationSec), 0),
                   COALESCE(SUM(Score), 0)
            FROM Games;";
        using var r = cmd.ExecuteReader();
        r.Read();
        return new StatsSummary(
            Convert.ToInt32(r.GetValue(0)), Convert.ToInt32(r.GetValue(1)),
            Convert.ToInt64(r.GetValue(2)), Convert.ToInt64(r.GetValue(3)));
    }

    /// <summary>Лучшее и среднее время побед по уровням сложности (MIN/AVG + GROUP BY).</summary>
    public Dictionary<Difficulty, TimeStat> GetTimes()
    {
        var res = new Dictionary<Difficulty, TimeStat>();
        using var c = Database.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = @"
            SELECT Difficulty, COUNT(*), MIN(DurationSec), AVG(DurationSec)
            FROM Games WHERE IsWin = 1 GROUP BY Difficulty;";
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            res[(Difficulty)r.GetInt32(0)] = new TimeStat(
                r.GetInt32(1), Convert.ToInt32(r.GetValue(2)), Convert.ToDouble(r.GetValue(3)));
        }
        return res;
    }

    // ---------- пользовательские уровни ----------

    public List<CustomLevel> GetLevels()
    {
        var list = new List<CustomLevel>();
        using var c = Database.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = @"
            SELECT Id, Name, Givens, Solution, Difficulty, CreatedAt
            FROM CustomLevels ORDER BY CreatedAt DESC;";
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            list.Add(new CustomLevel(
                r.GetInt32(0), r.GetString(1), r.GetString(2), r.GetString(3),
                (Difficulty)r.GetInt32(4), FromDb(r.GetString(5))));
        }
        return list;
    }

    /// <summary>Добавляет уровень (Id = 0) или обновляет существующий.</summary>
    public void SaveLevel(CustomLevel level)
    {
        using var c = Database.Open();
        using var cmd = c.CreateCommand();
        if (level.Id == 0)
        {
            cmd.CommandText = @"
                INSERT INTO CustomLevels (Name, Givens, Solution, Difficulty, CreatedAt)
                VALUES ($name, $givens, $solution, $diff, $created);";
            P(cmd, "$created", ToDb(level.CreatedAt));
        }
        else
        {
            cmd.CommandText = @"
                UPDATE CustomLevels
                SET Name = $name, Givens = $givens, Solution = $solution, Difficulty = $diff
                WHERE Id = $id;";
            P(cmd, "$id", level.Id);
        }
        P(cmd, "$name", level.Name);
        P(cmd, "$givens", level.Givens);
        P(cmd, "$solution", level.Solution);
        P(cmd, "$diff", (int)level.Difficulty);
        cmd.ExecuteNonQuery();
    }

    public void DeleteLevel(int id)
    {
        using var c = Database.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "DELETE FROM CustomLevels WHERE Id = $id;";
        P(cmd, "$id", id);
        cmd.ExecuteNonQuery();
    }

    // ---------- автосохранение партии ----------

    public bool HasSavedGame()
    {
        using var c = Database.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT COUNT(*) FROM SavedGame WHERE Id = 1;";
        return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
    }

    public void SaveProgress(SavedGame s)
    {
        using var c = Database.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = @"
            INSERT OR REPLACE INTO SavedGame
                (Id, Difficulty, CustomLevelId, IsCustom, Givens, Solution, Cells, Notes,
                 UndoStack, ElapsedSec, SecSinceLastMove, Mistakes, HintsUsed, Score)
            VALUES
                (1, $diff, $lvl, $custom, $givens, $solution, $cells, $notes,
                 $undo, $elapsed, $idle, $mis, $hints, $score);";
        P(cmd, "$diff", (int)s.Difficulty);
        P(cmd, "$lvl", s.CustomLevelId);
        P(cmd, "$custom", s.IsCustom ? 1 : 0);
        P(cmd, "$givens", s.Givens);
        P(cmd, "$solution", s.Solution);
        P(cmd, "$cells", s.Cells);
        P(cmd, "$notes", s.Notes);
        P(cmd, "$undo", s.UndoStack);
        P(cmd, "$elapsed", s.ElapsedSec);
        P(cmd, "$idle", s.SecSinceLastMove);
        P(cmd, "$mis", s.Mistakes);
        P(cmd, "$hints", s.HintsUsed);
        P(cmd, "$score", s.Score);
        cmd.ExecuteNonQuery();
    }

    public SavedGame? LoadProgress()
    {
        using var c = Database.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = @"
            SELECT Difficulty, CustomLevelId, IsCustom, Givens, Solution, Cells, Notes,
                   UndoStack, ElapsedSec, SecSinceLastMove, Mistakes, HintsUsed, Score
            FROM SavedGame WHERE Id = 1;";
        using var r = cmd.ExecuteReader();
        if (!r.Read()) return null;
        return new SavedGame(
            (Difficulty)r.GetInt32(0), r.IsDBNull(1) ? null : r.GetInt32(1), r.GetInt32(2) == 1,
            r.GetString(3), r.GetString(4), r.GetString(5), r.GetString(6), r.GetString(7),
            r.GetInt32(8), r.GetInt32(9), r.GetInt32(10), r.GetInt32(11), r.GetInt32(12));
    }

    public void ClearProgress()
    {
        using var c = Database.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "DELETE FROM SavedGame WHERE Id = 1;";
        cmd.ExecuteNonQuery();
    }
}
