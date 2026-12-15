using System.Windows.Input;
using Sudoku.Models;

namespace Sudoku.ViewModels;

/// <summary>Выбор сложности и фоновая генерация уровня.</summary>
public sealed class DifficultyViewModel : ViewModelBase
{
    private readonly MainViewModel _main;
    private CancellationTokenSource? _cts;
    private bool _isBusy;

    public IReadOnlyList<DifficultyRules> Levels { get; } =
        Enum.GetValues<Difficulty>().Select(DifficultyRules.For).ToList();

    public bool IsBusy
    {
        get => _isBusy;
        private set
        {
            if (Set(ref _isBusy, value)) CommandManager.InvalidateRequerySuggested();
        }
    }

    public ICommand PlayCommand { get; }
    public ICommand CancelCommand { get; }
    public ICommand BackCommand { get; }

    public DifficultyViewModel(MainViewModel main)
    {
        _main = main;
        PlayCommand = new RelayCommand(async p => await StartAsync((Difficulty)p!), _ => !IsBusy);
        CancelCommand = new RelayCommand(_ => _cts?.Cancel(), _ => IsBusy);
        BackCommand = new RelayCommand(_ => _main.ShowMenu(), _ => !IsBusy);
    }

    private async Task StartAsync(Difficulty difficulty)
    {
        if (IsBusy) return;
        IsBusy = true;
        _cts = new CancellationTokenSource();
        var token = _cts.Token;
        try
        {
            // Генерация в фоновом потоке, чтобы окно не «зависало»
            var level = await Task.Run(() => new LevelGenerator().Generate(difficulty, token), token);
            _main.StartGame(GameInit.FromGenerated(level));
        }
        catch (OperationCanceledException)
        {
            // пользователь нажал «Отмена»
        }
        finally
        {
            IsBusy = false;
        }
    }
}
