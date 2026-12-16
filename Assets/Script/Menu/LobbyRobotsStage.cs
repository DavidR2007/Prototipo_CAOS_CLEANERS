using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// Escenario 3D del Lobby: muestra los 4 robots reales sobre pedestales luminosos
/// directamente con cámara 3D (sin RenderTexture) y normaliza su tamaño/centro para que siempre se vean bien.
/// </summary>
public class LobbyRobotsStage : MonoBehaviour
{
    private static readonly Vector3 OrigenEscenario = new Vector3(0f, -180f, 0f);

    private Camera stageCamera;
    public Camera StageCamera => stageCamera;
    private readonly Transform[] bots = new Transform[4];
    private readonly Vector3[] posBase = new Vector3[4];
    private readonly Vector3[] posFrentePedestal = new Vector3[4];
    private readonly Material[] matsPedestal = new Material[4];
    private readonly Material[] matsOjos = new Material[4];
    private readonly bool[] estadosUnidos = new bool[4];
    private readonly bool[] estadosHover = new bool[4];
    private readonly List<Material> materialesCreados = new List<Material>();
    private float tiempo;

    public static LobbyRobotsStage Crear()
    {
        GameObject stageObj = new GameObject("LobbyRobots_3DStage");
        LobbyRobotsStage stage = stageObj.AddComponent<LobbyRobotsStage>();
        stage.Inicializar();
        return stage;
    }

    private void OnDestroy()
    {
        for (int i = 0; i < materialesCreados.Count; i++)
        {
            if (materialesCreados[i] != null) Destroy(materialesCreados[i]);
        }
    }

    public void SetHover(int index, bool hover)
    {
        if (index >= 0 && index < 4)
        {
            estadosHover[index] = hover;
        }
    }

    public Vector2 ObtenerViewportFrentePedestal(int index)
    {
        if (stageCamera == null || index < 0 || index >= 4)
        {
            return new Vector2(0.20f + index * 0.20f, 0.30f);
        }
        Vector3 vp = stageCamera.WorldToViewportPoint(posFrentePedestal[index]);
        return new Vector2(vp.x, vp.y);
    }

    public void ActualizarEstados(bool[] unidos)
    {
        if (unidos == null) return;
        for (int i = 0; i < 4 && i < unidos.Length; i++)
        {
            estadosUnidos[i] = unidos[i];
            if (matsPedestal[i] != null)
            {
                Color cPlayer = Player_Movement.DefaultPlayerColors[i];
                Color baseCol = unidos[i] ? cPlayer : new Color(0.12f, 0.22f, 0.34f);
                matsPedestal[i].SetColor("_BaseColor", baseCol);
                matsPedestal[i].SetColor("_Color", baseCol);
                matsPedestal[i].SetColor("_EmissionColor", unidos[i] ? cPlayer * 0.70f : Color.black);
            }
        }
    }

    private void Inicializar()
    {
        transform.position = OrigenEscenario;

        // Desactivar cámaras previas de la escena para que la cámara 3D del Lobby sea la principal
        foreach (Camera c in FindObjectsByType<Camera>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            c.enabled = false;
        }

        GameObject prefabRobot = ObtenerPrefabRobot();
        Shader lit = ObtenerShaderLitSeguro();

        // Luz direccional de estudio
        GameObject lightObj = new GameObject("LobbyStage_Light");
        lightObj.transform.SetParent(transform, false);
        lightObj.transform.localPosition = new Vector3(0f, 7f, -5f);
        lightObj.transform.localRotation = Quaternion.Euler(35f, 0f, 0f);
        Light l = lightObj.AddComponent<Light>();
        l.type = LightType.Directional;
        l.color = new Color(1f, 0.98f, 0.94f);
        l.intensity = 1.45f;

        // 4 pedestales alineados en el centro de la pantalla
        float[] posX = { -3.55f, -1.18f, 1.18f, 3.55f };
        for (int i = 0; i < 4; i++)
        {
            Material matPed = CrearMat(lit, new Color(0.12f, 0.22f, 0.34f), 0.45f, 0.75f, Color.black);
            matsPedestal[i] = matPed;

            GameObject ped = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ped.name = $"Lobby_Pedestal_P{i + 1}";
            ped.transform.SetParent(transform, false);
            ped.transform.localPosition = new Vector3(posX[i], 0.42f, 0f);
            ped.transform.localScale = new Vector3(1.60f, 0.42f, 1.60f);
            DestroyImmediate(ped.GetComponent<Collider>());
            ped.GetComponent<Renderer>().sharedMaterial = matPed;

            posFrentePedestal[i] = OrigenEscenario + new Vector3(posX[i], 0.22f, -0.85f);
            bots[i] = ClonarYNormalizarRobot(prefabRobot, i, new Vector3(posX[i], 0.84f, 0f));
            posBase[i] = bots[i].localPosition;
        }

        // Cámara dedicada con la distancia y encuadre originales
        GameObject camObj = new GameObject("LobbyStage_Camera");
        camObj.transform.SetParent(transform, false);
        camObj.transform.localPosition = new Vector3(0f, 2.35f, -8.8f);
        camObj.transform.LookAt(OrigenEscenario + new Vector3(0f, 1.05f, 0f));

        stageCamera = camObj.AddComponent<Camera>();
        stageCamera.depth = 5;
        stageCamera.clearFlags = CameraClearFlags.SolidColor;
        stageCamera.backgroundColor = new Color(0.05f, 0.20f, 0.34f, 1f);
        stageCamera.fieldOfView = 36f;
    }

    private Transform ClonarYNormalizarRobot(GameObject prefab, int playerIndex, Vector3 localPos)
    {
        GameObject cont = new GameObject($"Lobby_Bot_P{playerIndex + 1}");
        cont.transform.SetParent(transform, false);
        cont.transform.localPosition = localPos;
        cont.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);

        if (prefab != null)
        {
            GameObject clon = Instantiate(prefab, cont.transform, false);
            clon.name = "BotVisual";
            clon.transform.localPosition = Vector3.zero;
            clon.transform.localRotation = Quaternion.identity;

            foreach (MonoBehaviour mb in clon.GetComponentsInChildren<MonoBehaviour>(true)) DestroyImmediate(mb);
            foreach (Collider col in clon.GetComponentsInChildren<Collider>(true)) DestroyImmediate(col);
            foreach (Rigidbody rb in clon.GetComponentsInChildren<Rigidbody>(true)) DestroyImmediate(rb);

            string[] ocultar = { "BaseColorCircle", "ParryCooldownCircle", "EscudoParry", "Particulas_Pickup_Leves", "Luz_Pickup_LED" };
            foreach (string n in ocultar)
            {
                Transform t = clon.transform.Find(n);
                if (t != null) t.gameObject.SetActive(false);
            }

            // Material propio para los ojos (Ojo_Izquierdo / Ojo_Derecho) para iluminarlos en hover
            Shader shOjo = ObtenerShaderLitSeguro();
            Material matOjo = CrearMat(shOjo, new Color(0.24f, 0.80f, 0.92f), 0.1f, 0.9f, new Color(0.10f, 0.45f, 0.55f));
            matsOjos[playerIndex] = matOjo;
            foreach (Renderer r in clon.GetComponentsInChildren<Renderer>(true))
            {
                if (r.gameObject.name.IndexOf("Ojo", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                    r.gameObject.name.IndexOf("Eye", System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    r.sharedMaterial = matOjo;
                }
            }

            // Calcular bounds visibles reales para centrarlo en X/Z y apoyar sus pies en Y=0
            Renderer[] rends = clon.GetComponentsInChildren<Renderer>(false);
            if (rends.Length > 0)
            {
                Bounds bounds = rends[0].bounds;
                for (int r = 1; r < rends.Length; r++)
                {
                    bounds.Encapsulate(rends[r].bounds);
                }

                // Escalar solo en el Lobby a ~2.35m para que se vean grandes y claros sin tocar el gameplay
                float alturaActual = Mathf.Max(0.01f, bounds.size.y);
                float escalaLobby = 2.35f / alturaActual;
                clon.transform.localScale *= escalaLobby;

                bounds = rends[0].bounds;
                for (int r = 1; r < rends.Length; r++)
                {
                    bounds.Encapsulate(rends[r].bounds);
                }

                Vector3 centroPedestalMundo = cont.transform.position;
                Vector3 offset = new Vector3(
                    centroPedestalMundo.x - bounds.center.x,
                    centroPedestalMundo.y - bounds.min.y,
                    centroPedestalMundo.z - bounds.center.z
                );
                clon.transform.position += offset;
            }
        }
        else
        {
            GameObject cap = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            cap.transform.SetParent(cont.transform, false);
            cap.transform.localPosition = Vector3.up * 0.8f;
            DestroyImmediate(cap.GetComponent<Collider>());
        }

        return cont.transform;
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

    private static Shader ObtenerShaderLitSeguro()
    {
        Shader sh = Shader.Find("Universal Render Pipeline/Lit");
        if (sh != null) return sh;

        GameObject tmp = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Renderer r = tmp.GetComponent<Renderer>();
        Shader fallback = (r != null && r.sharedMaterial != null) ? r.sharedMaterial.shader : Shader.Find("Standard");
        DestroyImmediate(tmp);
        return fallback;
    }

    private static GameObject ObtenerPrefabRobot()
    {
        GameObject directo = Resources.Load<GameObject>("Robot/ChaosCleanerBot");
        if (directo != null) return directo;

        LobbyRobotConfig cfg = Resources.Load<LobbyRobotConfig>("UI/LobbyRobotConfig");
        if (cfg != null && cfg.robotPrefab != null) return cfg.robotPrefab;

#if UNITY_EDITOR
        return AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/Robot/ChaosCleanerBot.fbx");
#else
        return null;
#endif
    }

    private void Update()
    {
        float dt = Time.unscaledDeltaTime;
        tiempo += dt;

        for (int i = 0; i < 4; i++)
        {
            if (matsOjos[i] != null)
            {
                bool hover = estadosHover[i];
                bool unido = estadosUnidos[i];
                Color colBase = hover
                    ? new Color(0.75f, 0.99f, 1.0f)
                    : (unido ? new Color(0.35f, 0.95f, 1.0f) : new Color(0.18f, 0.55f, 0.68f));
                Color colEmision = hover
                    ? new Color(0.65f, 1.85f, 2.20f)
                    : (unido ? new Color(0.25f, 0.90f, 1.10f) : new Color(0.05f, 0.25f, 0.35f));

                Color actualBase = matsOjos[i].GetColor("_BaseColor");
                Color siguienteBase = Color.Lerp(actualBase, colBase, dt * 14f);
                matsOjos[i].SetColor("_BaseColor", siguienteBase);
                matsOjos[i].SetColor("_Color", siguienteBase);
                matsOjos[i].SetColor("_EmissionColor", Color.Lerp(matsOjos[i].GetColor("_EmissionColor"), colEmision, dt * 14f));
            }

            if (bots[i] == null) continue;
            if (estadosUnidos[i])
            {
                float salto = Mathf.Abs(Mathf.Sin(tiempo * 3.8f + i * 0.7f)) * 0.22f;
                float giro = Mathf.Sin(tiempo * 2.0f + i) * 16f;
                bots[i].localPosition = posBase[i] + Vector3.up * salto;
                bots[i].localRotation = Quaternion.Euler(0f, 180f + giro, 0f);
                bots[i].localScale = Vector3.Lerp(bots[i].localScale, Vector3.one * 1.04f, dt * 10f);
            }
            else
            {
                float bob = Mathf.Sin(tiempo * 1.8f + i) * 0.025f;
                bots[i].localPosition = posBase[i] + Vector3.up * bob;
                bots[i].localRotation = Quaternion.Slerp(bots[i].localRotation, Quaternion.Euler(0f, 180f, 0f), dt * 6f);
                bots[i].localScale = Vector3.Lerp(bots[i].localScale, Vector3.one * 0.95f, dt * 10f);
            }
        }
    }
}
