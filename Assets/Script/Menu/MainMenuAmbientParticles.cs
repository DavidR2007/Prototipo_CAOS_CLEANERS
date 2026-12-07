using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Partículas ambientales sutiles para el Menú Principal: burbujas suaves y pequeños destellos de limpio.
/// </summary>
public class MainMenuAmbientParticles : MonoBehaviour
{
    [Header("Cantidad y Sutileza")]
    [SerializeField] private int cantidadBurbujas = 7;
    [SerializeField] private int cantidadDestellos = 5;
    [Range(0.05f, 0.5f)] [SerializeField] private float opacidadMaxima = 0.24f;

    private struct Particula
    {
        public RectTransform rt;
        public RawImage img;
        public Vector2 pos;
        public float velocidadY;
        public float amplitudX;
        public float frecuenciaX;
        public float fase;
        public float tamanoBase;
        public float vida;
        public float duracion;
        public bool esDestello;
    }

    private RectTransform contenedor;
    private Particula[] particulas;
    private Texture2D texBurbuja;
    private Texture2D texDestello;

    public static void AsegurarEnCanvas(Canvas canvas)
    {
        if (canvas == null) return;
        if (canvas.GetComponentInChildren<MainMenuAmbientParticles>(true) != null) return;

        GameObject obj = new GameObject("AmbientParticles_MainMenu", typeof(RectTransform), typeof(MainMenuAmbientParticles));
        obj.transform.SetParent(canvas.transform, false);

        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private void Awake()
    {
        contenedor = GetComponent<RectTransform>();
        texBurbuja = CrearTexturaBurbuja(64);
        texDestello = CrearTexturaDestello(32);
        InicializarParticulas();
    }

    private void OnDestroy()
    {
        if (texBurbuja != null) Destroy(texBurbuja);
        if (texDestello != null) Destroy(texDestello);
    }

    private void Update()
    {
        if (particulas == null) return;

        float dt = Time.unscaledDeltaTime;
        float ancho = contenedor != null && contenedor.rect.width > 100f ? contenedor.rect.width : 1920f;
        float alto = contenedor != null && contenedor.rect.height > 100f ? contenedor.rect.height : 1080f;

        for (int i = 0; i < particulas.Length; i++)
        {
            ref Particula p = ref particulas[i];
            p.vida += dt;

            if (p.vida >= p.duracion)
            {
                ReiniciarParticula(ref p, ancho, alto, inicioAleatorio: false);
            }

            float progreso = Mathf.Clamp01(p.vida / p.duracion);

            if (p.esDestello)
            {
                float brillo = Mathf.Sin(progreso * Mathf.PI);
                p.rt.anchoredPosition = p.pos + new Vector2(0f, progreso * 18f);
                p.rt.localScale = Vector3.one * (0.4f + brillo * 0.75f);
                p.rt.localRotation = Quaternion.Euler(0f, 0f, progreso * 35f);
                p.img.color = new Color(1f, 0.90f, 0.72f, brillo * opacidadMaxima * 1.15f);
            }
            else
            {
                p.pos.y += p.velocidadY * dt;
                float derivaX = Mathf.Sin(p.vida * p.frecuenciaX + p.fase) * p.amplitudX;
                p.rt.anchoredPosition = new Vector2(p.pos.x + derivaX, p.pos.y);

                float fade = Mathf.Sin(progreso * Mathf.PI);
                float respiro = 1f + Mathf.Sin(p.vida * 2.5f + p.fase) * 0.06f;
                p.rt.localScale = Vector3.one * respiro;
                p.img.color = new Color(1f, 0.88f, 0.74f, fade * opacidadMaxima);
            }
        }
    }

    private void InicializarParticulas()
    {
        int total = cantidadBurbujas + cantidadDestellos;
        particulas = new Particula[total];

        float ancho = 1920f;
        float alto = 1080f;

        for (int i = 0; i < total; i++)
        {
            bool esDestello = i >= cantidadBurbujas;
            GameObject go = new GameObject(esDestello ? $"Destello_{i}" : $"Burbuja_{i}", typeof(RectTransform), typeof(RawImage));
            go.transform.SetParent(contenedor, false);

            RectTransform rt = go.GetComponent<RectTransform>();
            RawImage img = go.GetComponent<RawImage>();
            img.texture = esDestello ? texDestello : texBurbuja;
            img.raycastTarget = false;

            particulas[i] = new Particula
            {
                rt = rt,
                img = img,
                esDestello = esDestello
            };

            ReiniciarParticula(ref particulas[i], ancho, alto, inicioAleatorio: true);
        }
    }

    private void ReiniciarParticula(ref Particula p, float ancho, float alto, bool inicioAleatorio)
    {
        float mitadW = ancho * 0.46f;
        float mitadH = alto * 0.46f;

        p.fase = Random.Range(0f, Mathf.PI * 2f);

        if (p.esDestello)
        {
            p.tamanoBase = Random.Range(14f, 24f);
            p.rt.sizeDelta = Vector2.one * p.tamanoBase;
            p.pos = new Vector2(Random.Range(-mitadW, mitadW), Random.Range(-mitadH * 0.8f, mitadH * 0.85f));
            p.duracion = Random.Range(1.8f, 3.2f);
            p.vida = inicioAleatorio ? Random.Range(0f, p.duracion) : 0f;
        }
        else
        {
            p.tamanoBase = Random.Range(16f, 32f);
            p.rt.sizeDelta = Vector2.one * p.tamanoBase;
            p.velocidadY = Random.Range(24f, 44f);
            p.amplitudX = Random.Range(10f, 24f);
            p.frecuenciaX = Random.Range(0.9f, 1.8f);
            p.duracion = Random.Range(6.5f, 11.5f);
            p.vida = inicioAleatorio ? Random.Range(0f, p.duracion) : 0f;

            float startY = inicioAleatorio
                ? Random.Range(-mitadH, mitadH * 0.6f)
                : Random.Range(-mitadH, -mitadH * 0.4f);
            p.pos = new Vector2(Random.Range(-mitadW, mitadW), startY);
        }
    }

    private static Texture2D CrearTexturaBurbuja(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
        Color[] px = new Color[size * size];

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size * 2f - 1f;
                float v = (y + 0.5f) / size * 2f - 1f;
                float r = Mathf.Sqrt(u * u + v * v);

                if (r > 0.94f)
                {
                    px[y * size + x] = Color.clear;
                    continue;
                }

                // Aro suave de burbuja + reflejo especular arriba a la izquierda
                float borde = Mathf.SmoothStep(0.62f, 0.88f, r) * (1f - Mathf.SmoothStep(0.88f, 0.94f, r));
                float relleno = (1f - r) * 0.14f;
                float distReflejo = Vector2.Distance(new Vector2(u, v), new Vector2(-0.34f, 0.36f));
                float reflejo = Mathf.Clamp01(1f - distReflejo / 0.24f) * 0.65f;

                float alpha = Mathf.Clamp01(borde * 0.72f + relleno + reflejo);
                px[y * size + x] = new Color(1f, 0.95f, 0.88f, alpha);
            }
        }

        tex.SetPixels(px);
        tex.Apply();
        return tex;
    }

    private static Texture2D CrearTexturaDestello(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
        Color[] px = new Color[size * size];

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float u = Mathf.Abs((x + 0.5f) / size * 2f - 1f);
                float v = Mathf.Abs((y + 0.5f) / size * 2f - 1f);
                float estrella = Mathf.Clamp01(1f - (u * 0.25f + v)) * Mathf.Clamp01(1f - (v * 0.25f + u)) * 1.4f;
                px[y * size + x] = new Color(1f, 0.95f, 0.82f, Mathf.Clamp01(estrella));
            }
        }

        tex.SetPixels(px);
        tex.Apply();
        return tex;
    }
}
