using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Cuenta atrás estilo Mario Kart (3, 2, 1, GO!) al iniciar la escena MAIN, con audio y bloqueo temporal de movimiento.
/// </summary>
public class GameStartCountdown : MonoBehaviour
{
    [Header("Escenas y Tiempos")]
    [SerializeField] private string[] escenasObjetivo = { "map_1", "map_2", "map_3", "MAIN" };
    [SerializeField] private float duracionPorNumero = 0.85f;
    [SerializeField] private float duracionGo = 0.75f;

    private static bool hookRegistrado;

    private AudioClip clipBeep;
    private AudioClip clipGo;
    private AudioSource fuenteFallback;
    private TMP_Text textoCuenta;
    private RectTransform textoRt;
    private Image fondoOscuro;

    private readonly List<MonoBehaviour> componentesPausados = new List<MonoBehaviour>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void RegistrarInicioEscena()
    {
        if (hookRegistrado) return;
        hookRegistrado = true;
        SceneManager.sceneLoaded += OnSceneLoaded;
        IntentarIniciarEnEscena(SceneManager.GetActiveScene());
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        IntentarIniciarEnEscena(scene);
    }

    private static void IntentarIniciarEnEscena(Scene scene)
    {
        if (!EsEscenaDePartidaPorDefecto(scene.name)) return;
        if (FindAnyObjectByType<GameStartCountdown>() != null) return;

        GameObject go = new GameObject("GameStartCountdown_Overlay");
        go.AddComponent<GameStartCountdown>();
    }

    private static bool EsEscenaDePartidaPorDefecto(string sceneName)
    {
        return sceneName.Equals("map_1", System.StringComparison.OrdinalIgnoreCase) ||
               sceneName.Equals("map_2", System.StringComparison.OrdinalIgnoreCase) ||
               sceneName.Equals("map_3", System.StringComparison.OrdinalIgnoreCase) ||
               sceneName.Equals("MAIN", System.StringComparison.OrdinalIgnoreCase);
    }

    private void Awake()
    {
        clipBeep = Resources.Load<AudioClip>("SFX/SFX_CountdownBeep");
        clipGo = Resources.Load<AudioClip>("SFX/SFX_CountdownGo");
        ConstruirUI();
    }

    private void Start()
    {
        string actual = SceneManager.GetActiveScene().name;
        bool valida = false;
        foreach (string esc in escenasObjetivo)
        {
            if (actual.Equals(esc, System.StringComparison.OrdinalIgnoreCase))
            {
                valida = true;
                break;
            }
        }

        if (!valida)
        {
            Destroy(gameObject);
            return;
        }

        StartCoroutine(EjecutarCuentaAtras());
    }

    private IEnumerator EjecutarCuentaAtras()
    {
        BloquearJugadoresYTimer(true);

        // Esperar brevemente si la transición de pantalla aún está cubriendo
        float esperaMax = 0.5f;
        while (ScreenTransitionOverlay.EstaEnTransicion && esperaMax > 0f)
        {
            esperaMax -= Time.unscaledDeltaTime;
            yield return null;
        }

        yield return MostrarPaso("3", new Color(1.0f, 0.30f, 0.24f, 1f), clipBeep, 0.94f, duracionPorNumero);
        yield return MostrarPaso("2", new Color(1.0f, 0.58f, 0.16f, 1f), clipBeep, 1.00f, duracionPorNumero);
        yield return MostrarPaso("1", new Color(1.0f, 0.86f, 0.20f, 1f), clipBeep, 1.08f, duracionPorNumero);

        // ¡GO! Desbloquea a todos los jugadores y el temporizador al instante y desvanece el fondo
        BloquearJugadoresYTimer(false);
        StartCoroutine(DesvanecerFondo(0.28f));
        yield return MostrarPaso("GO!", new Color(0.32f, 0.96f, 0.82f, 1f), clipGo, 1.0f, duracionGo, esGo: true);

        Destroy(gameObject);
    }

    private IEnumerator DesvanecerFondo(float duracion)
    {
        if (fondoOscuro == null) yield break;
        Color c = fondoOscuro.color;
        float t = 0f;
        while (t < duracion)
        {
            t += Time.unscaledDeltaTime;
            c.a = Mathf.Lerp(1f, 0f, Mathf.Clamp01(t / duracion));
            fondoOscuro.color = c;
            yield return null;
        }
        fondoOscuro.gameObject.SetActive(false);
    }

    private IEnumerator MostrarPaso(string texto, Color color, AudioClip clip, float pitch, float duracion, bool esGo = false)
    {
        textoCuenta.text = texto;
        textoCuenta.color = color;
        ReproducirAudio(clip, pitch);

        float t = 0f;
        while (t < duracion)
        {
            t += Time.unscaledDeltaTime;
            float p = Mathf.Clamp01(t / duracion);

            float escala = p < 0.25f
                ? Mathf.Lerp(1.95f, 0.95f, p / 0.25f)
                : (p < 0.40f ? Mathf.Lerp(0.95f, 1.05f, (p - 0.25f) / 0.15f) : 1.05f);

            if (esGo && p > 0.55f)
            {
                float fade = 1f - Mathf.Clamp01((p - 0.55f) / 0.45f);
                Color c = color;
                c.a = fade;
                textoCuenta.color = c;
                escala += (1f - fade) * 0.35f;
            }

            textoRt.localScale = Vector3.one * escala;
            yield return null;
        }
    }

    private void ReproducirAudio(AudioClip clip, float pitch)
    {
        if (clip == null) return;

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySFX(clip, 0.9f, pitch);
            return;
        }

        if (fuenteFallback == null)
        {
            fuenteFallback = gameObject.AddComponent<AudioSource>();
            fuenteFallback.playOnAwake = false;
        }

        fuenteFallback.pitch = pitch;
        fuenteFallback.PlayOneShot(clip, 0.9f);
    }

    private void BloquearJugadoresYTimer(bool bloquear)
    {
        if (bloquear)
        {
            componentesPausados.Clear();

            foreach (Player_Movement mov in FindObjectsByType<Player_Movement>(FindObjectsInactive.Exclude))
            {
                if (mov.enabled)
                {
                    mov.enabled = false;
                    componentesPausados.Add(mov);
                }
            }

            foreach (Player_Combat comb in FindObjectsByType<Player_Combat>(FindObjectsInactive.Exclude))
            {
                if (comb.enabled)
                {
                    comb.enabled = false;
                    componentesPausados.Add(comb);
                }
            }

            GameTimer timer = FindAnyObjectByType<GameTimer>();
            if (timer != null && timer.enabled)
            {
                timer.enabled = false;
                componentesPausados.Add(timer);
            }
        }
        else
        {
            foreach (MonoBehaviour comp in componentesPausados)
            {
                if (comp != null) comp.enabled = true;
            }
            componentesPausados.Clear();
        }
    }

    private void ConstruirUI()
    {
        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1050;

        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        GameObject bgObj = new GameObject("Fondo_Countdown", typeof(RectTransform), typeof(Image));
        bgObj.transform.SetParent(transform, false);
        RectTransform bgRt = bgObj.GetComponent<RectTransform>();
        bgRt.anchorMin = Vector2.zero;
        bgRt.anchorMax = Vector2.one;
        bgRt.offsetMin = Vector2.zero;
        bgRt.offsetMax = Vector2.zero;
        fondoOscuro = bgObj.GetComponent<Image>();
        fondoOscuro.color = new Color(0.05f, 0.14f, 0.24f, 1f);
        fondoOscuro.raycastTarget = true;

        GameObject txtObj = new GameObject("Texto_Countdown", typeof(RectTransform), typeof(TextMeshProUGUI));
        txtObj.transform.SetParent(transform, false);
        textoRt = txtObj.GetComponent<RectTransform>();
        textoRt.anchorMin = new Vector2(0.5f, 0.5f);
        textoRt.anchorMax = new Vector2(0.5f, 0.5f);
        textoRt.pivot = new Vector2(0.5f, 0.5f);
        textoRt.anchoredPosition = new Vector2(0f, 35f);
        textoRt.sizeDelta = new Vector2(640f, 260f);

        textoCuenta = txtObj.GetComponent<TextMeshProUGUI>();
        UIFontTheme.AplicarFuenteTitulo(textoCuenta);
        textoCuenta.fontSize = 185;
        textoCuenta.fontStyle = FontStyles.Bold;
        textoCuenta.alignment = TextAlignmentOptions.Center;
        textoCuenta.raycastTarget = false;
        textoCuenta.outlineWidth = 0.24f;
        textoCuenta.outlineColor = new Color32(18, 12, 10, 255);
    }
}
