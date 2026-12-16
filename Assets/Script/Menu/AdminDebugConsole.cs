using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Consola / Modo Admin para debug y testing en tiempo real.
/// Se auto-inicializa en cualquier escena y se abre/cierra con F1 (o F12).
/// </summary>
public class AdminDebugConsole : MonoBehaviour
{
    private static AdminDebugConsole instancia;
    public static bool EstaAbierta => instancia != null && instancia.visible;

    private const int MaxLogs = 30;
    private readonly List<string> logs = new List<string>();

    private Canvas canvas;
    private GameObject panelPrincipal;
    private TMP_Text textoInfoEstado;
    private TMP_Text textoLogs;
    private bool visible;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoInicializar()
    {
        if (instancia != null) return;
        GameObject go = new GameObject("AdminDebugConsole");
        instancia = go.AddComponent<AdminDebugConsole>();
        DontDestroyOnLoad(go);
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

        Application.logMessageReceived += OnLogRecibido;
        ConstruirUI();
        SetVisible(false);
    }

    private void OnDestroy()
    {
        Application.logMessageReceived -= OnLogRecibido;
        if (instancia == this) instancia = null;
    }

    private void Update()
    {
        bool toggleTeclado = false;
        Keyboard kb = Keyboard.current;
        if (kb != null)
        {
            bool ctrl = kb.leftCtrlKey.isPressed || kb.rightCtrlKey.isPressed;
            bool shift = kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;
            toggleTeclado = (ctrl && shift && kb.dKey.wasPressedThisFrame) || kb.f12Key.wasPressedThisFrame;
        }

        bool toggleMando = false;
        Gamepad gp = Gamepad.current;
        if (gp != null)
        {
            bool comboHombrosSelect = gp.leftShoulder.isPressed && gp.rightShoulder.isPressed && gp.selectButton.wasPressedThisFrame;
            bool comboSticks = gp.leftStickButton.isPressed && gp.rightStickButton.wasPressedThisFrame;
            toggleMando = comboHombrosSelect || comboSticks;
        }

        if (toggleTeclado || toggleMando)
        {
            SetVisible(!visible);
        }

        if (visible)
        {
            ActualizarEstadoEnVivo();
        }
    }

    public void SetVisible(bool mostrar)
    {
        visible = mostrar;
        if (panelPrincipal != null)
        {
            panelPrincipal.SetActive(visible);
        }

        if (visible)
        {
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
            ActualizarEstadoEnVivo();
            GamepadMenuNavigator.SeleccionarPrimerElementoVisible();
        }
    }

    private void OnLogRecibido(string condition, string stackTrace, LogType type)
    {
        string color = type switch
        {
            LogType.Error or LogType.Exception or LogType.Assert => "#FF6B6B",
            LogType.Warning => "#FFD166",
            _ => "#D8EEFF"
        };

        string prefijo = type == LogType.Log ? "LOG" : type.ToString().ToUpperInvariant();
        string linea = $"<color={color}>[{prefijo}] {condition}</color>";

        logs.Add(linea);
        if (logs.Count > MaxLogs)
        {
            logs.RemoveAt(0);
        }

        if (visible && textoLogs != null)
        {
            textoLogs.text = string.Join("\n", logs);
        }
    }

    private void ActualizarEstadoEnVivo()
    {
        if (textoInfoEstado == null) return;

        string escena = SceneManager.GetActiveScene().name;
        string tiempoStr = GameTimer.Instance != null
            ? $"{GameTimer.Instance.TiempoRestante:0.0}s"
            : "N/A";
        int basuraCount = FindObjectsByType<Trash>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Length;

        textoInfoEstado.text =
            $"Escena: <b>{escena}</b>  |  TimeScale: <b>{Time.timeScale:0.00}x</b>  |  Timer: <b>{tiempoStr}</b>  |  Basura: <b>{basuraCount}</b>  |  Chaos: <b>{(GameSessionConfig.ChaosMode ? "ON" : "OFF")}</b>";
    }

    private void CargarEscena(string nombreEscena)
    {
        Time.timeScale = 1f;
        SetVisible(false);
        ScreenTransitionOverlay.CargarEscena(nombreEscena);
    }

    private void SaltarCountdown()
    {
        GameStartCountdown[] countdowns = FindObjectsByType<GameStartCountdown>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (GameStartCountdown c in countdowns)
        {
            Destroy(c.gameObject);
        }
        Time.timeScale = 1f;
        Debug.Log("[Admin] Countdown saltado.");
    }

    private void LimpiarTodaLaBasura()
    {
        Trash[] basuras = FindObjectsByType<Trash>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        foreach (Trash t in basuras)
        {
            Destroy(t.gameObject);
        }
        Debug.Log($"[Admin] Eliminadas {basuras.Length} piezas de basura.");
    }

    private void ActivarTodosLosJugadores()
    {
        for (int i = 0; i < 4; i++)
        {
            GameSessionConfig.SetJugadorActivo(i, true);
        }
        Debug.Log("[Admin] P1-P4 marcados como activos en GameSessionConfig.");
    }

    private void ToggleChaosMode()
    {
        GameSessionConfig.ChaosMode = !GameSessionConfig.ChaosMode;
        if (GameSessionConfig.ChaosMode) ChaosModeManager.ActivarEnEscenaActual();
        else ChaosModeManager.DesactivarEnEscenaActual();
        Debug.Log($"[Admin] Chaos Mode: {(GameSessionConfig.ChaosMode ? "ACTIVADO" : "DESACTIVADO")}");
    }

    private void SpawnPowerUpAdmin()
    {
        if (ChaosModeManager.Instance == null) ChaosModeManager.ActivarEnEscenaActual();
        if (ChaosModeManager.Instance != null)
        {
            ChaosModeManager.Instance.SpawnPowerUpAleatorio();
            Debug.Log("[Admin] Power-Up de Chaos Mode spawneado.");
        }
    }

    private void RespawnJugador(int playerIndex)
    {
        Player_Movement[] jugadores = FindObjectsByType<Player_Movement>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        foreach (Player_Movement mov in jugadores)
        {
            if (mov.PlayerIndex == playerIndex)
            {
                mov.Respawn();
                Debug.Log($"[Admin] Respawn P{playerIndex + 1}.");
                return;
            }
        }
    }

    private void VaciarCargaJugador(int playerIndex)
    {
        Player_TrashCollector[] collectors = FindObjectsByType<Player_TrashCollector>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        foreach (Player_TrashCollector c in collectors)
        {
            if (c.PlayerIndex == playerIndex)
            {
                c.PerderChatarraPendiente();
                Debug.Log($"[Admin] Carga pendiente de P{playerIndex + 1} vaciada.");
                return;
            }
        }
    }

    // -------------------------------------------------------------------------
    // CONSTRUCCIÓN DE UI
    // -------------------------------------------------------------------------

    private void ConstruirUI()
    {
        canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1200;

        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        gameObject.AddComponent<GraphicRaycaster>();

        panelPrincipal = new GameObject("Panel_AdminDebug", typeof(RectTransform), typeof(Image));
        panelPrincipal.transform.SetParent(transform, false);
        RectTransform rt = panelPrincipal.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(960f, 640f);

        Image bg = panelPrincipal.GetComponent<Image>();
        bg.color = new Color(0.06f, 0.08f, 0.12f, 0.94f);

        // Cabecera
        CrearTexto("Titulo_Admin", panelPrincipal.transform, new Vector2(-120f, 288f), new Vector2(680f, 40f),
            "<color=#FFD166><b>ADMIN CONSOLE</b></color>  <size=15><color=#9AB8D0>(Ctrl+Shift+D  |  LB+RB+Select)</color></size>", 24, esTitulo: true, TextAlignmentOptions.Left);
        CrearBoton("Btn_Cerrar", panelPrincipal.transform, new Vector2(415f, 288f), new Vector2(90f, 34f), "X",
            new Color(0.68f, 0.20f, 0.22f), () => SetVisible(false));

        textoInfoEstado = CrearTexto("Estado_EnVivo", panelPrincipal.transform, new Vector2(0f, 248f), new Vector2(900f, 26f),
            "", 16, esTitulo: false, TextAlignmentOptions.Left);
        textoInfoEstado.color = new Color(0.78f, 0.94f, 1f);

        // SECCIÓN 1: MAPAS Y ESCENAS
        CrearSeccionLabel("MAPAS", new Vector2(-310f, 210f));
        CrearBoton("Btn_Menu", panelPrincipal.transform, new Vector2(-380f, 170f), new Vector2(140f, 34f), "MENU", new Color(0.18f, 0.32f, 0.46f), () => CargarEscena("MAIN_MENU"));
        CrearBoton("Btn_Lobby", panelPrincipal.transform, new Vector2(-230f, 170f), new Vector2(140f, 34f), "LOBBY", new Color(0.18f, 0.32f, 0.46f), () => CargarEscena("LOBBY"));
        CrearBoton("Btn_Tut", panelPrincipal.transform, new Vector2(-80f, 170f), new Vector2(140f, 34f), "TUTORIAL", new Color(0.18f, 0.32f, 0.46f), () => CargarEscena("TUTORIAL"));
        CrearBoton("Btn_Map1", panelPrincipal.transform, new Vector2(70f, 170f), new Vector2(140f, 34f), "MAP 1", new Color(0.12f, 0.48f, 0.68f), () => CargarEscena("map_1"));
        CrearBoton("Btn_Map2", panelPrincipal.transform, new Vector2(220f, 170f), new Vector2(140f, 34f), "MAP 2", new Color(0.72f, 0.52f, 0.10f), () => CargarEscena("map_2"));
        CrearBoton("Btn_Map3", panelPrincipal.transform, new Vector2(370f, 170f), new Vector2(140f, 34f), "MAP 3", new Color(0.18f, 0.58f, 0.30f), () => CargarEscena("map_3"));

        CrearBoton("Btn_Reload", panelPrincipal.transform, new Vector2(-325f, 128f), new Vector2(210f, 32f), "Recargar Escena", new Color(0.24f, 0.28f, 0.38f), () => CargarEscena(SceneManager.GetActiveScene().name));
        CrearBoton("Btn_Ruleta", panelPrincipal.transform, new Vector2(-100f, 128f), new Vector2(210f, 32f), "Probar Ruleta", new Color(0.42f, 0.28f, 0.62f), () => { SetVisible(false); MapRouletteOverlay.MostrarYSeleccionar(); });
        CrearBoton("Btn_ActivarP", panelPrincipal.transform, new Vector2(125f, 128f), new Vector2(210f, 32f), "Activar P1-P4", new Color(0.18f, 0.44f, 0.44f), ActivarTodosLosJugadores);
        CrearBoton("Btn_ChaosToggle", panelPrincipal.transform, new Vector2(345f, 128f), new Vector2(190f, 32f), "Toggle Chaos Mode", new Color(0.54f, 0.18f, 0.62f), ToggleChaosMode);

        // SECCIÓN 2: TIEMPO Y PARTIDA
        CrearSeccionLabel("TIEMPO", new Vector2(-310f, 88f));
        CrearBoton("Btn_T0", panelPrincipal.transform, new Vector2(-395f, 50f), new Vector2(105f, 32f), "0x", new Color(0.48f, 0.24f, 0.24f), () => Time.timeScale = 0f);
        CrearBoton("Btn_T025", panelPrincipal.transform, new Vector2(-280f, 50f), new Vector2(105f, 32f), "0.25x", new Color(0.30f, 0.34f, 0.44f), () => Time.timeScale = 0.25f);
        CrearBoton("Btn_T1", panelPrincipal.transform, new Vector2(-165f, 50f), new Vector2(105f, 32f), "1x", new Color(0.18f, 0.50f, 0.36f), () => Time.timeScale = 1f);
        CrearBoton("Btn_T2", panelPrincipal.transform, new Vector2(-50f, 50f), new Vector2(105f, 32f), "2x", new Color(0.54f, 0.40f, 0.14f), () => Time.timeScale = 2f);
        CrearBoton("Btn_SkipCD", panelPrincipal.transform, new Vector2(90f, 50f), new Vector2(150f, 32f), "Saltar 3-2-1", new Color(0.22f, 0.42f, 0.60f), SaltarCountdown);
        CrearBoton("Btn_EndMatch", panelPrincipal.transform, new Vector2(250f, 50f), new Vector2(150f, 32f), "Fin Partida", new Color(0.64f, 0.24f, 0.20f), () => { if (GameTimer.Instance != null) GameTimer.Instance.DebugAjustarTiempo(0.05f); });
        CrearBoton("Btn_Add30", panelPrincipal.transform, new Vector2(380f, 50f), new Vector2(90f, 32f), "+30s", new Color(0.22f, 0.46f, 0.54f), () => { if (GameTimer.Instance != null) GameTimer.Instance.DebugAjustarTiempo(GameTimer.Instance.TiempoRestante + 30f); });

        // SECCIÓN 3: JUGADORES Y BASURA
        CrearSeccionLabel("JUGADORES", new Vector2(-310f, 8f));
        for (int i = 0; i < 4; i++)
        {
            int idx = i;
            float y = -28f - i * 36f;
            CrearTexto($"Lbl_P{i + 1}", panelPrincipal.transform, new Vector2(-425f, y), new Vector2(55f, 30f),
                $"<b>P{i + 1}</b>", 18, esTitulo: false, TextAlignmentOptions.Left);
            CrearBoton($"Btn_Pts_P{i + 1}", panelPrincipal.transform, new Vector2(-335f, y), new Vector2(105f, 30f), "+50 Pts", new Color(0.16f, 0.50f, 0.34f), () => GestorPuntos.SumarPuntos(idx, 50));
            CrearBoton($"Btn_Respawn_P{i + 1}", panelPrincipal.transform, new Vector2(-220f, y), new Vector2(105f, 30f), "Respawn", new Color(0.22f, 0.38f, 0.56f), () => RespawnJugador(idx));
            CrearBoton($"Btn_Vaciar_P{i + 1}", panelPrincipal.transform, new Vector2(-105f, y), new Vector2(105f, 30f), "Vaciar", new Color(0.46f, 0.32f, 0.18f), () => VaciarCargaJugador(idx));
        }

        CrearBoton("Btn_LimpiarBasura", panelPrincipal.transform, new Vector2(55f, -28f), new Vector2(150f, 34f), "Limpiar Basura", new Color(0.56f, 0.26f, 0.20f), LimpiarTodaLaBasura);
        CrearBoton("Btn_SpawnPU", panelPrincipal.transform, new Vector2(215f, -28f), new Vector2(150f, 34f), "Spawn PowerUp", new Color(0.54f, 0.18f, 0.62f), SpawnPowerUpAdmin);
        CrearBoton("Btn_LimpiarLogs", panelPrincipal.transform, new Vector2(370f, -28f), new Vector2(135f, 34f), "Limpiar Logs", new Color(0.24f, 0.28f, 0.36f), () => { logs.Clear(); if (textoLogs != null) textoLogs.text = ""; });

        // SECCIÓN 4: LOGS EN VIVO
        CrearSeccionLabel("LOGS", new Vector2(190f, -68f));
        GameObject logBg = new GameObject("Fondo_Logs", typeof(RectTransform), typeof(Image));
        logBg.transform.SetParent(panelPrincipal.transform, false);
        RectTransform lrt = logBg.GetComponent<RectTransform>();
        lrt.anchoredPosition = new Vector2(195f, -195f);
        lrt.sizeDelta = new Vector2(490f, 220f);
        Image lImg = logBg.GetComponent<Image>();
        lImg.color = new Color(0.02f, 0.03f, 0.06f, 0.96f);

        textoLogs = CrearTexto("Texto_Logs", logBg.transform, Vector2.zero, new Vector2(470f, 204f),
            "<color=#7FA8C9>Sin logs recientes...</color>", 13, esTitulo: false, TextAlignmentOptions.TopLeft);
        textoLogs.textWrappingMode = TextWrappingModes.Normal;
        textoLogs.overflowMode = TextOverflowModes.Truncate;
    }

    private void CrearSeccionLabel(string texto, Vector2 pos)
    {
        TMP_Text lbl = CrearTexto($"Sec_{texto}", panelPrincipal.transform, pos, new Vector2(360f, 26f),
            $"<color=#5CE1E6><b>{texto}</b></color>", 16, esTitulo: true, TextAlignmentOptions.Left);
    }

    private static TMP_Text CrearTexto(string nombre, Transform parent, Vector2 pos, Vector2 tamano, string contenido, float fontSize, bool esTitulo, TextAlignmentOptions align)
    {
        GameObject obj = new GameObject(nombre, typeof(RectTransform), typeof(TextMeshProUGUI));
        obj.transform.SetParent(parent, false);
        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = tamano;

        TextMeshProUGUI tmp = obj.GetComponent<TextMeshProUGUI>();
        if (esTitulo) UIFontTheme.AplicarFuenteTitulo(tmp);
        else UIFontTheme.AplicarFuenteTexto(tmp);
        tmp.text = contenido;
        tmp.fontSize = fontSize;
        tmp.alignment = align;
        tmp.color = Color.white;
        return tmp;
    }

    private static void CrearBoton(string nombre, Transform parent, Vector2 pos, Vector2 tamano, string etiqueta, Color colorFondo, UnityEngine.Events.UnityAction onClick)
    {
        GameObject obj = new GameObject(nombre, typeof(RectTransform), typeof(Image), typeof(Button));
        obj.transform.SetParent(parent, false);
        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = tamano;

        Image img = obj.GetComponent<Image>();
        img.color = colorFondo;

        Button btn = obj.GetComponent<Button>();
        btn.onClick.AddListener(onClick);

        TMP_Text tmp = CrearTexto("Texto", obj.transform, Vector2.zero, tamano - new Vector2(8f, 4f), etiqueta, 15, esTitulo: false, TextAlignmentOptions.Center);
        tmp.fontStyle = FontStyles.Bold;
    }
}
