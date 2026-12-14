using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;

public class LobbyManager : MonoBehaviour
{
    [Header("Escenas")]
    [SerializeField] private string escenaMapa1 = "map_1";
    [SerializeField] private string escenaMapa2 = "map_2";
    [SerializeField] private string escenaTutorial = "TUTORIAL";
    [SerializeField] private string escenaMenuPrincipal = "MAIN_MENU";
    [SerializeField] private int minJugadores = 2;

    [Header("UI del Lobby (Opcional: si lo dejas vacío se genera solo)")]
    [SerializeField] private TMP_Text textoContador;
    [SerializeField] private Button botonEmpezar;
    [SerializeField] private Button botonVolver;
    [SerializeField] private Toggle toggleTutorial;

    [Header("Tarjetas de Jugadores P1 - P4")]
    [SerializeField] private Image[] fondosTarjeta = new Image[4];
    [SerializeField] private TMP_Text[] textosEstado = new TMP_Text[4];

    private readonly Image[] bordesTarjeta = new Image[4];
    private readonly Image[] barrasColor = new Image[4];
    private readonly bool[] unidos = new bool[4];
    private Texture2D texFondoDegradado;

    private static readonly string[] teclasUnion = { "SPACE or QR", "R-SHIFT or QR", "R-CTRL or QR", "NUM 0 or QR" };

    private void Start()
    {
        Time.timeScale = 1f;
        GameSessionConfig.Resetear();

        EnsureCanvasUI();
        UIButtonFocusTint.AplicarATodosLosBotonesEscena();

        if (botonEmpezar != null)
        {
            botonEmpezar.onClick.RemoveAllListeners();
            botonEmpezar.onClick.AddListener(EmpezarPartida);
        }

        if (botonVolver != null)
        {
            botonVolver.onClick.RemoveAllListeners();
            botonVolver.onClick.AddListener(VolverAlMenu);
        }

        if (toggleTutorial != null)
        {
            toggleTutorial.onValueChanged.RemoveAllListeners();
            toggleTutorial.SetIsOnWithoutNotify(GameSessionConfig.NeedTutorial);
            toggleTutorial.onValueChanged.AddListener(OnTutorialToggleChanged);
        }

        RefrescarUI();
    }

    private void OnDestroy()
    {
        if (texFondoDegradado != null) Destroy(texFondoDegradado);
    }

    private void Update()
    {
        bool huboCambios = false;

        for (int i = 0; i < 4; i++)
        {
            if (NetworkServer.Instance != null && NetworkServer.Instance.HasRemotePlayer(i))
            {
                if (!unidos[i])
                {
                    unidos[i] = true;
                    huboCambios = true;
                }

                if (NetworkServer.Instance.ConsumeAction(i) && ContarUnidos() >= minJugadores)
                {
                    EmpezarPartida();
                    return;
                }
            }

            if (PulsoUnirse(i))
            {
                unidos[i] = !unidos[i];
                huboCambios = true;
            }
            else if (unidos[i] && PulsoSalir(i))
            {
                unidos[i] = false;
                huboCambios = true;
            }
        }

        if (Keyboard.current != null && Keyboard.current.enterKey.wasPressedThisFrame && ContarUnidos() >= minJugadores)
        {
            EmpezarPartida();
            return;
        }

        if (huboCambios)
        {
            RefrescarUI();
        }
    }

    public void AlternarJugadorDesdeUI(int playerIndex)
    {
        if (playerIndex < 0 || playerIndex >= 4) return;
        unidos[playerIndex] = !unidos[playerIndex];
        RefrescarUI();
    }

    public void OnTutorialToggleChanged(bool activo)
    {
        GameSessionConfig.NeedTutorial = activo;
    }

    public void EmpezarPartida()
    {
        if (ContarUnidos() < minJugadores) return;

        for (int i = 0; i < 4; i++)
        {
            GameSessionConfig.SetJugadorActivo(i, unidos[i]);
        }
        GameSessionConfig.ConfiguradoDesdeLobby = true;

        NetworkServer.Instance?.BroadcastStart();

        if (GameSessionConfig.NeedTutorial && Application.CanStreamedLevelBeLoaded(escenaTutorial))
        {
            ScreenTransitionOverlay.CargarEscena(escenaTutorial);
            return;
        }

        if (GameSessionConfig.NeedTutorial)
        {
            Debug.LogWarning($"[LobbyManager] Scene '{escenaTutorial}' is not in Build Settings. Opening map roulette.");
        }

        MapRouletteOverlay.MostrarYSeleccionar(escenaMapa1, escenaMapa2);
    }

    public void VolverAlMenu()
    {
        GameSessionConfig.Resetear();
        ScreenTransitionOverlay.CargarEscena(escenaMenuPrincipal, fallbackBuildIndex: 0);
    }

    private int ContarUnidos()
    {
        int total = 0;
        for (int i = 0; i < 4; i++)
        {
            if (unidos[i]) total++;
        }
        return total;
    }

    private void RefrescarUI()
    {
        int total = ContarUnidos();

        for (int i = 0; i < 4; i++)
        {
            Color colorPlayer = Player_Movement.DefaultPlayerColors[i];

            if (fondosTarjeta[i] != null)
            {
                fondosTarjeta[i].color = unidos[i]
                    ? new Color(
                        Mathf.Lerp(0.08f, colorPlayer.r, 0.24f),
                        Mathf.Lerp(0.24f, colorPlayer.g, 0.24f),
                        Mathf.Lerp(0.38f, colorPlayer.b, 0.24f),
                        0.96f)
                    : new Color(0.06f, 0.17f, 0.28f, 0.88f);
            }

            if (bordesTarjeta[i] != null)
            {
                bordesTarjeta[i].color = unidos[i]
                    ? colorPlayer
                    : new Color(0.24f, 0.58f, 0.80f, 0.60f);
            }

            if (barrasColor[i] != null)
            {
                barrasColor[i].color = unidos[i]
                    ? colorPlayer
                    : new Color(colorPlayer.r * 0.48f, colorPlayer.g * 0.48f, colorPlayer.b * 0.48f, 0.68f);
            }

            if (textosEstado[i] != null)
            {
                textosEstado[i].color = Color.white;
                string estado = unidos[i]
                    ? "<color=#80FFDB><b>READY TO CLEAN!</b></color>"
                    : $"<color=#BCE8FF>Want in?</color>\nPress <b>{teclasUnion[i]}</b>";
                textosEstado[i].text = $"<size=36><b>P{i + 1}</b></size>\n\n{estado}";
            }
        }

        if (textoContador != null)
        {
            textoContador.text = total >= minJugadores
                ? $"<color=#D8F4FF>Bots ready:</color> <color=#80FFDB><b>{total} / 4</b></color>  <size=24>(Let's clean up!)</size>"
                : $"<color=#D8F4FF>Bots ready:</color> <color=#FFD166><b>{total} / 4</b></color>  <size=24>(Need at least {minJugadores} friends)</size>";
        }

        if (botonEmpezar != null)
        {
            botonEmpezar.interactable = total >= minJugadores;
        }
    }

    private bool PulsoUnirse(int i)
    {
        if (Gamepad.all.Count > i && Gamepad.all[i] != null && Gamepad.all[i].buttonSouth.wasPressedThisFrame)
            return true;

        var kb = Keyboard.current;
        if (kb == null) return false;

        return i switch
        {
            0 => kb.spaceKey.wasPressedThisFrame,
            1 => kb.rightShiftKey.wasPressedThisFrame,
            2 => kb.rightCtrlKey.wasPressedThisFrame,
            3 => kb.numpad0Key.wasPressedThisFrame,
            _ => false
        };
    }

    private bool PulsoSalir(int i)
    {
        if (Gamepad.all.Count > i && Gamepad.all[i] != null && Gamepad.all[i].buttonEast.wasPressedThisFrame)
            return true;

        var kb = Keyboard.current;
        if (kb == null) return false;

        return i switch
        {
            0 => kb.qKey.wasPressedThisFrame,
            1 => kb.deleteKey.wasPressedThisFrame,
            2 => kb.uKey.wasPressedThisFrame,
            3 => kb.rKey.wasPressedThisFrame,
            _ => false
        };
    }

    private void EnsureCanvasUI()
    {
        if (textosEstado[0] != null && botonEmpezar != null) return;

        Canvas canvas = BuscarCanvasDeEstaEscena();
        if (canvas == null)
        {
            GameObject cObj = new GameObject("Canvas_Lobby", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas = cObj.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = cObj.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
        }

        Sprite spriteRedondeado = UIRoundedHelper.ObtenerSpriteRedondeado();
        Sprite spritePildora = UIRoundedHelper.ObtenerSpritePildora();

        // Fondo azul agua limpia
        GameObject bgObj = new GameObject("Fondo_Lobby", typeof(RectTransform), typeof(RawImage));
        bgObj.transform.SetParent(canvas.transform, false);
        bgObj.transform.SetAsFirstSibling();
        RectTransform bgRt = bgObj.GetComponent<RectTransform>();
        bgRt.anchorMin = Vector2.zero;
        bgRt.anchorMax = Vector2.one;
        bgRt.offsetMin = Vector2.zero;
        bgRt.offsetMax = Vector2.zero;

        texFondoDegradado = CrearTexturaFondoAgua();
        RawImage bgImg = bgObj.GetComponent<RawImage>();
        bgImg.texture = texFondoDegradado;
        bgImg.raycastTarget = false;

        // Cabecera cristalina redondeada
        GameObject headerBorde = new GameObject("Banner_Lobby", typeof(RectTransform), typeof(Image));
        headerBorde.transform.SetParent(canvas.transform, false);
        RectTransform hRt = headerBorde.GetComponent<RectTransform>();
        hRt.anchorMin = new Vector2(0.5f, 1f);
        hRt.anchorMax = new Vector2(0.5f, 1f);
        hRt.pivot = new Vector2(0.5f, 1f);
        hRt.anchoredPosition = new Vector2(0f, -26f);
        hRt.sizeDelta = new Vector2(880f, 118f);
        AplicarEstiloRedondeado(headerBorde.GetComponent<Image>(), spriteRedondeado, new Color(0.28f, 0.80f, 0.96f, 0.55f));

        GameObject header = new GameObject("Banner_Interior", typeof(RectTransform), typeof(Image));
        header.transform.SetParent(headerBorde.transform, false);
        RectTransform hiRt = header.GetComponent<RectTransform>();
        hiRt.anchorMin = Vector2.zero;
        hiRt.anchorMax = Vector2.one;
        hiRt.offsetMin = new Vector2(4f, 4f);
        hiRt.offsetMax = new Vector2(-4f, -4f);
        AplicarEstiloRedondeado(header.GetComponent<Image>(), spriteRedondeado, new Color(0.05f, 0.19f, 0.32f, 0.94f));

        GameObject tituloObj = new GameObject("Titulo_Lobby", typeof(RectTransform), typeof(TextMeshProUGUI));
        tituloObj.transform.SetParent(header.transform, false);
        RectTransform trt = tituloObj.GetComponent<RectTransform>();
        trt.anchorMin = new Vector2(0f, 0.46f);
        trt.anchorMax = new Vector2(1f, 1f);
        trt.offsetMin = Vector2.zero;
        trt.offsetMax = Vector2.zero;
        TextMeshProUGUI tituloTmp = tituloObj.GetComponent<TextMeshProUGUI>();
        tituloTmp.text = "GRAB A MOP!";
        tituloTmp.fontSize = 44;
        tituloTmp.fontStyle = FontStyles.Bold;
        tituloTmp.color = new Color(0.56f, 0.93f, 1.0f, 1f);
        tituloTmp.alignment = TextAlignmentOptions.Center;

        if (textoContador == null)
        {
            GameObject tObj = new GameObject("TextoContadorLobby", typeof(RectTransform), typeof(TextMeshProUGUI));
            tObj.transform.SetParent(header.transform, false);
            RectTransform rt = tObj.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(1f, 0.50f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            textoContador = tObj.GetComponent<TextMeshProUGUI>();
            textoContador.fontSize = 27;
            textoContador.fontStyle = FontStyles.Bold;
            textoContador.alignment = TextAlignmentOptions.Center;
        }

        // Tarjetas redondeadas de jugadores P1 - P4
        for (int i = 0; i < 4; i++)
        {
            if (textosEstado[i] != null) continue;

            GameObject borde = new GameObject($"Borde_P{i + 1}", typeof(RectTransform), typeof(Image));
            borde.transform.SetParent(canvas.transform, false);
            RectTransform brt = borde.GetComponent<RectTransform>();
            brt.anchorMin = new Vector2(0.09f + i * 0.21f, 0.30f);
            brt.anchorMax = new Vector2(0.28f + i * 0.21f, 0.74f);
            brt.offsetMin = Vector2.zero;
            brt.offsetMax = Vector2.zero;
            bordesTarjeta[i] = borde.GetComponent<Image>();
            AplicarEstiloRedondeado(bordesTarjeta[i], spriteRedondeado, Color.white);

            GameObject card = new GameObject($"Tarjeta_P{i + 1}", typeof(RectTransform), typeof(Image), typeof(Button));
            card.transform.SetParent(borde.transform, false);
            RectTransform rt = card.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(5f, 5f);
            rt.offsetMax = new Vector2(-5f, -5f);

            fondosTarjeta[i] = card.GetComponent<Image>();
            AplicarEstiloRedondeado(fondosTarjeta[i], spriteRedondeado, Color.white);
            int idx = i;
            card.GetComponent<Button>().onClick.AddListener(() => AlternarJugadorDesdeUI(idx));

            GameObject barra = new GameObject("BarraColor", typeof(RectTransform), typeof(Image));
            barra.transform.SetParent(card.transform, false);
            RectTransform barRt = barra.GetComponent<RectTransform>();
            barRt.anchorMin = new Vector2(0.08f, 0.87f);
            barRt.anchorMax = new Vector2(0.92f, 0.94f);
            barRt.offsetMin = Vector2.zero;
            barRt.offsetMax = Vector2.zero;
            barrasColor[i] = barra.GetComponent<Image>();
            AplicarEstiloRedondeado(barrasColor[i], spritePildora, Color.white);

            GameObject txtObj = new GameObject("Estado", typeof(RectTransform), typeof(TextMeshProUGUI));
            txtObj.transform.SetParent(card.transform, false);
            RectTransform ert = txtObj.GetComponent<RectTransform>();
            ert.anchorMin = new Vector2(0f, 0f);
            ert.anchorMax = new Vector2(1f, 0.84f);
            ert.offsetMin = new Vector2(14f, 14f);
            ert.offsetMax = new Vector2(-14f, -10f);

            textosEstado[i] = txtObj.GetComponent<TextMeshProUGUI>();
            textosEstado[i].fontSize = 24;
            textosEstado[i].fontStyle = FontStyles.Bold;
            textosEstado[i].alignment = TextAlignmentOptions.Center;
        }

        if (toggleTutorial == null)
        {
            toggleTutorial = CrearToggleNewPlayer(canvas.transform, new Vector2(0f, 165f), spritePildora, spriteRedondeado);
        }

        if (botonEmpezar == null)
        {
            botonEmpezar = CrearBotonSimple(canvas.transform, "BotonEmpezar", "LET'S GO!", new Vector2(175f, 65f), new Color(0.11f, 0.68f, 0.62f), spritePildora);
        }

        if (botonVolver == null)
        {
            botonVolver = CrearBotonSimple(canvas.transform, "BotonVolver", "BACK", new Vector2(-175f, 65f), new Color(0.15f, 0.36f, 0.54f), spritePildora);
        }
    }

    private static void AplicarEstiloRedondeado(Image img, Sprite sprite, Color color)
    {
        if (img == null) return;
        img.sprite = sprite;
        img.type = Image.Type.Sliced;
        img.color = color;
    }

    private static Toggle CrearToggleNewPlayer(Transform parent, Vector2 pos, Sprite spritePildora, Sprite spriteCaja)
    {
        GameObject root = new GameObject("Switch_NewPlayer", typeof(RectTransform), typeof(Image), typeof(Toggle));
        root.transform.SetParent(parent, false);
        RectTransform rt = root.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0f);
        rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(420f, 54f);
        AplicarEstiloRedondeado(root.GetComponent<Image>(), spritePildora, new Color(0.06f, 0.22f, 0.36f, 0.92f));

        GameObject box = new GameObject("CajaCheck", typeof(RectTransform), typeof(Image));
        box.transform.SetParent(root.transform, false);
        RectTransform brt = box.GetComponent<RectTransform>();
        brt.anchorMin = new Vector2(0f, 0.5f);
        brt.anchorMax = new Vector2(0f, 0.5f);
        brt.pivot = new Vector2(0f, 0.5f);
        brt.anchoredPosition = new Vector2(18f, 0f);
        brt.sizeDelta = new Vector2(30f, 30f);
        AplicarEstiloRedondeado(box.GetComponent<Image>(), spriteCaja, new Color(0.03f, 0.11f, 0.20f, 1f));

        GameObject check = new GameObject("Check", typeof(RectTransform), typeof(Image));
        check.transform.SetParent(box.transform, false);
        RectTransform crt = check.GetComponent<RectTransform>();
        crt.anchorMin = Vector2.zero;
        crt.anchorMax = Vector2.one;
        crt.offsetMin = new Vector2(5f, 5f);
        crt.offsetMax = new Vector2(-5f, -5f);
        Image checkImg = check.GetComponent<Image>();
        AplicarEstiloRedondeado(checkImg, spriteCaja, new Color(0.32f, 0.92f, 0.98f, 1f));

        GameObject lbl = new GameObject("Texto", typeof(RectTransform), typeof(TextMeshProUGUI));
        lbl.transform.SetParent(root.transform, false);
        RectTransform lrt = lbl.GetComponent<RectTransform>();
        lrt.anchorMin = Vector2.zero;
        lrt.anchorMax = Vector2.one;
        lrt.offsetMin = new Vector2(58f, 0f);
        lrt.offsetMax = new Vector2(-14f, 0f);
        TextMeshProUGUI tmp = lbl.GetComponent<TextMeshProUGUI>();
        tmp.text = "New Player? (Show me the ropes!)";
        tmp.fontSize = 19;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = new Color(0.86f, 0.97f, 1f, 1f);
        tmp.alignment = TextAlignmentOptions.MidlineLeft;

        Toggle toggle = root.GetComponent<Toggle>();
        toggle.targetGraphic = box.GetComponent<Image>();
        toggle.graphic = checkImg;
        return toggle;
    }

    private static Button CrearBotonSimple(Transform parent, string nombre, string etiqueta, Vector2 pos, Color colorFondo, Sprite spritePildora)
    {
        GameObject obj = new GameObject(nombre, typeof(RectTransform), typeof(Image), typeof(Button));
        obj.transform.SetParent(parent, false);

        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0f);
        rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(300f, 68f);

        AplicarEstiloRedondeado(obj.GetComponent<Image>(), spritePildora, colorFondo);

        GameObject txtObj = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        txtObj.transform.SetParent(obj.transform, false);
        RectTransform trt = txtObj.GetComponent<RectTransform>();
        trt.anchorMin = Vector2.zero;
        trt.anchorMax = Vector2.one;
        trt.offsetMin = Vector2.zero;
        trt.offsetMax = Vector2.zero;

        TextMeshProUGUI tmp = txtObj.GetComponent<TextMeshProUGUI>();
        tmp.text = etiqueta;
        tmp.fontSize = 26;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = Color.white;
        tmp.alignment = TextAlignmentOptions.Center;

        return obj.GetComponent<Button>();
    }

    private static Texture2D CrearTexturaFondoAgua()
    {
        Texture2D tex = new Texture2D(4, 64, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
        Color arriba = new Color(0.04f, 0.16f, 0.28f, 1f);
        Color abajo = new Color(0.09f, 0.34f, 0.52f, 1f);

        Color[] px = new Color[4 * 64];
        for (int y = 0; y < 64; y++)
        {
            Color c = Color.Lerp(abajo, arriba, y / 63f);
            for (int x = 0; x < 4; x++)
            {
                px[y * 4 + x] = c;
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        return tex;
    }

    private Canvas BuscarCanvasDeEstaEscena()
    {
        foreach (Canvas c in FindObjectsByType<Canvas>(FindObjectsInactive.Include))
        {
            if (c != null && c.gameObject.scene == gameObject.scene && c.GetComponent<ScreenTransitionOverlay>() == null)
            {
                return c;
            }
        }
        return null;
    }
}
