using System.Windows;
using System.Windows.Input;

namespace Sudoku.ViewModels;

public sealed class MenuViewModel : ViewModelBase
{
    public bool HasSavedGame { get; }

    public ICommand PlayCommand { get; }
    public ICommand ContinueCommand { get; }
    public ICommand StatsCommand { get; }
    public ICommand LevelsCommand { get; }
    public ICommand ExitCommand { get; }

    public MenuViewModel(MainViewModel main)
    {
        HasSavedGame = SafeHasSaved(main);
        PlayCommand = new RelayCommand(_ => main.ShowDifficulty());
        ContinueCommand = new RelayCommand(_ => main.Continue());
        StatsCommand = new RelayCommand(_ => main.ShowStats());
        LevelsCommand = new RelayCommand(_ => main.ShowLevels());
        ExitCommand = new RelayCommand(_ => Application.Current.Shutdown());
    }

    private static bool SafeHasSaved(MainViewModel main)
    {
        try { return main.Repo.HasSavedGame(); }
        catch { return false; }
    }
}
