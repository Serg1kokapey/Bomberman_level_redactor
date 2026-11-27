using System;
using System.Collections.Generic;

/// <summary>
/// Історія змін редактора: два стеки команд.
///   Execute / Push — команда йде в стек Undo, а стек Redo ОЧИЩУЄТЬСЯ (нова дія скасовує «майбутнє»);
///   Undo — знімає команду зі стека Undo, виконує обернену дію, кладе її в стек Redo;
///   Redo — навпаки.
/// Undo/Redo на порожньому стеку повертають false — редактор показує «Історія порожня».
/// </summary>
public class CommandHistory
{
    readonly Stack<IEditorCommand> undo = new Stack<IEditorCommand>();
    readonly Stack<IEditorCommand> redo = new Stack<IEditorCommand>();

    /// <summary>Зростає з кожною зміною (дія, Undo, Redo) — для позначки «є незбережені зміни».</summary>
    public int Revision { get; private set; }

    public bool CanUndo => undo.Count > 0;
    public bool CanRedo => redo.Count > 0;
    public int UndoCount => undo.Count;
    public int RedoCount => redo.Count;

    public event Action Changed;

    /// <summary>Виконати нову дію і записати її в історію.</summary>
    public void Execute(IEditorCommand command)
    {
        command.Execute();
        Push(command);
    }

    /// <summary>Записати дію, яку вже виконано (мазок мишею виконується по клітинках під час руху).</summary>
    public void Push(IEditorCommand command)
    {
        undo.Push(command);
        redo.Clear(); // нова дія очищує Redo
        Bump();
    }

    public bool Undo()
    {
        if (undo.Count == 0) return false;
        IEditorCommand command = undo.Pop();
        command.Undo();
        redo.Push(command);
        Bump();
        return true;
    }

    public bool Redo()
    {
        if (redo.Count == 0) return false;
        IEditorCommand command = redo.Pop();
        command.Execute();
        undo.Push(command);
        Bump();
        return true;
    }

    public void Clear()
    {
        undo.Clear();
        redo.Clear();
        Bump();
    }

    void Bump()
    {
        Revision++;
        Changed?.Invoke();
    }
}
