using UnityEngine;

/// <summary>
/// Створює гравця на точці старту ('P' у JSON рівня), щойно LevelLoader побудував рівень.
/// Якщо точок кілька — на випадковій (LevelLoader.ChosenSpawn), тож кожна партія трохи інша.
/// Гравець з'являється дочірнім об'єктом спавнера, щоб не засмічувати ієрархію сцени.
/// </summary>
public class PlayerSpawner : MonoBehaviour
{
    public LevelLoader levelLoader;
    public GameObject playerPrefab;

    /// <summary>Створений гравець (або null, поки рівень не завантажено).</summary>
    public GameObject Player { get; private set; }

    void OnEnable()
    {
        if (levelLoader == null) levelLoader = FindAnyObjectByType<LevelLoader>();
        if (levelLoader == null) return;

        levelLoader.Loaded += Spawn;
        if (levelLoader.IsLoaded) Spawn(); // рівень уже готовий — спавнимо одразу
    }

    void OnDisable()
    {
        if (levelLoader != null) levelLoader.Loaded -= Spawn;
    }

    void Spawn()
    {
        if (playerPrefab == null)
        {
            Debug.LogError("PlayerSpawner: не призначено префаб гравця.", this);
            return;
        }
        if (levelLoader.PlayerSpawns.Count == 0)
        {
            Debug.LogWarning("PlayerSpawner: у рівні немає точки старту 'P'.", this);
            return;
        }

        if (Player != null) Destroy(Player);

        Vector2Int cell = levelLoader.ChosenSpawn;
        Vector3 pos = levelLoader.grid.GridToWorld(cell);
        Player = Instantiate(playerPrefab, pos, Quaternion.identity, transform);
        Player.name = "Player";
    }
}
