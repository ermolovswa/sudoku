namespace Sudoku.Models;

public enum Difficulty { Easy = 0, Medium = 1, Hard = 2, Expert = 3 }

/// <summary>Вспомогательные функции (битовые флаги).</summary>
[Flags]
public enum Assist
{
    None = 0,
    Undo = 1,          // отмена хода
    Notes = 2,         // режим заметок («карандаш»)
    Highlight = 4,     // подсветка строки, столбца, блока и одинаковых цифр
    DigitShading = 8,  // затенение завершённой цифры
    All = Undo | Notes | Highlight | DigitShading
}

/// <summary>Таблица правил уровней сложности (из ТЗ).</summary>
public sealed record DifficultyRules(
    Difficulty Level,
    int MinGivens,
    int MaxGivens,
    int? MaxMistakes,        // null - без ограничений
    Assist Assists,
    TimeSpan? HintDelay,     // null - подсказок нет
    int PointsPerCell)
{
    private static readonly DifficultyRules[] Table =
    {
        new DifficultyRules(Difficulty.Easy, 40, 45, null, Assist.All,
            TimeSpan.FromMinutes(1), 10),
        new DifficultyRules(Difficulty.Medium, 34, 39, 5,
            Assist.Undo | Assist.Notes | Assist.Highlight,
            TimeSpan.FromMinutes(2), 15),
        new DifficultyRules(Difficulty.Hard, 28, 33, 3,
            Assist.Undo | Assist.Notes,
            TimeSpan.FromMinutes(3), 20),
        new DifficultyRules(Difficulty.Expert, 22, 27, 0, Assist.None, null, 30),
    };

    public static DifficultyRules For(Difficulty level) => Table[(int)level];

    /// <summary>Сложность пользовательского уровня по числу заданных клеток.</summary>
    public static Difficulty FromGivens(int givens) =>
        givens >= 40 ? Difficulty.Easy :
        givens >= 34 ? Difficulty.Medium :
        givens >= 28 ? Difficulty.Hard : Difficulty.Expert;

    public static string TitleOf(Difficulty d) => d switch
    {
        Difficulty.Easy => "Лёгкий",
        Difficulty.Medium => "Средний",
        Difficulty.Hard => "Сложный",
        _ => "Экспертный",
    };

    public string Title => TitleOf(Level);

    public bool Has(Assist a) => (Assists & a) == a;

    /// <summary>Поражение, если ошибок больше допустимого.</summary>
    public bool IsDefeat(int mistakes) => MaxMistakes is int max && mistakes > max;

    /// <summary>Подсказка доступна, если с последнего хода прошло достаточно времени.</summary>
    public bool HintAllowed(int idleSeconds) =>
        HintDelay is TimeSpan d && idleSeconds >= d.TotalSeconds;

    public string MistakesText => MaxMistakes switch
    {
        null => "без ограничений",
        0 => "без права на ошибку",
        int m => $"до {m}",
    };

    public string HintText => HintDelay is TimeSpan d
        ? $"через {(int)d.TotalMinutes} мин"
        : "нет";

    /// <summary>Описание уровня для экрана выбора сложности.</summary>
    public string Description =>
        $"{MinGivens}–{MaxGivens} клеток · ошибки: {MistakesText} · подсказка: {HintText} · {PointsPerCell} очк./клетка";
}
