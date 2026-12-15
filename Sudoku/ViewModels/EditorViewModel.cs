using System.Collections.ObjectModel;
using System.Windows.Input;
using Sudoku.Data;
using Sudoku.Models;

namespace Sudoku.ViewModels;

/// <summary>Редактор пользовательских уровней.</summary>
public sealed class EditorViewModel : ViewModelBase
{
    private readonly MainViewModel _main;
    private readonly CustomLevel? _editing;
    private CellViewModel? _selected;
    private string _name = "";
    private string _message = "Введите заданные цифры и нажмите «Проверить».";
    private string? _verifiedGrid;    // сетка, для которой подтверждена единственность решения
    private bool _isBusy;

    public ObservableCollection<CellViewModel> Cells { get; } = new();
    public int[] DigitList { get; } = { 1, 2, 3, 4, 5, 6, 7, 8, 9 };

    public string Name { get => _name; set => Set(ref _name, value); }
    public string Message { get => _message; private set => Set(ref _message, value); }
    public string GivensInfo { get; private set; } = "Заданных клеток: 0";
    public string Header => _editing == null ? "Новый уровень" : "Изменение уровня";

    public ICommand SelectCommand { get; }
    public ICommand DigitCommand { get; }
    public ICommand EraseCommand { get; }
    public ICommand ClearCommand { get; }
    public ICommand CheckCommand { get; }
    public ICommand SaveCommand { get; }
    public ICommand BackCommand { get; }

    public EditorViewModel(MainViewModel main, CustomLevel? level)
    {
        _main = main;
        _editing = level;

        var givens = level != null ? GridUtil.Parse(level.Givens) : new int[81];
        for (int i = 0; i < 81; i++) Cells.Add(new CellViewModel(i, givens[i], false));
        if (level != null) Name = level.Name;
        AfterEdit(resetMessage: false);

        SelectCommand = new RelayCommand(p => Select(p as CellViewModel));
        DigitCommand = new RelayCommand(p => SetDigit(Convert.ToInt32(p)));
        EraseCommand = new RelayCommand(_ => SetDigit(0));
        ClearCommand = new RelayCommand(_ => Clear());
        CheckCommand = new RelayCommand(async _ => await CheckAsync(), _ => !_isBusy);
        SaveCommand = new RelayCommand(_ => Save(), _ => !_isBusy);
        BackCommand = new RelayCommand(_ => _main.ShowLevels());
    }

    private int[] Grid() => Cells.Select(c => c.Value).ToArray();

    private void Select(CellViewModel? cell)
    {
        if (_selected != null) _selected.IsSelected = false;
        _selected = cell;
        if (cell != null) cell.IsSelected = true;
    }

    private void SetDigit(int digit)
    {
        if (_selected == null) return;
        _selected.Value = digit;
        AfterEdit();
    }

    private void Clear()
    {
        foreach (var c in Cells) c.Value = 0;
        AfterEdit();
    }

    // После любого изменения: подсветка конфликтов, счётчик клеток, сброс проверки
    private void AfterEdit(bool resetMessage = true)
    {
        var grid = Grid();
        var conflicts = GridUtil.FindConflicts(grid);
        for (int i = 0; i < 81; i++) Cells[i].IsError = conflicts[i];

        int n = GridUtil.CountGivens(grid);
        GivensInfo = $"Заданных клеток: {n}";
        OnPropertyChanged(nameof(GivensInfo));

        _verifiedGrid = null;
        if (resetMessage)
            Message = conflicts.Any(x => x)
                ? "Есть конфликтующие цифры (выделены красным)."
                : "Введите заданные цифры и нажмите «Проверить».";
    }

    private async Task CheckAsync()
    {
        var grid = Grid();
        if (GridUtil.FindConflicts(grid).Any(x => x))
        {
            Message = "Исправьте конфликты: одинаковые цифры в строке, столбце или блоке.";
            return;
        }
        if (GridUtil.CountGivens(grid) == 0)
        {
            Message = "Поле пустое. Введите заданные цифры.";
            return;
        }

        _isBusy = true;
        Message = "Проверка единственности решения…";
        CommandManager.InvalidateRequerySuggested();

        int count = await Task.Run(() => SudokuSolver.CountSolutions(grid, 2));

        _isBusy = false;
        if (count == 0)
            Message = "У этого уровня нет решения.";
        else if (count > 1)
            Message = "У уровня больше одного решения. Добавьте заданные цифры.";
        else
        {
            _verifiedGrid = GridUtil.Format(grid);
            var d = DifficultyRules.FromGivens(GridUtil.CountGivens(grid));
            Message = $"Уровень корректен: решение единственное. Сложность: {DifficultyRules.TitleOf(d)}.";
        }
        CommandManager.InvalidateRequerySuggested();
    }

    private void Save()
    {
        var grid = Grid();
        string formatted = GridUtil.Format(grid);

        if (_verifiedGrid != formatted)
        {
            Message = "Сначала нажмите «Проверить»: уровень должен иметь единственное решение.";
            return;
        }
        if (string.IsNullOrWhiteSpace(Name))
        {
            Message = "Введите название уровня.";
            return;
        }

        var solution = SudokuSolver.Solve(grid)!;
        var level = new CustomLevel(
            _editing?.Id ?? 0, Name.Trim(), formatted, GridUtil.Format(solution),
            DifficultyRules.FromGivens(GridUtil.CountGivens(grid)),
            _editing?.CreatedAt ?? DateTime.Now);

        _main.Repo.SaveLevel(level);
        _main.ShowLevels();
    }
}
