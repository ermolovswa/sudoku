using System.Numerics;

namespace Sudoku.Models;

/// <summary>Решатель: поиск с возвратом + эвристика MRV + битовые маски.</summary>
public static class SudokuSolver
{
    private sealed class State
    {
        public readonly int[] Cells = new int[81];
        public readonly int[] Rows = new int[9];
        public readonly int[] Cols = new int[9];
        public readonly int[] Boxes = new int[9];

        public State(int[] grid)
        {
            for (int i = 0; i < 81; i++)
                if (grid[i] != 0) Set(i, grid[i]);
        }

        public static int BoxOf(int i) => i / 27 * 3 + i % 9 / 3;

        public void Set(int i, int d)
        {
            int bit = 1 << (d - 1);
            Cells[i] = d;
            Rows[i / 9] |= bit;
            Cols[i % 9] |= bit;
            Boxes[BoxOf(i)] |= bit;
        }

        public void Clear(int i)
        {
            int bit = 1 << (Cells[i] - 1);
            Rows[i / 9] &= ~bit;
            Cols[i % 9] &= ~bit;
            Boxes[BoxOf(i)] &= ~bit;
            Cells[i] = 0;
        }

        public int Candidates(int i) =>
            ~(Rows[i / 9] | Cols[i % 9] | Boxes[BoxOf(i)]) & 0x1FF;
    }

    /// <summary>Одно решение или null, если решения нет.
    /// С генератором rng решение получается случайным.</summary>
    public static int[]? Solve(int[] grid, Random? rng = null)
    {
        var s = new State(grid);
        int found = 0;
        int[]? result = null;
        Search(s, ref found, 1, rng, r => result = r);
        return result;
    }

    /// <summary>Число решений, но не более limit (для проверки единственности limit = 2).</summary>
    public static int CountSolutions(int[] grid, int limit = 2)
    {
        var s = new State(grid);
        int found = 0;
        Search(s, ref found, limit, null, null);
        return found;
    }

    // true - набрано нужное число решений, перебор можно прекращать
    private static bool Search(State s, ref int found, int limit,
        Random? rng, Action<int[]>? onSolution)
    {
        int best = -1, bestMask = 0, bestCount = 10;
        for (int i = 0; i < 81; i++)               // выбор клетки по MRV
        {
            if (s.Cells[i] != 0) continue;
            int mask = s.Candidates(i);
            int n = BitOperations.PopCount((uint)mask);
            if (n == 0) return false;              // тупик
            if (n < bestCount)
            {
                best = i; bestMask = mask; bestCount = n;
                if (n == 1) break;
            }
        }

        if (best < 0)                              // пустых клеток нет - решение найдено
        {
            found++;
            onSolution?.Invoke((int[])s.Cells.Clone());
            return found >= limit;
        }

        foreach (int d in Digits(bestMask, rng))
        {
            s.Set(best, d);
            bool stop = Search(s, ref found, limit, rng, onSolution);
            s.Clear(best);                         // возврат
            if (stop) return true;
        }
        return false;
    }

    private static List<int> Digits(int mask, Random? rng)
    {
        var list = new List<int>(9);
        for (int d = 1; d <= 9; d++)
            if ((mask & (1 << (d - 1))) != 0) list.Add(d);

        if (rng != null)                           // перемешивание Фишера-Йейтса
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        return list;
    }
}
