using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Бонус, що лежить у клітинці. Гравець підбирає його, коли заходить у клітинку (PlayerPowerUps).
/// Вогонь вибуху знищує бонус, але щойно випалий бонус кілька секунд захищений,
/// щоб його не спалив той самий вибух, що розбив коробку.
/// </summary>
public class PowerUp : MonoBehaviour, IBlastReceiver
{
    public PowerUpType type;

    [Tooltip("Модель, яка обертається і погойдується.")]
    public Transform model;

    [Tooltip("Скільки секунд після появи бонус не горить у вогні.")]
    [Min(0f)] public float blastImmunity = 1.5f;

    public float spinSpeed = 90f;
    public float bobHeight = 0.06f;
    public float bobSpeed = 3f;

    // усі бонуси на полі за клітинками — щоб гравець знаходив свій без пошуку по сцені
    static readonly Dictionary<Vector2Int, PowerUp> byCell = new Dictionary<Vector2Int, PowerUp>();

    float spawnTime;
    Vector3 modelBasePos;
    bool registered;

    public Vector2Int Cell { get; private set; }
    public Vector3 Position => transform.position;

    /// <summary>Скидання на початку кожного запуску гри: у проєкті вимкнено Domain Reload, тож статичні поля
    /// інакше переживають вихід із Play mode разом із посиланнями на вже знищені об'єкти.</summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => byCell.Clear();

    /// <summary>Бонус у клітинці, якщо він там є.</summary>
    public static bool TryGetAt(Vector2Int cell, out PowerUp powerUp) => byCell.TryGetValue(cell, out powerUp);

    /// <summary>Прибрати всі бонуси з поля (перезавантаження рівня).</summary>
    public static void DestroyAll()
    {
        foreach (var p in new List<PowerUp>(byCell.Values))
            if (p != null) Destroy(p.gameObject);
        byCell.Clear();
    }

    public void Init(Vector2Int cell)
    {
        Cell = cell;
        spawnTime = Time.time;
        if (model == null) model = transform;
        modelBasePos = model.localPosition;

        if (byCell.TryGetValue(cell, out PowerUp old) && old != null && old != this)
            Destroy(old.gameObject); // у клітинці може лежати лише один бонус
        byCell[cell] = this;
        registered = true;
    }

    void OnEnable() => BlastReceivers.Register(this);

    void OnDisable()
    {
        BlastReceivers.Unregister(this);
        if (registered && byCell.TryGetValue(Cell, out PowerUp p) && p == this) byCell.Remove(Cell);
        registered = false;
    }

    void Update()
    {
        if (model == null) return;
        model.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);
        model.localPosition = modelBasePos + Vector3.up * (Mathf.Sin(Time.time * bobSpeed) * bobHeight);
    }

    /// <summary>Гравець підібрав бонус.</summary>
    public void Collect() => Destroy(gameObject);

    public void OnBlast()
    {
        if (Time.time - spawnTime < blastImmunity) return;
        Destroy(gameObject);
    }
}
