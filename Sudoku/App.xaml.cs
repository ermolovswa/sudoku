using System.Windows;
using Sudoku.Data;
using Sudoku.ViewModels;

namespace Sudoku;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        try
        {
            Database.Init();   // создаёт папку и таблицы, если их ещё нет
        }
        catch (Exception ex)
        {
            MessageBox.Show("Не удалось открыть базу данных:\n" + ex.Message,
                "Судоку", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown();
            return;
        }

        var window = new MainWindow { DataContext = new MainViewModel(new Repository()) };
        MainWindow = window;
        window.Show();
    }
}
