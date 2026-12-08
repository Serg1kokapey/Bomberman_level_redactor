using UnityEngine;

/// <summary>
/// Повільно зсуває текстуру (вода). Через MaterialPropertyBlock — спільний матеріал не змінюється.
/// </summary>
[RequireComponent(typeof(Renderer))]
public class ScrollingTexture : MonoBehaviour
{
    public Vector2 tiling = Vector2.one;
    public Vector2 speed = new Vector2(0.01f, 0.005f);

    static readonly int BaseMapST = Shader.PropertyToID("_BaseMap_ST");

    Renderer rend;
    MaterialPropertyBlock block;

    void Awake()
    {
        rend = GetComponent<Renderer>();
        block = new MaterialPropertyBlock();
    }

    void Update()
    {
        Vector2 offset = speed * Time.time;
        offset.x -= Mathf.Floor(offset.x);
        offset.y -= Mathf.Floor(offset.y);
        rend.GetPropertyBlock(block);
        block.SetVector(BaseMapST, new Vector4(tiling.x, tiling.y, offset.x, offset.y));
        rend.SetPropertyBlock(block);
    }
}
