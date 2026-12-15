namespace Sudoku.Models;

public sealed record GeneratedLevel(int[] Givens, int[] Solution, Difficulty Difficulty);

/// <summary>Генератор уровней: полная сетка + удаление клеток с контролем единственности.</summary>
public sealed class LevelGenerator
{
    private readonly Random _rng;

    public LevelGenerator(Random? rng = null) => _rng = rng ?? new Random();

    public GeneratedLevel Generate(Difficulty difficulty, CancellationToken ct = default)
    {
        var rules = DifficultyRules.For(difficulty);
        while (true)
        {
            ct.ThrowIfCancellationRequested();

            // Этап 1: полная сетка (эталонное решение)
            int[] solution = SudokuSolver.Solve(new int[81], _rng)!;

            // Этап 2: удаление клеток с контролем единственности
            int target = _rng.Next(rules.MinGivens, rules.MaxGivens + 1);
            int[]? puzzle = Dig(solution, target, rules.MaxGivens, ct);
            if (puzzle != null)
                return new GeneratedLevel(puzzle, solution, difficulty);
        }
    }

    // Удаляет клетки в случайном порядке, пока решение остаётся единственным.
    // Успех: число заданных клеток оказалось в диапазоне [target; maxGivens].
    private int[]? Dig(int[] solution, int target, int maxGivens, CancellationToken ct)
    {
        var puzzle = (int[])solution.Clone();
        int givens = 81;
        var order = Enumerable.Range(0, 81).OrderBy(_ => _rng.Next()).ToList();

        foreach (int pos in order)
        {
            if (givens <= target) break;
            ct.ThrowIfCancellationRequested();

            int saved = puzzle[pos];
            puzzle[pos] = 0;
            if (SudokuSolver.CountSolutions(puzzle, 2) == 1)
                givens--;                  // удаление допустимо
            else
                puzzle[pos] = saved;       // вернуть цифру
        }
        return givens <= maxGivens ? puzzle : null;
    }
}
