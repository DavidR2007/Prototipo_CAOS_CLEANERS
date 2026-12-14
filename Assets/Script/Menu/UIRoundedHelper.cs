using UnityEngine;

/// <summary>
/// Genera sprites 9-slice con esquinas redondeadas suaves para paneles, tarjetas y botones generados por código.
/// </summary>
public static class UIRoundedHelper
{
    private static Sprite spriteRedondeadoSuave;
    private static Sprite spritePildora;

    public static Sprite ObtenerSpriteRedondeado()
    {
        if (spriteRedondeadoSuave == null)
        {
            spriteRedondeadoSuave = CrearSpriteRedondeado(96, 24);
        }
        return spriteRedondeadoSuave;
    }

    public static Sprite ObtenerSpritePildora()
    {
        if (spritePildora == null)
        {
            spritePildora = CrearSpriteRedondeado(96, 44);
        }
        return spritePildora;
    }

    private static Sprite CrearSpriteRedondeado(int size, int radio)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };

        Color[] px = new Color[size * size];
        float half = size * 0.5f;
        float r = Mathf.Min(radio, half - 2f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float cx = Mathf.Abs((x + 0.5f) - half);
                float cy = Mathf.Abs((y + 0.5f) - half);

                float rx = Mathf.Max(0f, half - r - 1f);
                float ry = Mathf.Max(0f, half - r - 1f);
                float dx = Mathf.Max(cx - rx, 0f);
                float dy = Mathf.Max(cy - ry, 0f);
                float dist = Mathf.Sqrt(dx * dx + dy * dy) - r;

                float alpha = Mathf.Clamp01(0.5f - dist);
                px[y * size + x] = new Color(1f, 1f, 1f, alpha);
            }
        }

        tex.SetPixels(px);
        tex.Apply();

        Vector4 border = new Vector4(radio, radio, radio, radio);
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
    }
}
