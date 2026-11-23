using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Пошук найкоротшого шляху по сітці алгоритмом A* з манхеттенською евристикою.
///
/// Рух — лише в 4 напрямки, вартість кроку 1, тож евристика h = |dx| + |dy| (манхеттенська
/// відстань) допустима й монотонна: A* гарантовано знаходить найкоротший шлях і не
/// розглядає жодну клітинку двічі.
///   g(n) — кроків від старту до n;  f(n) = g(n) + h(n).
/// Відкрита множина — бінарна купа за f (при рівних f — за більшим g, щоб іти «вглиб»).
///
/// Клас не виділяє пам'ять при повторних викликах на полі того самого розміру.
/// </summary>
public class AStarPathfinder
{
    static readonly Vector2Int[] Directions =
    {
        Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left
    };

    int width, height;
    int[] gScore;           // -1 = ще не бачили
    int[] cameFrom;         // індекс попередньої клітинки
    bool[] closed;
    readonly MinHeap open = new MinHeap();

    /// <summary>Скільки клітинок розкрив останній пошук (для налагодження / звіту).</summary>
    public int LastExpanded { get; private set; }

    /// <summary>Манхеттенська відстань між клітинками.</summary>
    public static int Manhattan(Vector2Int a, Vector2Int b) => Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y);

    /// <summary>
    /// Знайти шлях від start до goal. У path записуються клітинки після start до goal включно.
    /// isWalkable(cell) визначає прохідність; start вважається прохідним завжди.
    /// Повертає false, якщо шляху немає.
    /// </summary>
    public bool FindPath(int fieldWidth, int fieldHeight, Vector2Int start, Vector2Int goal,
                         Func<Vector2Int, bool> isWalkable, List<Vector2Int> path)
    {
        path.Clear();
        LastExpanded = 0;
        if (!InBounds(start, fieldWidth, fieldHeight) || !InBounds(goal, fieldWidth, fieldHeight)) return false;
        if (start == goal) return true;
        if (!isWalkable(goal)) return false;

        Prepare(fieldWidth, fieldHeight);

        int startIndex = Index(start);
        gScore[startIndex] = 0;
        open.Push(startIndex, Manhattan(start, goal), 0);

        int goalIndex = Index(goal);
        while (open.Count > 0)
        {
            int current = open.Pop();
            if (closed[current]) continue; // застарілий запис у купі
            closed[current] = true;
            LastExpanded++;

            if (current == goalIndex)
            {
                Reconstruct(goalIndex, startIndex, path);
                return true;
            }

            Vector2Int cell = new Vector2Int(current % width, current / width);
            int nextG = gScore[current] + 1;

            foreach (Vector2Int dir in Directions)
            {
                Vector2Int next = cell + dir;
                if (!InBounds(next, width, height)) continue;
                int ni = Index(next);
                if (closed[ni] || !isWalkable(next)) continue;
                if (gScore[ni] >= 0 && gScore[ni] <= nextG) continue; // вже знаємо коротший шлях

                gScore[ni] = nextG;
                cameFrom[ni] = current;
                open.Push(ni, nextG + Manhattan(next, goal), nextG);
            }
        }
        return false;
    }

    void Prepare(int w, int h)
    {
        int size = w * h;
        if (gScore == null || gScore.Length != size)
        {
            gScore = new int[size];
            cameFrom = new int[size];
            closed = new bool[size];
        }
        width = w;
        height = h;
        for (int i = 0; i < size; i++) { gScore[i] = -1; closed[i] = false; }
        open.Clear();
    }

    void Reconstruct(int goalIndex, int startIndex, List<Vector2Int> path)
    {
        for (int i = goalIndex; i != startIndex; i = cameFrom[i])
            path.Add(new Vector2Int(i % width, i / width));
        path.Reverse();
    }

    int Index(Vector2Int c) => c.y * width + c.x;
    static bool InBounds(Vector2Int c, int w, int h) => c.x >= 0 && c.y >= 0 && c.x < w && c.y < h;

    /// <summary>Бінарна купа: менший f першим, при рівних f — більший g.</summary>
    class MinHeap
    {
        readonly List<(int index, int f, int g)> items = new List<(int, int, int)>();

        public int Count => items.Count;
        public void Clear() => items.Clear();

        public void Push(int index, int f, int g)
        {
            items.Add((index, f, g));
            int i = items.Count - 1;
            while (i > 0)
            {
                int parent = (i - 1) / 2;
                if (!Less(items[i], items[parent])) break;
                (items[i], items[parent]) = (items[parent], items[i]);
                i = parent;
            }
        }

        public int Pop()
        {
            int top = items[0].index;
            int last = items.Count - 1;
            items[0] = items[last];
            items.RemoveAt(last);

            int i = 0;
            while (true)
            {
                int l = i * 2 + 1, r = l + 1, best = i;
                if (l < items.Count && Less(items[l], items[best])) best = l;
                if (r < items.Count && Less(items[r], items[best])) best = r;
                if (best == i) break;
                (items[i], items[best]) = (items[best], items[i]);
                i = best;
            }
            return top;
        }

        static bool Less((int index, int f, int g) a, (int index, int f, int g) b) =>
            a.f < b.f || (a.f == b.f && a.g > b.g);
    }
}
