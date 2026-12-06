using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

/// <summary>
/// Знімає «міні-скріншоти» справжніх моделей гри (гравець, монстри, вихід, бомба, бонуси)
/// у PNG з прозорим фоном: Assets/Resources/Icons/{name}.png.
/// Ці іконки використовують палітра редактора рівнів та ігрова панель (GameHUD).
/// Запуск: меню Bomberman → Render Icons. Якщо замінили модель — просто перезапустіть.
///
/// Як: префаб ставиться в окрему preview-сцену з власним світлом і камерою, анімація
/// ставиться на гарний кадр, і кадр рендериться двічі — на чорному й на білому фоні.
/// З різниці двох кадрів відновлюється прозорість (працює з будь-яким пост-ефектом).
/// </summary>
public static class IconRenderer
{
    public const string Folder = "Assets/Resources/Icons";
    const int Size = 256;

    struct Shot
    {
        public string name, prefab, state;
        public float time, yaw, pitch, padding;
        public Action<GameObject> prepare;
    }

    [MenuItem("Bomberman/Render Icons")]
    public static string RenderAll()
    {
        Directory.CreateDirectory(Folder);
        var shots = new[]
        {
            new Shot { name = "player", prefab = "Assets/Prefabs/Player/Player.prefab", state = "Idle", time = 0.4f, yaw = -20f, pitch = 12f },
            new Shot { name = "enemy_slime", prefab = "Assets/Prefabs/Enemies/Enemy.prefab", state = "Move", time = 0.1f, yaw = 155f, pitch = 15f },
            new Shot { name = "enemy_turtle", prefab = "Assets/Prefabs/Enemies/Enemy_Turtle.prefab", state = "Move", time = 0.1f, yaw = 155f, pitch = 15f },
            new Shot { name = "enemy_flower", prefab = "Assets/Prefabs/Enemies/Enemy_Chaser.prefab", state = "Attack", time = 0.35f, yaw = 150f, pitch = 10f },
            new Shot { name = "exit", prefab = "Assets/Prefabs/Game/ExitDoor.prefab", state = "Idle", time = 0f, yaw = 180f, pitch = 22f, prepare = OpenExit },
            new Shot { name = "exit_closed", prefab = "Assets/Prefabs/Game/ExitDoor.prefab", state = "Idle", time = 0f, yaw = 180f, pitch = 22f },
            new Shot { name = "enemy_flyer", prefab = "Assets/Prefabs/Enemies/Enemy_Flyer.prefab", state = "Fly", time = 0.2f, yaw = 160f, pitch = 15f },
            new Shot { name = "bomb_enemy", prefab = "Assets/Prefabs/Bombs/Bomb_Enemy.prefab", state = "Idle", time = 0.3f, yaw = 200f, pitch = 15f },
            new Shot { name = "bomb", prefab = "Assets/Prefabs/Bombs/Bomb.prefab", state = "Idle", time = 0.3f, yaw = 200f, pitch = 15f },
            new Shot { name = "fire", prefab = "Assets/Prefabs/Bombs/ExplosionFlame.prefab", state = "Burn", time = 0.6f, yaw = 180f, pitch = 8f },
            new Shot { name = "powerup_bombs", prefab = "Assets/Prefabs/PowerUps/PowerUp_BombCount.prefab", yaw = 180f, pitch = 25f },
            new Shot { name = "powerup_range", prefab = "Assets/Prefabs/PowerUps/PowerUp_BombRange.prefab", yaw = 180f, pitch = 25f },
            new Shot { name = "powerup_speed", prefab = "Assets/Prefabs/PowerUps/PowerUp_Speed.prefab", yaw = 180f, pitch = 25f },
            new Shot { name = "powerup_ghost", prefab = "Assets/Prefabs/PowerUps/PowerUp_Ghost.prefab", yaw = 180f, pitch = 25f },
            new Shot { name = "powerup_detonator", prefab = "Assets/Prefabs/PowerUps/PowerUp_Detonator.prefab", yaw = 200f, pitch = 30f },
            new Shot { name = "powerup_bomb_normal", prefab = "Assets/Prefabs/PowerUps/PowerUp_NormalBomb.prefab", yaw = 180f, pitch = 25f },
            new Shot { name = "bomb_remote", prefab = "Assets/Prefabs/Bombs/Bomb_Remote.prefab", state = "Idle", time = 0.3f, yaw = 200f, pitch = 15f },
        };

        var log = new System.Text.StringBuilder();
        foreach (Shot shot in shots)
        {
            try { log.Append(Render(shot) ? shot.name + " " : shot.name + "(skip) "); }
            catch (Exception e) { log.Append(shot.name + "(ERR " + e.Message + ") "); }
        }
        AssetDatabase.Refresh();
        foreach (Shot shot in shots) Configure($"{Folder}/{shot.name}.png");
        return log.ToString();
    }

    static void OpenExit(GameObject go)
    {
        var door = go.GetComponent<ExitDoor>();
        if (door == null || door.openMaterial == null) return;
        foreach (Renderer r in door.indicators) if (r != null) r.sharedMaterial = door.openMaterial;
    }

    static bool Render(Shot shot)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(shot.prefab);
        if (prefab == null) return false;

        Scene scene = EditorSceneManager.NewPreviewScene();
        try
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.Euler(0f, shot.yaw, 0f));
            shot.prepare?.Invoke(go);
            var temp = new System.Collections.Generic.List<Material>();
            MatteMaterials(go, temp);
            Pose(go, shot.state, shot.time);

            var lightGo = new GameObject("Key");
            SceneManager.MoveGameObjectToScene(lightGo, scene);
            var key = lightGo.AddComponent<Light>();
            key.type = LightType.Directional; key.intensity = 1.25f; key.color = new Color(1f, 0.97f, 0.9f);
            lightGo.transform.rotation = Quaternion.Euler(40f, -35f, 0f);
            var fillGo = new GameObject("Fill");
            SceneManager.MoveGameObjectToScene(fillGo, scene);
            var fill = fillGo.AddComponent<Light>();
            fill.type = LightType.Directional; fill.intensity = 0.55f; fill.color = new Color(0.75f, 0.85f, 1f);
            fillGo.transform.rotation = Quaternion.Euler(20f, 150f, 0f);

            Bounds b = BoundsOf(go);
            if (b.size == Vector3.zero) return false;

            var camGo = new GameObject("IconCamera");
            SceneManager.MoveGameObjectToScene(camGo, scene);
            var cam = camGo.AddComponent<Camera>();
            cam.scene = scene;
            cam.fieldOfView = 22f;
            cam.nearClipPlane = 0.01f; cam.farClipPlane = 100f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            float radius = b.extents.magnitude * (1.08f + shot.padding);
            float distance = radius / Mathf.Sin(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            Quaternion rot = Quaternion.Euler(shot.pitch, 0f, 0f);
            // камера дивиться на модель спереду (-Z): модель розвернута yaw-ем
            camGo.transform.SetPositionAndRotation(b.center - rot * Vector3.forward * distance, rot);

            Color[] black = Capture(cam, Color.black);
            Color[] white = Capture(cam, Color.white);
            var result = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            var pixels = new Color[black.Length];
            for (int i = 0; i < pixels.Length; i++)
            {
                float a = Mathf.Clamp01(1f - (white[i].r - black[i].r + white[i].g - black[i].g + white[i].b - black[i].b) / 3f);
                Color c = a > 0.001f ? black[i] / a : Color.clear;
                c.a = a;
                pixels[i] = c;
            }
            result.SetPixels(pixels);
            result.Apply();
            File.WriteAllBytes($"{Folder}/{shot.name}.png", result.EncodeToPNG());
            Object.DestroyImmediate(result);
            foreach (Material m in temp) Object.DestroyImmediate(m);
            return true;
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(scene);
        }
    }

    /// <summary>
    /// Металеві URP Lit-матеріали без відображень оточення (у preview-сцені його немає) виходять чорними —
    /// для знімка підміняємо їх тимчасовими неметалевими копіями. Самі ассети не змінюються.
    /// </summary>
    static void MatteMaterials(GameObject go, System.Collections.Generic.List<Material> temp)
    {
        foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
        {
            Material[] mats = r.sharedMaterials;
            bool changed = false;
            for (int i = 0; i < mats.Length; i++)
            {
                if (mats[i] == null || !mats[i].HasProperty("_Metallic")) continue;
                var copy = new Material(mats[i]);
                copy.SetFloat("_Metallic", 0f);
                if (copy.HasProperty("_MetallicGlossMap")) copy.SetTexture("_MetallicGlossMap", null);
                copy.DisableKeyword("_METALLICSPECGLOSSMAP");
                if (copy.HasProperty("_Smoothness")) copy.SetFloat("_Smoothness", 0.35f);
                mats[i] = copy; temp.Add(copy); changed = true;
            }
            if (changed) r.sharedMaterials = mats;
        }
    }

    /// <summary>Поставити анімацію на потрібний кадр (у редакторі Animator сам не грає).</summary>
    static void Pose(GameObject go, string state, float time)
    {
        foreach (Animator a in go.GetComponentsInChildren<Animator>())
        {
            if (a.runtimeAnimatorController == null) continue;
            a.Rebind();
            if (!string.IsNullOrEmpty(state)) a.Play(state, 0, 0f);
            a.Update(0f);
            a.Update(time);
        }
    }

    static Bounds BoundsOf(GameObject go)
    {
        bool any = false;
        var b = new Bounds();
        foreach (Renderer r in go.GetComponentsInChildren<Renderer>())
        {
            if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
            Bounds rb = r.bounds;
            if (r is SkinnedMeshRenderer smr)
            {
                var baked = new Mesh();
                smr.BakeMesh(baked, true);
                rb = GeometryUtility.CalculateBounds(baked.vertices, smr.transform.localToWorldMatrix);
                Object.DestroyImmediate(baked);
            }
            if (!any) { b = rb; any = true; } else b.Encapsulate(rb);
        }
        return b;
    }

    static Color[] Capture(Camera cam, Color background)
    {
        var rt = RenderTexture.GetTemporary(Size, Size, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        rt.antiAliasing = 4;
        cam.backgroundColor = background;
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture prev = RenderTexture.active;
        RenderTexture.active = rt;
        var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
        tex.ReadPixels(new Rect(0, 0, Size, Size), 0, 0);
        tex.Apply();
        RenderTexture.active = prev;
        cam.targetTexture = null;
        RenderTexture.ReleaseTemporary(rt);
        Color[] pixels = tex.GetPixels();
        Object.DestroyImmediate(tex);
        return pixels;
    }

    static void Configure(string path)
    {
        if (!(AssetImporter.GetAtPath(path) is TextureImporter importer)) return;
        importer.textureType = TextureImporterType.Sprite;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();
    }
}
