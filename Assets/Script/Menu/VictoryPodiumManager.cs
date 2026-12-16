using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Pantalla de victoria épica con podio 3D real usando los modelos de los jugadores,
/// animación de celebración, confeti y cámara dedicada.
/// </summary>
public class VictoryPodiumManager : MonoBehaviour
{
    public struct EntradaPodio
    {
        public int playerIndex;
        public int puntos;
        public int puesto; // 0 = 1º, 1 = 2º, etc.
        public Player_Movement jugadorOrigen;
    }

    private static VictoryPodiumManager instancia;
    public static bool EstaActivo => instancia != null;
    private static readonly Vector3 OrigenEscenario = new Vector3(0f, -220f, 0f);

    private Camera podiumCamera;
    private Vector3 camPosInicio;
    private Vector3 camPosFin;
    private float tiempoAnim;

    private readonly List<Transform> botsPodio = new List<Transform>();
    private readonly List<Vector3> posBaseBots = new List<Vector3>();
    private readonly List<int> puestosBots = new List<int>();
    private readonly List<Transform> confetis = new List<Transform>();
    private readonly List<Vector3> velConfetis = new List<Vector3>();
    private readonly List<Material> materialesCreados = new List<Material>();

    private GameObject canvasObj;
    private Button btnReiniciar;
    private System.Action onReiniciar;
    private System.Action onMenuPrincipal;

    public static void MostrarPodio(List<int> jugadoresActivos, System.Action accionReiniciar, System.Action accionMenu)
    {
        if (instancia != null) Destroy(instancia.gameObject);

        GameObject go = new GameObject("VictoryPodium_Stage");
        instancia = go.AddComponent<VictoryPodiumManager>();
        instancia.Inicializar(jugadoresActivos, accionReiniciar, accionMenu);
    }

    private void OnDestroy()
    {
        if (instancia == this) instancia = null;
        for (int i = 0; i < materialesCreados.Count; i++)
        {
            if (materialesCreados[i] != null) Destroy(materialesCreados[i]);
        }
    }

    private void Inicializar(List<int> jugadoresActivos, System.Action accionReiniciar, System.Action accionMenu)
    {
        onReiniciar = accionReiniciar;
        onMenuPrincipal = accionMenu;
        transform.position = OrigenEscenario;

        // Desactivar cámaras de gameplay y split screen para mostrar el podio a pantalla completa
        DynamicSplitScreen split = FindAnyObjectByType<DynamicSplitScreen>();
        if (split != null) split.enabled = false;

        foreach (Camera c in FindObjectsByType<Camera>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            c.enabled = false;
        }

        // Ocultar HUDs de puntuación, radar y mensajes para que solo se vea el Podio 3D
        foreach (Canvas c in FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            if (c.GetComponentInParent<ScreenTransitionOverlay>() != null) continue;
            if (c.GetComponentInParent<AdminDebugConsole>() != null) continue;
            c.enabled = false;
        }

        // Ordenar jugadores por puntuación descendente
        Player_Movement[] todosJugadores = FindObjectsByType<Player_Movement>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        List<EntradaPodio> ranking = new List<EntradaPodio>();
        foreach (int idx in jugadoresActivos)
        {
            Player_Movement origen = null;
            foreach (Player_Movement pm in todosJugadores)
            {
                if (pm.PlayerIndex == idx) { origen = pm; break; }
            }
            ranking.Add(new EntradaPodio
            {
                playerIndex = idx,
                puntos = GestorPuntos.GetPuntosJugador(idx),
                jugadorOrigen = origen
            });
        }

        ranking.Sort((a, b) =>
        {
            int cmp = b.puntos.CompareTo(a.puntos);
            return cmp != 0 ? cmp : a.playerIndex.CompareTo(b.playerIndex);
        });

        // Asignar puestos respetando empates
        for (int i = 0; i < ranking.Count; i++)
        {
            EntradaPodio e = ranking[i];
            e.puesto = (i > 0 && ranking[i].puntos == ranking[i - 1].puntos) ? ranking[i - 1].puesto : i;
            ranking[i] = e;
        }

        ConstruirEscenario3D(ranking);
        ConstruirConfeti();
        ConstruirCamara();
        ConstruirUI(ranking);
    }

    private void ConstruirEscenario3D(List<EntradaPodio> ranking)
    {
        Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

        Material matSuelo = CrearMat(lit, new Color(0.05f, 0.11f, 0.20f), 0.25f, 0.65f);
        Material matFondo = CrearMat(lit, new Color(0.03f, 0.08f, 0.16f), 0.1f, 0.2f);
        Material matOro = CrearMat(lit, new Color(1.00f, 0.78f, 0.14f), 0.65f, 0.80f, new Color(0.35f, 0.24f, 0.02f));
        Material matPlata = CrearMat(lit, new Color(0.76f, 0.82f, 0.90f), 0.55f, 0.75f);
        Material matBronce = CrearMat(lit, new Color(0.80f, 0.46f, 0.22f), 0.45f, 0.65f);
        Material matCuarto = CrearMat(lit, new Color(0.24f, 0.34f, 0.46f), 0.25f, 0.45f);

        // Suelo y fondo del estudio
        CrearBloque("Podium_Floor", new Vector3(0f, -0.25f, 0f), new Vector3(26f, 0.5f, 18f), matSuelo);
        CrearBloque("Podium_Backdrop", new Vector3(0f, 5.5f, 5.5f), new Vector3(28f, 13f, 0.5f), matFondo);

        // Iluminación dramática
        GameObject keyLightObj = new GameObject("Podium_KeyLight");
        keyLightObj.transform.SetParent(transform, false);
        keyLightObj.transform.localPosition = new Vector3(0f, 7f, -4.5f);
        keyLightObj.transform.localRotation = Quaternion.Euler(40f, 0f, 0f);
        Light keyLight = keyLightObj.AddComponent<Light>();
        keyLight.type = LightType.Directional;
        keyLight.color = new Color(1f, 0.96f, 0.88f);
        keyLight.intensity = 1.45f;

        GameObject spotObj = new GameObject("Podium_ChampionSpotlight");
        spotObj.transform.SetParent(transform, false);
        spotObj.transform.localPosition = new Vector3(0f, 7.5f, -1.5f);
        spotObj.transform.localRotation = Quaternion.Euler(78f, 0f, 0f);
        Light spot = spotObj.AddComponent<Light>();
        spot.type = LightType.Spot;
        spot.spotAngle = 48f;
        spot.range = 16f;
        spot.intensity = 18f;
        spot.color = new Color(1.0f, 0.92f, 0.65f);

        // Posiciones X simétricas y centradas en 0 según la cantidad real de jugadores (1, 2, 3 o 4)
        int cantidad = Mathf.Clamp(ranking.Count, 1, 4);
        float[] posX = ObtenerPosicionesXCentradas(cantidad);
        float[] alturas = { 2.15f, 1.35f, 0.90f, 0.45f };
        Material[] mats = { matOro, matPlata, matBronce, matCuarto };
        string[] etiquetas = { "1ST", "2ND", "3RD", "4TH" };

        spotObj.transform.localPosition = new Vector3(posX[0], 7.5f, -1.5f);

        for (int i = 0; i < cantidad; i++)
        {
            EntradaPodio e = ranking[i];
            int slotVisual = i;
            float altura = alturas[Mathf.Clamp(e.puesto, 0, 3)];
            Material matPedestal = mats[Mathf.Clamp(e.puesto, 0, 3)];

            // Pedestal
            CrearBloque($"Pedestal_{i + 1}", new Vector3(posX[slotVisual], altura * 0.5f, 0f), new Vector3(2.25f, altura, 2.25f), matPedestal);

            // Placa frontal con puesto + puntuación
            GameObject placa = new GameObject($"Placa_P{e.playerIndex + 1}");
            placa.transform.SetParent(transform, false);
            placa.transform.localPosition = new Vector3(posX[slotVisual], altura * 0.52f, -1.16f);
            TextMeshPro tmp = placa.AddComponent<TextMeshPro>();
            UIFontTheme.AplicarFuenteTitulo(tmp);
            tmp.text = $"{etiquetas[Mathf.Clamp(e.puesto, 0, 3)]}\n<size=65%>P{e.playerIndex + 1} · {e.puntos} PTS</size>";
            tmp.fontSize = 4.2f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            tmp.GetComponent<RectTransform>().sizeDelta = new Vector2(4.2f, 2.2f);

            // Clonar robot real del jugador sobre el pedestal
            Vector3 posBot = new Vector3(posX[slotVisual], altura, 0f);
            Transform bot = ClonarVisualJugador(e.jugadorOrigen, e.playerIndex, posBot);
            botsPodio.Add(bot);
            posBaseBots.Add(bot.localPosition);
            puestosBots.Add(e.puesto);
        }
    }

    private static float[] ObtenerPosicionesXCentradas(int cantidad)
    {
        return cantidad switch
        {
            1 => new[] { 0f },
            2 => new[] { -1.50f, 1.50f },
            3 => new[] { 0f, -2.75f, 2.75f },
            _ => new[] { -1.35f, -4.05f, 1.35f, 4.05f } // 4 jugadores centrados simétricamente alrededor de X=0
        };
    }

    private Transform ClonarVisualJugador(Player_Movement origen, int playerIndex, Vector3 localPos)
    {
        GameObject contenedor = new GameObject($"Podium_Bot_P{playerIndex + 1}");
        contenedor.transform.SetParent(transform, false);
        contenedor.transform.localPosition = localPos;
        contenedor.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);

        if (origen != null)
        {
            GameObject clon = Instantiate(origen.gameObject, contenedor.transform, false);
            clon.name = "BotVisual";
            clon.transform.localPosition = Vector3.zero;
            clon.transform.localRotation = Quaternion.identity;
            clon.transform.localScale = Vector3.one * 1.15f;

            // Eliminar scripts de gameplay, físicas y colisiones del clon
            foreach (MonoBehaviour mb in clon.GetComponentsInChildren<MonoBehaviour>(true))
            {
                DestroyImmediate(mb);
            }
            foreach (Collider col in clon.GetComponentsInChildren<Collider>(true))
            {
                DestroyImmediate(col);
            }
            foreach (Rigidbody rb in clon.GetComponentsInChildren<Rigidbody>(true))
            {
                DestroyImmediate(rb);
            }

            // Ocultar anillos/canvas auxiliares heredados del gameplay
            string[] ocultar = { "BaseColorCircle", "ParryCooldownCircle", "EscudoParry", "Particulas_Pickup_Leves", "Luz_Pickup_LED" };
            foreach (string n in ocultar)
            {
                Transform t = clon.transform.Find(n);
                if (t != null) t.gameObject.SetActive(false);
            }
        }
        else
        {
            GameObject cubo = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            cubo.transform.SetParent(contenedor.transform, false);
            cubo.transform.localPosition = Vector3.up;
            DestroyImmediate(cubo.GetComponent<Collider>());
        }

        return contenedor.transform;
    }

    private void ConstruirConfeti()
    {
        Shader unlit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Color[] colores =
        {
            new Color(1.0f, 0.84f, 0.20f),
            new Color(0.28f, 0.90f, 1.0f),
            new Color(1.0f, 0.35f, 0.72f),
            new Color(0.40f, 1.0f, 0.45f)
        };

        Material[] mats = new Material[colores.Length];
        for (int i = 0; i < colores.Length; i++)
        {
            mats[i] = CrearMat(unlit, colores[i], 0.1f, 0.5f, colores[i] * 0.5f);
        }

        for (int i = 0; i < 42; i++)
        {
            GameObject c = GameObject.CreatePrimitive(PrimitiveType.Cube);
            c.name = $"Confetti_{i}";
            c.transform.SetParent(transform, false);
            DestroyImmediate(c.GetComponent<Collider>());
            c.transform.localPosition = new Vector3(Random.Range(-6.5f, 6.5f), Random.Range(2.5f, 8.5f), Random.Range(-2.5f, 2.5f));
            c.transform.localScale = new Vector3(0.16f, 0.04f, 0.24f);
            c.transform.localRotation = Random.rotation;

            Renderer r = c.GetComponent<Renderer>();
            if (r != null) r.sharedMaterial = mats[i % mats.Length];

            confetis.Add(c.transform);
            velConfetis.Add(new Vector3(Random.Range(-0.6f, 0.6f), Random.Range(-2.4f, -1.2f), Random.Range(-0.4f, 0.4f)));
        }
    }

    private void ConstruirCamara()
    {
        GameObject camObj = new GameObject("Podium_Camera");
        camObj.transform.SetParent(transform, false);
        camPosInicio = new Vector3(0f, 4.5f, -12.2f);
        camPosFin = new Vector3(0f, 3.1f, -9.4f);
        camObj.transform.localPosition = camPosInicio;
        camObj.transform.LookAt(OrigenEscenario + new Vector3(0f, 2.0f, 0f));

        podiumCamera = camObj.AddComponent<Camera>();
        podiumCamera.depth = 60;
        podiumCamera.clearFlags = CameraClearFlags.SolidColor;
        podiumCamera.backgroundColor = new Color(0.03f, 0.08f, 0.16f, 1f);
        podiumCamera.fieldOfView = 46f;
    }

    private void ConstruirUI(List<EntradaPodio> ranking)
    {
        canvasObj = new GameObject("Canvas_VictoryPodium", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasObj.transform.SetParent(transform, false);
        Canvas canvas = canvasObj.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1100;

        CanvasScaler scaler = canvasObj.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        // Título superior
        GameObject titObj = new GameObject("Titulo_Podio", typeof(RectTransform), typeof(TextMeshProUGUI));
        titObj.transform.SetParent(canvasObj.transform, false);
        RectTransform trt = titObj.GetComponent<RectTransform>();
        trt.anchorMin = new Vector2(0.5f, 1f);
        trt.anchorMax = new Vector2(0.5f, 1f);
        trt.pivot = new Vector2(0.5f, 1f);
        trt.anchoredPosition = new Vector2(0f, -26f);
        trt.sizeDelta = new Vector2(1200f, 110f);

        TextMeshProUGUI titTmp = titObj.GetComponent<TextMeshProUGUI>();
        UIFontTheme.AplicarFuenteTitulo(titTmp);

        bool empate = ranking.Count >= 2 && ranking[0].puntos == ranking[1].puntos;
        if (empate)
        {
            titTmp.text = "<color=#FFD166><b>TIE FOR 1ST PLACE!</b></color>";
        }
        else if (ranking.Count > 0)
        {
            Color cWin = Player_Movement.DefaultPlayerColors[Mathf.Clamp(ranking[0].playerIndex, 0, 3)];
            string hex = ColorUtility.ToHtmlStringRGB(cWin);
            titTmp.text = $"<color=#{hex}><b>PLAYER {ranking[0].playerIndex + 1} IS THE CHAMPION!</b></color>";
        }
        titTmp.fontSize = 54;
        titTmp.alignment = TextAlignmentOptions.Center;
        titTmp.outlineWidth = 0.22f;
        titTmp.outlineColor = new Color32(10, 14, 24, 255);

        // Botones inferiores
        Sprite pildora = UIRoundedHelper.ObtenerSpritePildora();
        btnReiniciar = CrearBoton("Btn_PlayAgain", canvasObj.transform, new Vector2(-175f, 52f), "PLAY AGAIN",
            new Color(0.11f, 0.68f, 0.62f), pildora, () =>
            {
                if (canvasObj != null) canvasObj.SetActive(false);
                onReiniciar?.Invoke();
            });
        Button btnMenu = CrearBoton("Btn_MainMenu", canvasObj.transform, new Vector2(175f, 52f), "MAIN MENU",
            new Color(0.16f, 0.36f, 0.56f), pildora, () => onMenuPrincipal?.Invoke());

        Navigation navPlay = new Navigation { mode = Navigation.Mode.Explicit, selectOnRight = btnMenu };
        btnReiniciar.navigation = navPlay;
        Navigation navMenu = new Navigation { mode = Navigation.Mode.Explicit, selectOnLeft = btnReiniciar };
        btnMenu.navigation = navMenu;

        UIButtonFocusTint.AplicarATodosLosBotonesEscena();

        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
            EventSystem.current.SetSelectedGameObject(btnReiniciar.gameObject);
        }
    }

    private void Update()
    {
        float dt = Time.unscaledDeltaTime;
        tiempoAnim += dt;

        // Zoom suave de cámara hacia el podio
        if (podiumCamera != null)
        {
            float u = Mathf.Clamp01(tiempoAnim / 1.4f);
            float ease = 1f - Mathf.Pow(1f - u, 3f);
            podiumCamera.transform.localPosition = Vector3.Lerp(camPosInicio, camPosFin, ease);
            podiumCamera.transform.LookAt(OrigenEscenario + new Vector3(0f, 2.0f, 0f));
        }

        // Animación de los robots en el podio (saltos de celebración para el 1º, idle para el resto)
        for (int i = 0; i < botsPodio.Count; i++)
        {
            if (botsPodio[i] == null) continue;
            if (puestosBots[i] == 0)
            {
                float salto = Mathf.Abs(Mathf.Sin(tiempoAnim * 4.2f)) * 0.42f;
                float giro = Mathf.Sin(tiempoAnim * 2.1f) * 18f;
                botsPodio[i].localPosition = posBaseBots[i] + Vector3.up * salto;
                botsPodio[i].localRotation = Quaternion.Euler(0f, 180f + giro, 0f);
            }
            else
            {
                float bob = Mathf.Sin(tiempoAnim * 2.4f + i) * 0.04f;
                botsPodio[i].localPosition = posBaseBots[i] + Vector3.up * bob;
            }
        }

        // Confeti cayendo
        for (int i = 0; i < confetis.Count; i++)
        {
            Transform c = confetis[i];
            if (c == null) continue;
            c.localPosition += velConfetis[i] * dt;
            c.Rotate(new Vector3(140f, 200f, 95f) * dt, Space.Self);
            if (c.localPosition.y < 0.1f)
            {
                c.localPosition = new Vector3(Random.Range(-6.5f, 6.5f), Random.Range(6.5f, 9.0f), Random.Range(-2.5f, 2.5f));
            }
        }
    }

    private GameObject CrearBloque(string nombre, Vector3 localPos, Vector3 escala, Material mat)
    {
        GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
        obj.name = nombre;
        obj.transform.SetParent(transform, false);
        obj.transform.localPosition = localPos;
        obj.transform.localScale = escala;
        DestroyImmediate(obj.GetComponent<Collider>());
        Renderer r = obj.GetComponent<Renderer>();
        if (r != null && mat != null) r.sharedMaterial = mat;
        return obj;
    }

    private Material CrearMat(Shader sh, Color col, float metallic, float smoothness, Color? emision = null)
    {
        Material m = new Material(sh);
        m.SetColor("_BaseColor", col);
        m.SetColor("_Color", col);
        m.SetFloat("_Metallic", metallic);
        m.SetFloat("_Smoothness", smoothness);
        m.SetFloat("_Glossiness", smoothness);
        if (emision.HasValue)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", emision.Value);
        }
        materialesCreados.Add(m);
        return m;
    }

    private static Button CrearBoton(string nombre, Transform parent, Vector2 pos, string texto, Color colorFondo, Sprite sprite, UnityEngine.Events.UnityAction onClick)
    {
        GameObject obj = new GameObject(nombre, typeof(RectTransform), typeof(Image), typeof(Button));
        obj.transform.SetParent(parent, false);
        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0f);
        rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(280f, 64f);

        Image img = obj.GetComponent<Image>();
        img.sprite = sprite;
        img.type = Image.Type.Sliced;
        img.color = colorFondo;

        Button btn = obj.GetComponent<Button>();
        btn.onClick.AddListener(onClick);

        GameObject txtObj = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        txtObj.transform.SetParent(obj.transform, false);
        RectTransform trt = txtObj.GetComponent<RectTransform>();
        trt.anchorMin = Vector2.zero;
        trt.anchorMax = Vector2.one;
        trt.offsetMin = Vector2.zero;
        trt.offsetMax = Vector2.zero;

        TextMeshProUGUI tmp = txtObj.GetComponent<TextMeshProUGUI>();
        UIFontTheme.AplicarFuenteTexto(tmp);
        tmp.text = texto;
        tmp.fontSize = 24;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;

        return btn;
    }
}
