using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;
using Sudoku.Data;
using Sudoku.Models;

namespace Sudoku.ViewModels;

/// <summary>Строка списка «Мои уровни».</summary>
public sealed class LevelRow
{
    public LevelRow(CustomLevel level) => Level = level;

    public CustomLevel Level { get; }
    public string Name => Level.Name;
    public string Info =>
        $"{DifficultyRules.TitleOf(Level.Difficulty)} · {Level.GivensCount} клеток · {Level.CreatedAt:dd.MM.yyyy}";
}

public sealed class LevelsViewModel : ViewModelBase
{
    private readonly MainViewModel _main;

    public ObservableCollection<LevelRow> Levels { get; } = new();
    public bool IsEmpty => Levels.Count == 0;

    public ICommand CreateCommand { get; }
    public ICommand PlayCommand { get; }
    public ICommand EditCommand { get; }
    public ICommand DeleteCommand { get; }
    public ICommand BackCommand { get; }

    public LevelsViewModel(MainViewModel main)
    {
        _main = main;
        foreach (var l in main.Repo.GetLevels()) Levels.Add(new LevelRow(l));

        CreateCommand = new RelayCommand(_ => _main.ShowEditor(null));
        PlayCommand = new RelayCommand(p => { if (p is LevelRow r) _main.PlayCustom(r.Level); });
        EditCommand = new RelayCommand(p => { if (p is LevelRow r) _main.ShowEditor(r.Level); });
        DeleteCommand = new RelayCommand(p => { if (p is LevelRow r) Delete(r); });
        BackCommand = new RelayCommand(_ => _main.ShowMenu());
    }

    private void Delete(LevelRow row)
    {
        var answer = MessageBox.Show($"Удалить уровень «{row.Name}»?", "Мои уровни",
            MessageBoxButton.YesNo, MessageBoxImage.Question);
        if (answer != MessageBoxResult.Yes) return;

        _main.Repo.DeleteLevel(row.Level.Id);
        Levels.Remove(row);
        OnPropertyChanged(nameof(IsEmpty));
    }
}
