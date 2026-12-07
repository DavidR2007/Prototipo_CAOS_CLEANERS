using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Overlay persistente que alterna aleatoriamente entre "Slime Splash" y "Limpieza con espuma"
/// (con enjambre de burbujas y destellos animados) al cambiar de panel o de escena.
/// </summary>
public class ScreenTransitionOverlay : MonoBehaviour
{
    private enum TipoTransicion
    {
        SlimeSplash,
        LimpiezaEspuma
    }

    private struct ParticulaBurbuja
    {
        public RectTransform rt;
        public RawImage img;
        public float xBase;
        public float yOffset;
        public float tamano;
        public float amplitudWobble;
        public float freqWobble;
        public float fase;
        public float retardo;
        public Color tint;
    }

    private struct ParticulaDestello
    {
        public RectTransform rt;
        public RawImage img;
        public Vector2 pos;
        public float tamano;
        public float inicioNorm;
        public float velocidadGiro;
    }

    private static ScreenTransitionOverlay instancia;

    private const int CantidadBurbujas = 72;
    private const int CantidadDestellos = 22;

    private Canvas canvasOverlay;
    private RectTransform splashRt;
    private RawImage splashImg;
    private Material matSlime;
    private Material matEspuma;
    private Material matActivo;

    private RectTransform contenedorParticulas;
    private ParticulaBurbuja[] burbujas;
    private ParticulaDestello[] destellos;
    private Texture2D texBurbuja;
    private Texture2D texDestello;

    private TipoTransicion tipoActivo;
    private bool enTransicion;

    private static readonly int PropProgress = Shader.PropertyToID("_Progress");
    private static readonly int PropAspect = Shader.PropertyToID("_Aspect");
    private static readonly int PropSeed = Shader.PropertyToID("_Seed");

    public static ScreenTransitionOverlay Instancia
    {
        get
        {
            if (instancia == null)
            {
                GameObject go = new GameObject("ScreenTransition_Overlay");
                instancia = go.AddComponent<ScreenTransitionOverlay>();
                DontDestroyOnLoad(go);
            }
            return instancia;
        }
    }

    public static bool EstaEnTransicion => instancia != null && instancia.enTransicion;

    private void Awake()
    {
        if (instancia != null && instancia != this)
        {
            Destroy(gameObject);
            return;
        }

        instancia = this;
        DontDestroyOnLoad(gameObject);
        ConstruirOverlay();
    }

    private void OnDestroy()
    {
        if (matSlime != null) Destroy(matSlime);
        if (matEspuma != null) Destroy(matEspuma);
        if (texBurbuja != null) Destroy(texBurbuja);
        if (texDestello != null) Destroy(texDestello);
    }

    public static void CambiarPanel(Action accionCambio, float duracionFase = 0.28f)
    {
        Instancia.IniciarTransicionPanel(accionCambio, duracionFase);
    }

    public static void CargarEscena(string sceneName, int fallbackBuildIndex = -1, float duracionFase = 0.38f)
    {
        Instancia.IniciarTransicionEscena(sceneName, fallbackBuildIndex, duracionFase);
    }

    private void IniciarTransicionPanel(Action accionCambio, float duracionFase)
    {
        if (enTransicion)
        {
            accionCambio?.Invoke();
            return;
        }
        StartCoroutine(RutinaPanel(accionCambio, duracionFase));
    }

    private void IniciarTransicionEscena(string sceneName, int fallbackBuildIndex, float duracionFase)
    {
        if (enTransicion) return;
        StartCoroutine(RutinaEscena(sceneName, fallbackBuildIndex, duracionFase));
    }

    private IEnumerator RutinaPanel(Action accionCambio, float duracionFase)
    {
        enTransicion = true;
        TipoTransicion tipo = PrepararTransicionAleatoria();
        float dur = tipo == TipoTransicion.LimpiezaEspuma ? Mathf.Max(duracionFase, 0.38f) : duracionFase;

        yield return Animar(desde: 0f, hasta: 1f, dur, cubrir: true);
        accionCambio?.Invoke();
        yield return new WaitForSecondsRealtime(0.05f);
        yield return Animar(desde: 1f, hasta: 0f, dur, cubrir: false);

        FinalizarTransicion();
    }

    private IEnumerator RutinaEscena(string sceneName, int fallbackBuildIndex, float duracionFase)
    {
        enTransicion = true;
        TipoTransicion tipo = PrepararTransicionAleatoria();
        float dur = tipo == TipoTransicion.LimpiezaEspuma ? Mathf.Max(duracionFase, 0.44f) : duracionFase;

        yield return Animar(desde: 0f, hasta: 1f, dur, cubrir: true);

        AsyncOperation carga = null;
        if (!string.IsNullOrEmpty(sceneName) && Application.CanStreamedLevelBeLoaded(sceneName))
        {
            carga = SceneManager.LoadSceneAsync(sceneName);
        }
        else if (fallbackBuildIndex >= 0 && SceneManager.sceneCountInBuildSettings > fallbackBuildIndex)
        {
            carga = SceneManager.LoadSceneAsync(fallbackBuildIndex);
        }

        if (carga != null)
        {
            while (!carga.isDone)
            {
                yield return null;
            }
        }
        else
        {
            Debug.LogError($"[ScreenTransitionOverlay] No se pudo cargar la escena '{sceneName}'.");
        }

        yield return new WaitForSecondsRealtime(0.06f);
        yield return Animar(desde: 1f, hasta: 0f, dur, cubrir: false);

        FinalizarTransicion();
    }

    private TipoTransicion PrepararTransicionAleatoria()
    {
        splashImg.raycastTarget = true;
        splashRt.gameObject.SetActive(true);

        tipoActivo = (matEspuma != null && UnityEngine.Random.value < 0.5f)
            ? TipoTransicion.LimpiezaEspuma
            : TipoTransicion.SlimeSplash;

        matActivo = tipoActivo == TipoTransicion.LimpiezaEspuma ? matEspuma : matSlime;
        splashImg.material = matActivo;

        if (matActivo != null)
        {
            float aspect = Screen.width / (float)Mathf.Max(1, Screen.height);
            matActivo.SetFloat(PropAspect, aspect);
            matActivo.SetFloat(PropSeed, UnityEngine.Random.Range(0f, 6.283f));
            matActivo.SetFloat(PropProgress, 0f);
        }

        bool usarParticulas = tipoActivo == TipoTransicion.LimpiezaEspuma;
        contenedorParticulas.gameObject.SetActive(usarParticulas);
        if (usarParticulas)
        {
            AleatorizarParticulasEspuma();
        }

        return tipoActivo;
    }

    private void FinalizarTransicion()
    {
        splashImg.raycastTarget = false;
        splashRt.gameObject.SetActive(false);
        contenedorParticulas.gameObject.SetActive(false);
        enTransicion = false;
    }

    private IEnumerator Animar(float desde, float hasta, float duracion, bool cubrir)
    {
        float t = 0f;
        float dur = Mathf.Max(0.05f, duracion);

        while (t < dur)
        {
            t += Time.unscaledDeltaTime;
            float u = Mathf.Clamp01(t / dur);

            float curva = cubrir
                ? 1f - Mathf.Pow(1f - u, 2.2f)
                : Mathf.SmoothStep(0f, 1f, u);

            float progreso = Mathf.Lerp(desde, hasta, curva);
            AplicarProgreso(progreso, u, cubrir);
            yield return null;
        }

        AplicarProgreso(hasta, 1f, cubrir);
    }

    private void AplicarProgreso(float progreso, float tiempoNorm, bool cubrir)
    {
        if (matActivo != null)
        {
            matActivo.SetFloat(PropProgress, progreso);
        }
        else if (splashImg != null)
        {
            splashImg.color = new Color(0.22f, 0.08f, 0.04f, progreso);
        }

        if (tipoActivo == TipoTransicion.LimpiezaEspuma)
        {
            ActualizarParticulasEspuma(progreso, tiempoNorm, cubrir);
        }
    }

    private void AleatorizarParticulasEspuma()
    {
        Rect rect = contenedorParticulas.rect;
        float ancho = rect.width > 100f ? rect.width : 1920f;
        float alto = rect.height > 100f ? rect.height : 1080f;

        Color[] tonos =
        {
            new Color(1.00f, 1.00f, 1.00f, 0.92f),
            new Color(0.84f, 0.96f, 1.00f, 0.88f),
            new Color(0.68f, 0.90f, 1.00f, 0.82f)
        };

        for (int i = 0; i < burbujas.Length; i++)
        {
            ref ParticulaBurbuja b = ref burbujas[i];
            b.xBase = UnityEngine.Random.Range(-ancho * 0.52f, ancho * 0.52f);
            b.yOffset = UnityEngine.Random.Range(-alto * 0.16f, alto * 0.14f);
            b.tamano = UnityEngine.Random.Range(32f, 145f);
            b.amplitudWobble = UnityEngine.Random.Range(14f, 46f);
            b.freqWobble = UnityEngine.Random.Range(5f, 11f);
            b.fase = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
            b.retardo = UnityEngine.Random.Range(-0.08f, 0.08f);
            b.tint = tonos[i % tonos.Length];
            b.rt.sizeDelta = Vector2.one * b.tamano;
        }

        for (int i = 0; i < destellos.Length; i++)
        {
            ref ParticulaDestello d = ref destellos[i];
            d.pos = new Vector2(
                UnityEngine.Random.Range(-ancho * 0.46f, ancho * 0.46f),
                UnityEngine.Random.Range(-alto * 0.44f, alto * 0.44f)
            );
            d.tamano = UnityEngine.Random.Range(24f, 52f);
            d.inicioNorm = UnityEngine.Random.Range(0.05f, 0.55f);
            d.velocidadGiro = UnityEngine.Random.Range(-180f, 180f);
            d.rt.sizeDelta = Vector2.one * d.tamano;
            d.rt.anchoredPosition = d.pos;
        }
    }

    private void ActualizarParticulasEspuma(float progreso, float tiempoNorm, bool cubrir)
    {
        Rect rect = contenedorParticulas.rect;
        float alto = rect.height > 100f ? rect.height : 1080f;
        float nivelCrestaY = (progreso * 1.24f - 0.62f) * alto;

        for (int i = 0; i < burbujas.Length; i++)
        {
            ref ParticulaBurbuja b = ref burbujas[i];
            float wobbleX = Mathf.Sin(Time.unscaledTime * b.freqWobble + b.fase) * b.amplitudWobble;
            float y = nivelCrestaY + b.yOffset + (cubrir ? 0f : -tiempoNorm * 40f);

            b.rt.anchoredPosition = new Vector2(b.xBase + wobbleX, y);

            // Escala con efecto pop al entrar/salir
            float factorPop = Mathf.Clamp01((progreso + b.retardo) * 3.5f);
            float pulso = 1f + Mathf.Sin(Time.unscaledTime * 8f + b.fase) * 0.08f;
            b.rt.localScale = Vector3.one * (factorPop * pulso);

            Color c = b.tint;
            c.a *= Mathf.Clamp01(progreso * 2.2f);
            b.img.color = c;
        }

        // Destellos de "limpio" al retirarse la espuma
        for (int i = 0; i < destellos.Length; i++)
        {
            ref ParticulaDestello d = ref destellos[i];
            if (cubrir)
            {
                d.img.color = Color.clear;
                continue;
            }

            float localT = Mathf.Clamp01((tiempoNorm - d.inicioNorm) / 0.45f);
            float alpha = Mathf.Sin(localT * Mathf.PI);
            d.rt.localScale = Vector3.one * (0.4f + alpha * 0.9f);
            d.rt.localRotation = Quaternion.Euler(0f, 0f, tiempoNorm * d.velocidadGiro);
            d.img.color = new Color(1f, 0.98f, 0.88f, alpha * 0.92f);
        }
    }

    private void ConstruirOverlay()
    {
        canvasOverlay = gameObject.AddComponent<Canvas>();
        canvasOverlay.renderMode = RenderMode.ScreenSpaceOverlay;
        canvasOverlay.sortingOrder = 9999;

        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        gameObject.AddComponent<GraphicRaycaster>();

        GameObject splashObj = new GameObject("Transicion_OverlayImg", typeof(RectTransform), typeof(RawImage));
        splashObj.transform.SetParent(transform, false);

        splashRt = splashObj.GetComponent<RectTransform>();
        splashRt.anchorMin = Vector2.zero;
        splashRt.anchorMax = Vector2.one;
        splashRt.offsetMin = Vector2.zero;
        splashRt.offsetMax = Vector2.zero;

        splashImg = splashObj.GetComponent<RawImage>();
        splashImg.texture = Texture2D.whiteTexture;
        splashImg.raycastTarget = false;

        Shader shaderSlime = Resources.Load<Shader>("Shaders/SlimeSplashTransition") ?? Shader.Find("UI/SlimeSplashTransition");
        if (shaderSlime != null) matSlime = new Material(shaderSlime);

        Shader shaderEspuma = Resources.Load<Shader>("Shaders/FoamWaveTransition") ?? Shader.Find("UI/FoamWaveTransition");
        if (shaderEspuma != null) matEspuma = new Material(shaderEspuma);

        splashObj.SetActive(false);

        ConstruirPoolParticulas();
    }

    private void ConstruirPoolParticulas()
    {
        GameObject poolObj = new GameObject("Particulas_Espuma", typeof(RectTransform));
        poolObj.transform.SetParent(transform, false);
        contenedorParticulas = poolObj.GetComponent<RectTransform>();
        contenedorParticulas.anchorMin = Vector2.zero;
        contenedorParticulas.anchorMax = Vector2.one;
        contenedorParticulas.offsetMin = Vector2.zero;
        contenedorParticulas.offsetMax = Vector2.zero;

        texBurbuja = CrearTexturaBurbuja(64);
        texDestello = CrearTexturaDestello(32);

        burbujas = new ParticulaBurbuja[CantidadBurbujas];
        for (int i = 0; i < CantidadBurbujas; i++)
        {
            GameObject go = new GameObject($"Burbuja_{i}", typeof(RectTransform), typeof(RawImage));
            go.transform.SetParent(contenedorParticulas, false);
            RawImage img = go.GetComponent<RawImage>();
            img.texture = texBurbuja;
            img.raycastTarget = false;
            burbujas[i] = new ParticulaBurbuja { rt = go.GetComponent<RectTransform>(), img = img };
        }

        destellos = new ParticulaDestello[CantidadDestellos];
        for (int i = 0; i < CantidadDestellos; i++)
        {
            GameObject go = new GameObject($"Destello_{i}", typeof(RectTransform), typeof(RawImage));
            go.transform.SetParent(contenedorParticulas, false);
            RawImage img = go.GetComponent<RawImage>();
            img.texture = texDestello;
            img.raycastTarget = false;
            destellos[i] = new ParticulaDestello { rt = go.GetComponent<RectTransform>(), img = img };
        }

        poolObj.SetActive(false);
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

                if (r > 0.96f)
                {
                    px[y * size + x] = Color.clear;
                    continue;
                }

                // Relleno jabonoso + contorno brillante + reflejo especular
                float borde = Mathf.SmoothStep(0.68f, 0.88f, r) * (1f - Mathf.SmoothStep(0.90f, 0.96f, r));
                float cuerpo = (1f - r * 0.35f) * 0.52f;
                float distReflejo = Vector2.Distance(new Vector2(u, v), new Vector2(-0.34f, 0.36f));
                float reflejo = Mathf.Clamp01(1f - distReflejo / 0.25f) * 0.85f;

                float alpha = Mathf.Clamp01(cuerpo + borde * 0.75f + reflejo);
                px[y * size + x] = new Color(1f, 1f, 1f, alpha);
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
