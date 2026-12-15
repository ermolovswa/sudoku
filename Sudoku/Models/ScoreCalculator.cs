namespace Sudoku.Models;

/// <summary>Расчёт очков (формулы - раздел 4.5.7 пояснительной записки).</summary>
public sealed class ScoreCalculator
{
    private const double SecondsPerCell = 30;   // эталонное время на одну клетку

    private readonly DifficultyRules _rules;
    private readonly int _empty;                // N = 81 - G

    public int Score { get; private set; }
    public int SpeedBonus { get; private set; }
    public int CleanBonus { get; private set; }

    public ScoreCalculator(DifficultyRules rules, int givens, int initialScore = 0)
    {
        _rules = rules;
        _empty = 81 - givens;
        Score = initialScore;
    }

    public void OnCorrectCell() => Score += _rules.PointsPerCell;

    public void OnMistake() => Score = Math.Max(0, Score - _rules.PointsPerCell / 2);

    public void OnHint() => Score = Math.Max(0, Score - _rules.PointsPerCell);

    /// <summary>Бонусы при победе; возвращает итоговые очки.</summary>
    public int CompleteGame(int elapsedSeconds, int mistakes)
    {
        double reference = _empty * SecondsPerCell;
        double ratio = Math.Max(0, 1 - elapsedSeconds / reference);
        double maxBonus = _empty * _rules.PointsPerCell / 2.0;

        SpeedBonus = (int)Math.Round(maxBonus * ratio);
        CleanBonus = mistakes == 0 ? (int)maxBonus : 0;

        Score += SpeedBonus + CleanBonus;
        return Score;
    }
}
