using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Muestra de forma aleatoria en la parte inferior central del Menú Principal
/// una mancha que es limpiada por un robot estilo Chaos Cleaners.
/// </summary>
public class MainMenuCleanerBot : MonoBehaviour
{
    [Header("Tiempos Aleatorios (Segundos)")]
    [SerializeField] private float esperaInicialMin = 6.0f;
    [SerializeField] private float esperaInicialMax = 11.0f;
    [SerializeField] private float esperaEntreCiclosMin = 15.0f;
    [SerializeField] private float esperaEntreCiclosMax = 30.0f;

    [Header("Zona Inferior Central")]
    [SerializeField] private float alturaDesdeAbajo = 58f;
    [SerializeField] private float rangoHorizontalMancha = 240f;
    [SerializeField] private float velocidadRobot = 380f;

    private RectTransform contenedor;
    private RectTransform manchaRt;
    private RawImage manchaImg;
    private RectTransform robotRt;
    private RawImage robotImg;
    private RectTransform cepilloRt;
    private RectTransform[] destellos = new RectTransform[3];
    private RawImage[] destellosImg = new RawImage[3];

    private Texture2D texMancha;
    private Texture2D texRobot;
    private Texture2D texCepillo;
    private Texture2D texDestello;

    private Coroutine rutinaCiclo;

    public static void AsegurarEnCanvas(Canvas canvas)
    {
        if (canvas == null) return;
        if (canvas.GetComponentInChildren<MainMenuCleanerBot>(true) != null) return;

        GameObject obj = new GameObject("CleanerBot_MenuOverlay", typeof(RectTransform), typeof(MainMenuCleanerBot));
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
        GenerarTexturas();
        ConstruirUI();
    }

    private void OnEnable()
    {
        if (rutinaCiclo != null) StopCoroutine(rutinaCiclo);
        rutinaCiclo = StartCoroutine(CicloLimpieza());
    }

    private void OnDisable()
    {
        if (rutinaCiclo != null)
        {
            StopCoroutine(rutinaCiclo);
            rutinaCiclo = null;
        }
    }

    private void OnDestroy()
    {
        if (texMancha != null) Destroy(texMancha);
        if (texRobot != null) Destroy(texRobot);
        if (texCepillo != null) Destroy(texCepillo);
        if (texDestello != null) Destroy(texDestello);
    }

    private IEnumerator CicloLimpieza()
    {
        OcultarTodo();
        yield return new WaitForSecondsRealtime(Random.Range(esperaInicialMin, esperaInicialMax));

        while (true)
        {
            float anchoCanvas = contenedor != null && contenedor.rect.width > 100f ? contenedor.rect.width : 1920f;
            float mitadAncho = anchoCanvas * 0.5f + 180f;

            float xMancha = Random.Range(-rangoHorizontalMancha, rangoHorizontalMancha);
            float dirEntrada = Random.value < 0.5f ? 1f : -1f; // +1: izquierda -> derecha, -1: derecha -> izquierda
            float xInicio = -dirEntrada * mitadAncho;
            float xSalida = dirEntrada * mitadAncho;

            // 1. Aparece la mancha en la parte inferior central
            manchaRt.anchoredPosition = new Vector2(xMancha, alturaDesdeAbajo - 18f);
            manchaRt.localRotation = Quaternion.Euler(0f, 0f, Random.Range(-25f, 25f));
            manchaImg.color = Color.white;
            manchaRt.gameObject.SetActive(true);

            yield return AnimarPopMancha(0.35f);
            yield return new WaitForSecondsRealtime(Random.Range(0.45f, 0.9f));

            // 2. Entra el robot hacia la mancha (con variante aleatoria dentro de la paleta cálida)
            AplicarColorAleatorioRobot();
            robotRt.gameObject.SetActive(true);
            robotRt.localScale = new Vector3(dirEntrada, 1f, 1f);
            float xParada = xMancha - dirEntrada * 24f;

            yield return MoverRobot(xInicio, xParada, dirEntrada, true);

            // 3. Limpia la mancha con vaivén, giro de cepillo y destellos
            yield return LimpiarMancha(xParada, dirEntrada);

            // 4. Pequeño saltito y salida por el lado opuesto
            yield return SaltitoSatisfaccion(xParada, dirEntrada);
            yield return MoverRobot(xParada, xSalida, dirEntrada, false);

            OcultarTodo();

            float espera = Random.Range(esperaEntreCiclosMin, esperaEntreCiclosMax);
            yield return new WaitForSecondsRealtime(espera);
        }
    }

    private IEnumerator AnimarPopMancha(float duracion)
    {
        float t = 0f;
        while (t < duracion)
        {
            t += Time.unscaledDeltaTime;
            float p = Mathf.Clamp01(t / duracion);
            float escala = p < 0.7f
                ? Mathf.Lerp(0f, 1.15f, p / 0.7f)
                : Mathf.Lerp(1.15f, 1f, (p - 0.7f) / 0.3f);
            manchaRt.localScale = Vector3.one * escala;
            yield return null;
        }
        manchaRt.localScale = Vector3.one;
    }

    private IEnumerator MoverRobot(float xDesde, float xHasta, float dir, bool conCepilloLento)
    {
        float distancia = Mathf.Abs(xHasta - xDesde);
        float duracion = Mathf.Max(0.2f, distancia / Mathf.Max(80f, velocidadRobot));
        float t = 0f;

        while (t < duracion)
        {
            t += Time.unscaledDeltaTime;
            float p = Mathf.Clamp01(t / duracion);
            float x = Mathf.Lerp(xDesde, xHasta, p);
            float rebote = Mathf.Abs(Mathf.Sin(t * 14f)) * 5.5f;
            float inclinacion = Mathf.Sin(t * 14f) * -3.5f;

            robotRt.anchoredPosition = new Vector2(x, alturaDesdeAbajo + rebote);
            robotRt.localRotation = Quaternion.Euler(0f, 0f, inclinacion * dir);

            if (cepilloRt != null)
            {
                cepilloRt.Rotate(0f, 0f, (conCepilloLento ? -220f : -120f) * Time.unscaledDeltaTime);
            }

            yield return null;
        }

        robotRt.anchoredPosition = new Vector2(xHasta, alturaDesdeAbajo);
        robotRt.localRotation = Quaternion.identity;
    }

    private IEnumerator LimpiarMancha(float xBase, float dir)
    {
        float duracion = Random.Range(1.35f, 1.85f);
        float t = 0f;

        for (int i = 0; i < destellos.Length; i++)
        {
            destellos[i].gameObject.SetActive(true);
        }

        while (t < duracion)
        {
            t += Time.unscaledDeltaTime;
            float p = Mathf.Clamp01(t / duracion);

            // Vaivén de limpieza
            float vaiven = Mathf.Sin(t * 18f) * 18f;
            float vibracionY = Mathf.Abs(Mathf.Sin(t * 28f)) * 4f;
            robotRt.anchoredPosition = new Vector2(xBase + vaiven, alturaDesdeAbajo + vibracionY);
            robotRt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 18f) * 5f * dir);

            if (cepilloRt != null)
            {
                cepilloRt.Rotate(0f, 0f, -720f * Time.unscaledDeltaTime);
            }

            // La mancha se encoge y desaparece progresivamente
            float factorRestante = 1f - Mathf.SmoothStep(0f, 1f, p);
            manchaRt.localScale = Vector3.one * Mathf.Max(0.01f, factorRestante);
            manchaImg.color = new Color(1f, 1f, 1f, factorRestante);

            // Destellos alrededor del cepillo
            for (int i = 0; i < destellos.Length; i++)
            {
                float fase = (t * 2.4f + i * 0.33f) % 1f;
                float ang = (i - 1) * 0.65f + Mathf.Sin(t * 6f) * 0.2f;
                Vector2 posDestello = new Vector2(
                    xBase + dir * 26f + Mathf.Sin(ang) * (16f + fase * 28f),
                    alturaDesdeAbajo - 16f + fase * 36f
                );
                destellos[i].anchoredPosition = posDestello;
                float escDestello = Mathf.Sin(fase * Mathf.PI) * 1.1f;
                destellos[i].localScale = Vector3.one * escDestello;
                destellosImg[i].color = new Color(1f, 0.9f, 0.7f, Mathf.Sin(fase * Mathf.PI));
            }

            yield return null;
        }

        manchaRt.gameObject.SetActive(false);
        for (int i = 0; i < destellos.Length; i++)
        {
            destellos[i].gameObject.SetActive(false);
        }
        robotRt.localRotation = Quaternion.identity;
    }

    private IEnumerator SaltitoSatisfaccion(float xBase, float dir)
    {
        float duracion = 0.28f;
        float t = 0f;
        while (t < duracion)
        {
            t += Time.unscaledDeltaTime;
            float p = Mathf.Clamp01(t / duracion);
            float salto = Mathf.Sin(p * Mathf.PI) * 20f;
            float squash = 1f + Mathf.Sin(p * Mathf.PI) * 0.1f;
            robotRt.anchoredPosition = new Vector2(xBase, alturaDesdeAbajo + salto);
            robotRt.localScale = new Vector3(dir * (2f - squash), squash, 1f);
            yield return null;
        }
        robotRt.anchoredPosition = new Vector2(xBase, alturaDesdeAbajo);
        robotRt.localScale = new Vector3(dir, 1f, 1f);
    }

    private void OcultarTodo()
    {
        if (manchaRt != null) manchaRt.gameObject.SetActive(false);
        if (robotRt != null) robotRt.gameObject.SetActive(false);
        for (int i = 0; i < destellos.Length; i++)
        {
            if (destellos[i] != null) destellos[i].gameObject.SetActive(false);
        }
    }

    private void ConstruirUI()
    {
        manchaRt = CrearRawImage("Mancha_Menu", new Vector2(96f, 44f), texMancha, out manchaImg);
        manchaRt.anchorMin = new Vector2(0.5f, 0f);
        manchaRt.anchorMax = new Vector2(0.5f, 0f);
        manchaRt.pivot = new Vector2(0.5f, 0.5f);

        robotRt = CrearRawImage("CleanBot_Menu", new Vector2(104f, 104f), texRobot, out robotImg);
        robotRt.anchorMin = new Vector2(0.5f, 0f);
        robotRt.anchorMax = new Vector2(0.5f, 0f);
        robotRt.pivot = new Vector2(0.5f, 0.5f);

        cepilloRt = CrearRawImage("Cepillo_CleanBot", new Vector2(38f, 38f), texCepillo, out _, robotRt);
        cepilloRt.anchoredPosition = new Vector2(32f, -26f);

        for (int i = 0; i < destellos.Length; i++)
        {
            destellos[i] = CrearRawImage($"Destello_{i}", new Vector2(22f, 22f), texDestello, out destellosImg[i]);
            destellos[i].anchorMin = new Vector2(0.5f, 0f);
            destellos[i].anchorMax = new Vector2(0.5f, 0f);
            destellos[i].pivot = new Vector2(0.5f, 0.5f);
        }
    }

    private RectTransform CrearRawImage(string nombre, Vector2 tamano, Texture2D textura, out RawImage rawImg, Transform padre = null)
    {
        GameObject go = new GameObject(nombre, typeof(RectTransform), typeof(RawImage));
        go.transform.SetParent(padre != null ? padre : contenedor, false);

        RectTransform rt = go.GetComponent<RectTransform>();
        rt.sizeDelta = tamano;

        rawImg = go.GetComponent<RawImage>();
        rawImg.texture = textura;
        rawImg.raycastTarget = false;
        return rt;
    }

    private void GenerarTexturas()
    {
        texMancha = CrearTexturaMancha(128);
        texRobot = CrearTexturaRobot(160, 0);
        texCepillo = CrearTexturaCepillo(64);
        texDestello = CrearTexturaDestello(32);
    }

    private void AplicarColorAleatorioRobot()
    {
        if (robotImg == null) return;
        int variante = Random.Range(0, 5);
        Texture2D nuevaTex = CrearTexturaRobot(160, variante);
        if (texRobot != null) Destroy(texRobot);
        texRobot = nuevaTex;
        robotImg.texture = texRobot;
    }

    private static Texture2D CrearTexturaMancha(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
        Color[] px = new Color[size * size];

        Color oscuro = new Color(0.18f, 0.07f, 0.04f, 0.96f);
        Color medio = new Color(0.38f, 0.14f, 0.06f, 0.92f);
        Color brillo = new Color(0.75f, 0.28f, 0.09f, 0.85f);

        Vector2[] lobulos =
        {
            new Vector2(0.0f, 0.0f),
            new Vector2(-0.28f, 0.08f),
            new Vector2(0.30f, -0.05f),
            new Vector2(0.14f, 0.16f),
            new Vector2(-0.18f, -0.14f),
            new Vector2(0.46f, 0.09f),
            new Vector2(-0.45f, -0.08f)
        };
        float[] radios = { 0.34f, 0.22f, 0.23f, 0.17f, 0.16f, 0.10f, 0.09f };

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float nx = (x / (float)(size - 1)) * 2f - 1f;
                float ny = (y / (float)(size - 1)) * 2f - 1f;

                float campo = 0f;
                for (int i = 0; i < lobulos.Length; i++)
                {
                    float dx = nx - lobulos[i].x;
                    float dy = (ny - lobulos[i].y) * 1.35f;
                    float d2 = dx * dx + dy * dy;
                    campo += (radios[i] * radios[i]) / Mathf.Max(0.002f, d2);
                }

                float alpha = Mathf.Clamp01((campo - 1.15f) * 2.2f);
                if (alpha <= 0.01f)
                {
                    px[y * size + x] = Color.clear;
                    continue;
                }

                Color c = Color.Lerp(medio, oscuro, Mathf.Clamp01((campo - 1.2f) * 0.45f));
                if (ny > 0.04f && ny < 0.22f && nx > -0.25f && nx < 0.15f)
                {
                    c = Color.Lerp(c, brillo, 0.35f);
                }
                c.a *= alpha;
                px[y * size + x] = c;
            }
        }

        tex.SetPixels(px);
        tex.Apply();
        return tex;
    }

    private static Texture2D CrearTexturaRobot(int size, int variante)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
        Color[] px = new Color[size * size];

        // Variantes dentro de la paleta marrón / naranja / rojo del menú
        (Color principal, Color brillo, Color sombra, Color ojo)[] paletas =
        {
            (new Color(0.92f, 0.42f, 0.10f, 1f), new Color(1.00f, 0.58f, 0.20f, 1f), new Color(0.76f, 0.20f, 0.09f, 1f), new Color(0.28f, 0.92f, 1.00f, 1f)), // Naranja Chaos
            (new Color(0.82f, 0.22f, 0.12f, 1f), new Color(0.96f, 0.38f, 0.20f, 1f), new Color(0.52f, 0.11f, 0.07f, 1f), new Color(1.00f, 0.85f, 0.35f, 1f)), // Rojo Óxido
            (new Color(0.93f, 0.56f, 0.14f, 1f), new Color(1.00f, 0.74f, 0.32f, 1f), new Color(0.68f, 0.30f, 0.08f, 1f), new Color(0.32f, 0.95f, 0.88f, 1f)), // Ámbar Cálido
            (new Color(0.74f, 0.32f, 0.15f, 1f), new Color(0.90f, 0.48f, 0.24f, 1f), new Color(0.44f, 0.15f, 0.08f, 1f), new Color(1.00f, 0.72f, 0.28f, 1f)), // Cobre Terracota
            (new Color(0.56f, 0.24f, 0.12f, 1f), new Color(0.76f, 0.38f, 0.18f, 1f), new Color(0.34f, 0.12f, 0.06f, 1f), new Color(0.98f, 0.52f, 0.18f, 1f))  // Marrón Caoba
        };

        var pal = paletas[Mathf.Clamp(variante, 0, paletas.Length - 1)];
        Color naranja = pal.principal;
        Color naranjaClaro = pal.brillo;
        Color rojo = pal.sombra;
        Color marronOscuro = new Color(0.20f, 0.08f, 0.04f, 1f);
        Color visor = new Color(0.14f, 0.07f, 0.05f, 1f);
        Color ojoCyan = pal.ojo;
        Color rueda = new Color(0.16f, 0.11f, 0.10f, 1f);
        Color llanta = pal.principal;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size * 2f - 1f;
                float v = (y + 0.5f) / size * 2f - 1f;
                Color col = Color.clear;

                // Antena
                float dMastil = SdfBox(u + 0.12f, v - 0.62f, 0.035f, 0.18f, 0.02f);
                float dBombilla = Vector2.Distance(new Vector2(u + 0.12f, v - 0.80f), Vector2.zero) - 0.09f;
                if (dMastil < 0f) col = marronOscuro;
                if (dBombilla < 0f) col = rojo;
                if (dBombilla < -0.03f) col = naranjaClaro;

                // Cuerpo principal redondeado
                float dCuerpo = SdfBox(u, v - 0.08f, 0.54f, 0.46f, 0.18f);
                float dBorde = SdfBox(u, v - 0.08f, 0.59f, 0.51f, 0.20f);
                if (dBorde < 0f) col = marronOscuro;
                if (dCuerpo < 0f)
                {
                    float grad = Mathf.Clamp01((v + 0.4f) * 0.9f);
                    col = Color.Lerp(rojo, naranja, grad);
                    if (v > 0.34f) col = Color.Lerp(col, naranjaClaro, 0.45f);
                }

                // Franja inferior decorativa marrón
                if (dCuerpo < 0f && v < -0.20f)
                {
                    col = Color.Lerp(marronOscuro, rojo, 0.35f);
                }

                // Visor frontal (mirando hacia +X)
                float dVisor = SdfBox(u - 0.14f, v - 0.14f, 0.30f, 0.17f, 0.09f);
                if (dVisor < 0f) col = visor;

                // Ojos LED brillantes
                float dOjo1 = SdfBox(u - 0.05f, v - 0.14f, 0.055f, 0.075f, 0.03f);
                float dOjo2 = SdfBox(u - 0.25f, v - 0.14f, 0.055f, 0.075f, 0.03f);
                if (dOjo1 < 0f || dOjo2 < 0f) col = ojoCyan;

                // Ruedas inferiores
                float dRueda1 = Vector2.Distance(new Vector2(u + 0.30f, v + 0.48f), Vector2.zero) - 0.18f;
                float dRueda2 = Vector2.Distance(new Vector2(u - 0.14f, v + 0.48f), Vector2.zero) - 0.18f;
                if (dRueda1 < 0f || dRueda2 < 0f)
                {
                    col = rueda;
                    if (dRueda1 < -0.09f || dRueda2 < -0.09f) col = llanta;
                }

                px[y * size + x] = col;
            }
        }

        tex.SetPixels(px);
        tex.Apply();
        return tex;
    }

    private static Texture2D CrearTexturaCepillo(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
        Color[] px = new Color[size * size];

        Color centro = new Color(0.24f, 0.10f, 0.05f, 1f);
        Color cerdas = new Color(1.0f, 0.72f, 0.32f, 1f);
        Color cerdasOsc = new Color(0.86f, 0.42f, 0.12f, 1f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size * 2f - 1f;
                float v = (y + 0.5f) / size * 2f - 1f;
                float r = Mathf.Sqrt(u * u + v * v);
                float ang = Mathf.Atan2(v, u);

                float aspas = Mathf.Sin(ang * 8f) * 0.10f;
                float radioMax = 0.85f + aspas;

                if (r > radioMax)
                {
                    px[y * size + x] = Color.clear;
                }
                else if (r < 0.30f)
                {
                    px[y * size + x] = centro;
                }
                else
                {
                    px[y * size + x] = Mathf.Sin(ang * 8f) > 0f ? cerdas : cerdasOsc;
                }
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
                float estrella = (u * 0.25f + v) < 0.9f && (v * 0.25f + u) < 0.9f
                    ? Mathf.Clamp01(1f - Mathf.Sqrt(u * u + v * v))
                    : 0f;
                px[y * size + x] = new Color(1f, 0.92f, 0.72f, estrella);
            }
        }

        tex.SetPixels(px);
        tex.Apply();
        return tex;
    }

    private static float SdfBox(float px, float py, float hw, float hh, float r)
    {
        float rx = Mathf.Max(0f, hw - r);
        float ry = Mathf.Max(0f, hh - r);
        float dx = Mathf.Max(Mathf.Abs(px) - rx, 0f);
        float dy = Mathf.Max(Mathf.Abs(py) - ry, 0f);
        return Mathf.Sqrt(dx * dx + dy * dy) - r;
    }
}
