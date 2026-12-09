using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

/// <summary>
/// Редактор рівнів: малювання мишею, гарячі клавіші, камера і дії над рівнем.
///
/// Миша: ЛКМ — поставити вибраний об'єкт, ПКМ — прибрати; можна вести затиснутою кнопкою.
///       Один мазок = одна команда (CompositeCommand), тож Undo скасовує його цілком.
/// Камера: колесо — масштаб, СКМ (затиснути) або WASD/стрілки — рух; чутливість з налаштувань.
/// Клавіші: Ctrl+Z — Undo, Ctrl+Y / Ctrl+Shift+Z — Redo, Ctrl+S — Save, F5 — Test Play.
/// </summary>
public class LevelEditorController : MonoBehaviour
{
    public Camera cam;
    public EditorGridView view;
    public LevelEditorUI ui;

    [Header("Камера")]
    public float minZoom = 3f;
    public float maxZoom = 30f;
    public float keyPanSpeed = 1.2f;  // частка висоти кадру за секунду
    public float zoomStep = 1.12f;

    [Header("Місце під панелі інтерфейсу (пікселі 1920×1080) — щоб рівень не ховався під ними")]
    public float leftPanel = 330f;
    public float rightPanel = 330f;
    public float topBar = 80f;
    public float bottomBar = 44f;

    CompositeCommand stroke;
    bool strokeErase;
    Vector2Int? lastStrokeCell;
    bool panning;
    Vector3 panGrabWorld;

    public EditorLevel Level => EditorSession.Level;
    public CommandHistory History => EditorSession.History;

    /// <summary>Клітинка під курсором (null — курсор над інтерфейсом або поза полем).</summary>
    public Vector2Int? HoverCell { get; private set; }

    /// <summary>Рівень замінено (New / Load) — інтерфейс оновлює поля.</summary>
    public event Action LevelReplaced;

    void Start()
    {
        EditorSession.EnsureStarted();
        view.Bind(Level);

        cam.orthographic = true;
        cam.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        if (EditorSession.HasCamera)
        {
            cam.transform.position = EditorSession.CameraPosition;
            cam.orthographicSize = EditorSession.CameraZoom;
        }
        else FrameLevel();

        ui.Init(this);
    }

    void OnDestroy() => RememberCamera();

    void Update()
    {
        if (ui.IsBlockingInput)
        {
            EndStroke();
            HoverCell = null;
            view.SetHover(null, false);
            return;
        }

        HandleShortcuts();
        HandleCamera();
        HandlePainting();
    }

    // ==================================================================
    // Дії (їх викликає й інтерфейс)
    // ==================================================================

    public void Undo()
    {
        EndStroke();
        if (!History.Undo()) ui.ShowToast("Історія порожня");
    }

    public void Redo()
    {
        EndStroke();
        if (!History.Redo()) ui.ShowToast("Історія порожня");
    }

    public void ApplySize(int width, int height)
    {
        width = Mathf.Clamp(width, EditorLevel.MinSize, EditorLevel.MaxSize);
        height = Mathf.Clamp(height, EditorLevel.MinSize, EditorLevel.MaxSize);
        if (width == Level.Width && height == Level.Height) return;
        History.Execute(new ResizeCommand(Level, width, height));
    }

    public void SetFloor(string a, string b)
    {
        if (a == Level.FloorA && b == Level.FloorB) return;
        History.Execute(new SetFloorCommand(Level, a, b));
    }

    public void SetTimeLimit(int seconds)
    {
        seconds = Mathf.Clamp(seconds, 10, 3600);
        if (seconds == Level.TimeLimit) return;
        History.Execute(new SetTimeLimitCommand(Level, seconds));
    }

    public void SetFlyingBomber(bool enabled)
    {
        if (enabled == Level.FlyingBomber) return;
        History.Execute(new SetFlyingBomberCommand(Level, enabled));
    }

    /// <summary>Новий порожній рівень того самого розміру.</summary>
    public void NewLevel() => Replace(EditorLevel.CreateDefault(Level.Width, Level.Height), null);

    /// <summary>Відкрити рівень з файлу. false — файл пошкоджений або некоректний (причина — у error).</summary>
    public bool OpenLevel(LevelFiles.Entry entry) => OpenLevel(entry, out _);

    public bool OpenLevel(LevelFiles.Entry entry, out string error)
    {
        LevelData data;
        try { data = LevelPreview.Parse(entry.ReadJson(), out error); }
        catch (System.Exception e) { error = "Не вдалося прочитати файл: " + e.Message; return false; }
        if (data == null) return false;
        Replace(EditorLevel.FromLevelData(data, entry.Name), entry.IsBuiltIn ? null : entry.Name);
        return true;
    }

    /// <summary>Записати рівень у UserLevels під ім'ям name (перевірки робить інтерфейс).</summary>
    public string SaveAs(string name)
    {
        Level.Name = name;
        string path = LevelFiles.Save(name, Level.ToJson());
        EditorSession.MarkSaved(name);
        return path;
    }

    /// <summary>Тестова гра на поточній мапі. false — немає точки спавну.</summary>
    public bool TestPlay()
    {
        EndStroke();
        if (Level.FindAll(EditorCellKind.Spawn).Count == 0) return false;
        RememberCamera();
        SceneFlow.TestPlay(Level.Name, Level.ToJson());
        return true;
    }

    public void BackToMenu()
    {
        EditorSession.Reset();
        SceneFlow.ToMainMenu();
    }

    void Replace(EditorLevel level, string fileName)
    {
        EndStroke();
        EditorSession.NewLevel(level, fileName);
        view.Bind(Level);
        FrameLevel();
        LevelReplaced?.Invoke();
    }

    // ==================================================================
    // Малювання
    // ==================================================================

    void HandlePainting()
    {
        Mouse mouse = Mouse.current;
        if (mouse == null) return;

        bool overUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        Vector2Int cell = ScreenToCell(mouse.position.ReadValue());
        HoverCell = !overUI && Level.InBounds(cell) ? cell : (Vector2Int?)null;

        bool erasing = stroke != null ? strokeErase : mouse.rightButton.isPressed || EditorSession.Brush.kind == EditorCellKind.Empty;
        view.SetHover(HoverCell, erasing);

        if (stroke == null && HoverCell.HasValue)
        {
            if (mouse.leftButton.wasPressedThisFrame) BeginStroke(false);
            else if (mouse.rightButton.wasPressedThisFrame) BeginStroke(true);
        }

        if (stroke == null) return;

        bool held = strokeErase ? mouse.rightButton.isPressed : mouse.leftButton.isPressed;
        if (!held)
        {
            EndStroke();
            return;
        }
        if (HoverCell.HasValue) PaintLine(lastStrokeCell ?? HoverCell.Value, HoverCell.Value);
    }

    void BeginStroke(bool erase)
    {
        strokeErase = erase;
        lastStrokeCell = null;
        EditorCell brush = erase ? EditorCell.Empty : EditorSession.Brush;
        stroke = new CompositeCommand(brush.kind == EditorCellKind.Empty ? "Erase" : $"Paint {brush.kind}");
    }

    void EndStroke()
    {
        if (stroke == null) return;
        if (!stroke.IsEmpty) History.Push(stroke);
        stroke = null;
        lastStrokeCell = null;
    }

    /// <summary>Малюємо всі клітинки між попередньою і поточною (Брезенгем), щоб швидкий рух не лишав пропусків.</summary>
    void PaintLine(Vector2Int from, Vector2Int to)
    {
        int dx = Mathf.Abs(to.x - from.x), dy = -Mathf.Abs(to.y - from.y);
        int sx = from.x < to.x ? 1 : -1, sy = from.y < to.y ? 1 : -1;
        int err = dx + dy;
        Vector2Int p = from;
        while (true)
        {
            if (lastStrokeCell != p) Paint(p);
            if (p == to) break;
            int e2 = 2 * err;
            if (e2 >= dy) { err += dy; p.x += sx; }
            if (e2 <= dx) { err += dx; p.y += sy; }
        }
        lastStrokeCell = to;
    }

    void Paint(Vector2Int cell)
    {
        if (!Level.InBounds(cell)) return;
        EditorCell brush = strokeErase ? EditorCell.Empty : EditorSession.Brush;
        EditorCell current = Level.Get(cell);

        if (brush.kind == EditorCellKind.Exit)
        {
            // клік по зламному блоку — вихід ховається під ним; по іншій клітинці — відкритий вихід
            string block = current.kind is EditorCellKind.Breakable or EditorCellKind.Exit ? current.block : null;
            brush = EditorCell.Exit(block);

            // вихід на рівні один: попередній зникає (схований — лишається просто зламним блоком); у тому ж мазку — для Undo
            foreach (Vector2Int other in Level.FindAll(EditorCellKind.Exit))
            {
                if (other == cell) continue;
                EditorCell old = Level.Get(other);
                stroke.Run(new SetCellCommand(Level, other, old.IsHiddenExit ? EditorCell.Breakable(old.block) : EditorCell.Empty));
            }
        }
        else if (brush.kind == EditorCellKind.Breakable && current.kind == EditorCellKind.Exit)
        {
            // зламний блок на вихід — ховаємо вихід за ним (або міняємо блок, під яким він схований)
            brush = EditorCell.Exit(brush.block);
        }
        else if (strokeErase && current.IsHiddenExit)
        {
            // гумка спершу знімає блок з виходу, другий клік — прибирає сам вихід
            brush = EditorCell.Exit(null);
        }

        if (current.Equals(brush)) return;
        stroke.Run(new SetCellCommand(Level, cell, brush));
    }

    Vector2Int ScreenToCell(Vector2 screen)
    {
        Ray ray = cam.ScreenPointToRay(screen);
        var ground = new Plane(Vector3.up, Vector3.zero);
        return ground.Raycast(ray, out float d) ? EditorGridView.WorldToCell(ray.GetPoint(d)) : new Vector2Int(-1, -1);
    }

    // ==================================================================
    // Клавіші й камера
    // ==================================================================

    void HandleShortcuts()
    {
        Keyboard kb = Keyboard.current;
        if (kb == null || IsTyping()) return;

        bool ctrl = kb.ctrlKey.isPressed;
        if (ctrl && kb.zKey.wasPressedThisFrame)
        {
            if (kb.shiftKey.isPressed) Redo();
            else Undo();
        }
        else if (ctrl && kb.yKey.wasPressedThisFrame) Redo();
        else if (ctrl && kb.sKey.wasPressedThisFrame) ui.BeginSave();
        else if (kb.f5Key.wasPressedThisFrame) ui.BeginTestPlay();
    }

    void HandleCamera()
    {
        float sensitivity = SettingsService.Current.sensitivity;
        Mouse mouse = Mouse.current;
        Keyboard kb = Keyboard.current;

        // масштаб колесом — до точки під курсором
        if (mouse != null)
        {
            float scroll = mouse.scroll.ReadValue().y;
            bool overUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            if (Mathf.Abs(scroll) > 0.01f && !overUI)
            {
                Vector3 before = ScreenToGround(mouse.position.ReadValue());
                float factor = Mathf.Pow(zoomStep, sensitivity);
                cam.orthographicSize = Mathf.Clamp(cam.orthographicSize * (scroll > 0 ? 1f / factor : factor), minZoom, maxZoom);
                Vector3 after = ScreenToGround(mouse.position.ReadValue());
                cam.transform.position += before - after;
            }

            // перетягування середньою кнопкою: точка під курсором «прилипає» до нього
            if (mouse.middleButton.wasPressedThisFrame && !overUI)
            {
                panning = true;
                panGrabWorld = ScreenToGround(mouse.position.ReadValue());
            }
            if (!mouse.middleButton.isPressed) panning = false;
            if (panning)
                cam.transform.position += panGrabWorld - ScreenToGround(mouse.position.ReadValue());
        }

        // WASD / стрілки (не коли друкуємо в поле)
        if (kb != null && !IsTyping() && !kb.ctrlKey.isPressed)
        {
            Vector2 dir = Vector2.zero;
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) dir.y += 1;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) dir.y -= 1;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) dir.x -= 1;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) dir.x += 1;
            if (dir != Vector2.zero)
            {
                float speed = cam.orthographicSize * 2f * keyPanSpeed * sensitivity * Time.unscaledDeltaTime;
                cam.transform.position += new Vector3(dir.x, 0f, dir.y).normalized * speed;
            }
        }
    }

    Vector3 ScreenToGround(Vector2 screen)
    {
        Ray ray = cam.ScreenPointToRay(screen);
        return new Plane(Vector3.up, Vector3.zero).Raycast(ray, out float d) ? ray.GetPoint(d) : cam.transform.position;
    }

    /// <summary>Показати весь рівень у вільній від панелей частині екрана.</summary>
    public void FrameLevel()
    {
        const float refWidth = 1920f, refHeight = 1080f;
        float aspect = cam.aspect;
        float freeW = 1f - (leftPanel + rightPanel) / refWidth;
        float freeH = 1f - (topBar + bottomBar) / refHeight;

        float halfH = (Level.Height * 0.5f + 1f) / freeH;
        float halfW = (Level.Width * 0.5f + 1f) / (freeW * aspect);
        cam.orthographicSize = Mathf.Clamp(Mathf.Max(halfH, halfW), minZoom, maxZoom);

        // центр вільної області зсунутий відносно центру екрана, якщо панелі різні
        float worldPerPixel = cam.orthographicSize * 2f / refHeight;
        float shiftX = (leftPanel - rightPanel) * 0.5f * worldPerPixel * (refHeight * aspect / refWidth);
        float shiftZ = (bottomBar - topBar) * 0.5f * worldPerPixel;
        Vector3 center = new Vector3((Level.Width - 1) * 0.5f, 0f, (Level.Height - 1) * 0.5f);
        cam.transform.position = center + new Vector3(-shiftX, 30f, -shiftZ);
    }

    void RememberCamera()
    {
        if (cam == null) return;
        EditorSession.HasCamera = true;
        EditorSession.CameraPosition = cam.transform.position;
        EditorSession.CameraZoom = cam.orthographicSize;
    }

    static bool IsTyping()
    {
        GameObject selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        return selected != null && selected.TryGetComponent(out TMP_InputField field) && field.isFocused;
    }
}
