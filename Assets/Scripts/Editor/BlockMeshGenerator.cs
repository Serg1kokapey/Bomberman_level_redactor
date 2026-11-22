using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Створює меш куба 1×1×1 для блоків сітки (стін і зламних блоків): Assets/Meshes/BlockCube.asset.
///
/// Кожна з 6 граней отримує всю текстуру (UV 0..1), бічні грані — «вертикально»
/// (верх текстури = верх блока), верхня грань вирівняна по осях сітки (верх текстури = +Z).
/// Так тайлові текстури лягають на блок однаково з усіх боків.
/// Запуск: меню Bomberman → Generate Block Mesh. Повторний запуск оновлює той самий asset
/// (посилання в префабах зберігаються).
/// </summary>
public static class BlockMeshGenerator
{
    public const string MeshPath = "Assets/Meshes/BlockCube.asset";

    [MenuItem("Bomberman/Generate Block Mesh")]
    public static Mesh Generate()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Meshes")) AssetDatabase.CreateFolder("Assets", "Meshes");

        Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath);
        bool isNew = mesh == null;
        if (isNew) mesh = new Mesh();
        mesh.Clear();
        mesh.name = "BlockCube";

        var vertices = new List<Vector3>();
        var normals = new List<Vector3>();
        var uvs = new List<Vector2>();
        var triangles = new List<int>();

        // (нормаль грані, напрямок «вгору» для текстури на цій грані)
        AddFace(Vector3.back,    Vector3.up,      vertices, normals, uvs, triangles);
        AddFace(Vector3.forward, Vector3.up,      vertices, normals, uvs, triangles);
        AddFace(Vector3.left,    Vector3.up,      vertices, normals, uvs, triangles);
        AddFace(Vector3.right,   Vector3.up,      vertices, normals, uvs, triangles);
        AddFace(Vector3.up,      Vector3.forward, vertices, normals, uvs, triangles);
        AddFace(Vector3.down,    Vector3.back,    vertices, normals, uvs, triangles);

        mesh.SetVertices(vertices);
        mesh.SetNormals(normals);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();

        if (isNew) AssetDatabase.CreateAsset(mesh, MeshPath);
        else EditorUtility.SetDirty(mesh);
        AssetDatabase.SaveAssets();
        return mesh;
    }

    /// <summary>
    /// Квадрат 1×1 на відстані 0.5 від центру. Якщо дивитись на грань ззовні,
    /// up — верх текстури, а right = n × up — її правий бік.
    /// </summary>
    static void AddFace(Vector3 normal, Vector3 up, List<Vector3> v, List<Vector3> n, List<Vector2> uv, List<int> t)
    {
        Vector3 right = Vector3.Cross(normal, up);
        Vector3 center = normal * 0.5f;
        int start = v.Count;

        v.Add(center - right * 0.5f - up * 0.5f); uv.Add(new Vector2(0f, 0f)); // низ-ліво
        v.Add(center + right * 0.5f - up * 0.5f); uv.Add(new Vector2(1f, 0f)); // низ-право
        v.Add(center + right * 0.5f + up * 0.5f); uv.Add(new Vector2(1f, 1f)); // верх-право
        v.Add(center - right * 0.5f + up * 0.5f); uv.Add(new Vector2(0f, 1f)); // верх-ліво
        for (int i = 0; i < 4; i++) n.Add(normal);

        // за годинниковою стрілкою, якщо дивитись ззовні (лицьова сторона в Unity)
        t.Add(start); t.Add(start + 3); t.Add(start + 2);
        t.Add(start); t.Add(start + 2); t.Add(start + 1);
    }
}
