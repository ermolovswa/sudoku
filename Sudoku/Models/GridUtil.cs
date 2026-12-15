namespace Sudoku.Models;

/// <summary>Вспомогательные методы для сетки 9x9, хранимой массивом из 81 числа.</summary>
public static class GridUtil
{
    public static int[] Parse(string s)
    {
        var g = new int[81];
        for (int i = 0; i < 81 && i < s.Length; i++)
            g[i] = s[i] - '0';
        return g;
    }

    public static string Format(int[] g) =>
        new string(g.Select(v => (char)('0' + v)).ToArray());

    public static int CountGivens(int[] g) => g.Count(v => v != 0);

    /// <summary>Признак конфликта для каждой клетки
    /// (такая же цифра есть в её строке, столбце или блоке).</summary>
    public static bool[] FindConflicts(int[] g)
    {
        var res = new bool[81];
        for (int i = 0; i < 81; i++)
        {
            if (g[i] == 0) continue;
            for (int j = 0; j < 81; j++)
            {
                if (i == j || g[j] != g[i]) continue;
                bool sameRow = i / 9 == j / 9;
                bool sameCol = i % 9 == j % 9;
                bool sameBox = i / 27 == j / 27 && i % 9 / 3 == j % 9 / 3;
                if (sameRow || sameCol || sameBox) { res[i] = true; break; }
            }
        }
        return res;
    }
}
