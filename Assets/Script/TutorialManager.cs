using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Tutorial secuencial por fases para Chaos Cleaners (en inglés).
/// Todos los jugadores activos deben completar la fase actual antes de pasar a la siguiente.
/// </summary>
public class TutorialManager : MonoBehaviour
{
    private enum FaseTutorial
    {
        Moverse = 0,
        RecogerChatarra = 1,
        HacerDash = 2,
        HacerParry = 3,
        Reciclar = 4,
        Completado = 5
    }

    [Header("Escenas Destino (Ruleta)")]
    [SerializeField] private string escenaMapa1 = "map_1";
    [SerializeField] private string escenaMapa2 = "map_2";
    [SerializeField] private string escenaMapa3 = "map_3";
    [SerializeField] private float distanciaMinimaMovimiento = 3.5f;
    [SerializeField] private float pausaEntreFases = 1.25f;
    [SerializeField] private float retardoAlCompletar = 2.0f;
    [SerializeField] private bool desactivarSwitchAlCompletar = true;

    private class ProgresoJugador
    {
        public int playerIndex;
        public Player_Movement mov;
        public Player_TrashCollector collector;
        public Player_Combat combat;
        public Vector3 ultimaPos;
        public float distancia;

        public int pendienteBase;
        public int piezasBase;
        public int aseguradaBase;
        public bool faseCompletada;

        public TMP_Text textoTarjeta;
        public Image fondoTarjeta;
        public Color colorBaseTarjeta;
    }

    private static readonly string[] teclasMover = { "WASD", "Arrows", "IJKL", "TFGH / Num" };
    private static readonly string[] teclasDash = { "SPACE", "R-SHIFT", "R-CTRL", "NUM 0" };
    private static readonly string[] teclasParry = { "E", "M", "O", "NUM ENTER" };

    // Tonos suaves ligeramente variados dentro de la paleta azul agua limpia
    private static readonly Color[] tonosTarjetaSuaves =
    {
        new Color(0.06f, 0.21f, 0.34f, 0.88f),
        new Color(0.07f, 0.24f, 0.37f, 0.88f),
        new Color(0.05f, 0.23f, 0.33f, 0.88f),
        new Color(0.08f, 0.22f, 0.38f, 0.88f)
    };

    private readonly List<ProgresoJugador> jugadores = new List<ProgresoJugador>();
    private FaseTutorial faseActual = FaseTutorial.Moverse;
    private bool enTransicionFase;

    private TMP_Text textoTituloFase;
    private TMP_Text textoInstruccionFase;
    private Button botonSaltar;
    private Transform marcadorRecicladora;
    private TextMeshPro textoMarcadorRecicladora;
    private Vector3 posBaseMarcador;

    private void Start()
    {
        Time.timeScale = 1f;
        DetectarJugadores();
        ConstruirHUD();
        CrearMarcadorRecicladora();
        UIButtonFocusTint.AplicarATodosLosBotonesEscena();
        IniciarFase(FaseTutorial.Moverse);
    }

    private void Update()
    {
        ActualizarMarcadorRecicladora();
        if (enTransicionFase || faseActual == FaseTutorial.Completado) return;

        if (Keyboard.current != null && Keyboard.current.enterKey.wasPressedThisFrame)
        {
            IrAPartida();
            return;
        }

        bool huboCambio = false;
        int completados = 0;

        foreach (ProgresoJugador j in jugadores)
        {
            if (j.mov == null) continue;

            if (!j.faseCompletada)
            {
                if (EvaluarObjetivoFase(j, ref huboCambio))
                {
                    j.faseCompletada = true;
                    huboCambio = true;
                }
            }

            if (j.faseCompletada) completados++;
        }

        if (huboCambio)
        {
            ActualizarHUD();
        }

        if (jugadores.Count > 0 && completados == jugadores.Count)
        {
            StartCoroutine(AvanzarSiguienteFase());
        }
    }

    private bool EvaluarObjetivoFase(ProgresoJugador j, ref bool huboCambio)
    {
        switch (faseActual)
        {
            case FaseTutorial.Moverse:
            {
                float delta = Vector3.Distance(j.mov.transform.position, j.ultimaPos);
                j.ultimaPos = j.mov.transform.position;
                if (delta > 0.01f)
                {
                    j.distancia += delta;
                    huboCambio = true;
                }
                return j.distancia >= distanciaMinimaMovimiento;
            }

            case FaseTutorial.RecogerChatarra:
                if (j.collector == null) return true;
                return j.collector.PiezasPendientes > j.piezasBase ||
                       j.collector.ChatarraPendiente > j.pendienteBase ||
                       j.collector.ChatarraAsegurada > j.aseguradaBase;

            case FaseTutorial.HacerDash:
                return j.combat != null && j.combat.EstaEnDash;

            case FaseTutorial.HacerParry:
                return j.combat != null && j.combat.EstaEnParry;

            case FaseTutorial.Reciclar:
                return j.collector != null && j.collector.ChatarraAsegurada > j.aseguradaBase;
        }

        return false;
    }

    private IEnumerator AvanzarSiguienteFase()
    {
        enTransicionFase = true;

        if (faseActual == FaseTutorial.Reciclar)
        {
            faseActual = FaseTutorial.Completado;
            textoTituloFase.text = "<color=#80FFDB><b>YOU'RE CERTIFIED CLEANERS NOW!</b></color>";
            textoInstruccionFase.text = "All geared up! Loading the real match...";
            yield return new WaitForSecondsRealtime(retardoAlCompletar);
            IrAPartida();
            yield break;
        }

        textoTituloFase.text = "<color=#80FFDB><b>AWESOME! EVERYONE NAILED IT!</b></color>";
        textoInstruccionFase.text = "Get ready for the next step...";
        yield return new WaitForSecondsRealtime(pausaEntreFases);

        enTransicionFase = false;
        IniciarFase(faseActual + 1);
    }

    private void IniciarFase(FaseTutorial nuevaFase)
    {
        faseActual = nuevaFase;

        foreach (ProgresoJugador j in jugadores)
        {
            j.faseCompletada = false;
            j.distancia = 0f;
            if (j.mov != null) j.ultimaPos = j.mov.transform.position;
            if (j.collector != null)
            {
                j.pendienteBase = j.collector.ChatarraPendiente;
                j.piezasBase = j.collector.PiezasPendientes;
                j.aseguradaBase = j.collector.ChatarraAsegurada;
            }
        }

        if (faseActual == FaseTutorial.Reciclar)
        {
            ActivarGuiaRecicladora();
        }

        ActualizarHUD();
    }

    public void IrAPartida()
    {
        enTransicionFase = true;
        if (desactivarSwitchAlCompletar)
        {
            GameSessionConfig.NeedTutorial = false;
        }
        MapRouletteOverlay.MostrarYSeleccionar(escenaMapa1, escenaMapa2, escenaMapa3);
    }

    private void DetectarJugadores()
    {
        Player_Movement[] activos = FindObjectsByType<Player_Movement>(FindObjectsInactive.Exclude);
        System.Array.Sort(activos, (a, b) => a.PlayerIndex.CompareTo(b.PlayerIndex));

        foreach (Player_Movement mov in activos)
        {
            int idx = Mathf.Clamp(mov.PlayerIndex, 0, tonosTarjetaSuaves.Length - 1);
            jugadores.Add(new ProgresoJugador
            {
                playerIndex = mov.PlayerIndex,
                mov = mov,
                collector = mov.GetComponent<Player_TrashCollector>(),
                combat = mov.GetComponent<Player_Combat>(),
                ultimaPos = mov.transform.position,
                colorBaseTarjeta = tonosTarjetaSuaves[idx]
            });
        }
    }

    private void ConstruirHUD()
    {
        GameObject cObj = new GameObject("Canvas_Tutorial", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = cObj.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;

        CanvasScaler scaler = cObj.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        Sprite spriteRedondeado = UIRoundedHelper.ObtenerSpriteRedondeado();
        Sprite spritePildora = UIRoundedHelper.ObtenerSpritePildora();

        // Banner superior redondeado con borde suave
        GameObject bannerBorde = new GameObject("Banner_Tutorial", typeof(RectTransform), typeof(Image));
        bannerBorde.transform.SetParent(canvas.transform, false);
        RectTransform brt = bannerBorde.GetComponent<RectTransform>();
        brt.anchorMin = new Vector2(0.5f, 1f);
        brt.anchorMax = new Vector2(0.5f, 1f);
        brt.pivot = new Vector2(0.5f, 1f);
        brt.anchoredPosition = new Vector2(0f, -14f);
        brt.sizeDelta = new Vector2(1040f, 96f);
        AplicarRedondeado(bannerBorde.GetComponent<Image>(), spriteRedondeado, new Color(0.28f, 0.80f, 0.96f, 0.50f));

        GameObject banner = new GameObject("Banner_Interior", typeof(RectTransform), typeof(Image));
        banner.transform.SetParent(bannerBorde.transform, false);
        RectTransform birt = banner.GetComponent<RectTransform>();
        birt.anchorMin = Vector2.zero;
        birt.anchorMax = Vector2.one;
        birt.offsetMin = new Vector2(3f, 3f);
        birt.offsetMax = new Vector2(-3f, -3f);
        AplicarRedondeado(banner.GetComponent<Image>(), spriteRedondeado, new Color(0.05f, 0.18f, 0.30f, 0.92f));

        GameObject titObj = new GameObject("TituloFase", typeof(RectTransform), typeof(TextMeshProUGUI));
        titObj.transform.SetParent(banner.transform, false);
        RectTransform trt = titObj.GetComponent<RectTransform>();
        trt.anchorMin = new Vector2(0f, 0.50f);
        trt.anchorMax = new Vector2(1f, 1f);
        trt.offsetMin = new Vector2(18f, 0f);
        trt.offsetMax = new Vector2(-18f, -4f);
        textoTituloFase = titObj.GetComponent<TextMeshProUGUI>();
        UIFontTheme.AplicarFuenteTitulo(textoTituloFase);
        textoTituloFase.fontSize = 27;
        textoTituloFase.fontStyle = FontStyles.Bold;
        textoTituloFase.alignment = TextAlignmentOptions.Center;

        GameObject insObj = new GameObject("InstruccionFase", typeof(RectTransform), typeof(TextMeshProUGUI));
        insObj.transform.SetParent(banner.transform, false);
        RectTransform irt = insObj.GetComponent<RectTransform>();
        irt.anchorMin = new Vector2(0f, 0f);
        irt.anchorMax = new Vector2(1f, 0.52f);
        irt.offsetMin = new Vector2(22f, 4f);
        irt.offsetMax = new Vector2(-22f, 0f);
        textoInstruccionFase = insObj.GetComponent<TextMeshProUGUI>();
        UIFontTheme.AplicarFuenteTexto(textoInstruccionFase);
        textoInstruccionFase.fontSize = 20;
        textoInstruccionFase.color = new Color(0.86f, 0.96f, 1f, 1f);
        textoInstruccionFase.alignment = TextAlignmentOptions.Center;

        // Tarjetas redondeadas suaves por jugador
        int n = jugadores.Count;
        float anchoTarjeta = 306f;
        float separacion = 20f;
        float anchoTotal = n * anchoTarjeta + Mathf.Max(0, n - 1) * separacion;
        float startX = -anchoTotal * 0.5f + anchoTarjeta * 0.5f;

        for (int i = 0; i < n; i++)
        {
            GameObject borde = new GameObject($"Borde_Tut_P{jugadores[i].playerIndex + 1}", typeof(RectTransform), typeof(Image));
            borde.transform.SetParent(canvas.transform, false);
            RectTransform rtB = borde.GetComponent<RectTransform>();
            rtB.anchorMin = new Vector2(0.5f, 1f);
            rtB.anchorMax = new Vector2(0.5f, 1f);
            rtB.pivot = new Vector2(0.5f, 1f);
            rtB.anchoredPosition = new Vector2(startX + i * (anchoTarjeta + separacion), -120f);
            rtB.sizeDelta = new Vector2(anchoTarjeta, 94f);
            Color cPlayer = Player_Movement.DefaultPlayerColors[Mathf.Clamp(jugadores[i].playerIndex, 0, 3)];
            AplicarRedondeado(borde.GetComponent<Image>(), spriteRedondeado, new Color(cPlayer.r, cPlayer.g, cPlayer.b, 0.55f));

            GameObject card = new GameObject($"Tarjeta_Tut_P{jugadores[i].playerIndex + 1}", typeof(RectTransform), typeof(Image));
            card.transform.SetParent(borde.transform, false);
            RectTransform rt = card.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(3f, 3f);
            rt.offsetMax = new Vector2(-3f, -3f);

            jugadores[i].fondoTarjeta = card.GetComponent<Image>();
            AplicarRedondeado(jugadores[i].fondoTarjeta, spriteRedondeado, jugadores[i].colorBaseTarjeta);

            GameObject txt = new GameObject("Texto", typeof(RectTransform), typeof(TextMeshProUGUI));
            txt.transform.SetParent(card.transform, false);
            RectTransform xrt = txt.GetComponent<RectTransform>();
            xrt.anchorMin = Vector2.zero;
            xrt.anchorMax = Vector2.one;
            xrt.offsetMin = new Vector2(14f, 8f);
            xrt.offsetMax = new Vector2(-14f, -8f);

            jugadores[i].textoTarjeta = txt.GetComponent<TextMeshProUGUI>();
            UIFontTheme.AplicarFuenteTexto(jugadores[i].textoTarjeta);
            jugadores[i].textoTarjeta.fontSize = 18;
            jugadores[i].textoTarjeta.alignment = TextAlignmentOptions.Center;
        }

        // Botón Saltar con forma de píldora
        GameObject btnObj = new GameObject("BotonSaltarTutorial", typeof(RectTransform), typeof(Image), typeof(Button));
        btnObj.transform.SetParent(canvas.transform, false);
        RectTransform btnRt = btnObj.GetComponent<RectTransform>();
        btnRt.anchorMin = new Vector2(1f, 0f);
        btnRt.anchorMax = new Vector2(1f, 0f);
        btnRt.pivot = new Vector2(1f, 0f);
        btnRt.anchoredPosition = new Vector2(-24f, 24f);
        btnRt.sizeDelta = new Vector2(240f, 52f);
        AplicarRedondeado(btnObj.GetComponent<Image>(), spritePildora, new Color(0.11f, 0.62f, 0.68f, 0.95f));

        botonSaltar = btnObj.GetComponent<Button>();
        botonSaltar.onClick.AddListener(IrAPartida);

        GameObject btnTxt = new GameObject("Texto", typeof(RectTransform), typeof(TextMeshProUGUI));
        btnTxt.transform.SetParent(btnObj.transform, false);
        RectTransform btr = btnTxt.GetComponent<RectTransform>();
        btr.anchorMin = Vector2.zero;
        btr.anchorMax = Vector2.one;
        btr.offsetMin = Vector2.zero;
        btr.offsetMax = Vector2.zero;
        TextMeshProUGUI tmp = btnTxt.GetComponent<TextMeshProUGUI>();
        UIFontTheme.AplicarFuenteTexto(tmp);
        tmp.text = "SKIP (ENTER)";
        tmp.fontSize = 20;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = Color.white;
        tmp.alignment = TextAlignmentOptions.Center;
    }

    private static void AplicarRedondeado(Image img, Sprite sprite, Color color)
    {
        if (img == null) return;
        img.sprite = sprite;
        img.type = Image.Type.Sliced;
        img.color = color;
    }

    private void ActualizarHUD()
    {
        if (textoTituloFase != null && textoInstruccionFase != null && !enTransicionFase)
        {
            switch (faseActual)
            {
                case FaseTutorial.Moverse:
                    textoTituloFase.text = "<color=#5CE1E6><b>PHASE 1/5 — WARM UP THOSE WHEELS!</b></color>";
                    textoInstruccionFase.text = "Drive your bot around the arena until your bar hits 100%!";
                    break;
                case FaseTutorial.RecogerChatarra:
                    textoTituloFase.text = "<color=#FFD166><b>PHASE 2/5 — BUILD YOUR STRENGTH!</b></color>";
                    textoInstruccionFase.text = "Small scrap builds STRENGTH! With 0 strength you bounce off BIG trash ('Need X more!') — grow stronger first!";
                    break;
                case FaseTutorial.HacerDash:
                    textoTituloFase.text = "<color=#FF9E44><b>PHASE 3/5 — TURBO & STEAL! (DASH)</b></color>";
                    textoInstruccionFase.text = "Press DASH to boost forward or slam into friends to steal their scrap!";
                    break;
                case FaseTutorial.HacerParry:
                    textoTituloFase.text = "<color=#6EC6FF><b>PHASE 4/5 — ANTI-THIEF SHIELD! (PARRY)</b></color>";
                    textoInstruccionFase.text = "Press PARRY to pop your blue shield and bounce away anyone trying to steal!";
                    break;
                case FaseTutorial.Reciclar:
                    textoTituloFase.text = "<color=#80FFDB><b>PHASE 5/5 — DUMP IT IN! (RECYCLE)</b></color>";
                    textoInstruccionFase.text = "Follow the CYAN compass arrow to the RECYCLER and wait inside. No recycling, no points!";
                    break;
            }
        }

        foreach (ProgresoJugador j in jugadores)
        {
            if (j.textoTarjeta == null) continue;

            int idx = Mathf.Clamp(j.playerIndex, 0, 3);
            Color c = Player_Movement.DefaultPlayerColors[idx];
            string hex = ColorUtility.ToHtmlStringRGB(c);
            string detalle = ObtenerTextoObjetivoJugador(j, idx);

            j.textoTarjeta.text = $"<color=#{hex}><b>PLAYER {j.playerIndex + 1}</b></color>\n{detalle}";

            if (j.fondoTarjeta != null)
            {
                j.fondoTarjeta.color = j.faseCompletada
                    ? new Color(0.08f, 0.36f, 0.28f, 0.94f)
                    : j.colorBaseTarjeta;
            }
        }
    }

    private string ObtenerTextoObjetivoJugador(ProgresoJugador j, int idx)
    {
        if (j.faseCompletada)
        {
            return "<color=#80FFDB><b>DONE! Waiting for friends...</b></color>";
        }

        switch (faseActual)
        {
            case FaseTutorial.Moverse:
            {
                int pct = Mathf.Clamp(Mathf.RoundToInt((j.distancia / distanciaMinimaMovimiento) * 100f), 0, 99);
                return $"Use <b>{teclasMover[idx]}</b> / Phone ({pct}%)";
            }
            case FaseTutorial.RecogerChatarra:
                return "Grab <b>small scrap</b> to gain Strength!";
            case FaseTutorial.HacerDash:
                return $"Press <b>{teclasDash[idx]}</b> / Gamepad A";
            case FaseTutorial.HacerParry:
                return $"Press <b>{teclasParry[idx]}</b> / Gamepad B";
            case FaseTutorial.Reciclar:
                return (j.collector != null && j.collector.TieneChatarraPendiente)
                    ? "Step into the <b>Recycler</b>!"
                    : "Grab scrap & bring it to the <b>Recycler</b>";
            default:
                return "";
        }
    }

    private void CrearMarcadorRecicladora()
    {
        Recicladora recicladora = FindAnyObjectByType<Recicladora>();
        if (recicladora == null) return;

        GameObject marcadorObj = new GameObject("Marcador_Recicladora");
        posBaseMarcador = recicladora.transform.position + Vector3.up * 3.8f;
        marcadorObj.transform.position = posBaseMarcador;
        marcadorRecicladora = marcadorObj.transform;

        textoMarcadorRecicladora = marcadorObj.AddComponent<TextMeshPro>();
        UIFontTheme.AplicarFuenteTitulo(textoMarcadorRecicladora);
        textoMarcadorRecicladora.text = "RECYCLER\n▼";
        textoMarcadorRecicladora.fontSize = 6.5f;
        textoMarcadorRecicladora.fontStyle = FontStyles.Bold;
        textoMarcadorRecicladora.alignment = TextAlignmentOptions.Center;
        textoMarcadorRecicladora.color = new Color(0.50f, 1.0f, 0.86f, 1f);

        RectTransform rt = textoMarcadorRecicladora.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(10f, 3.5f);

        MeshRenderer mr = textoMarcadorRecicladora.GetComponent<MeshRenderer>();
        if (mr != null) mr.sortingOrder = 55;

        // Oculto hasta llegar a la última fase (Reciclar)
        marcadorObj.SetActive(false);
    }

    private void ActivarGuiaRecicladora()
    {
        Recicladora recicladora = FindAnyObjectByType<Recicladora>();
        if (recicladora == null) return;

        if (marcadorRecicladora != null)
        {
            marcadorRecicladora.gameObject.SetActive(true);
        }

        PlayerRadar radar = FindAnyObjectByType<PlayerRadar>();
        if (radar == null)
        {
            radar = gameObject.AddComponent<PlayerRadar>();
        }
        radar.ActivarPingRecicladora(recicladora.transform);
    }

    private void ActualizarMarcadorRecicladora()
    {
        if (marcadorRecicladora == null || !marcadorRecicladora.gameObject.activeSelf) return;

        bool esFaseReciclar = faseActual == FaseTutorial.Reciclar;
        float velBob = esFaseReciclar ? 5.5f : 2.8f;
        float ampBob = esFaseReciclar ? 0.45f : 0.22f;
        marcadorRecicladora.position = posBaseMarcador + Vector3.up * (Mathf.Sin(Time.time * velBob) * ampBob);

        float escala = esFaseReciclar ? 1.18f + Mathf.Sin(Time.time * 6f) * 0.08f : 0.92f;
        marcadorRecicladora.localScale = Vector3.one * escala;

        if (textoMarcadorRecicladora != null)
        {
            textoMarcadorRecicladora.color = esFaseReciclar
                ? new Color(0.50f, 1.0f, 0.86f, 1f)
                : new Color(0.36f, 0.88f, 1.0f, 0.82f);
        }

        Camera cam = Camera.main ?? FindAnyObjectByType<Camera>();
        if (cam != null)
        {
            marcadorRecicladora.rotation = Quaternion.LookRotation(cam.transform.forward, cam.transform.up);
        }
    }
}
