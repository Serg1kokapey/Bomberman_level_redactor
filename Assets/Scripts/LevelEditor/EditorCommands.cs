using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Команда редактора (патерн Command): пряма дія Execute і обернена Undo.
/// Кожна зміна рівня в редакторі — команда, тож її можна скасувати й повторити.
/// </summary>
public interface IEditorCommand
{
    string Name { get; }
    void Execute();
    void Undo();
}

/// <summary>Поставити в клітинку новий вміст (запам'ятовує старий для Undo).</summary>
public class SetCellCommand : IEditorCommand
{
    readonly EditorLevel level;
    readonly Vector2Int cell;
    readonly EditorCell before;
    readonly EditorCell after;

    public SetCellCommand(EditorLevel level, Vector2Int cell, EditorCell after)
    {
        this.level = level;
        this.cell = cell;
        before = level.Get(cell);
        this.after = after;
    }

    public string Name => after.kind == EditorCellKind.Empty ? "Erase" : $"Place {after.kind}";
    public void Execute() => level.Set(cell, after);
    public void Undo() => level.Set(cell, before);
}

/// <summary>
/// Кілька команд як одна: один мазок мишею (натиснув — провів — відпустив) скасовується одним Undo.
/// Undo виконує обернені дії у зворотному порядку.
/// </summary>
public class CompositeCommand : IEditorCommand
{
    readonly List<IEditorCommand> commands = new List<IEditorCommand>();

    public CompositeCommand(string name) => Name = name;

    public string Name { get; }
    public bool IsEmpty => commands.Count == 0;

    /// <summary>Виконати і додати до мазка.</summary>
    public void Run(IEditorCommand command)
    {
        command.Execute();
        commands.Add(command);
    }

    public void Execute()
    {
        foreach (IEditorCommand c in commands) c.Execute();
    }

    public void Undo()
    {
        for (int i = commands.Count - 1; i >= 0; i--) commands[i].Undo();
    }
}

/// <summary>Змінити розмір поля (знімок старих клітинок — для Undo).</summary>
public class ResizeCommand : IEditorCommand
{
    readonly EditorLevel level;
    readonly EditorCell[,] before;
    readonly int width, height;

    public ResizeCommand(EditorLevel level, int width, int height)
    {
        this.level = level;
        this.width = width;
        this.height = height;
        before = level.Snapshot();
    }

    public string Name => $"Resize to {width}×{height}";
    public void Execute() => level.Resize(width, height);
    public void Undo() => level.Restore(before);
}

/// <summary>Змінити плитки підлоги.</summary>
public class SetFloorCommand : IEditorCommand
{
    readonly EditorLevel level;
    readonly string beforeA, beforeB, afterA, afterB;

    public SetFloorCommand(EditorLevel level, string a, string b)
    {
        this.level = level;
        beforeA = level.FloorA;
        beforeB = level.FloorB;
        afterA = a;
        afterB = b;
    }

    public string Name => "Change floor";
    public void Execute() => level.SetFloor(afterA, afterB);
    public void Undo() => level.SetFloor(beforeA, beforeB);
}

/// <summary>Увімкнути / вимкнути літаючого бомбардувальника на рівні.</summary>
public class SetFlyingBomberCommand : IEditorCommand
{
    readonly EditorLevel level;
    readonly bool before, after;

    public SetFlyingBomberCommand(EditorLevel level, bool enabled)
    {
        this.level = level;
        before = level.FlyingBomber;
        after = enabled;
    }

    public string Name => after ? "Enable flying bomber" : "Disable flying bomber";
    public void Execute() => level.FlyingBomber = after;
    public void Undo() => level.FlyingBomber = before;
}

/// <summary>Змінити ліміт часу рівня.</summary>
public class SetTimeLimitCommand : IEditorCommand
{
    readonly EditorLevel level;
    readonly int before, after;

    public SetTimeLimitCommand(EditorLevel level, int seconds)
    {
        this.level = level;
        before = level.TimeLimit;
        after = seconds;
    }

    public string Name => "Change time limit";
    public void Execute() => level.TimeLimit = after;
    public void Undo() => level.TimeLimit = before;
}
