using UnityEngine;

/// <summary>
/// Той, кого може зачепити вибух (гравець, ворог, згодом бонуси).
/// Реалізація реєструється в BlastReceivers в OnEnable і знімається в OnDisable.
/// </summary>
public interface IBlastReceiver
{
    /// <summary>Світова позиція — за нею визначається клітинка сітки.</summary>
    Vector3 Position { get; }

    /// <summary>Вогонь вибуху потрапив у клітинку цього об'єкта.</summary>
    void OnBlast();
}
