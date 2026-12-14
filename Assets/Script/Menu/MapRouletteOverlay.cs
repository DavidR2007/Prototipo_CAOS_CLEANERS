using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Ruleta animada en tonos azules y amarillos que elige aleatoriamente entre map_1 y map_2 antes de empezar la partida.
/// </summary>
public class MapRouletteOverlay : MonoBehaviour
{
    private static MapRouletteOverlay instancia;
    private static string ultimoMapaElegido = "";

    private const int CantidadSectores = 8;
    private const int CantidadDestellos = 14;

    private Canvas canvasOverlay;
    private RectTransform ruletaRt;
    private RectTransform punteroRt;
    private RectTransform tarjetaResultadoRt;
    private Image tarjetaResultadoImg;
    private Image bordeResultadoImg;
    private TMP_Text textoTitulo;
    private TMP_Text textoResultado;

    private Texture2D texFondo;
    private Texture2D texRuleta;
    private Texture2D texPuntero;
    private Texture2D texHalo;
    private Texture2D texDestello;

    private readonly RectTransform[] destellosRt = new RectTransform[CantidadDestellos];
    private readonly RawImage[] destellosImg = new RawImage[CantidadDestellos];
    private readonly Vector2[] destellosDir = new Vector2[CantidadDestellos];

    private AudioClip clipTick;
    private AudioClip clipWin;
    private AudioSource fuenteFallback;
    private bool girando;

    public static void MostrarYSeleccionar(string escenaMapa1 = "map_1", string escenaMapa2 = "map_2")
    {
        if (instancia == null)
        {
            GameObject go = new GameObject("MapRoulette_Overlay");
            instancia = go.AddComponent<MapRouletteOverlay>();
        }

        instancia.IniciarRuleta(escenaMapa1, escenaMapa2);
    }

    private void Awake()
    {
        clipTick = Resources.Load<AudioClip>("SFX/SFX_RouletteTick");
        clipWin = Resources.Load<AudioClip>("SFX/SFX_RouletteWin");
        ConstruirUI();
    }

    private void OnDestroy()
    {
        if (instancia == this) instancia = null;
        if (texFondo != null) Destroy(texFondo);
        if (texRuleta != null) Destroy(texRuleta);
        if (texPuntero != null) Destroy(texPuntero);
        if (texHalo != null) Destroy(texHalo);
        if (texDestello != null) Destroy(texDestello);
    }

    private void IniciarRuleta(string escenaMapa1, string escenaMapa2)
    {
        if (girando) return;
        StartCoroutine(RutinaRuleta(escenaMapa1, escenaMapa2));
    }

    private IEnumerator RutinaRuleta(string escenaMapa1, string escenaMapa2)
    {
        girando = true;

        // Elegir aleatoriamente entre map_1 y map_2 (evitando repetir dos veces seguidas si es posible)
        bool elegirMapa2 = Random.value < 0.5f;
        if (!string.IsNullOrEmpty(ultimoMapaElegido))
        {
            if (ultimoMapaElegido == escenaMapa1 && Random.value < 0.72f) elegirMapa2 = true;
            else if (ultimoMapaElegido == escenaMapa2 && Random.value < 0.72f) elegirMapa2 = false;
        }

        string escenaGanadora = elegirMapa2 ? escenaMapa2 : escenaMapa1;
        ultimoMapaElegido = escenaGanadora;

        // Sectores pares = MAP 1 (Azul), impares = MAP 2 (Amarillo)
        int[] candidatos = elegirMapa2 ? new[] { 1, 3, 5, 7 } : new[] { 0, 2, 4, 6 };
        int sectorObjetivo = candidatos[Random.Range(0, candidatos.Length)];

        float gradosPorSector = 360f / CantidadSectores;
        int vueltasCompletas = Random.Range(4, 6);
        float offsetAleatorio = Random.Range(-11f, 11f);
        float anguloFinal = vueltasCompletas * 360f + sectorObjetivo * gradosPorSector + offsetAleatorio;

        float duracionGiro = 3.1f;
        float t = 0f;
        int ultimoSectorSonado = -1;
        float anguloPuntero = 0f;

        while (t < duracionGiro)
        {
            t += Time.unscaledDeltaTime;
            float u = Mathf.Clamp01(t / duracionGiro);
            float easeOut = 1f - Mathf.Pow(1f - u, 3.8f);

            float anguloActual = anguloFinal * easeOut;
            ruletaRt.localRotation = Quaternion.Euler(0f, 0f, anguloActual);

            int sectorActual = Mathf.FloorToInt((anguloActual + gradosPorSector * 0.5f) / gradosPorSector) % CantidadSectores;
            if (sectorActual != ultimoSectorSonado)
            {
                ultimoSectorSonado = sectorActual;
                float velocidadRestante = 1f - u;
                ReproducirSonido(clipTick, 0.78f, 0.92f + velocidadRestante * 0.28f);
                anguloPuntero = -24f;
                ActualizarTarjetaEnVivo(sectorActual % 2 == 1);
            }

            anguloPuntero = Mathf.Lerp(anguloPuntero, 0f, Time.unscaledDeltaTime * 22f);
            punteroRt.localRotation = Quaternion.Euler(0f, 0f, anguloPuntero);

            yield return null;
        }

        ruletaRt.localRotation = Quaternion.Euler(0f, 0f, anguloFinal);
        punteroRt.localRotation = Quaternion.identity;

        // Celebración al caer en el mapa elegido
        bool esMapa2 = sectorObjetivo % 2 == 1;
        ActualizarTarjetaEnVivo(esMapa2, ganador: true);
        textoTitulo.text = esMapa2
            ? "<color=#FFD166><b>ARENA SELECTED: MAP 2!</b></color>"
            : "<color=#5CE1E6><b>ARENA SELECTED: MAP 1!</b></color>";
        ReproducirSonido(clipWin, 0.9f, 1.0f);

        yield return AnimarCelebracion(0.95f);

        // Cargar escena elegida con transición suave (fallback a MAIN si aún no existe map_1/map_2)
        string destinoFinal = Application.CanStreamedLevelBeLoaded(escenaGanadora)
            ? escenaGanadora
            : (Application.CanStreamedLevelBeLoaded("MAIN") ? "MAIN" : escenaGanadora);

        if (destinoFinal != escenaGanadora)
        {
            Debug.LogWarning($"[MapRouletteOverlay] '{escenaGanadora}' is not in Build Settings yet. Loading '{destinoFinal}'.");
        }

        ScreenTransitionOverlay.CargarEscena(destinoFinal);
        yield return new WaitForSecondsRealtime(0.45f);
        Destroy(gameObject);
    }

    private IEnumerator AnimarCelebracion(float duracion)
    {
        for (int i = 0; i < CantidadDestellos; i++)
        {
            destellosRt[i].gameObject.SetActive(true);
            float ang = (i / (float)CantidadDestellos) * Mathf.PI * 2f + Random.Range(-0.15f, 0.15f);
            destellosDir[i] = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
        }

        float t = 0f;
        while (t < duracion)
        {
            t += Time.unscaledDeltaTime;
            float p = Mathf.Clamp01(t / duracion);

            float pulsoCard = 1f + Mathf.Sin(p * Mathf.PI) * 0.10f;
            tarjetaResultadoRt.localScale = Vector3.one * pulsoCard;
            ruletaRt.localScale = Vector3.one * (1f + Mathf.Sin(p * Mathf.PI) * 0.05f);

            for (int i = 0; i < CantidadDestellos; i++)
            {
                float dist = 170f + p * 180f;
                destellosRt[i].anchoredPosition = new Vector2(0f, 35f) + destellosDir[i] * dist;
                float alpha = Mathf.Sin(p * Mathf.PI);
                destellosRt[i].localScale = Vector3.one * (0.6f + alpha * 0.9f);
                destellosRt[i].localRotation = Quaternion.Euler(0f, 0f, p * 180f);
                destellosImg[i].color = (i % 2 == 0)
                    ? new Color(1f, 0.85f, 0.25f, alpha)
                    : new Color(0.36f, 0.92f, 1f, alpha);
            }

            yield return null;
        }
    }

    private void ActualizarTarjetaEnVivo(bool esMapa2, bool ganador = false)
    {
        if (esMapa2)
        {
            textoResultado.text = ganador
                ? "<color=#FFD166><b>MAP 2 — CHAOS DOCKS!</b></color>"
                : "<color=#FFD166><b>MAP 2</b></color>  <size=20>Chaos Docks</size>";
            tarjetaResultadoImg.color = ganador
                ? new Color(0.24f, 0.19f, 0.05f, 0.96f)
                : new Color(0.11f, 0.17f, 0.24f, 0.92f);
            bordeResultadoImg.color = new Color(1.0f, 0.78f, 0.16f, ganador ? 1f : 0.75f);
        }
        else
        {
            textoResultado.text = ganador
                ? "<color=#5CE1E6><b>MAP 1 — CENTRAL PLANT!</b></color>"
                : "<color=#5CE1E6><b>MAP 1</b></color>  <size=20>Central Plant</size>";
            tarjetaResultadoImg.color = ganador
                ? new Color(0.05f, 0.22f, 0.36f, 0.96f)
                : new Color(0.06f, 0.18f, 0.30f, 0.92f);
            bordeResultadoImg.color = new Color(0.24f, 0.82f, 0.98f, ganador ? 1f : 0.75f);
        }
    }

    private void ReproducirSonido(AudioClip clip, float volumen, float pitch)
    {
        if (clip == null) return;

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySFX(clip, volumen, pitch);
            return;
        }

        if (fuenteFallback == null)
        {
            fuenteFallback = gameObject.AddComponent<AudioSource>();
            fuenteFallback.playOnAwake = false;
        }

        fuenteFallback.pitch = pitch;
        fuenteFallback.PlayOneShot(clip, volumen);
    }

    private void ConstruirUI()
    {
        canvasOverlay = gameObject.AddComponent<Canvas>();
        canvasOverlay.renderMode = RenderMode.ScreenSpaceOverlay;
        canvasOverlay.sortingOrder = 900;

        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        gameObject.AddComponent<GraphicRaycaster>();

        Sprite spriteRedondeado = UIRoundedHelper.ObtenerSpriteRedondeado();
        Sprite spritePildora = UIRoundedHelper.ObtenerSpritePildora();

        // Fondo degradado azul profundo
        GameObject bgObj = new GameObject("Fondo_Ruleta", typeof(RectTransform), typeof(RawImage));
        bgObj.transform.SetParent(transform, false);
        RectTransform bgRt = bgObj.GetComponent<RectTransform>();
        bgRt.anchorMin = Vector2.zero;
        bgRt.anchorMax = Vector2.one;
        bgRt.offsetMin = Vector2.zero;
        bgRt.offsetMax = Vector2.zero;
        texFondo = CrearTexturaFondo();
        bgObj.GetComponent<RawImage>().texture = texFondo;

        // Halo luminoso detrás de la ruleta
        GameObject haloObj = new GameObject("Halo_Ruleta", typeof(RectTransform), typeof(RawImage));
        haloObj.transform.SetParent(transform, false);
        RectTransform hRt = haloObj.GetComponent<RectTransform>();
        hRt.anchoredPosition = new Vector2(0f, 35f);
        hRt.sizeDelta = new Vector2(640f, 640f);
        texHalo = CrearTexturaHalo(128);
        RawImage hImg = haloObj.GetComponent<RawImage>();
        hImg.texture = texHalo;
        hImg.color = new Color(0.28f, 0.80f, 1.0f, 0.35f);
        hImg.raycastTarget = false;

        // Título superior
        GameObject titObj = new GameObject("Titulo_Ruleta", typeof(RectTransform), typeof(TextMeshProUGUI));
        titObj.transform.SetParent(transform, false);
        RectTransform titRt = titObj.GetComponent<RectTransform>();
        titRt.anchorMin = new Vector2(0.5f, 1f);
        titRt.anchorMax = new Vector2(0.5f, 1f);
        titRt.pivot = new Vector2(0.5f, 1f);
        titRt.anchoredPosition = new Vector2(0f, -45f);
        titRt.sizeDelta = new Vector2(900f, 70f);
        textoTitulo = titObj.GetComponent<TextMeshProUGUI>();
        textoTitulo.text = "<color=#FFD166><b>SPINNING FOR THE ARENA...</b></color>";
        textoTitulo.fontSize = 42;
        textoTitulo.fontStyle = FontStyles.Bold;
        textoTitulo.alignment = TextAlignmentOptions.Center;

        // Ruleta giratoria
        GameObject wheelObj = new GameObject("Ruleta_Wheel", typeof(RectTransform), typeof(RawImage));
        wheelObj.transform.SetParent(transform, false);
        ruletaRt = wheelObj.GetComponent<RectTransform>();
        ruletaRt.anchoredPosition = new Vector2(0f, 35f);
        ruletaRt.sizeDelta = new Vector2(460f, 460f);
        texRuleta = CrearTexturaRuleta(512);
        RawImage wImg = wheelObj.GetComponent<RawImage>();
        wImg.texture = texRuleta;
        wImg.raycastTarget = false;

        // Puntero superior amarillo
        GameObject ptrObj = new GameObject("Puntero_Ruleta", typeof(RectTransform), typeof(RawImage));
        ptrObj.transform.SetParent(transform, false);
        punteroRt = ptrObj.GetComponent<RectTransform>();
        punteroRt.anchoredPosition = new Vector2(0f, 272f);
        punteroRt.pivot = new Vector2(0.5f, 0.85f);
        punteroRt.sizeDelta = new Vector2(54f, 64f);
        texPuntero = CrearTexturaPuntero(64);
        RawImage pImg = ptrObj.GetComponent<RawImage>();
        pImg.texture = texPuntero;
        pImg.raycastTarget = false;

        // Destellos celebratorios
        texDestello = CrearTexturaDestello(32);
        for (int i = 0; i < CantidadDestellos; i++)
        {
            GameObject dObj = new GameObject($"Destello_Ruleta_{i}", typeof(RectTransform), typeof(RawImage));
            dObj.transform.SetParent(transform, false);
            destellosRt[i] = dObj.GetComponent<RectTransform>();
            destellosRt[i].sizeDelta = new Vector2(28f, 28f);
            destellosImg[i] = dObj.GetComponent<RawImage>();
            destellosImg[i].texture = texDestello;
            destellosImg[i].raycastTarget = false;
            dObj.SetActive(false);
        }

        // Tarjeta inferior redondeada mostrando el mapa actual
        GameObject bordeRes = new GameObject("Borde_ResultadoRuleta", typeof(RectTransform), typeof(Image));
        bordeRes.transform.SetParent(transform, false);
        tarjetaResultadoRt = bordeRes.GetComponent<RectTransform>();
        tarjetaResultadoRt.anchorMin = new Vector2(0.5f, 0f);
        tarjetaResultadoRt.anchorMax = new Vector2(0.5f, 0f);
        tarjetaResultadoRt.pivot = new Vector2(0.5f, 0f);
        tarjetaResultadoRt.anchoredPosition = new Vector2(0f, 62f);
        tarjetaResultadoRt.sizeDelta = new Vector2(520f, 84f);
        bordeResultadoImg = bordeRes.GetComponent<Image>();
        bordeResultadoImg.sprite = spritePildora;
        bordeResultadoImg.type = Image.Type.Sliced;

        GameObject cardRes = new GameObject("Tarjeta_ResultadoRuleta", typeof(RectTransform), typeof(Image));
        cardRes.transform.SetParent(bordeRes.transform, false);
        RectTransform cRt = cardRes.GetComponent<RectTransform>();
        cRt.anchorMin = Vector2.zero;
        cRt.anchorMax = Vector2.one;
        cRt.offsetMin = new Vector2(4f, 4f);
        cRt.offsetMax = new Vector2(-4f, -4f);
        tarjetaResultadoImg = cardRes.GetComponent<Image>();
        tarjetaResultadoImg.sprite = spriteRedondeado;
        tarjetaResultadoImg.type = Image.Type.Sliced;

        GameObject resTxtObj = new GameObject("Texto_Resultado", typeof(RectTransform), typeof(TextMeshProUGUI));
        resTxtObj.transform.SetParent(cardRes.transform, false);
        RectTransform rtRes = resTxtObj.GetComponent<RectTransform>();
        rtRes.anchorMin = Vector2.zero;
        rtRes.anchorMax = Vector2.one;
        rtRes.offsetMin = Vector2.zero;
        rtRes.offsetMax = Vector2.zero;
        textoResultado = resTxtObj.GetComponent<TextMeshProUGUI>();
        textoResultado.fontSize = 30;
        textoResultado.fontStyle = FontStyles.Bold;
        textoResultado.alignment = TextAlignmentOptions.Center;

        ActualizarTarjetaEnVivo(false);
    }

    private static Texture2D CrearTexturaRuleta(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
        Color[] px = new Color[size * size];
        float half = size * 0.5f;
        float rOuter = half - 4f;
        float rRim = half - 22f;
        float rCenter = size * 0.11f;

        Color azul1 = new Color(0.08f, 0.42f, 0.72f, 1f);
        Color azul2 = new Color(0.16f, 0.60f, 0.88f, 1f);
        Color amarillo1 = new Color(1.00f, 0.74f, 0.08f, 1f);
        Color amarillo2 = new Color(1.00f, 0.85f, 0.30f, 1f);
        Color bordeOscuro = new Color(0.04f, 0.14f, 0.25f, 1f);
        Color dorado = new Color(1.00f, 0.82f, 0.22f, 1f);

        float sectorRad = (Mathf.PI * 2f) / CantidadSectores;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = x + 0.5f - half;
                float dy = y + 0.5f - half;
                float r = Mathf.Sqrt(dx * dx + dy * dy);

                if (r > rOuter)
                {
                    px[y * size + x] = Color.clear;
                    continue;
                }

                float aa = Mathf.Clamp01(rOuter - r);
                Color col;

                if (r <= rCenter)
                {
                    col = r > rCenter - 5f ? bordeOscuro : dorado;
                }
                else if (r >= rRim)
                {
                    col = (r >= rRim + 4f && r <= rOuter - 4f) ? bordeOscuro : dorado;
                }
                else
                {
                    // Ángulo desde las 12 en punto en sentido horario
                    float ang = Mathf.Atan2(dx, dy);
                    if (ang < 0f) ang += Mathf.PI * 2f;

                    float shifted = (ang + sectorRad * 0.5f) % (Mathf.PI * 2f);
                    int sector = Mathf.FloorToInt(shifted / sectorRad) % CantidadSectores;

                    float tRad = (r - rCenter) / (rRim - rCenter);
                    col = (sector % 2 == 0)
                        ? Color.Lerp(azul1, azul2, tRad)
                        : Color.Lerp(amarillo1, amarillo2, tRad);

                    // Líneas divisorias limpias entre sectores
                    float distLinea = Mathf.Abs((shifted % sectorRad) - sectorRad * 0.5f);
                    float distArco = (sectorRad * 0.5f - distLinea) * r;
                    if (distArco < 2.5f) col = bordeOscuro;
                }

                // Clavijas doradas en el borde entre sectores
                for (int s = 0; s < CantidadSectores; s++)
                {
                    float pegAng = (s + 0.5f) * sectorRad;
                    float pxPeg = Mathf.Sin(pegAng) * (rRim + 8f);
                    float pyPeg = Mathf.Cos(pegAng) * (rRim + 8f);
                    float dPeg = Vector2.Distance(new Vector2(dx, dy), new Vector2(pxPeg, pyPeg));
                    if (dPeg < 6.5f) col = dPeg < 4.2f ? Color.white : bordeOscuro;
                }

                col.a *= aa;
                px[y * size + x] = col;
            }
        }

        tex.SetPixels(px);
        tex.Apply();
        return tex;
    }

    private static Texture2D CrearTexturaPuntero(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
        Color[] px = new Color[size * size];

        Color relleno = new Color(1.0f, 0.82f, 0.18f, 1f);
        Color borde = new Color(0.05f, 0.14f, 0.24f, 1f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size * 2f - 1f;
                float v = (y + 0.5f) / size; // 0 abajo (punta), 1 arriba (base)

                float anchoPermitido = Mathf.Lerp(0.05f, 0.72f, v);
                float absU = Mathf.Abs(u);

                if (v < 0.08f || v > 0.94f || absU > anchoPermitido)
                {
                    px[y * size + x] = Color.clear;
                }
                else if (absU > anchoPermitido - 0.13f || v > 0.84f || v < 0.16f)
                {
                    px[y * size + x] = borde;
                }
                else
                {
                    px[y * size + x] = relleno;
                }
            }
        }

        tex.SetPixels(px);
        tex.Apply();
        return tex;
    }

    private static Texture2D CrearTexturaFondo()
    {
        Texture2D tex = new Texture2D(4, 64, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
        Color arriba = new Color(0.03f, 0.11f, 0.21f, 0.97f);
        Color abajo = new Color(0.07f, 0.24f, 0.40f, 0.97f);

        Color[] px = new Color[4 * 64];
        for (int y = 0; y < 64; y++)
        {
            Color c = Color.Lerp(abajo, arriba, y / 63f);
            for (int x = 0; x < 4; x++) px[y * 4 + x] = c;
        }
        tex.SetPixels(px);
        tex.Apply();
        return tex;
    }

    private static Texture2D CrearTexturaHalo(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
        Color[] px = new Color[size * size];
        float half = size * 0.5f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float r = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(half, half)) / half;
                float a = Mathf.Pow(Mathf.Clamp01(1f - r), 2.2f);
                px[y * size + x] = new Color(1f, 1f, 1f, a);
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
                float estrella = Mathf.Clamp01(1f - (u * 0.24f + v)) * Mathf.Clamp01(1f - (v * 0.24f + u)) * 1.45f;
                px[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(estrella));
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        return tex;
    }
}
