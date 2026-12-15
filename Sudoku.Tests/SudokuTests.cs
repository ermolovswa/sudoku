using Sudoku.Models;
using Xunit;

namespace Sudoku.Tests;

public class SolverTests
{
    // Проверенный уровень с единственным решением (30 заданных клеток)
    private const string Puzzle = "700008000000420000000300000001054003048239005370010004000002640100600059900001038";
    private const string Solution = "753168492869425317412397586291754863648239175375816924537982641184673259926541738";

    [Fact]
    public void Solve_FindsKnownSolution()
    {
        var solved = SudokuSolver.Solve(GridUtil.Parse(Puzzle));
        Assert.NotNull(solved);
        Assert.Equal(Solution, GridUtil.Format(solved!));
    }

    [Fact]
    public void CountSolutions_UniquePuzzle_ReturnsOne() =>
        Assert.Equal(1, SudokuSolver.CountSolutions(GridUtil.Parse(Puzzle), 2));

    [Fact]
    public void CountSolutions_EmptyGrid_ReturnsLimit() =>
        Assert.Equal(2, SudokuSolver.CountSolutions(new int[81], 2));

    [Fact]
    public void CountSolutions_Contradiction_ReturnsZero()
    {
        var g = new int[81];
        for (int c = 0; c < 8; c++) g[c] = c + 1;   // 1..8 в первой строке
        g[9 + 8] = 9;                               // 9 в последнем столбце ниже
        // у клетки (0;8) не остаётся кандидатов
        Assert.Equal(0, SudokuSolver.CountSolutions(g, 2));
    }

    [Fact]
    public void FindConflicts_DetectsDuplicates()
    {
        var g = new int[81];
        g[0] = 5; g[8] = 5;      // одна строка
        var res = GridUtil.FindConflicts(g);
        Assert.True(res[0]);
        Assert.True(res[8]);
        Assert.False(res[1]);
    }
}

public class GeneratorTests
{
    [Theory]
    [InlineData(Difficulty.Easy)]
    [InlineData(Difficulty.Medium)]
    [InlineData(Difficulty.Hard)]
    [InlineData(Difficulty.Expert)]
    public void Generate_UniqueSolution_AndGivensInRange(Difficulty d)
    {
        var rules = DifficultyRules.For(d);
        var gen = new LevelGenerator(new Random(12345));
        for (int i = 0; i < 3; i++)
        {
            var level = gen.Generate(d);
            int givens = GridUtil.CountGivens(level.Givens);
            Assert.InRange(givens, rules.MinGivens, rules.MaxGivens);
            Assert.Equal(1, SudokuSolver.CountSolutions(level.Givens, 2));
            Assert.Equal(GridUtil.Format(level.Solution),
                GridUtil.Format(SudokuSolver.Solve(level.Givens)!));
        }
    }
}

public class RulesTests
{
    [Theory]
    [InlineData(Difficulty.Easy, 1000, false)]
    [InlineData(Difficulty.Medium, 5, false)]
    [InlineData(Difficulty.Medium, 6, true)]
    [InlineData(Difficulty.Hard, 3, false)]
    [InlineData(Difficulty.Hard, 4, true)]
    [InlineData(Difficulty.Expert, 0, false)]
    [InlineData(Difficulty.Expert, 1, true)]
    public void IsDefeat_FollowsMistakeLimit(Difficulty d, int mistakes, bool expected) =>
        Assert.Equal(expected, DifficultyRules.For(d).IsDefeat(mistakes));

    [Theory]
    [InlineData(Difficulty.Easy, 59, false)]
    [InlineData(Difficulty.Easy, 60, true)]
    [InlineData(Difficulty.Medium, 119, false)]
    [InlineData(Difficulty.Medium, 120, true)]
    [InlineData(Difficulty.Hard, 179, false)]
    [InlineData(Difficulty.Hard, 180, true)]
    [InlineData(Difficulty.Expert, 100000, false)]
    public void HintAllowed_FollowsDelay(Difficulty d, int idle, bool expected) =>
        Assert.Equal(expected, DifficultyRules.For(d).HintAllowed(idle));

    [Theory]
    [InlineData(45, Difficulty.Easy)]
    [InlineData(40, Difficulty.Easy)]
    [InlineData(39, Difficulty.Medium)]
    [InlineData(34, Difficulty.Medium)]
    [InlineData(33, Difficulty.Hard)]
    [InlineData(28, Difficulty.Hard)]
    [InlineData(27, Difficulty.Expert)]
    [InlineData(22, Difficulty.Expert)]
    public void FromGivens_Boundaries(int givens, Difficulty expected) =>
        Assert.Equal(expected, DifficultyRules.FromGivens(givens));

    [Fact]
    public void Assists_PerLevel()
    {
        Assert.Equal(Assist.All, DifficultyRules.For(Difficulty.Easy).Assists);
        Assert.False(DifficultyRules.For(Difficulty.Medium).Has(Assist.DigitShading));
        Assert.True(DifficultyRules.For(Difficulty.Medium).Has(Assist.Highlight));
        Assert.Equal(Assist.Undo | Assist.Notes, DifficultyRules.For(Difficulty.Hard).Assists);
        Assert.Equal(Assist.None, DifficultyRules.For(Difficulty.Expert).Assists);
    }
}

public class ScoreTests
{
    [Fact]
    public void Example1_Hard_1110()
    {
        var s = new ScoreCalculator(DifficultyRules.For(Difficulty.Hard), 30);
        for (int i = 0; i < 51; i++) s.OnCorrectCell();
        s.OnMistake(); s.OnMistake();
        Assert.Equal(1110, s.CompleteGame(1200, 2));
    }

    [Fact]
    public void Example2_Easy_680()
    {
        var s = new ScoreCalculator(DifficultyRules.For(Difficulty.Easy), 42);
        for (int i = 0; i < 39; i++) s.OnCorrectCell();
        Assert.Equal(680, s.CompleteGame(600, 0));
    }

    [Fact]
    public void Example3_Medium_638()
    {
        var s = new ScoreCalculator(DifficultyRules.For(Difficulty.Medium), 36);
        for (int i = 0; i < 44; i++) s.OnCorrectCell();
        s.OnMistake();
        s.OnHint();
        Assert.Equal(638, s.CompleteGame(1500, 1));
    }

    [Fact]
    public void Score_NeverNegative()
    {
        var s = new ScoreCalculator(DifficultyRules.For(Difficulty.Hard), 30);
        s.OnMistake(); s.OnHint();
        Assert.Equal(0, s.Score);
    }
}
