using System.ComponentModel;
using System.Windows;
using Sudoku.ViewModels;

namespace Sudoku;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
    }

    // При закрытии окна посреди партии сохраняем её
    private void Window_Closing(object? sender, CancelEventArgs e)
    {
        (DataContext as MainViewModel)?.OnWindowClosing();
    }
}
