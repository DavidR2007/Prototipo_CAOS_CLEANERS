using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Aplica automáticamente el cursor personalizado de Chaos Cleaners (64x64) al iniciar el juego
/// e ilumina sus ojos en azul claro cuando pasa por encima de un elemento interactuable (hover).
/// </summary>
public class CustomCursor : MonoBehaviour
{
    [Header("Ajustes del Cursor")]
    [SerializeField] private Texture2D texturaPersonalizada;
    [SerializeField] private Vector2 hotspot = new Vector2(5f, 5f);

    private static CustomCursor instancia;
    private static Texture2D texturaCargada;
    private static Texture2D texturaHover;
    private static bool aplicado;

    private static readonly List<RaycastResult> raycastResults = new List<RaycastResult>();
    private bool estadoHoverActual;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AplicarAutomaticamente()
    {
        if (aplicado) return;
        aplicado = true;

        TextAsset datos = Resources.Load<TextAsset>("UI/Cursor_ChaosCleaners");
        if (datos == null) return;

        Texture2D temp = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        if (temp.LoadImage(datos.bytes, markNonReadable: false))
        {
            texturaCargada = CrearTexturaSinMipmaps(temp);
            texturaHover = CrearTexturaHoverOjos(texturaCargada);
            Destroy(temp);

            Cursor.SetCursor(texturaCargada, new Vector2(5f, 5f), CursorMode.Auto);
            Cursor.visible = true;
        }
        else
        {
            Destroy(temp);
        }

        if (instancia == null)
        {
            GameObject go = new GameObject("CustomCursor_Manager");
            instancia = go.AddComponent<CustomCursor>();
            DontDestroyOnLoad(go);
        }
    }

    private static Texture2D CrearTexturaSinMipmaps(Texture2D origen)
    {
        Texture2D tex = new Texture2D(origen.width, origen.height, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear
        };
        tex.SetPixels32(origen.GetPixels32());
        tex.Apply(updateMipmaps: false, makeNoLongerReadable: false);
        return tex;
    }

    private static Texture2D CrearTexturaHoverOjos(Texture2D baseTex)
    {
        int w = baseTex.width;
        int h = baseTex.height;
        Color32[] orig = baseTex.GetPixels32();
        Color32[] mod = new Color32[orig.Length];
        System.Array.Copy(orig, mod, orig.Length);

        bool[] esOjo = new bool[orig.Length];
        for (int i = 0; i < orig.Length; i++)
        {
            Color32 c = orig[i];
            if (c.a > 20 && c.b >= 180 && c.g >= 170 && c.r <= 140)
            {
                esOjo[i] = true;
                // Ojos encendidos en azul claro brillante casi blanco
                mod[i] = new Color32(190, 250, 255, c.a);
            }
        }

        // Halo sutil de 1 píxel alrededor de los ojos
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                int idx = y * w + x;
                if (esOjo[idx] || orig[idx].a < 20) continue;

                bool adyacenteAOjo =
                    (x > 0 && esOjo[idx - 1]) ||
                    (x < w - 1 && esOjo[idx + 1]) ||
                    (y > 0 && esOjo[idx - w]) ||
                    (y < h - 1 && esOjo[idx + w]);

                if (adyacenteAOjo)
                {
                    Color32 c = mod[idx];
                    mod[idx] = new Color32(
                        (byte)Mathf.Min(255, c.r + 75),
                        (byte)Mathf.Min(255, c.g + 135),
                        (byte)Mathf.Min(255, c.b + 165),
                        c.a
                    );
                }
            }
        }

        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear
        };
        tex.SetPixels32(mod);
        tex.Apply(updateMipmaps: false, makeNoLongerReadable: false);
        return tex;
    }

    private void Awake()
    {
        if (instancia != null && instancia != this)
        {
            Destroy(gameObject);
            return;
        }
        instancia = this;
        DontDestroyOnLoad(gameObject);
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

    private void Update()
    {
        if (texturaCargada == null || texturaHover == null) return;

        bool hover = EstaSobreElementoInteractuable();
        if (hover != estadoHoverActual)
        {
            estadoHoverActual = hover;
            Cursor.SetCursor(hover ? texturaHover : texturaCargada, hotspot, CursorMode.Auto);
        }
    }

    private static bool EstaSobreElementoInteractuable()
    {
        EventSystem es = EventSystem.current;
        Mouse mouse = Mouse.current;
        if (es == null || mouse == null) return false;

        PointerEventData ped = new PointerEventData(es)
        {
            position = mouse.position.ReadValue()
        };
        raycastResults.Clear();
        es.RaycastAll(ped, raycastResults);

        for (int i = 0; i < raycastResults.Count; i++)
        {
            GameObject go = raycastResults[i].gameObject;
            if (go == null) continue;
            Selectable sel = go.GetComponentInParent<Selectable>();
            if (sel != null && sel.IsActive() && sel.IsInteractable())
            {
                return true;
            }
        }
        return false;
    }
}
