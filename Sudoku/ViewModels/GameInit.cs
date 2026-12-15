using Sudoku.Data;
using Sudoku.Models;

namespace Sudoku.ViewModels;

/// <summary>Начальные данные партии: новая, из пользовательского уровня или сохранённая.</summary>
public sealed class GameInit
{
    public Difficulty Difficulty { get; set; }
    public int? CustomLevelId { get; set; }
    public bool IsCustom { get; set; }
    public int[] Givens { get; set; } = new int[81];
    public int[] Solution { get; set; } = new int[81];

    // Только для продолжения сохранённой партии
    public int[]? Cells { get; set; }
    public int[]? Notes { get; set; }
    public List<CellState>? Undo { get; set; }      // от дна стека к вершине
    public int Elapsed { get; set; }
    public int Idle { get; set; }
    public int Mistakes { get; set; }
    public int Hints { get; set; }
    public int Score { get; set; }

    public static GameInit FromGenerated(GeneratedLevel l) => new()
    {
        Difficulty = l.Difficulty,
        Givens = l.Givens,
        Solution = l.Solution,
    };

    public static GameInit FromLevel(CustomLevel l) => new()
    {
        Difficulty = l.Difficulty,
        IsCustom = true,
        CustomLevelId = l.Id,
        Givens = GridUtil.Parse(l.Givens),
        Solution = GridUtil.Parse(l.Solution),
    };

    public static GameInit FromSaved(SavedGame s) => new()
    {
        Difficulty = s.Difficulty,
        IsCustom = s.IsCustom,
        CustomLevelId = s.CustomLevelId,
        Givens = GridUtil.Parse(s.Givens),
        Solution = GridUtil.Parse(s.Solution),
        Cells = GridUtil.Parse(s.Cells),
        Notes = s.Notes.Split(',').Select(int.Parse).ToArray(),
        Undo = ParseUndo(s.UndoStack),
        Elapsed = s.ElapsedSec,
        Idle = s.SecSinceLastMove,
        Mistakes = s.Mistakes,
        Hints = s.HintsUsed,
        Score = s.Score,
    };

    /// <summary>Формат: «индекс:значение:заметки:ошибка» через «;».</summary>
    public static List<CellState> ParseUndo(string s)
    {
        var list = new List<CellState>();
        if (string.IsNullOrWhiteSpace(s)) return list;
        foreach (var part in s.Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            var p = part.Split(':');
            list.Add(new CellState(int.Parse(p[0]), int.Parse(p[1]), int.Parse(p[2]), p[3] == "1"));
        }
        return list;
    }

    public static string SerializeUndo(IEnumerable<CellState> bottomToTop) =>
        string.Join(";", bottomToTop.Select(
            s => $"{s.Index}:{s.Value}:{s.Notes}:{(s.IsError ? 1 : 0)}"));
}
