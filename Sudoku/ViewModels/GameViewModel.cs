using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using Sudoku.Data;
using Sudoku.Models;

namespace Sudoku.ViewModels;

/// <summary>Игровой экран: поле, таймер, очки, ошибки, подсказка, отмена, заметки, пауза.</summary>
public sealed class GameViewModel : ViewModelBase
{
    private const int AutosaveEverySec = 15;

    private readonly Repository _repo;
    private readonly Action _exitToMenu;
    private readonly Action _newGame;
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(1) };

    private readonly int[] _givens;
    private readonly int[] _solution;
    private readonly int? _customLevelId;
    private readonly bool _isCustom;
    private readonly ScoreCalculator _score;
    private readonly Stack<CellState> _undo = new();
    private readonly HashSet<int> _awarded = new();   // клетки, за которые очки уже начислялись

    private int _elapsed, _idle, _mistakes, _hints, _points;
    private bool _isPaused, _isFinished, _isWin, _notesMode;
    private CellViewModel? _selected;

    public DifficultyRules Rules { get; }
    public ObservableCollection<CellViewModel> Cells { get; } = new();
    public ObservableCollection<DigitViewModel> Digits { get; } = new();

    public ICommand SelectCommand { get; }
    public ICommand DigitCommand { get; }
    public ICommand EraseCommand { get; }
    public ICommand UndoCommand { get; }
    public ICommand NotesCommand { get; }
    public ICommand HintCommand { get; }
    public ICommand PauseCommand { get; }
    public ICommand MenuCommand { get; }
    public ICommand NewGameCommand { get; }

    public GameViewModel(Repository repo, GameInit init, Action exitToMenu, Action newGame)
    {
        _repo = repo;
        _exitToMenu = exitToMenu;
        _newGame = newGame;

        Rules = DifficultyRules.For(init.Difficulty);
        _givens = init.Givens;
        _solution = init.Solution;
        _customLevelId = init.CustomLevelId;
        _isCustom = init.IsCustom;

        for (int i = 0; i < 81; i++)
        {
            bool given = _givens[i] != 0;
            int value = init.Cells != null ? init.Cells[i] : _givens[i];
            var cell = new CellViewModel(i, value, given);
            if (!given)
            {
                if (init.Notes != null) cell.Notes = init.Notes[i];
                cell.IsError = value != 0 && value != _solution[i];
                if (value != 0 && value == _solution[i]) _awarded.Add(i);
            }
            Cells.Add(cell);
        }

        if (init.Undo != null)
            foreach (var st in init.Undo) _undo.Push(st);

        _elapsed = init.Elapsed;
        _idle = init.Idle;
        _mistakes = init.Mistakes;
        _hints = init.Hints;
        _points = init.Score;
        _score = new ScoreCalculator(Rules, GridUtil.CountGivens(_givens), init.Score);

        for (int d = 1; d <= 9; d++) Digits.Add(new DigitViewModel(d));
        RefreshDigits();

        SelectCommand = new RelayCommand(p => Select(p as CellViewModel), _ => CanEdit);
        DigitCommand = new RelayCommand(p => EnterDigit(Convert.ToInt32(p)), _ => CanEdit);
        EraseCommand = new RelayCommand(_ => Erase(), _ => CanEdit);
        UndoCommand = new RelayCommand(_ => Undo(), _ => CanEdit && _undo.Count > 0);
        NotesCommand = new RelayCommand(_ => ToggleNotes(), _ => CanEdit);
        HintCommand = new RelayCommand(_ => UseHint(), _ => IsHintAvailable);
        PauseCommand = new RelayCommand(_ => IsPaused = !IsPaused, _ => !_isFinished);
        MenuCommand = new RelayCommand(_ => { Shutdown(); _exitToMenu(); });
        NewGameCommand = new RelayCommand(_ => { Shutdown(); _newGame(); });

        _timer.Tick += OnTick;
        _timer.Start();
        SaveProgress();   // сразу сохраняем, чтобы в меню появилась кнопка «Продолжить»
    }

    // ---------- свойства для привязки ----------

    private bool CanEdit => !_isPaused && !_isFinished;

    public string Title => Rules.Title;
    public string ElapsedText => TimeFmt.Format(_elapsed);
    public int Points => _points;
    public string MistakesText => Rules.MaxMistakes is int m ? $"{_mistakes} / {m}" : $"{_mistakes}";

    public bool ShowUndo => Rules.Has(Assist.Undo);
    public bool ShowNotes => Rules.Has(Assist.Notes);
    public bool ShowHint => Rules.HintDelay != null;
    public string NotesLabel => _notesMode ? "Заметки: вкл" : "Заметки: выкл";
    public string PauseLabel => _isPaused ? "Продолжить" : "Пауза";

    public string HintLabel
    {
        get
        {
            if (Rules.HintDelay is not TimeSpan d) return "";
            int left = (int)d.TotalSeconds - _idle;
            return left <= 0 ? "Подсказка" : $"Подсказка через {TimeFmt.Format(left)}";
        }
    }

    /// <summary>Подсказка доступна: вышло время простоя и выбрана неверная/пустая клетка.</summary>
    public bool IsHintAvailable =>
        CanEdit && Rules.HintAllowed(_idle) &&
        _selected is { IsGiven: false } c && c.Value != _solution[c.Index];

    public bool IsPaused
    {
        get => _isPaused;
        set
        {
            if (_isFinished || !Set(ref _isPaused, value)) return;
            if (value) _timer.Stop(); else _timer.Start();
            OnPropertyChanged(nameof(PauseLabel));
            SaveProgress();
            CommandManager.InvalidateRequerySuggested();
        }
    }

    public bool IsFinished => _isFinished;
    public string ResultTitle => _isWin ? "Победа!" : "Поражение";

    public string ResultDetails
    {
        get
        {
            var lines = new List<string>
            {
                $"Уровень: {Rules.Title}",
                $"Время: {TimeFmt.Format(_elapsed)}",
                $"Ошибок: {_mistakes}",
                $"Подсказок: {_hints}",
            };
            if (_isWin)
            {
                lines.Add($"Бонус за скорость: {_score.SpeedBonus}");
                lines.Add($"Бонус без ошибок: {_score.CleanBonus}");
            }
            lines.Add($"Очки: {_points}");
            return string.Join("\n", lines);
        }
    }

    // ---------- выбор клетки и подсветка ----------

    private void Select(CellViewModel? cell)
    {
        if (_selected != null) _selected.IsSelected = false;
        _selected = cell;
        if (cell != null) cell.IsSelected = true;
        UpdateHighlights();
        Refresh();
    }

    private void UpdateHighlights()
    {
        bool on = Rules.Has(Assist.Highlight) && _selected != null;
        foreach (var c in Cells)
        {
            if (!on || c == _selected)
            {
                c.IsRelated = false;
                c.IsSameDigit = false;
                continue;
            }
            var s = _selected!;
            c.IsRelated = c.Row == s.Row || c.Col == s.Col ||
                          (c.Row / 3 == s.Row / 3 && c.Col / 3 == s.Col / 3);
            c.IsSameDigit = s.Value != 0 && c.Value == s.Value;
        }
    }

    private void RefreshDigits()
    {
        bool shading = Rules.Has(Assist.DigitShading);
        foreach (var dg in Digits)
            dg.IsShaded = shading && Cells.Count(c => c.Value == dg.Digit && !c.IsError) >= 9;
    }

    // ---------- действия игрока ----------

    private void PushUndo(CellViewModel c) =>
        _undo.Push(new CellState(c.Index, c.Value, c.Notes, c.IsError));

    private void EnterDigit(int digit)
    {
        var cell = _selected;
        if (cell == null || cell.IsGiven || !CanEdit) return;

        // Режим заметок: цифра добавляется в кандидаты или убирается
        if (_notesMode && Rules.Has(Assist.Notes))
        {
            if (cell.Value != 0) return;
            PushUndo(cell);
            cell.Notes ^= 1 << (digit - 1);
            AfterMove();
            return;
        }

        if (cell.Value == digit) return;
        PushUndo(cell);
        cell.Value = digit;
        cell.Notes = 0;

        if (digit == _solution[cell.Index])          // проверка по эталонному решению
        {
            cell.IsError = false;
            if (_awarded.Add(cell.Index)) _score.OnCorrectCell();   // очки - один раз за клетку
        }
        else
        {
            cell.IsError = true;
            _mistakes++;
            _score.OnMistake();
        }
        AfterMove();
        CheckEnd();
    }

    private void Erase()
    {
        var cell = _selected;
        if (cell == null || cell.IsGiven || !CanEdit) return;
        // Стирать можно только неверную цифру или заметки (верную цифру не стереть)
        bool canErase = cell.IsError || (cell.Value == 0 && cell.Notes != 0);
        if (!canErase) return;
        PushUndo(cell);
        cell.Value = 0;
        cell.Notes = 0;
        cell.IsError = false;
        AfterMove();
    }

    private void Undo()
    {
        if (!Rules.Has(Assist.Undo) || _undo.Count == 0 || !CanEdit) return;
        var st = _undo.Pop();
        var cell = Cells[st.Index];
        cell.Value = st.Value;        // счётчик ошибок при отмене не уменьшается
        cell.Notes = st.Notes;
        cell.IsError = st.IsError;
        AfterMove();
    }

    private void ToggleNotes()
    {
        if (!Rules.Has(Assist.Notes)) return;
        _notesMode = !_notesMode;
        OnPropertyChanged(nameof(NotesLabel));
    }

    private void UseHint()
    {
        var cell = _selected;
        if (cell == null || cell.IsGiven || cell.Value == _solution[cell.Index]) return;
        cell.Value = _solution[cell.Index];
        cell.Notes = 0;
        cell.IsError = false;
        _hints++;
        _awarded.Add(cell.Index);   // клетка, заполненная подсказкой, очков не приносит
        _score.OnHint();
        AfterMove();
        CheckEnd();
    }

    // Любой ход: сбрасывает отсчёт подсказки, обновляет подсветку, цифры, очки и сохраняет партию
    private void AfterMove()
    {
        _idle = 0;
        _points = _score.Score;
        UpdateHighlights();
        RefreshDigits();
        Refresh();
        SaveProgress();
    }

    private void Refresh()
    {
        OnPropertyChanged(nameof(Points));
        OnPropertyChanged(nameof(MistakesText));
        OnPropertyChanged(nameof(HintLabel));
        OnPropertyChanged(nameof(IsHintAvailable));
        CommandManager.InvalidateRequerySuggested();
    }

    // ---------- таймер ----------

    private void OnTick(object? sender, EventArgs e)
    {
        _elapsed++;
        _idle++;
        OnPropertyChanged(nameof(ElapsedText));
        OnPropertyChanged(nameof(HintLabel));
        OnPropertyChanged(nameof(IsHintAvailable));
        CommandManager.InvalidateRequerySuggested();
        if (_elapsed % AutosaveEverySec == 0) SaveProgress();
    }

    // ---------- окончание партии ----------

    private void CheckEnd()
    {
        if (_isFinished) return;
        if (Rules.IsDefeat(_mistakes)) { Finish(false); return; }
        if (Cells.All(c => c.Value == _solution[c.Index])) Finish(true);
    }

    private void Finish(bool win)
    {
        _isFinished = true;
        _isWin = win;
        _timer.Stop();
        if (win) _points = _score.CompleteGame(_elapsed, _mistakes);

        try
        {
            _repo.AddGameAndClearSaved(new GameRecord(
                0, DateTime.Now, Rules.Level, _isCustom, _customLevelId,
                win, _elapsed, _points, _mistakes, _hints));
        }
        catch (Exception ex)
        {
            MessageBox.Show("Не удалось сохранить результат партии:\n" + ex.Message,
                "Судоку", MessageBoxButton.OK, MessageBoxImage.Warning);
        }

        OnPropertyChanged(nameof(IsFinished));
        OnPropertyChanged(nameof(ResultTitle));
        OnPropertyChanged(nameof(ResultDetails));
        OnPropertyChanged(nameof(Points));
        CommandManager.InvalidateRequerySuggested();
    }

    // ---------- автосохранение ----------

    private void SaveProgress()
    {
        if (_isFinished) return;
        try
        {
            _repo.SaveProgress(new SavedGame(
                Rules.Level, _customLevelId, _isCustom,
                GridUtil.Format(_givens),
                GridUtil.Format(_solution),
                GridUtil.Format(Cells.Select(c => c.Value).ToArray()),
                string.Join(",", Cells.Select(c => c.Notes)),
                GameInit.SerializeUndo(_undo.Reverse()),   // от дна стека к вершине
                _elapsed, _idle, _mistakes, _hints, _points));
        }
        catch
        {
            // ошибка автосохранения не должна ронять игру
        }
    }

    /// <summary>Останавливает таймер и сохраняет партию (выход в меню, закрытие окна).</summary>
    public void Shutdown()
    {
        _timer.Stop();
        SaveProgress();
    }

    // ---------- клавиатура (вызывается из GameView.xaml.cs) ----------

    public void KeyDigit(int digit) => EnterDigit(digit);

    public void KeyErase() => Erase();

    public void KeyMove(int dRow, int dCol)
    {
        if (!CanEdit) return;
        if (_selected == null) { Select(Cells[0]); return; }
        int r = Math.Clamp(_selected.Row + dRow, 0, 8);
        int c = Math.Clamp(_selected.Col + dCol, 0, 8);
        Select(Cells[r * 9 + c]);
    }
}
