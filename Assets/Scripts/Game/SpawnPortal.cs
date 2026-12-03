using System.Collections;
using UnityEngine;

/// <summary>
/// Портал появи гравця: на старті рівня стоїть на клітинці гравця,
/// промінь світиться кілька секунд і згасає. Основа порталу лишається
/// на підлозі як декорація. Ставить портал GameManager, коли рівень завантажено.
/// </summary>
public class SpawnPortal : MonoBehaviour
{
    [Tooltip("Рендерер променя, що згасає після появи гравця.")]
    public Renderer beam;

    [Tooltip("Скільки секунд промінь світиться на повну.")]
    public float holdTime = 1.6f;

    [Tooltip("За скільки секунд промінь згасає.")]
    public float fadeTime = 0.8f;

    static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

    IEnumerator Start()
    {
        if (beam == null || beam.sharedMaterial == null) yield break;
        Color color = beam.sharedMaterial.GetColor(BaseColor);
        var block = new MaterialPropertyBlock();

        void SetAlpha(float k)
        {
            beam.GetPropertyBlock(block);
            block.SetColor(BaseColor, new Color(color.r, color.g, color.b, color.a * k));
            beam.SetPropertyBlock(block);
        }

        for (float t = 0f; t < 0.3f; t += Time.deltaTime) { SetAlpha(t / 0.3f); yield return null; }
        SetAlpha(1f);

        yield return new WaitForSeconds(holdTime);

        for (float t = 0f; t < fadeTime; t += Time.deltaTime) { SetAlpha(1f - t / fadeTime); yield return null; }
        beam.enabled = false;
    }
}
