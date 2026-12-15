using System.ComponentModel;
using System.Windows.Data;
using System.Windows.Input;
using Sudoku.Data;
using Sudoku.Models;

namespace Sudoku.ViewModels;

/// <summary>Строка истории партий.</summary>
public sealed class GameRow
{
    public DateTime Date { get; init; }
    public string DateText => Date.ToString("dd.MM.yyyy HH:mm");
    public Difficulty Difficulty { get; init; }
    public string DifficultyTitle => DifficultyRules.TitleOf(Difficulty);
    public string Source { get; init; } = "";
    public bool IsWin { get; init; }
    public string ResultText => IsWin ? "Победа" : "Поражение";
    public int DurationSec { get; init; }
    public string DurationText => TimeFmt.Format(DurationSec);
    public int Score { get; init; }
    public int Mistakes { get; init; }
    public int Hints { get; init; }
}

/// <summary>Строка таблицы «лучшее и среднее время».</summary>
public sealed record TimeRow(string Level, string Wins, string Best, string Average);

public sealed class StatsViewModel : ViewModelBase
{
    private int _difficultyFilter, _resultFilter, _sortIndex;

    public string TotalGames { get; }
    public string Wins { get; }
    public string WinRate { get; }
    public string TotalTime { get; }
    public string TotalScore { get; }
    public string CurrentStreak { get; }
    public string BestStreak { get; }
    public List<TimeRow> Times { get; }

    public ICollectionView History { get; }

    public string[] DifficultyFilters { get; } =
        { "Все уровни", "Лёгкий", "Средний", "Сложный", "Экспертный" };
    public string[] ResultFilters { get; } = { "Все результаты", "Победы", "Поражения" };
    public string[] SortOptions { get; } =
    {
        "Дата: новые сверху", "Дата: старые сверху",
        "Время: быстрые сверху", "Время: долгие сверху",
        "Очки: больше сверху", "Очки: меньше сверху",
    };

    public int DifficultyFilter
    {
        get => _difficultyFilter;
        set { if (Set(ref _difficultyFilter, value)) History.Refresh(); }
    }

    public int ResultFilter
    {
        get => _resultFilter;
        set { if (Set(ref _resultFilter, value)) History.Refresh(); }
    }

    public int SortIndex
    {
        get => _sortIndex;
        set { if (Set(ref _sortIndex, value)) ApplySort(); }
    }

    public ICommand BackCommand { get; }

    public StatsViewModel(MainViewModel main)
    {
        BackCommand = new RelayCommand(_ => main.ShowMenu());

        var games = main.Repo.GetGames();
        var summary = main.Repo.GetSummary();       // SQL: COUNT / SUM
        var times = main.Repo.GetTimes();           // SQL: MIN / AVG / GROUP BY

        TotalGames = summary.Total.ToString();
        Wins = summary.Wins.ToString();
        WinRate = summary.Total == 0 ? "0%" : $"{summary.Wins * 100.0 / summary.Total:0.#}%";
        TotalTime = TimeFmt.Format((int)Math.Min(summary.TotalSeconds, int.MaxValue));
        TotalScore = summary.TotalScore.ToString();

        // Серии побед считаем по истории в хронологическом порядке
        int best = 0, run = 0;
        foreach (var g in games.OrderBy(x => x.PlayedAt))
        {
            run = g.IsWin ? run + 1 : 0;
            best = Math.Max(best, run);
        }
        CurrentStreak = run.ToString();
        BestStreak = best.ToString();

        Times = Enum.GetValues<Difficulty>().Select(d =>
            times.TryGetValue(d, out var t)
                ? new TimeRow(DifficultyRules.TitleOf(d), t.Wins.ToString(),
                    TimeFmt.Format(t.BestSec), TimeFmt.Format((int)Math.Round(t.AvgSec)))
                : new TimeRow(DifficultyRules.TitleOf(d), "0", "—", "—")).ToList();

        var rows = games.Select(g => new GameRow
        {
            Date = g.PlayedAt,
            Difficulty = g.Difficulty,
            Source = g.IsCustom ? "Мой уровень" : "Случайный",
            IsWin = g.IsWin,
            DurationSec = g.DurationSec,
            Score = g.Score,
            Mistakes = g.Mistakes,
            Hints = g.HintsUsed,
        }).ToList();

        History = CollectionViewSource.GetDefaultView(rows);
        History.Filter = FilterRow;
        ApplySort();
    }

    private bool FilterRow(object o)
    {
        if (o is not GameRow r) return false;
        if (_difficultyFilter > 0 && (int)r.Difficulty != _difficultyFilter - 1) return false;
        if (_resultFilter == 1 && !r.IsWin) return false;
        if (_resultFilter == 2 && r.IsWin) return false;
        return true;
    }

    private void ApplySort()
    {
        History.SortDescriptions.Clear();
        var (prop, dir) = _sortIndex switch
        {
            1 => (nameof(GameRow.Date), ListSortDirection.Ascending),
            2 => (nameof(GameRow.DurationSec), ListSortDirection.Ascending),
            3 => (nameof(GameRow.DurationSec), ListSortDirection.Descending),
            4 => (nameof(GameRow.Score), ListSortDirection.Descending),
            5 => (nameof(GameRow.Score), ListSortDirection.Ascending),
            _ => (nameof(GameRow.Date), ListSortDirection.Descending),
        };
        History.SortDescriptions.Add(new SortDescription(prop, dir));
    }
}
