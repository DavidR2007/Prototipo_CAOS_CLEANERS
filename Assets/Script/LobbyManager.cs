using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class LobbyManager : MonoBehaviour
{
    [Header("Escenas")]
    [SerializeField] private string escenaJuego = "MAIN";
    [SerializeField] private string escenaMenuPrincipal = "MAIN_MENU";
    [SerializeField] private int minJugadores = 2;

    [Header("UI del Lobby (Opcional: si lo dejas vacío se genera solo)")]
    [SerializeField] private TMP_Text textoContador;
    [SerializeField] private Button botonEmpezar;
    [SerializeField] private Button botonVolver;

    [Header("Tarjetas de Jugadores P1 - P4")]
    [SerializeField] private Image[] fondosTarjeta = new Image[4];
    [SerializeField] private TMP_Text[] textosEstado = new TMP_Text[4];

    private readonly bool[] unidos = new bool[4];

    private static readonly string[] teclasUnion = { "ESPACIO / QR", "SHIFT DER / QR", "CTRL DER / QR", "NUM 0 / QR" };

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

        RefrescarUI();
    }

    private void Update()
    {
        bool huboCambios = false;

        for (int i = 0; i < 4; i++)
        {
            // 1. Si hay un móvil conectado en ese slot, marcarlo automáticamente como listo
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

            // 2. Teclado / Mando físico para unirse o salir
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

    public void EmpezarPartida()
    {
        if (ContarUnidos() < minJugadores) return;

        for (int i = 0; i < 4; i++)
        {
            GameSessionConfig.SetJugadorActivo(i, unidos[i]);
        }
        GameSessionConfig.ConfiguradoDesdeLobby = true;

        NetworkServer.Instance?.BroadcastStart();
        ScreenTransitionOverlay.CargarEscena(escenaJuego);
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
                    ? new Color(colorPlayer.r * 0.35f, colorPlayer.g * 0.35f, colorPlayer.b * 0.35f, 0.95f)
                    : new Color(0.12f, 0.15f, 0.2f, 0.85f);
            }

            if (textosEstado[i] != null)
            {
                textosEstado[i].color = unidos[i] ? colorPlayer : Color.white;
                textosEstado[i].text = unidos[i]
                    ? $"PLAYER {i + 1}\nLISTO"
                    : $"PLAYER {i + 1}\nPulsa {teclasUnion[i]}";
            }
        }

        if (textoContador != null)
        {
            textoContador.text = total >= minJugadores
                ? $"Jugadores listos: {total} / 4 (¡Listos para jugar!)"
                : $"Jugadores listos: {total} / 4 (Mínimo {minJugadores})";
        }

        if (botonEmpezar != null)
        {
            botonEmpezar.interactable = total >= minJugadores;
        }
    }

    private bool PulsoUnirse(int i)
    {
        if (Gamepad.all.Count > i && Gamepad.all[i] != null && Gamepad.all[i].buttonSouth.wasPressedThisFrame)
        {
            return true;
        }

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
        {
            return true;
        }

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
        }

        if (textoContador == null)
        {
            GameObject tObj = new GameObject("TextoContadorLobby", typeof(RectTransform), typeof(TextMeshProUGUI));
            tObj.transform.SetParent(canvas.transform, false);
            RectTransform rt = tObj.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -45f);
            rt.sizeDelta = new Vector2(900f, 70f);

            textoContador = tObj.GetComponent<TextMeshProUGUI>();
            textoContador.fontSize = 36;
            textoContador.fontStyle = FontStyles.Bold;
            textoContador.alignment = TextAlignmentOptions.Center;
        }

        for (int i = 0; i < 4; i++)
        {
            if (textosEstado[i] != null) continue;

            GameObject card = new GameObject($"Tarjeta_P{i + 1}", typeof(RectTransform), typeof(Image));
            card.transform.SetParent(canvas.transform, false);

            RectTransform rt = card.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.12f + i * 0.20f, 0.35f);
            rt.anchorMax = new Vector2(0.28f + i * 0.20f, 0.72f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            fondosTarjeta[i] = card.GetComponent<Image>();

            GameObject txtObj = new GameObject("Estado", typeof(RectTransform), typeof(TextMeshProUGUI));
            txtObj.transform.SetParent(card.transform, false);
            RectTransform trt = txtObj.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(12f, 12f);
            trt.offsetMax = new Vector2(-12f, -12f);

            textosEstado[i] = txtObj.GetComponent<TextMeshProUGUI>();
            textosEstado[i].fontSize = 26;
            textosEstado[i].fontStyle = FontStyles.Bold;
            textosEstado[i].alignment = TextAlignmentOptions.Center;
        }

        if (botonEmpezar == null)
        {
            botonEmpezar = CrearBotonSimple(canvas.transform, "BotonEmpezar", "EMPEZAR PARTIDA", new Vector2(160f, 75f), new Color(0.2f, 0.82f, 0.35f));
        }

        if (botonVolver == null)
        {
            botonVolver = CrearBotonSimple(canvas.transform, "BotonVolver", "VOLVER", new Vector2(-160f, 75f), new Color(0.32f, 0.36f, 0.42f));
        }
    }

    private static Button CrearBotonSimple(Transform parent, string nombre, string etiqueta, Vector2 pos, Color colorFondo)
    {
        GameObject obj = new GameObject(nombre, typeof(RectTransform), typeof(Image), typeof(Button));
        obj.transform.SetParent(parent, false);

        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0f);
        rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(280f, 68f);

        obj.GetComponent<Image>().color = colorFondo;

        GameObject txtObj = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        txtObj.transform.SetParent(obj.transform, false);
        RectTransform trt = txtObj.GetComponent<RectTransform>();
        trt.anchorMin = Vector2.zero;
        trt.anchorMax = Vector2.one;
        trt.offsetMin = Vector2.zero;
        trt.offsetMax = Vector2.zero;

        TextMeshProUGUI tmp = txtObj.GetComponent<TextMeshProUGUI>();
        tmp.text = etiqueta;
        tmp.fontSize = 24;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = Color.white;
        tmp.alignment = TextAlignmentOptions.Center;

        return obj.GetComponent<Button>();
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
