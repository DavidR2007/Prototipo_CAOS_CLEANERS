using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public enum ChaosPowerUpType
{
    TurboSpeed,
    ScrapMagnet,
    GiantTitan,
    Shockwave,
    CryoFreeze
}

/// <summary>
/// Gestor de Chaos Mode: spawnea Power-Ups locos periódicamente en los mapas de partida.
/// </summary>
public class ChaosModeManager : MonoBehaviour
{
    public static ChaosModeManager Instance { get; private set; }

    private static bool hookRegistrado;

    [Header("Ritmo de Power-Ups")]
    [SerializeField] private float intervaloSpawn = 7.5f;
    [SerializeField] private int maxPowerUpsEnMapa = 3;

    private readonly List<GameObject> powerUpsActivos = new List<GameObject>();
    private readonly List<Vector3> puntosSpawnValidos = new List<Vector3>();
    private TMP_Text bannerAnuncio;
    private Coroutine rutinaAnuncio;
    private Coroutine rutinaSpawn;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void RegistrarInicioEscena()
    {
        if (hookRegistrado) return;
        hookRegistrado = true;
        SceneManager.sceneLoaded += OnSceneLoaded;
        IntentarIniciarEnEscena(SceneManager.GetActiveScene().name);
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        IntentarIniciarEnEscena(scene.name);
    }

    private static void IntentarIniciarEnEscena(string sceneName)
    {
        if (!GameSessionConfig.ChaosMode) return;
        if (!EsEscenaDePartida(sceneName)) return;
        ActivarEnEscenaActual();
    }

    private static bool EsEscenaDePartida(string sceneName)
    {
        return sceneName.Equals("map_1", System.StringComparison.OrdinalIgnoreCase) ||
               sceneName.Equals("map_2", System.StringComparison.OrdinalIgnoreCase) ||
               sceneName.Equals("map_3", System.StringComparison.OrdinalIgnoreCase) ||
               sceneName.Equals("MAIN", System.StringComparison.OrdinalIgnoreCase);
    }

    public static void ActivarEnEscenaActual()
    {
        if (Instance != null) return;
        GameObject go = new GameObject("ChaosMode_Manager");
        go.AddComponent<ChaosModeManager>();
    }

    public static void DesactivarEnEscenaActual()
    {
        if (Instance == null) return;
        Destroy(Instance.gameObject);
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        ConstruirBannerAnuncio();
    }

    private void Start()
    {
        RecopilarPuntosSpawn();
        MostrarAnuncio("<color=#FF6BFF><b>CHAOS MODE ACTIVE!</b></color>  <size=22>Grab wild power-ups!</size>", 3.0f);
        rutinaSpawn = StartCoroutine(RutinaSpawn());
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
        for (int i = 0; i < powerUpsActivos.Count; i++)
        {
            if (powerUpsActivos[i] != null) Destroy(powerUpsActivos[i]);
        }
    }

    private IEnumerator RutinaSpawn()
    {
        yield return new WaitForSeconds(3.5f);
        WaitForSeconds espera = new WaitForSeconds(intervaloSpawn);

        while (true)
        {
            powerUpsActivos.RemoveAll(p => p == null);
            if (powerUpsActivos.Count < maxPowerUpsEnMapa)
            {
                SpawnPowerUpAleatorio();
            }
            yield return espera;
        }
    }

    public void SpawnPowerUpAleatorio()
    {
        if (puntosSpawnValidos.Count == 0) RecopilarPuntosSpawn();
        if (puntosSpawnValidos.Count == 0) return;

        Vector3 basePos = puntosSpawnValidos[Random.Range(0, puntosSpawnValidos.Count)];
        Vector3 pos = basePos + new Vector3(Random.Range(-1.8f, 1.8f), 1.15f, Random.Range(-1.8f, 1.8f));

        // Verificar que hay suelo debajo y no un DeadZone
        if (Physics.Raycast(pos + Vector3.up * 2f, Vector3.down, out RaycastHit hit, 6f, ~0, QueryTriggerInteraction.Collide))
        {
            if (hit.collider.GetComponent<DeadZone>() != null) pos = basePos + Vector3.up * 1.15f;
            else pos = hit.point + Vector3.up * 1.15f;
        }

        ChaosPowerUpType tipo = (ChaosPowerUpType)Random.Range(0, 5);
        GameObject orb = CrearPowerUpVisual(tipo, pos);
        powerUpsActivos.Add(orb);
    }

    private void RecopilarPuntosSpawn()
    {
        puntosSpawnValidos.Clear();

        Trash_Spawn[] spawners = FindObjectsByType<Trash_Spawn>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        foreach (Trash_Spawn sp in spawners)
        {
            puntosSpawnValidos.Add(sp.transform.position);
        }

        if (puntosSpawnValidos.Count == 0)
        {
            Player_Movement[] jugadores = FindObjectsByType<Player_Movement>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            foreach (Player_Movement j in jugadores)
            {
                puntosSpawnValidos.Add(j.transform.position);
            }
        }
    }

    private GameObject CrearPowerUpVisual(ChaosPowerUpType tipo, Vector3 pos)
    {
        GetInfoPowerUp(tipo, out string nombreCorto, out Color color);

        GameObject go = new GameObject($"ChaosPowerUp_{tipo}");
        go.transform.position = pos;

        SphereCollider col = go.AddComponent<SphereCollider>();
        col.isTrigger = true;
        col.radius = 1.15f;

        GameObject modeloRoot = new GameObject("Modelo_PowerUp");
        modeloRoot.transform.SetParent(go.transform, false);
        ChaosPowerUpModel.PartesAnimables partes = ChaosPowerUpModel.Construir(modeloRoot.transform, color, alturaSobreSuelo: 1.15f);

        // Desacoplar Ground_Beacon para que quede fijo en el suelo mientras el cristal flota
        Vector3 posBeacon = Vector3.zero;
        if (partes.aroSuelo != null)
        {
            partes.aroSuelo.SetParent(go.transform, false);
            posBeacon = partes.aroSuelo.localPosition;
        }

        // Etiqueta flotante
        GameObject lblObj = new GameObject("Label");
        lblObj.transform.SetParent(go.transform, false);
        lblObj.transform.localPosition = Vector3.up * 1.45f;
        TextMeshPro tmp = lblObj.AddComponent<TextMeshPro>();
        UIFontTheme.AplicarFuenteTitulo(tmp);
        tmp.text = nombreCorto;
        tmp.fontSize = 4.5f;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = color;
        tmp.GetComponent<RectTransform>().sizeDelta = new Vector2(8f, 2f);

        ChaosPowerUpPickup pickup = go.AddComponent<ChaosPowerUpPickup>();
        pickup.Inicializar(tipo, this, modeloRoot.transform, partes, lblObj.transform, posBeacon);
        return go;
    }

    public void AplicarPowerUp(ChaosPowerUpType tipo, Player_Movement receptor)
    {
        if (receptor == null) return;

        GetInfoPowerUp(tipo, out string nombreCorto, out Color color);
        string hex = ColorUtility.ToHtmlStringRGB(color);
        MostrarAnuncio($"<color=#{hex}><b>P{receptor.PlayerIndex + 1} GOT {nombreCorto}!</b></color>", 2.6f);

        switch (tipo)
        {
            case ChaosPowerUpType.TurboSpeed:
                StartCoroutine(RutinaTurbo(receptor, 7f));
                break;
            case ChaosPowerUpType.ScrapMagnet:
                StartCoroutine(RutinaIman(receptor, 8f));
                break;
            case ChaosPowerUpType.GiantTitan:
                StartCoroutine(RutinaTitan(receptor, 8f));
                break;
            case ChaosPowerUpType.Shockwave:
                EjecutarOndaDeChoque(receptor);
                break;
            case ChaosPowerUpType.CryoFreeze:
                StartCoroutine(RutinaCongelarRivales(receptor, 4f));
                break;
        }
    }

    private IEnumerator RutinaTurbo(Player_Movement player, float duracion)
    {
        if (player == null) yield break;
        player.MultiplicadorVelocidadExterno = 1.65f;
        yield return new WaitForSeconds(duracion);
        if (player != null) player.MultiplicadorVelocidadExterno = 1f;
    }

    private IEnumerator RutinaIman(Player_Movement player, float duracion)
    {
        if (player == null) yield break;
        Player_TrashCollector collector = player.GetComponent<Player_TrashCollector>();
        float t = 0f;
        const float radioIman = 13.0f;
        const float velocidadIman = 17.5f;

        while (t < duracion && player != null)
        {
            float dt = Time.deltaTime;
            t += dt;
            Vector3 destino = player.transform.position + Vector3.up * 0.45f;
            Trash[] basuras = FindObjectsByType<Trash>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);

            foreach (Trash b in basuras)
            {
                if (b == null) continue;
                if (collector != null && !collector.IgnorarRequisitoCarga && collector.ChatarraPendiente < b.cargaMinimaRequerida)
                {
                    continue;
                }

                Renderer rend = b.GetComponentInChildren<Renderer>();
                Vector3 posBasura = rend != null ? rend.bounds.center : b.transform.position;
                Vector3 dir = destino - posBasura;
                float dist = dir.magnitude;

                if (dist < radioIman)
                {
                    Rigidbody rbTrash = b.GetComponent<Rigidbody>() ?? b.GetComponentInParent<Rigidbody>();
                    if (rbTrash != null)
                    {
                        rbTrash.useGravity = false;
                        rbTrash.linearVelocity = Vector3.zero;
                        rbTrash.angularVelocity = Vector3.zero;
                    }

                    // Desactivar colliders sólidos temporalmente para que no rebote contra el robot ni el suelo
                    foreach (Collider col in b.GetComponentsInChildren<Collider>())
                    {
                        if (!col.isTrigger) col.enabled = false;
                    }

                    float paso = velocidadIman * dt;
                    b.transform.position += dir.normalized * Mathf.Min(paso, dist);
                }
            }
            yield return null;
        }
    }

    private IEnumerator RutinaTitan(Player_Movement player, float duracion)
    {
        if (player == null) yield break;
        Vector3 escalaOrig = player.transform.localScale;
        Player_TrashCollector collector = player.GetComponent<Player_TrashCollector>();
        player.transform.localScale = escalaOrig * 1.45f;
        if (collector != null) collector.IgnorarRequisitoCarga = true;

        yield return new WaitForSeconds(duracion);

        if (player != null) player.transform.localScale = escalaOrig;
        if (collector != null) collector.IgnorarRequisitoCarga = false;
    }

    private void EjecutarOndaDeChoque(Player_Movement origen)
    {
        Player_Movement[] jugadores = FindObjectsByType<Player_Movement>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        foreach (Player_Movement rival in jugadores)
        {
            if (rival == null || rival == origen) continue;
            Vector3 diff = rival.transform.position - origen.transform.position;
            diff.y = 0f;
            if (diff.magnitude <= 10.5f)
            {
                Vector3 dir = diff.sqrMagnitude > 0.01f ? diff.normalized : Vector3.forward;
                rival.AplicarImpulso(dir * 22f + Vector3.up * 4f);
                rival.AplicarAturdimiento(0.85f);

                Player_TrashCollector col = rival.GetComponent<Player_TrashCollector>();
                if (col != null) col.SoltarChatarraPorRobo(0.35f, dir);
            }
        }
    }

    private IEnumerator RutinaCongelarRivales(Player_Movement origen, float duracion)
    {
        Player_Movement[] jugadores = FindObjectsByType<Player_Movement>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        List<Player_Movement> afectados = new List<Player_Movement>();
        foreach (Player_Movement rival in jugadores)
        {
            if (rival != null && rival != origen)
            {
                rival.MultiplicadorVelocidadExterno = 0.35f;
                afectados.Add(rival);
            }
        }

        yield return new WaitForSeconds(duracion);

        foreach (Player_Movement r in afectados)
        {
            if (r != null) r.MultiplicadorVelocidadExterno = 1f;
        }
    }

    public static void GetInfoPowerUp(ChaosPowerUpType tipo, out string nombre, out Color color)
    {
        switch (tipo)
        {
            case ChaosPowerUpType.TurboSpeed:
                nombre = "TURBO MOP";
                color = new Color(1.00f, 0.88f, 0.20f);
                break;
            case ChaosPowerUpType.ScrapMagnet:
                nombre = "MEGA MAGNET";
                color = new Color(0.28f, 0.94f, 1.00f);
                break;
            case ChaosPowerUpType.GiantTitan:
                nombre = "GIANT TITAN";
                color = new Color(1.00f, 0.54f, 0.14f);
                break;
            case ChaosPowerUpType.Shockwave:
                nombre = "SHOCKWAVE";
                color = new Color(1.00f, 0.28f, 0.36f);
                break;
            default:
                nombre = "CRYO BLAST";
                color = new Color(0.45f, 0.72f, 1.00f);
                break;
        }
    }

    private void ConstruirBannerAnuncio()
    {
        GameObject cObj = new GameObject("Canvas_ChaosAnuncio", typeof(Canvas), typeof(UnityEngine.UI.CanvasScaler));
        cObj.transform.SetParent(transform, false);
        Canvas c = cObj.GetComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = 120;

        var scaler = cObj.GetComponent<UnityEngine.UI.CanvasScaler>();
        scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        GameObject txtObj = new GameObject("Texto_AnuncioChaos", typeof(RectTransform), typeof(TextMeshProUGUI));
        txtObj.transform.SetParent(cObj.transform, false);
        RectTransform rt = txtObj.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = new Vector2(1100f, 120f);

        bannerAnuncio = txtObj.GetComponent<TextMeshProUGUI>();
        UIFontTheme.AplicarFuenteTitulo(bannerAnuncio);
        bannerAnuncio.fontSize = 48;
        bannerAnuncio.alignment = TextAlignmentOptions.Center;
        bannerAnuncio.outlineWidth = 0.25f;
        bannerAnuncio.outlineColor = new Color32(10, 14, 24, 255);
        bannerAnuncio.raycastTarget = false;
        bannerAnuncio.gameObject.SetActive(false);
    }

    private void MostrarAnuncio(string mensaje, float duracion)
    {
        if (bannerAnuncio == null) return;
        if (rutinaAnuncio != null) StopCoroutine(rutinaAnuncio);
        rutinaAnuncio = StartCoroutine(RutinaAnuncio(mensaje, duracion));
    }

    private IEnumerator RutinaAnuncio(string mensaje, float duracion)
    {
        bannerAnuncio.text = mensaje;
        bannerAnuncio.gameObject.SetActive(true);
        RectTransform rt = bannerAnuncio.rectTransform;

        float tIn = 0f;
        while (tIn < 0.18f)
        {
            tIn += Time.deltaTime;
            float u = Mathf.Clamp01(tIn / 0.18f);
            float scale = Mathf.LerpUnclamped(0.65f, 1.08f, 1f - Mathf.Pow(1f - u, 3f));
            rt.localScale = Vector3.one * scale;
            bannerAnuncio.alpha = u;
            yield return null;
        }
        rt.localScale = Vector3.one;
        bannerAnuncio.alpha = 1f;

        yield return new WaitForSeconds(Mathf.Max(0.2f, duracion - 0.43f));

        float tOut = 0f;
        while (tOut < 0.25f)
        {
            tOut += Time.deltaTime;
            float u = Mathf.Clamp01(tOut / 0.25f);
            bannerAnuncio.alpha = 1f - u;
            rt.localScale = Vector3.one * Mathf.Lerp(1f, 0.9f, u);
            yield return null;
        }

        if (bannerAnuncio != null) bannerAnuncio.gameObject.SetActive(false);
    }
}

/// <summary>
/// Componente del ítem coleccionable en el mapa.
/// </summary>
public class ChaosPowerUpPickup : MonoBehaviour
{
    private ChaosPowerUpType tipo;
    private ChaosModeManager manager;
    private Transform cuerpoFlotante;
    private ChaosPowerUpModel.PartesAnimables partes;
    private Transform label;
    private Vector3 baseBeaconPos;
    private float fase;
    private bool recogido;

    public void Inicializar(ChaosPowerUpType t, ChaosModeManager m, Transform flotante, ChaosPowerUpModel.PartesAnimables p, Transform l, Vector3 beaconPos)
    {
        tipo = t;
        manager = m;
        cuerpoFlotante = flotante;
        partes = p;
        label = l;
        baseBeaconPos = beaconPos;
        fase = Random.Range(0f, Mathf.PI * 2f);
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        float tiempo = Time.time + fase;
        float bob = Mathf.Sin(tiempo * 3.0f) * 0.22f;

        if (cuerpoFlotante != null)
        {
            cuerpoFlotante.localPosition = Vector3.up * bob;
        }

        if (partes.nucleo != null)
        {
            partes.nucleo.Rotate(Vector3.up * (110f * dt), Space.Self);
        }

        if (partes.anilloA != null)
        {
            partes.anilloA.Rotate(new Vector3(45f, 120f, 30f) * dt, Space.Self);
        }

        if (partes.anilloB != null)
        {
            partes.anilloB.Rotate(new Vector3(-35f, -140f, 50f) * dt, Space.Self);
        }

        if (partes.grupoSatelites != null)
        {
            partes.grupoSatelites.Rotate(Vector3.up * (160f * dt), Space.Self);
        }

        if (partes.aroSuelo != null)
        {
            partes.aroSuelo.localPosition = baseBeaconPos;
            float pulso = 1.0f + Mathf.Sin(tiempo * 4.0f) * 0.08f;
            partes.aroSuelo.localScale = new Vector3(1.05f * pulso, 0.35f, 1.05f * pulso);
        }

        if (label != null)
        {
            label.localPosition = Vector3.up * (1.45f + bob);
            if (Camera.main != null) label.rotation = Camera.main.transform.rotation;
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (recogido) return;
        Player_Movement mov = other.GetComponentInParent<Player_Movement>();
        if (mov == null) return;

        recogido = true;
        AudioManager.ReproducirSFX(AudioManager.TipoSFX.Recoger);
        if (manager != null) manager.AplicarPowerUp(tipo, mov);
        Destroy(gameObject);
    }
}
