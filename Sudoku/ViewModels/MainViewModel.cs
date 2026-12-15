using Sudoku.Data;

namespace Sudoku.ViewModels;

/// <summary>Главная ViewModel: хранит текущий экран и выполняет навигацию.</summary>
public sealed class MainViewModel : ViewModelBase
{
    private object? _current;

    public Repository Repo { get; }

    /// <summary>Текущий экран (ViewModel). View подбирается через DataTemplate в MainWindow.xaml.</summary>
    public object? Current
    {
        get => _current;
        private set => Set(ref _current, value);
    }

    public MainViewModel(Repository repo)
    {
        Repo = repo;
        ShowMenu();
    }

    public void ShowMenu() => Current = new MenuViewModel(this);
    public void ShowDifficulty() => Current = new DifficultyViewModel(this);
    public void ShowStats() => Current = new StatsViewModel(this);
    public void ShowLevels() => Current = new LevelsViewModel(this);
    public void ShowEditor(CustomLevel? level) => Current = new EditorViewModel(this, level);

    public void StartGame(GameInit init) =>
        Current = new GameViewModel(Repo, init, ShowMenu, ShowDifficulty);

    public void Continue()
    {
        var saved = Repo.LoadProgress();
        if (saved != null) StartGame(GameInit.FromSaved(saved));
    }

    public void PlayCustom(CustomLevel level) => StartGame(GameInit.FromLevel(level));

    /// <summary>Закрытие окна: если идёт партия, сохраняем её.</summary>
    public void OnWindowClosing()
    {
        if (Current is GameViewModel g) g.Shutdown();
    }
}
