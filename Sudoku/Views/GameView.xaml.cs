using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Sudoku.ViewModels;

namespace Sudoku.Views;

public partial class GameView : UserControl
{
    public GameView() => InitializeComponent();

    private void OnLoaded(object sender, RoutedEventArgs e) => Focus();

    // Ввод с клавиатуры: цифры 1-9, Delete/Backspace - стереть, стрелки - перемещение
    private void OnKeyDown(object sender, KeyEventArgs e)
    {
        if (DataContext is not GameViewModel vm) return;

        int digit = 0;
        if (e.Key >= Key.D1 && e.Key <= Key.D9) digit = e.Key - Key.D0;
        else if (e.Key >= Key.NumPad1 && e.Key <= Key.NumPad9) digit = e.Key - Key.NumPad0;

        if (digit != 0) { vm.KeyDigit(digit); e.Handled = true; return; }

        switch (e.Key)
        {
            case Key.Delete:
            case Key.Back: vm.KeyErase(); e.Handled = true; break;
            case Key.Up: vm.KeyMove(-1, 0); e.Handled = true; break;
            case Key.Down: vm.KeyMove(1, 0); e.Handled = true; break;
            case Key.Left: vm.KeyMove(0, -1); e.Handled = true; break;
            case Key.Right: vm.KeyMove(0, 1); e.Handled = true; break;
        }
    }
}
