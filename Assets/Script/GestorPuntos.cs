using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Gestor de Puntuación visual en Canvas para Chaos Cleaners.
/// 
/// Cómo funciona:
/// 1. Asignación directa en el Canvas: Arrastras los textos de tus jugadores (Texto P1, Texto P2, etc.)
///    a las casillas del Inspector.
/// 2. Adaptable a 2, 3 o 4 jugadores: Detecta automáticamente cuántos robots (Player_Movement) hay activos
///    en la partida y oculta (SetActive false) los marcadores de los jugadores que no estén jugando.
/// 3. Respaldo automático: Si no asignas nada en el Inspector, el script crea el objeto
///    "HUD_Puntuaciones" en tu Canvas para que puedas verlo en la jerarquía y colocarlo a tu gusto.
/// </summary>
public class GestorPuntos : MonoBehaviour
{
    public static GestorPuntos Instance { get; private set; }

    [Header("Marcadores en el Canvas")]
    [Tooltip("Texto para la puntuación del Jugador 1")]
    public TextMeshProUGUI textoP1;

    [Tooltip("Texto para la puntuación del Jugador 2")]
    public TextMeshProUGUI textoP2;

    [Tooltip("Texto para la puntuación del Jugador 3")]
    public TextMeshProUGUI textoP3;

    [Tooltip("Texto para la puntuación del Jugador 4")]
    public TextMeshProUGUI textoP4;

    [Header("Fondos de Marcadores (Opcional)")]
    [Tooltip("Si los textos están dentro de paneles/fondos, puedes arrastrarlos aquí o se detectarán automáticamente si son el padre directo")]
    public GameObject[] fondosJugadores = new GameObject[4];

    [Header("Estilo de Texto")]
    [Tooltip("Mezcla el color del jugador hacia blanco para que el texto sea legible sobre su propio fondo")]
    [SerializeField, Range(0f, 1f)] private float aclaradoTexto = 0.75f;

    [Header("Valores en Tiempo Real (Solo Lectura)")]
    [SerializeField] private int puntosP1 = 0;
    [SerializeField] private int puntosP2 = 0;
    [SerializeField] private int puntosP3 = 0;
    [SerializeField] private int puntosP4 = 0;

    // Array interno para acceder por índice de jugador (0=P1, 1=P2, 2=P3, 3=P4)
    private readonly int[] puntosJugadores = new int[4];
    private readonly int[] pendienteJugadores = new int[4];
    private readonly float[] proporcionCargaJugadores = new float[4];
    private readonly float[] proporcionVisualJugadores = new float[4];
    private readonly float[] popAddonTimer = new float[4];
    private readonly float[] flashRecicladoTimer = new float[4];
    private readonly float[] punchPuntosTimer = new float[4];
    private TextMeshProUGUI[] textosJugadores;

    private readonly GameObject[] addonsPendiente = new GameObject[4];
    private readonly RectTransform[] addonsRt = new RectTransform[4];
    private readonly Image[] addonsBordeImg = new Image[4];
    private readonly TMP_Text[] addonsTexto = new TMP_Text[4];
    private readonly RectTransform[] addonsBarraFillRt = new RectTransform[4];
    private readonly Image[] addonsBarraFillImg = new Image[4];
    private readonly Vector3[] addonsEscalaBase = new Vector3[4];
    private readonly Vector3[] textosPuntosEscalaBase = new Vector3[4];
    private readonly Image[] rankBadgesImg = new Image[4];
    private readonly TMP_Text[] rankBadgesTxt = new TMP_Text[4];

    private const int LlamasPorBote = 6;
    private readonly GameObject[] gruposFuego = new GameObject[4];
    private readonly RectTransform[,] llamasRt = new RectTransform[4, LlamasPorBote];
    private readonly Image[,] llamasImg = new Image[4, LlamasPorBote];
    private static Sprite spriteLlama;
    private static Texture2D texLlama;

    // Colores oficiales por jugador de Player_Movement
    private static readonly Color[] coloresJugador = new Color[]
    {
        new Color(1.0f, 0.84f, 0.0f),  // P1: 1.0f, 0.84f, 0.0f Amarillo  
        new Color(0.0f, 0.90f, 1.0f),  // P2: 0.0f, 0.90f, 1.0f Cyan
        new Color(1.0f, 0.24f, 0.0f),  // P3: 1.0f, 0.24f, 0.0f Rojo Coral
        new Color(0.0f, 0.90f, 0.46f)  // P4: 0.0f, 0.90f, 0.46f Verde Lima 
    };

    public static event Action<int, int> OnPuntosJugadorCambiados;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        for (int i = 0; i < puntosJugadores.Length; i++)
        {
            puntosJugadores[i] = 0;
            pendienteJugadores[i] = 0;
        }

        textosJugadores = new TextMeshProUGUI[] { textoP1, textoP2, textoP3, textoP4 };
    }

    private void Start()
    {
        // 1. Si no hay textos asignados a mano en el Inspector, vincularlos o crearlos en el Canvas
        EnsureCanvasTextos();

        // 2. Detectar si juegan 2, 3 o 4 jugadores y ocultar los que no estén en la partida
        ConfigurarJugadoresActivos();

        // 3. Crear addons visuales de basura pendiente debajo de cada marcador
        CrearAddonsPendiente();

        // 4. Actualizar textos con valor 0 inicial
        RefrescarTodo();
        ActualizarBadgesRanking();
    }

    private void Update()
    {
        ActualizarAnimacionesHUD();
    }

    /// <summary>
    /// Escanea los robots activos en la escena. Si juegan 2, oculta P3 y P4 para que no aparezcan.
    /// Si juegan 3, oculta P4. Si juegan 4, activa todos.
    /// </summary>
    private void ConfigurarJugadoresActivos()
    {
        Player_Movement[] jugadoresEnEscena = FindObjectsByType<Player_Movement>(FindObjectsInactive.Exclude);

        HashSet<int> indicesPresentes = new HashSet<int>();
        foreach (var jug in jugadoresEnEscena)
        {
            indicesPresentes.Add(jug.PlayerIndex);
        }

        // Si aún no detectó ninguno, asumir como mínimo P1 y P2
        if (indicesPresentes.Count == 0)
        {
            indicesPresentes.Add(0);
            indicesPresentes.Add(1);
        }

        for (int i = 0; i < textosJugadores.Length; i++)
        {
            if (textosJugadores[i] != null)
            {
                bool estaEnPartida = indicesPresentes.Contains(i);
                textosJugadores[i].gameObject.SetActive(estaEnPartida);

                GameObject fondo = ObtenerFondoJugador(i);
                if (fondo != null)
                {
                    fondo.SetActive(estaEnPartida);
                }

                if (estaEnPartida)
                {
                    textosJugadores[i].color = Color.Lerp(coloresJugador[i], Color.white, aclaradoTexto);
                }
            }
        }

        Debug.Log($"[GestorPuntos] HUD adaptado a {indicesPresentes.Count} jugadores activos en la partida.");
    }

    public static void SumarPuntos(int playerIndex, int puntos)
    {
        if (Instance == null)
        {
            GameObject auto = new GameObject("GestorPuntos");
            auto.AddComponent<GestorPuntos>();
        }

        Instance.SumarPuntosInterno(playerIndex, puntos);
    }

    public static void SumarPuntos(int puntos)
    {
        SumarPuntos(0, puntos);
    }

    private void SumarPuntosInterno(int playerIndex, int puntos)
    {
        if (playerIndex >= 0 && playerIndex < puntosJugadores.Length)
        {
            puntosJugadores[playerIndex] += puntos;

            // Actualizar variables visibles en el Inspector de Unity
            puntosP1 = puntosJugadores[0];
            puntosP2 = puntosJugadores[1];
            puntosP3 = puntosJugadores[2];
            puntosP4 = puntosJugadores[3];

            if (puntos > 0)
            {
                punchPuntosTimer[playerIndex] = 0.28f;
                flashRecicladoTimer[playerIndex] = 0.28f;
            }

            ActualizarTextoJugador(playerIndex);
            OnPuntosJugadorCambiados?.Invoke(playerIndex, puntosJugadores[playerIndex]);
        }
    }

    public static void ActualizarPendiente(int playerIndex, int pendiente)
    {
        ActualizarPendiente(playerIndex, pendiente, Mathf.Clamp01(pendiente / 160f));
    }

    public static void ActualizarPendiente(int playerIndex, int pendiente, float proporcionCarga)
    {
        if (Instance == null)
        {
            GameObject auto = new GameObject("GestorPuntos");
            auto.AddComponent<GestorPuntos>();
        }

        Instance.ActualizarPendienteInterno(playerIndex, pendiente, proporcionCarga);
    }

    private void ActualizarPendienteInterno(int playerIndex, int pendiente, float proporcionCarga)
    {
        if (playerIndex >= 0 && playerIndex < pendienteJugadores.Length)
        {
            int nuevoPendiente = Mathf.Max(0, pendiente);
            if (nuevoPendiente > pendienteJugadores[playerIndex])
            {
                popAddonTimer[playerIndex] = 0.22f;
            }

            pendienteJugadores[playerIndex] = nuevoPendiente;
            proporcionCargaJugadores[playerIndex] = Mathf.Clamp01(proporcionCarga);
            ActualizarTextoJugador(playerIndex);
        }
    }

    public static int GetPuntosJugador(int playerIndex)
    {
        if (Instance != null && playerIndex >= 0 && playerIndex < Instance.puntosJugadores.Length)
            return Instance.puntosJugadores[playerIndex];
        return 0;
    }

    private void ActualizarTextoJugador(int i)
    {
        if (i >= 0 && i < textosJugadores.Length && textosJugadores[i] != null)
        {
            int asegurado = puntosJugadores[i];
            int pendiente = pendienteJugadores[i];

            textosJugadores[i].text = $"P{i + 1}: {asegurado}";

            if (addonsTexto[i] != null)
            {
                addonsTexto[i].text = pendiente > 0 ? $"+{pendiente}" : "SAVED!";
            }

            if (addonsPendiente[i] != null)
            {
                bool mostrar = textosJugadores[i].gameObject.activeInHierarchy && (pendiente > 0 || flashRecicladoTimer[i] > 0f);
                addonsPendiente[i].SetActive(mostrar);
            }
        }

        ActualizarBadgesRanking();
    }

    private void ActualizarBadgesRanking()
    {
        for (int i = 0; i < 4; i++)
        {
            if (rankBadgesImg[i] == null || rankBadgesTxt[i] == null) continue;
            if (textosJugadores[i] == null || !textosJugadores[i].gameObject.activeInHierarchy) continue;

            int puesto = 0;
            int misPuntos = puntosJugadores[i];
            for (int j = 0; j < 4; j++)
            {
                if (j == i) continue;
                if (textosJugadores[j] == null || !textosJugadores[j].gameObject.activeInHierarchy) continue;
                if (puntosJugadores[j] > misPuntos) puesto++;
            }

            string[] etiquetas = { "1ST", "2ND", "3RD", "4TH" };
            Color[] coloresPodio =
            {
                new Color(1.00f, 0.80f, 0.14f, 1f), // 1ST Oro
                new Color(0.78f, 0.84f, 0.92f, 1f), // 2ND Plata
                new Color(0.84f, 0.48f, 0.22f, 1f), // 3RD Bronce
                new Color(0.28f, 0.38f, 0.50f, 1f)  // 4TH Pizarra
            };

            int pClamped = Mathf.Clamp(puesto, 0, 3);
            rankBadgesTxt[i].text = etiquetas[pClamped];
            rankBadgesImg[i].color = coloresPodio[pClamped];
            rankBadgesTxt[i].color = pClamped == 3 ? Color.white : new Color(0.06f, 0.09f, 0.14f, 1f);
        }
    }

    private void CrearAddonsPendiente()
    {
        Sprite spriteRedondeado = UIRoundedHelper.ObtenerSpriteRedondeado();
        Sprite spritePildora = UIRoundedHelper.ObtenerSpritePildora();

        for (int i = 0; i < textosJugadores.Length; i++)
        {
            if (textosJugadores[i] == null) continue;

            textosPuntosEscalaBase[i] = textosJugadores[i].rectTransform.localScale;
            if (!textosJugadores[i].gameObject.activeSelf) continue;

            GameObject fondo = ObtenerFondoJugador(i);
            Transform padreAddon = fondo != null ? fondo.transform : textosJugadores[i].transform.parent;
            if (padreAddon == null) continue;

            Vector3 lossy = padreAddon.localScale;
            float invX = Mathf.Abs(lossy.x) > 0.001f ? 1f / lossy.x : 1f;
            float invY = Mathf.Abs(lossy.y) > 0.001f ? 1f / lossy.y : 1f;
            addonsEscalaBase[i] = new Vector3(invX, invY, 1f);

            // Badge pequeño de posición (1ST / 2ND / 3RD / 4TH) en la esquina superior derecha
            Transform padreBadge = fondo != null ? fondo.transform : textosJugadores[i].transform;
            GameObject badgeObj = new GameObject($"Badge_Rank_P{i + 1}", typeof(RectTransform), typeof(Image));
            badgeObj.transform.SetParent(padreBadge, false);
            RectTransform badgeRt = badgeObj.GetComponent<RectTransform>();
            badgeRt.anchorMin = new Vector2(1f, 1f);
            badgeRt.anchorMax = new Vector2(1f, 1f);
            badgeRt.pivot = new Vector2(0.5f, 0.5f);
            badgeRt.anchoredPosition = new Vector2(-10f, -6f);
            badgeRt.sizeDelta = new Vector2(54f, 26f);
            badgeRt.localScale = addonsEscalaBase[i];

            Image badgeImg = badgeObj.GetComponent<Image>();
            badgeImg.sprite = spritePildora;
            badgeImg.type = Image.Type.Sliced;
            badgeImg.color = new Color(1.00f, 0.80f, 0.14f, 1f);
            badgeImg.raycastTarget = false;

            Outline badgeOutline = badgeObj.AddComponent<Outline>();
            badgeOutline.effectColor = new Color(0.03f, 0.06f, 0.12f, 0.96f);
            badgeOutline.effectDistance = new Vector2(2f, -2f);

            GameObject badgeTxtObj = new GameObject("RankText", typeof(RectTransform), typeof(TextMeshProUGUI));
            badgeTxtObj.transform.SetParent(badgeObj.transform, false);
            RectTransform btrt = badgeTxtObj.GetComponent<RectTransform>();
            btrt.anchorMin = Vector2.zero;
            btrt.anchorMax = Vector2.one;
            btrt.offsetMin = Vector2.zero;
            btrt.offsetMax = Vector2.zero;

            TextMeshProUGUI badgeTmp = badgeTxtObj.GetComponent<TextMeshProUGUI>();
            UIFontTheme.AplicarFuenteTexto(badgeTmp);
            badgeTmp.fontSize = 15;
            badgeTmp.fontStyle = FontStyles.Bold;
            badgeTmp.alignment = TextAlignmentOptions.Center;
            badgeTmp.text = "1ST";
            badgeTmp.raycastTarget = false;

            rankBadgesImg[i] = badgeImg;
            rankBadgesTxt[i] = badgeTmp;

            GameObject addon = new GameObject($"Addon_Pendiente_P{i + 1}", typeof(RectTransform), typeof(Image));
            addon.transform.SetParent(padreAddon, false);

            RectTransform rt = addon.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0f);
            rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -4f);
            rt.sizeDelta = new Vector2(204f, 52f);
            rt.localScale = addonsEscalaBase[i];

            Image bordeImg = addon.GetComponent<Image>();
            bordeImg.sprite = spriteRedondeado;
            bordeImg.type = Image.Type.Sliced;
            bordeImg.color = new Color(0.22f, 0.88f, 0.42f, 1f);

            // Contorno y sombra gruesa estilo cómic / cartoon
            Outline outlineComic = addon.AddComponent<Outline>();
            outlineComic.effectColor = new Color(0.03f, 0.06f, 0.12f, 0.96f);
            outlineComic.effectDistance = new Vector2(3f, -3f);

            Shadow sombraComic = addon.AddComponent<Shadow>();
            sombraComic.effectColor = new Color(0f, 0f, 0f, 0.55f);
            sombraComic.effectDistance = new Vector2(0f, -5f);

            GameObject interior = new GameObject("Interior", typeof(RectTransform), typeof(Image));
            interior.transform.SetParent(addon.transform, false);
            RectTransform intRt = interior.GetComponent<RectTransform>();
            intRt.anchorMin = Vector2.zero;
            intRt.anchorMax = Vector2.one;
            intRt.offsetMin = new Vector2(4f, 4f);
            intRt.offsetMax = new Vector2(-4f, -4f);
            Image intImg = interior.GetComponent<Image>();
            intImg.sprite = spriteRedondeado;
            intImg.type = Image.Type.Sliced;
            intImg.color = new Color(0.07f, 0.13f, 0.22f, 0.96f);

            GameObject txtObj = new GameObject("Texto_Pendiente", typeof(RectTransform), typeof(TextMeshProUGUI));
            txtObj.transform.SetParent(interior.transform, false);
            RectTransform txtRt = txtObj.GetComponent<RectTransform>();
            txtRt.anchorMin = new Vector2(0f, 0.42f);
            txtRt.anchorMax = new Vector2(1f, 1f);
            txtRt.offsetMin = new Vector2(8f, 0f);
            txtRt.offsetMax = new Vector2(-8f, -1f);
            TextMeshProUGUI tmp = txtObj.GetComponent<TextMeshProUGUI>();
            UIFontTheme.AplicarFuenteTitulo(tmp);
            tmp.fontSize = 23;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.outlineWidth = 0.22f;
            tmp.outlineColor = new Color32(10, 14, 24, 255);
            tmp.color = new Color(0.22f, 0.88f, 0.42f, 1f);
            tmp.text = "+0";

            GameObject barBg = new GameObject("BarraCarga_Fondo", typeof(RectTransform), typeof(Image), typeof(RectMask2D));
            barBg.transform.SetParent(interior.transform, false);
            RectTransform bgRt = barBg.GetComponent<RectTransform>();
            bgRt.anchorMin = new Vector2(0.07f, 0.12f);
            bgRt.anchorMax = new Vector2(0.93f, 0.38f);
            bgRt.offsetMin = Vector2.zero;
            bgRt.offsetMax = Vector2.zero;
            Image bgImg = barBg.GetComponent<Image>();
            bgImg.sprite = spritePildora;
            bgImg.type = Image.Type.Sliced;
            bgImg.color = new Color(0.04f, 0.08f, 0.14f, 0.98f);

            GameObject barFill = new GameObject("BarraCarga_Fill", typeof(RectTransform), typeof(Image));
            barFill.transform.SetParent(barBg.transform, false);
            RectTransform fillRt = barFill.GetComponent<RectTransform>();
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = Vector2.one;
            fillRt.offsetMin = Vector2.zero;
            fillRt.offsetMax = Vector2.zero;
            Image fillImg = barFill.GetComponent<Image>();
            fillImg.sprite = spritePildora;
            fillImg.type = Image.Type.Filled;
            fillImg.fillMethod = Image.FillMethod.Horizontal;
            fillImg.fillOrigin = (int)Image.OriginHorizontal.Left;
            fillImg.fillAmount = 0f;
            fillImg.color = new Color(0.22f, 0.88f, 0.42f, 1f);

            // Brillo blanco superior estilo cartoon sobre la barra
            GameObject gloss = new GameObject("Brillo_Cartoon", typeof(RectTransform), typeof(Image));
            gloss.transform.SetParent(barBg.transform, false);
            RectTransform glossRt = gloss.GetComponent<RectTransform>();
            glossRt.anchorMin = new Vector2(0.03f, 0.56f);
            glossRt.anchorMax = new Vector2(0.97f, 0.86f);
            glossRt.offsetMin = Vector2.zero;
            glossRt.offsetMax = Vector2.zero;
            Image glossImg = gloss.GetComponent<Image>();
            glossImg.sprite = spritePildora;
            glossImg.type = Image.Type.Sliced;
            glossImg.color = new Color(1f, 1f, 1f, 0.24f);
            glossImg.raycastTarget = false;

            // Marcas de división (25%, 50%, 75%) para lectura arcade rápida
            float[] marcas = { 0.25f, 0.50f, 0.75f };
            for (int m = 0; m < marcas.Length; m++)
            {
                GameObject tick = new GameObject($"Tick_{m}", typeof(RectTransform), typeof(Image));
                tick.transform.SetParent(barBg.transform, false);
                RectTransform trt = tick.GetComponent<RectTransform>();
                trt.anchorMin = new Vector2(marcas[m], 0f);
                trt.anchorMax = new Vector2(marcas[m], 1f);
                trt.sizeDelta = new Vector2(2f, 0f);
                Image tImg = tick.GetComponent<Image>();
                tImg.color = new Color(0.03f, 0.06f, 0.12f, 0.45f);
                tImg.raycastTarget = false;
            }

            addonsPendiente[i] = addon;
            addonsRt[i] = rt;
            addonsBordeImg[i] = bordeImg;
            addonsTexto[i] = tmp;
            addonsBarraFillRt[i] = fillRt;
            addonsBarraFillImg[i] = fillImg;

            CrearFuegoBoteGrande(i, addon.transform);

            addon.SetActive(false);
        }
    }

    private void ActualizarAnimacionesHUD()
    {
        float dt = Time.unscaledDeltaTime;

        for (int i = 0; i < textosJugadores.Length; i++)
        {
            if (textosJugadores[i] == null) continue;

            if (punchPuntosTimer[i] > 0f)
            {
                punchPuntosTimer[i] = Mathf.Max(0f, punchPuntosTimer[i] - dt);
                float u = punchPuntosTimer[i] / 0.28f;
                float escala = 1f + Mathf.Sin(u * Mathf.PI) * 0.18f;
                textosJugadores[i].rectTransform.localScale = textosPuntosEscalaBase[i] * escala;
            }
            else
            {
                textosJugadores[i].rectTransform.localScale = textosPuntosEscalaBase[i];
            }

            if (addonsPendiente[i] == null) continue;

            if (flashRecicladoTimer[i] > 0f)
            {
                flashRecicladoTimer[i] = Mathf.Max(0f, flashRecicladoTimer[i] - dt);
                if (flashRecicladoTimer[i] <= 0f && pendienteJugadores[i] <= 0)
                {
                    addonsPendiente[i].SetActive(false);
                    continue;
                }
            }

            if (!addonsPendiente[i].activeSelf) continue;

            proporcionVisualJugadores[i] = Mathf.Lerp(proporcionVisualJugadores[i], proporcionCargaJugadores[i], dt * 10f);
            float cargaNorm = Mathf.Clamp01(proporcionVisualJugadores[i]);
            if (addonsBarraFillImg[i] != null)
            {
                addonsBarraFillImg[i].fillAmount = cargaNorm;
            }

            // Verde (ligero/rápido) -> Naranja (medio) -> Rojo (pesado/lento)
            Color verdeLigero = new Color(0.22f, 0.88f, 0.42f, 1f);
            Color naranjaMedio = new Color(1.00f, 0.62f, 0.14f, 1f);
            Color rojoPesado = new Color(0.96f, 0.22f, 0.22f, 1f);
            Color colorCarga = cargaNorm < 0.5f
                ? Color.Lerp(verdeLigero, naranjaMedio, cargaNorm * 2f)
                : Color.Lerp(naranjaMedio, rojoPesado, (cargaNorm - 0.5f) * 2f);

            bool enFlash = flashRecicladoTimer[i] > 0f && pendienteJugadores[i] <= 0;
            if (enFlash)
            {
                colorCarga = new Color(0.32f, 0.96f, 0.78f, 1f);
                if (addonsBarraFillImg[i] != null) addonsBarraFillImg[i].fillAmount = 1f;
                if (addonsTexto[i] != null) addonsTexto[i].color = colorCarga;
            }
            else if (addonsTexto[i] != null)
            {
                addonsTexto[i].color = colorCarga;
            }

            if (addonsBarraFillImg[i] != null) addonsBarraFillImg[i].color = colorCarga;
            if (addonsBordeImg[i] != null) addonsBordeImg[i].color = colorCarga;

            float multEscala = 1f;
            if (popAddonTimer[i] > 0f)
            {
                popAddonTimer[i] = Mathf.Max(0f, popAddonTimer[i] - dt);
                multEscala += Mathf.Sin((popAddonTimer[i] / 0.22f) * Mathf.PI) * 0.16f;
            }
            else if (pendienteJugadores[i] > 0)
            {
                multEscala += Mathf.Sin(Time.unscaledTime * 5.2f + i) * 0.03f;
            }

            addonsRt[i].localScale = addonsEscalaBase[i] * multEscala;

            ActualizarFuegoBote(i, cargaNorm, enFlash);
        }
    }

    private void CrearFuegoBoteGrande(int playerIdx, Transform addonTransform)
    {
        if (spriteLlama == null) spriteLlama = CrearSpriteLlama(48);

        GameObject grupo = new GameObject("Fuego_BoteGrande", typeof(RectTransform));
        grupo.transform.SetParent(addonTransform, false);
        grupo.transform.SetAsFirstSibling(); // Detrás del interior para rodear el borde
        RectTransform grt = grupo.GetComponent<RectTransform>();
        grt.anchorMin = Vector2.zero;
        grt.anchorMax = Vector2.one;
        grt.offsetMin = Vector2.zero;
        grt.offsetMax = Vector2.zero;

        for (int f = 0; f < LlamasPorBote; f++)
        {
            GameObject fObj = new GameObject($"Llama_{f}", typeof(RectTransform), typeof(Image));
            fObj.transform.SetParent(grupo.transform, false);
            RectTransform frt = fObj.GetComponent<RectTransform>();
            float normX = (f + 0.5f) / LlamasPorBote;
            frt.anchorMin = new Vector2(normX, 0.85f);
            frt.anchorMax = new Vector2(normX, 0.85f);
            frt.pivot = new Vector2(0.5f, 0.2f);
            frt.sizeDelta = new Vector2(28f, 34f);

            Image fImg = fObj.GetComponent<Image>();
            fImg.sprite = spriteLlama;
            fImg.raycastTarget = false;

            llamasRt[playerIdx, f] = frt;
            llamasImg[playerIdx, f] = fImg;
        }

        gruposFuego[playerIdx] = grupo;
        grupo.SetActive(false);
    }

    private void ActualizarFuegoBote(int playerIdx, float cargaNorm, bool enFlash)
    {
        GameObject grupo = gruposFuego[playerIdx];
        if (grupo == null) return;

        bool boteGrande = !enFlash && (cargaNorm >= 0.55f || pendienteJugadores[playerIdx] >= 90);
        if (grupo.activeSelf != boteGrande)
        {
            grupo.SetActive(boteGrande);
        }
        if (!boteGrande) return;

        float intensidad = Mathf.InverseLerp(0.55f, 1.0f, cargaNorm);
        float tiempo = Time.unscaledTime;

        for (int f = 0; f < LlamasPorBote; f++)
        {
            RectTransform frt = llamasRt[playerIdx, f];
            Image fImg = llamasImg[playerIdx, f];
            if (frt == null || fImg == null) continue;

            float ciclo = (tiempo * (1.8f + (f % 3) * 0.35f) + f * 0.37f + playerIdx * 0.2f) % 1f;
            float dx = Mathf.Sin((tiempo * 5f) + f * 1.9f) * 4f;
            float dy = ciclo * (10f + intensidad * 10f);
            frt.anchoredPosition = new Vector2(dx, dy);

            float escala = Mathf.Lerp(0.85f, 0.45f, ciclo) * Mathf.Lerp(0.78f, 1.18f, intensidad);
            frt.localScale = new Vector3(escala, escala * 1.15f, 1f);

            Color cInicio = new Color(1.0f, 0.90f, 0.25f, 0.85f);
            Color cFin = new Color(1.0f, 0.28f, 0.08f, 0.0f);
            fImg.color = Color.Lerp(cInicio, cFin, ciclo);
        }
    }

    private static Sprite CrearSpriteLlama(int size)
    {
        if (texLlama == null)
        {
            texLlama = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            Color[] px = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                float v = (y + 0.5f) / size; // 0 abajo, 1 arriba
                for (int x = 0; x < size; x++)
                {
                    float u = ((x + 0.5f) / size) * 2f - 1f; // -1..1
                    float ancho = Mathf.Lerp(0.85f, 0.05f, Mathf.Pow(v, 0.85f));
                    float distX = Mathf.Abs(u) / Mathf.Max(0.05f, ancho);
                    float distY = Mathf.Abs(v - 0.32f) / 0.68f;
                    float forma = Mathf.Clamp01(1f - Mathf.Sqrt(distX * distX * 0.75f + distY * distY * 0.55f));
                    px[y * size + x] = new Color(1f, 1f, 1f, Mathf.Pow(forma, 1.6f));
                }
            }
            texLlama.SetPixels(px);
            texLlama.Apply();
        }
        return Sprite.Create(texLlama, new Rect(0, 0, size, size), new Vector2(0.5f, 0.2f), 100f);
    }

    private void RefrescarTodo()
    {
        for (int i = 0; i < textosJugadores.Length; i++)
        {
            ActualizarTextoJugador(i);
        }
    }

    /// <summary>
    /// Respaldo amigable: si no arrastraste textos en el Inspector, busca o crea
    /// el objeto 'HUD_Puntuaciones' en tu Canvas para que puedas verlo en la jerarquía.
    /// </summary>
    private void EnsureCanvasTextos()
    {
        // Si el usuario ya arrastró sus textos en el Inspector, respetamos su Canvas al 100%
        if (textoP1 != null || textoP2 != null)
        {
            textosJugadores[0] = textoP1;
            textosJugadores[1] = textoP2;
            textosJugadores[2] = textoP3;
            textosJugadores[3] = textoP4;
            return;
        }

        Canvas canvas = FindAnyObjectByType<Canvas>();
        if (canvas == null) return;

        Transform hudExistente = canvas.transform.Find("HUD_Puntuaciones");
        GameObject panelHud;

        if (hudExistente == null)
        {
            panelHud = new GameObject("HUD_Puntuaciones", typeof(RectTransform));
            panelHud.transform.SetParent(canvas.transform, false);
            panelHud.transform.SetAsFirstSibling(); // Detrás de menús de pausa y paneles de victoria

            RectTransform rt = panelHud.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -20f);
            rt.sizeDelta = new Vector2(0f, 60f);
        }
        else
        {
            panelHud = hudExistente.gameObject;
        }

        for (int i = 0; i < 4; i++)
        {
            Transform hijoExistente = panelHud.transform.Find($"Texto_P{i + 1}");
            TextMeshProUGUI tmp;

            if (hijoExistente == null)
            {
                GameObject obj = new GameObject($"Texto_P{i + 1}", typeof(RectTransform), typeof(TextMeshProUGUI));
                obj.transform.SetParent(panelHud.transform, false);

                RectTransform r = obj.GetComponent<RectTransform>();
                r.anchorMin = new Vector2(0.12f + i * 0.20f, 0f);
                r.anchorMax = new Vector2(0.28f + i * 0.20f, 1f);
                r.anchoredPosition = Vector2.zero;
                r.sizeDelta = Vector2.zero;

                tmp = obj.GetComponent<TextMeshProUGUI>();
                UIFontTheme.AplicarFuenteTexto(tmp);
                tmp.fontSize = 28;
                tmp.fontStyle = FontStyles.Bold;
                tmp.alignment = TextAlignmentOptions.Center;
            }
            else
            {
                tmp = hijoExistente.GetComponent<TextMeshProUGUI>();
            }

            textosJugadores[i] = tmp;
        }

        textoP1 = textosJugadores[0];
        textoP2 = textosJugadores[1];
        textoP3 = textosJugadores[2];
        textoP4 = textosJugadores[3];
    }

    private GameObject ObtenerFondoJugador(int i)
    {
        if (fondosJugadores != null && i < fondosJugadores.Length && fondosJugadores[i] != null)
        {
            return fondosJugadores[i];
        }

        if (textosJugadores[i] == null) return null;
        Transform padre = textosJugadores[i].transform.parent;
        if (padre == null || padre.GetComponent<Canvas>() != null || padre.name == "HUD_Puntuaciones")
        {
            return null;
        }

        if (padre.GetComponent<Image>() != null || padre.GetComponent<RawImage>() != null)
        {
            return padre.gameObject;
        }

        return null;
    }
}
