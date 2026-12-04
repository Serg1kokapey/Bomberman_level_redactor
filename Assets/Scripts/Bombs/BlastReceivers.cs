using System.Collections.Generic;

/// <summary>
/// Реєстр усіх, кого може зачепити вибух. Вибух перевіряє лише цей список,
/// тож не треба ні колайдерів, ні пошуку об'єктів по сцені.
/// </summary>
public static class BlastReceivers
{
    static readonly List<IBlastReceiver> receivers = new List<IBlastReceiver>();

    /// <summary>Скидання на початку кожного запуску гри: у проєкті вимкнено Domain Reload, тож статичні поля
    /// інакше переживають вихід із Play mode разом із посиланнями на вже знищені об'єкти.</summary>
    [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => receivers.Clear();

    public static void Register(IBlastReceiver receiver)
    {
        if (!receivers.Contains(receiver)) receivers.Add(receiver);
    }

    public static void Unregister(IBlastReceiver receiver) => receivers.Remove(receiver);

    /// <summary>
    /// Копія списку: OnBlast може знищити об'єкт і зняти його з реєстру прямо під час обходу.
    /// </summary>
    public static IBlastReceiver[] Snapshot() => receivers.ToArray();
}
