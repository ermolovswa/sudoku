using System.Text;
using System.Windows;

namespace Sudoku.ViewModels;

/// <summary>Состояние клетки для стека отмены.</summary>
public sealed record CellState(int Index, int Value, int Notes, bool IsError);

/// <summary>Клетка поля 9x9 (используется и в игре, и в редакторе).</summary>
public sealed class CellViewModel : ViewModelBase
{
    private int _value, _notes;
    private bool _isError, _isSelected, _isRelated, _isSameDigit;

    public CellViewModel(int index, int value, bool isGiven)
    {
        Index = index;
        Row = index / 9;
        Col = index % 9;
        _value = value;
        IsGiven = isGiven;
        // Толстые линии между блоками 3x3 и по внешней рамке
        Borders = new Thickness(
            Col % 3 == 0 ? 2 : 0.5,
            Row % 3 == 0 ? 2 : 0.5,
            Col == 8 ? 2 : 0,
            Row == 8 ? 2 : 0);
    }

    public int Index { get; }
    public int Row { get; }
    public int Col { get; }
    public bool IsGiven { get; }
    public Thickness Borders { get; }

    public int Value
    {
        get => _value;
        set
        {
            if (Set(ref _value, value))
            {
                OnPropertyChanged(nameof(Text));
                OnPropertyChanged(nameof(NotesText));
            }
        }
    }

    /// <summary>Заметки: 9-битная маска (бит d-1 = цифра d).</summary>
    public int Notes
    {
        get => _notes;
        set
        {
            if (Set(ref _notes, value))
                OnPropertyChanged(nameof(NotesText));
        }
    }

    public bool IsError { get => _isError; set => Set(ref _isError, value); }
    public bool IsSelected { get => _isSelected; set => Set(ref _isSelected, value); }
    public bool IsRelated { get => _isRelated; set => Set(ref _isRelated, value); }
    public bool IsSameDigit { get => _isSameDigit; set => Set(ref _isSameDigit, value); }

    public string Text => _value == 0 ? "" : _value.ToString();

    /// <summary>Заметки в виде трёх строк по три символа (1 2 3 / 4 5 6 / 7 8 9).</summary>
    public string NotesText
    {
        get
        {
            if (_value != 0 || _notes == 0) return "";
            var rows = new string[3];
            for (int r = 0; r < 3; r++)
            {
                var sb = new StringBuilder();
                for (int c = 0; c < 3; c++)
                {
                    int d = r * 3 + c + 1;
                    sb.Append((_notes & (1 << (d - 1))) != 0 ? d.ToString() : " ");
                    if (c < 2) sb.Append(' ');
                }
                rows[r] = sb.ToString();
            }
            return string.Join("\n", rows);
        }
    }
}

/// <summary>Кнопка цифры на цифровой панели.</summary>
public sealed class DigitViewModel : ViewModelBase
{
    private bool _isShaded;

    public DigitViewModel(int digit) => Digit = digit;

    public int Digit { get; }

    /// <summary>Цифра уже полностью размещена на поле (затеняется).</summary>
    public bool IsShaded { get => _isShaded; set => Set(ref _isShaded, value); }
}
