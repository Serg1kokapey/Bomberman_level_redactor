using UnityEngine;

/// <summary>
/// Двері-вихід: стоять на підлозі під зламним блоком і з'являються, коли блок зруйновано.
/// Зачинені (червоний щит із замками), доки живі вороги; відчинені (синій щит) — коли всі знищені.
/// Текстура щита повільно прокручується, а при відчиненні щит коротко «спалахує».
/// Логіку перемоги веде GameManager — двері лише показують свій стан.
/// </summary>
public class ExitDoor : MonoBehaviour
{
    [Tooltip("Рендерери, які міняють матеріал залежно від стану.")]
    public Renderer[] indicators;

    public Material closedMaterial;
    public Material openMaterial;

    [Tooltip("Що обертається/пульсує, коли двері відчинені (необов'язково).")]
    public Transform glow;

    [Tooltip("Швидкість прокручування текстури щита (UV за секунду).")]
    public Vector2 scrollSpeed = new Vector2(0f, 0.25f);

    [Tooltip("Що збільшується-спалахує в момент відчинення.")]
    public Transform popTarget;

    public bool IsOpen { get; private set; }

    Vector3 glowBaseScale;
    Vector3 popBaseScale;
    float popTime = -1f;
    MaterialPropertyBlock block;
    static readonly int BaseMapST = Shader.PropertyToID("_BaseMap_ST");

    void Awake()
    {
        if (glow != null) glowBaseScale = glow.localScale;
        if (popTarget != null) popBaseScale = popTarget.localScale;
        block = new MaterialPropertyBlock();
        Apply();
    }

    public void SetOpen(bool open)
    {
        if (open == IsOpen) return;
        IsOpen = open;
        if (open) popTime = 0f;
        Apply();
    }

    void Update()
    {
        if (glow != null)
        {
            glow.gameObject.SetActive(IsOpen);
            if (IsOpen)
                glow.localScale = glowBaseScale * (1f + Mathf.Sin(Time.time * 4f) * 0.08f);
        }

        ScrollShield();

        if (popTarget != null && popTime >= 0f)
        {
            popTime += Time.deltaTime;
            float k = popTime < 0.5f ? 1f + Mathf.Sin(popTime / 0.5f * Mathf.PI) * 0.35f : 1f;
            popTarget.localScale = popBaseScale * k;
            if (popTime >= 0.5f) popTime = -1f;
        }
    }

    void ScrollShield()
    {
        if (indicators == null || scrollSpeed == Vector2.zero) return;
        Vector2 offset = scrollSpeed * Time.time;
        offset.x -= Mathf.Floor(offset.x);
        offset.y -= Mathf.Floor(offset.y);
        foreach (var r in indicators)
        {
            if (r == null || r.sharedMaterial == null) continue;
            Vector4 st = r.sharedMaterial.GetVector(BaseMapST);
            r.GetPropertyBlock(block);
            block.SetVector(BaseMapST, new Vector4(st.x, st.y, st.z + offset.x, st.w + offset.y));
            r.SetPropertyBlock(block);
        }
    }

    void Apply()
    {
        Material mat = IsOpen ? openMaterial : closedMaterial;
        if (mat == null || indicators == null) return;
        foreach (var r in indicators)
            if (r != null) r.sharedMaterial = mat;
    }
}
