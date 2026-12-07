using UnityEngine;

/// <summary>
/// Aplica automáticamente el cursor personalizado de Chaos Cleaners (64x64) al iniciar el juego.
/// </summary>
public class CustomCursor : MonoBehaviour
{
    [Header("Ajustes del Cursor")]
    [SerializeField] private Texture2D texturaPersonalizada;
    [SerializeField] private Vector2 hotspot = new Vector2(5f, 5f);

    private static Texture2D texturaCargada;
    private static bool aplicado;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AplicarAutomaticamente()
    {
        if (aplicado) return;
        aplicado = true;

        TextAsset datos = Resources.Load<TextAsset>("UI/Cursor_ChaosCleaners");
        if (datos == null) return;

        texturaCargada = new Texture2D(64, 64, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear
        };

        if (texturaCargada.LoadImage(datos.bytes, markNonReadable: false))
        {
            Cursor.SetCursor(texturaCargada, new Vector2(5f, 5f), CursorMode.Auto);
            Cursor.visible = true;
        }
    }

    private void Start()
    {
        if (texturaPersonalizada != null)
        {
            Cursor.SetCursor(texturaPersonalizada, hotspot, CursorMode.Auto);
        }
        else if (!aplicado)
        {
            AplicarAutomaticamente();
        }
    }
}
