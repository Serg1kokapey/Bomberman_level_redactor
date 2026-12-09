using System.Collections;
using UnityEngine;

/// <summary>
/// Літаючий ворог-бомбардувальник: пролітає над ареною, зависає над клітинкою, позначає її
/// прицілом на підлозі, скидає бомбу і відлітає. Вбити його не можна і не потрібно —
/// він не рахується серед ворогів рівня (EnemySpawner) і не реагує на вибухи.
/// Запускає його FlyingBomberDirector.
/// </summary>
public class FlyingBomber : MonoBehaviour
{
    [Tooltip("Модель, що нахиляється в польоті й погойдується.")]
    public Transform model;
    public Animator animator;
    [Tooltip("Тригер анімації атаки (скидання бомби).")]
    public string attackTrigger = "Attack";

    [Header("Бомба")]
    [Tooltip("Бомба, яку він скидає (інший колір, та сама логіка, що й у гравця).")]
    public Bomb bombPrefab;
    [Min(1)] public int bombRange = 2;
    [Min(0.1f)] public float fuseTime = 2.4f;

    [Header("Приціл на підлозі")]
    public GameObject targetMarkerPrefab;

    [Header("Політ")]
    public float flyHeight = 3.2f;
    [Tooltip("Швидкість польоту, одиниць за секунду.")]
    public float speed = 6f;
    [Tooltip("Скільки секунд висить над ціллю перед скиданням (час на реакцію гравця).")]
    public float hoverTime = 1.2f;
    [Tooltip("Скільки секунд падає бомба.")]
    public float dropTime = 0.45f;

    public bool IsBusy { get; private set; }

    Vector3 modelBasePos;

    void Awake()
    {
        if (model == null) model = transform;
        modelBasePos = model.localPosition;
    }

    void Update()
    {
        // легке погойдування в повітрі
        model.localPosition = modelBasePos + Vector3.up * (Mathf.Sin(Time.time * 3f) * 0.12f);
    }

    /// <summary>Проліт: from → над target → скидання → to → зникнення.</summary>
    public void Launch(GridManager grid, Vector2Int target, Vector3 from, Vector3 to)
    {
        StartCoroutine(Run(grid, target, from, to));
    }

    IEnumerator Run(GridManager grid, Vector2Int target, Vector3 from, Vector3 to)
    {
        IsBusy = true;
        Vector3 above = grid.GridToWorld(target) + Vector3.up * flyHeight;
        transform.position = from;
        yield return FlyTo(above);

        // приціл і атака
        GameObject marker = null;
        if (targetMarkerPrefab != null)
            marker = Instantiate(targetMarkerPrefab, grid.GridToWorld(target) + Vector3.up * 0.03f, Quaternion.identity, grid.transform);
        if (animator != null && !string.IsNullOrEmpty(attackTrigger)) animator.SetTrigger(attackTrigger);

        for (float t = 0f; t < hoverTime; t += Time.deltaTime)
        {
            if (marker != null)
            {
                float pulse = 0.8f + Mathf.Abs(Mathf.Sin(t * 9f)) * 0.25f;
                marker.transform.localScale = Vector3.one * pulse;
            }
            yield return null;
        }

        yield return DropBomb(grid, target, above);
        if (marker != null) Destroy(marker);

        yield return FlyTo(to);
        IsBusy = false;
        Destroy(gameObject);
    }

    IEnumerator FlyTo(Vector3 destination)
    {
        Vector3 dir = destination - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(dir.normalized, Vector3.up);

        while ((transform.position - destination).sqrMagnitude > 0.0004f)
        {
            transform.position = Vector3.MoveTowards(transform.position, destination, speed * Time.deltaTime);
            yield return null;
        }
        transform.position = destination;
    }

    IEnumerator DropBomb(GridManager grid, Vector2Int target, Vector3 from)
    {
        if (bombPrefab == null) yield break;

        // падаюча бомба — лише картинка; справжня бомба з'являється в клітинці при приземленні
        Bomb falling = Instantiate(bombPrefab, from + Vector3.down * 0.6f, Quaternion.identity);
        falling.enabled = false;
        Vector3 start = falling.transform.position, ground = grid.GridToWorld(target);
        for (float t = 0f; t < dropTime; t += Time.deltaTime)
        {
            float k = t / dropTime;
            falling.transform.position = Vector3.Lerp(start, ground, k * k);
            yield return null;
        }
        Destroy(falling.gameObject);

        // клітинку могли зайняти, поки бомба падала — тоді вона просто розбивається
        if (grid.GetCell(target) != CellType.Empty) yield break;
        GameObject go = grid.Place(target.x, target.y, CellType.Bomb, bombPrefab.gameObject);
        go.GetComponent<Bomb>().Arm(grid, target, bombRange, fuseTime);
        AudioManager.Play(Sfx.BombPlace, 1f, 0.1f);
        CameraShake.Add(0.12f);
    }
}
