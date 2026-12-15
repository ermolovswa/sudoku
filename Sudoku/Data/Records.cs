using Sudoku.Models;

namespace Sudoku.Data;

/// <summary>Запись о сыгранной партии (таблица Games).</summary>
public sealed record GameRecord(
    int Id, DateTime PlayedAt, Difficulty Difficulty, bool IsCustom, int? CustomLevelId,
    bool IsWin, int DurationSec, int Score, int Mistakes, int HintsUsed);

/// <summary>Пользовательский уровень (таблица CustomLevels).</summary>
public sealed record CustomLevel(
    int Id, string Name, string Givens, string Solution, Difficulty Difficulty, DateTime CreatedAt)
{
    public int GivensCount => Givens.Count(ch => ch != '0');
}

/// <summary>Сохранённая незавершённая партия (таблица SavedGame).</summary>
public sealed record SavedGame(
    Difficulty Difficulty, int? CustomLevelId, bool IsCustom,
    string Givens, string Solution, string Cells, string Notes, string UndoStack,
    int ElapsedSec, int SecSinceLastMove, int Mistakes, int HintsUsed, int Score);

/// <summary>Общая сводка статистики.</summary>
public sealed record StatsSummary(int Total, int Wins, long TotalSeconds, long TotalScore);

/// <summary>Лучшее и среднее время побед на одном уровне сложности.</summary>
public sealed record TimeStat(int Wins, int BestSec, double AvgSec);
