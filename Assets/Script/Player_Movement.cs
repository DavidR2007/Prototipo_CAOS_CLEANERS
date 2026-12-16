using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Controlador de movimiento para Chaos Cleaners.
/// Arquitectura escalable de 1 a 4 jugadores con soporte simultáneo de Teclado y Gamepads.
/// 
/// Buenas prácticas aplicadas:
/// - Físicas sólidas: Rigidbody con restricciones en X y Z para evitar que las cápsulas/robots vuelquen.
/// - Inercia controlada: Amortiguación suave al soltar controles para evitar efecto "hielo".
/// - Detección continua de colisiones (ContinuousDynamic) para evitar atravesar paredes.
/// - Entrada desacoplada: cada jugador tiene su canal de teclado y gamepad independiente.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class Player_Movement : MonoBehaviour
{
    public enum PlayerID
    {
        Player1 = 0, // WASD       | Gamepad 1
        Player2 = 1, // Flechas    | Gamepad 2
        Player3 = 2, // I-J-K-L    | Gamepad 3
        Player4 = 3  // T-F-G-H    | Gamepad 4 (o Numpad 8-4-5-6)
    }

    [Header("Identificación")]
    [Tooltip("Índice de jugador (P1 a P4)")]
    public PlayerID playerID = PlayerID.Player1;

    [Header("Indicador de Base (Círculo de Color)")]
    [Tooltip("Muestra un círculo de color bajo los pies del robot para diferenciarlo al instante.")]
    public bool showBaseCircle = true;

    [Tooltip("Diámetro del círculo bajo el robot")]
    [SerializeField] private float baseCircleDiameter = 2.2f;

    [Tooltip("Color personalizado (si se deja transparente, usa el color oficial asignado a este PlayerID)")]
    public Color customCircleColor = Color.clear;

    [Header("Personalización por Jugador (P1 - P4)")]
    [SerializeField] private bool personalizarAspectoPorJugador = false;
    [SerializeField] private float intensidadTinteModelo = 0.38f;

    // Paleta oficial compartida para sincronía perfecta con el Radar y la guía
    public static readonly Color[] DefaultPlayerColors = new Color[4]
    {
        new Color(1f, 0.85f, 0.2f, 1f), // P1: Amarillo / Dorado
        new Color(0.2f, 0.85f, 1f, 1f), // P2: Cian
        new Color(1f, 0.35f, 0.75f, 1f),// P3: Magenta
        new Color(0.35f, 1f, 0.4f, 1f)  // P4: Verde Lima
    };

    [Header("Parámetros de Conducción")]
    [Tooltip("Velocidad de traslación horizontal")]
    [SerializeField] private float speed = 12f;

    [Tooltip("Velocidad de giro suave hacia la dirección de avance")]
    [SerializeField] private float turnSpeed = 16f;

    [Tooltip("Fuerza de frenada/amortiguación al soltar los controles")]
    [SerializeField] private float deceleration = 25f;

    private const float VelocidadBaseGlobal = 8.0f;
    private const float PenalizacionVelocidadGlobal = 0.52f;
    private const float ExponenteSlowGlobal = 1.25f;

    [Header("Dilema del Tamaño (Peso por Chatarra)")]
    [SerializeField] private float escalaMaximaPorCarga = 1.55f;
    [SerializeField] private float penalizacionVelocidadMaxima = 0.52f;
    [SerializeField] private float exponenteSlowPorCarga = 1.25f;
    [SerializeField] private float velocidadEscaladoVisual = 6f;

    [Header("Modelo Visual (Opcional)")]
    [Tooltip("Si tienes un modelo hijo que deba rotar o teñirse, asígnalo aquí; de lo contrario rotará la propia cápsula")]
    [SerializeField] private Transform visualTransform;

    // Componentes internos
    private Rigidbody rb;
    private Vector3 currentInputDirection;
    private bool isInputActive;
    private SpriteRenderer baseCircleRenderer;
    private SpriteRenderer parryCircleRenderer;
    private Material matDashRing;
    private Material matParryRing;
    private static Sprite baseRingSprite;
    private static Texture2D baseRingTexture;
    private static readonly int PropFill = Shader.PropertyToID("_Fill");
    private static readonly int PropInnerRadius = Shader.PropertyToID("_InnerRadius");
    private static readonly int PropOuterRadius = Shader.PropertyToID("_OuterRadius");
    private static readonly int PropEmptyAlpha = Shader.PropertyToID("_EmptyAlpha");
    private static readonly int PropInnerGlowAlpha = Shader.PropertyToID("_InnerGlowAlpha");
    private Vector3 initialPosition;
    private Quaternion initialRotation;
    private Vector3 initialScale;
    private Player_TrashCollector trashCollector;
    private Player_Combat playerCombat;
    private float stunTimeRemaining = 0f;

    // Propiedades públicas para consultar estado desde otros sistemas
    public int PlayerIndex => (int)playerID;
    public Vector3 MoveDirection => currentInputDirection;
    public Rigidbody RigidbodyComponent => rb;
    public bool EstaAturdido => stunTimeRemaining > 0f;
    public float MultiplicadorVelocidadExterno { get; set; } = 1f;

    private void Awake()
    {
        if (GameSessionConfig.ConfiguradoDesdeLobby && !GameSessionConfig.EstaJugadorActivo(PlayerIndex))
        {
            gameObject.SetActive(false);
            return;
        }

        InitializePhysics();

        // Guardar posición y orientación inicial para reaparición en caso de caída a la DeadZone
        initialPosition = transform.position;
        initialRotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
        initialScale = transform.localScale;

        Transform accesorioPrevio = transform.Find("AccesorioJugador");
        if (accesorioPrevio != null)
        {
            Destroy(accesorioPrevio.gameObject);
        }

        trashCollector = GetComponent<Player_TrashCollector>();
        playerCombat = GetComponent<Player_Combat>();
        if (playerCombat == null)
        {
            playerCombat = gameObject.AddComponent<Player_Combat>();
        }
        if (GetComponent<RobotProceduralAnimator>() == null)
        {
            gameObject.AddComponent<RobotProceduralAnimator>();
        }

        // Forzar al robot a levantarse erguido (0 grados en X y Z) si estaba inclinado en la escena
        transform.rotation = initialRotation;
    }

    public void AplicarAturdimiento(float duracion)
    {
        stunTimeRemaining = Mathf.Max(stunTimeRemaining, duracion);
        currentInputDirection = Vector3.zero;
        isInputActive = false;
    }

    public void AplicarImpulso(Vector3 fuerza)
    {
        if (rb != null)
        {
            rb.AddForce(fuerza, ForceMode.Impulse);
        }
    }

    /// <summary>
    /// Devuelve al jugador a su posición inicial y anula cualquier inercia física (velocidad lineal y angular).
    /// </summary>
    public void Respawn()
    {
        transform.position = initialPosition;
        transform.rotation = initialRotation;

        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        currentInputDirection = Vector3.zero;
        isInputActive = false;
    }

    private void Start()
    {
        if (showBaseCircle)
        {
            SetupBaseCircleIndicator();
        }
    }

    private void InitializePhysics()
    {
        rb = GetComponent<Rigidbody>();


        rb.constraints = RigidbodyConstraints.FreezeRotation;

        rb.angularVelocity = Vector3.zero;


        rb.interpolation = RigidbodyInterpolation.Interpolate;


        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
    }

    private void AplicarIdentidadVisualJugador()
    {
        int idx = Mathf.Clamp(PlayerIndex, 0, DefaultPlayerColors.Length - 1);
        Color colorPlayer = customCircleColor.a > 0.05f ? customCircleColor : DefaultPlayerColors[idx];
        Color tinteSuave = Color.Lerp(Color.white, colorPlayer, intensidadTinteModelo);

        Renderer[] renderers = GetComponentsInChildren<Renderer>(true);
        foreach (Renderer r in renderers)
        {
            if (r is SpriteRenderer) continue;
            if (r.gameObject.name == "EscudoParry" || r.gameObject.name == "BaseColorCircle") continue;

            Material mat = r.material;
            if (mat.HasProperty("_BaseColor"))
            {
                mat.SetColor("_BaseColor", mat.GetColor("_BaseColor") * tinteSuave);
            }
            if (mat.HasProperty("_Color"))
            {
                mat.color = mat.color * tinteSuave;
            }
            if (mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", colorPlayer * 0.45f);
            }
        }

        CrearAccesorioJugador(idx, colorPlayer);
    }

    private void CrearAccesorioJugador(int idx, Color colorPlayer)
    {
        if (transform.Find("AccesorioJugador") != null) return;

        GameObject root = new GameObject("AccesorioJugador");
        root.transform.SetParent(transform, false);
        root.transform.localPosition = new Vector3(0f, 1.55f, 0f);

        switch (idx)
        {
            case 0: // P1: Antena con esfera dorada
                CrearPiezaAccesorio(root.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.18f, 0f), new Vector3(0.08f, 0.22f, 0.08f), colorPlayer);
                CrearPiezaAccesorio(root.transform, PrimitiveType.Sphere, new Vector3(0f, 0.42f, 0f), new Vector3(0.24f, 0.24f, 0.24f), colorPlayer);
                break;

            case 1: // P2: Aleta / Cresta cian
                CrearPiezaAccesorio(root.transform, PrimitiveType.Cube, new Vector3(0f, 0.16f, -0.05f), new Vector3(0.12f, 0.30f, 0.48f), colorPlayer);
                break;

            case 2: // P3: Dos antenitas / orejas magenta
                CrearPiezaAccesorio(root.transform, PrimitiveType.Capsule, new Vector3(-0.26f, 0.16f, 0f), new Vector3(0.14f, 0.22f, 0.14f), colorPlayer);
                CrearPiezaAccesorio(root.transform, PrimitiveType.Capsule, new Vector3(0.26f, 0.16f, 0f), new Vector3(0.14f, 0.22f, 0.14f), colorPlayer);
                break;

            case 3: // P4: Corona / Aro verde lima
                CrearPiezaAccesorio(root.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.10f, 0f), new Vector3(0.45f, 0.08f, 0.45f), colorPlayer);
                CrearPiezaAccesorio(root.transform, PrimitiveType.Cube, new Vector3(0f, 0.22f, 0f), new Vector3(0.22f, 0.16f, 0.22f), colorPlayer);
                break;
        }
    }

    private static void CrearPiezaAccesorio(Transform parent, PrimitiveType tipo, Vector3 pos, Vector3 scale, Color color)
    {
        GameObject obj = GameObject.CreatePrimitive(tipo);
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = pos;
        obj.transform.localScale = scale;

        Collider col = obj.GetComponent<Collider>();
        if (col != null) Destroy(col);

        Renderer rend = obj.GetComponent<Renderer>();
        if (rend != null)
        {
            Material mat = rend.material;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.color = color;
            if (mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", color * 0.55f);
            }
        }
    }

    private void Update()
    {
        if (stunTimeRemaining > 0f || GamepadMenuNavigator.HayMenuActivo)
        {
            if (stunTimeRemaining > 0f) stunTimeRemaining -= Time.deltaTime;
            currentInputDirection = Vector3.zero;
            isInputActive = false;
        }
        else
        {
            ReadInputForPlayer();
        }

        ActualizarTamanoPorCarga();
        ActualizarAnillosCooldown();
    }

    private void ActualizarAnillosCooldown()
    {
        if (playerCombat == null) return;
        if (matDashRing != null) matDashRing.SetFloat(PropFill, playerCombat.DashProgresoListo);
        if (matParryRing != null) matParryRing.SetFloat(PropFill, playerCombat.ParryProgresoListo);
    }

    private void ActualizarTamanoPorCarga()
    {
        float proporcion = trashCollector != null ? trashCollector.ProporcionCarga : 0f;
        float factorEscala = Mathf.Lerp(1f, escalaMaximaPorCarga, proporcion);
        Vector3 objetivo = initialScale * factorEscala;
        transform.localScale = Vector3.Lerp(transform.localScale, objetivo, velocidadEscaladoVisual * Time.deltaTime);
    }

    private void FixedUpdate()
    {

        rb.angularVelocity = Vector3.zero;


        Vector3 euler = transform.eulerAngles;
        if (Mathf.Abs(euler.x) > 0.01f || Mathf.Abs(euler.z) > 0.01f)
        {
            transform.rotation = Quaternion.Euler(0f, euler.y, 0f);
        }

        ApplyMovement();
    }

    /// <summary>
    /// Lee la entrada asignada a este jugador de forma completamente aislada para evitar conflictos.
    /// Soporta hasta 4 esquemas de teclado en la misma máquina y asignación a 4 mandos.
    /// </summary>
    private void ReadInputForPlayer()
    {
        float horizontal = 0f;
        float vertical = 0f;

        var keyboard = Keyboard.current;
        if (keyboard != null)
        {
            switch (playerID)
            {
                case PlayerID.Player1:
                    // WASD
                    if (keyboard.aKey.isPressed) horizontal -= 1f;
                    if (keyboard.dKey.isPressed) horizontal += 1f;
                    if (keyboard.wKey.isPressed) vertical += 1f;
                    if (keyboard.sKey.isPressed) vertical -= 1f;
                    break;

                case PlayerID.Player2:
                    // Flechas del cursor
                    if (keyboard.leftArrowKey.isPressed) horizontal -= 1f;
                    if (keyboard.rightArrowKey.isPressed) horizontal += 1f;
                    if (keyboard.upArrowKey.isPressed) vertical += 1f;
                    if (keyboard.downArrowKey.isPressed) vertical -= 1f;
                    break;

                case PlayerID.Player3:
                    // IJKL
                    if (keyboard.jKey.isPressed) horizontal -= 1f;
                    if (keyboard.lKey.isPressed) horizontal += 1f;
                    if (keyboard.iKey.isPressed) vertical += 1f;
                    if (keyboard.kKey.isPressed) vertical -= 1f;
                    break;

                case PlayerID.Player4:
                    // TFGH o Teclado Numérico (8, 4, 5, 6)
                    if (keyboard.fKey.isPressed || keyboard.numpad4Key.isPressed) horizontal -= 1f;
                    if (keyboard.hKey.isPressed || keyboard.numpad6Key.isPressed) horizontal += 1f;
                    if (keyboard.tKey.isPressed || keyboard.numpad8Key.isPressed) vertical += 1f;
                    if (keyboard.gKey.isPressed || keyboard.numpad5Key.isPressed) vertical -= 1f;
                    break;
            }
        }

        // Lectura de Gamepad correspondiente al índice del jugador (Gamepad 0, 1, 2, 3)
        int padIndex = (int)playerID;
        if (Gamepad.all.Count > padIndex && Gamepad.all[padIndex] != null)
        {
            Vector2 stick = Gamepad.all[padIndex].leftStick.ReadValue();
            if (stick.magnitude > 0.15f) // Zona muerta contra stick drift
            {
                horizontal = stick.x;
                vertical = stick.y;
            }
        }

        // Lectura de mando móvil conectado por WebSocket (Controller_CC)
        if (NetworkServer.Instance != null)
        {
            Vector2 remoteStick = NetworkServer.Instance.GetMoveInput(padIndex);
            if (remoteStick.sqrMagnitude > 0.01f)
            {
                horizontal = remoteStick.x;
                vertical = remoteStick.y;
            }
        }

        Vector3 inputDir = new Vector3(horizontal, 0f, vertical);
        if (inputDir.sqrMagnitude > 1f)
        {
            inputDir.Normalize();
        }

        currentInputDirection = inputDir;
        isInputActive = currentInputDirection.sqrMagnitude > 0.05f;
    }

    /// <summary>
    /// Aplica velocidad física lineal conservando la gravedad natural en el eje Y.
    /// </summary>
    private void ApplyMovement()
    {
        if (playerCombat != null && playerCombat.EstaEnDash) return;

        Vector3 currentVel = rb.linearVelocity;

        if (isInputActive)
        {
            float proporcion = trashCollector != null ? trashCollector.ProporcionCarga : 0f;
            float factorSlow = Mathf.Pow(Mathf.Clamp01(proporcion), ExponenteSlowGlobal);
            float velocidadEfectiva = VelocidadBaseGlobal * (1f - PenalizacionVelocidadGlobal * factorSlow) * Mathf.Max(0.15f, MultiplicadorVelocidadExterno);

            // Conducción activa hacia la dirección deseada
            Vector3 targetVelocity = new Vector3(
                currentInputDirection.x * velocidadEfectiva,
                currentVel.y,
                currentInputDirection.z * velocidadEfectiva
            );

            rb.linearVelocity = targetVelocity;

            // Orientación suave EXCLUSIVAMENTE en el eje Y (vertical)
            // Esto bloquea a 0 grados X y Z matemáticamente, impidiendo que el robot se incline o tumbe
            float targetAngle = Mathf.Atan2(currentInputDirection.x, currentInputDirection.z) * Mathf.Rad2Deg;
            float currentAngle = transform.eulerAngles.y;
            float smoothedAngle = Mathf.LerpAngle(currentAngle, targetAngle, turnSpeed * Time.fixedDeltaTime);

            transform.rotation = Quaternion.Euler(0f, smoothedAngle, 0f);
        }
        else
        {
            // Amortiguación gradual en el plano horizontal (X/Z) sin frenazo seco ni patinaje excesivo
            float newX = Mathf.MoveTowards(currentVel.x, 0f, deceleration * Time.fixedDeltaTime);
            float newZ = Mathf.MoveTowards(currentVel.z, 0f, deceleration * Time.fixedDeltaTime);
            rb.linearVelocity = new Vector3(newX, currentVel.y, newZ);
        }
    }

    /// <summary>
    /// Configura el círculo de color brillante en la base del robot.
    /// </summary>
    public void SetupBaseCircleIndicator()
    {
        Transform existing = transform.Find("BaseColorCircle");
        GameObject ringObj;

        if (existing != null)
        {
            ringObj = existing.gameObject;
        }
        else
        {
            ringObj = new GameObject("BaseColorCircle");
            ringObj.transform.SetParent(transform, false);
        }

        ringObj.transform.localPosition = new Vector3(0f, 0.05f, 0f); 
        ringObj.transform.localRotation = Quaternion.Euler(90f, 0f, 0f); 
        ringObj.transform.localScale = Vector3.one * baseCircleDiameter;

        
        if (!ringObj.TryGetComponent<SpriteRenderer>(out baseCircleRenderer) || baseCircleRenderer == null)
        {
            baseCircleRenderer = ringObj.AddComponent<SpriteRenderer>();
        }

        if (baseCircleRenderer != null)
        {
            Shader shaderRing = Resources.Load<Shader>("Shaders/RadialCooldownRing") ?? Shader.Find("UI/RadialCooldownRing");
            if (shaderRing != null)
            {
                baseCircleRenderer.sprite = GetOrCreateSolidSprite();
                matDashRing = new Material(shaderRing);
                matDashRing.SetFloat(PropInnerRadius, 0.27f);
                matDashRing.SetFloat(PropOuterRadius, 0.405f);
                matDashRing.SetFloat(PropEmptyAlpha, 0.18f);
                matDashRing.SetFloat(PropInnerGlowAlpha, 0.16f);
                matDashRing.SetFloat(PropFill, 1f);
                baseCircleRenderer.material = matDashRing;
            }
            else
            {
                baseCircleRenderer.sprite = GetOrCreateRingSprite();
            }

            baseCircleRenderer.color = GetPlayerColor();
            baseCircleRenderer.sortingOrder = 1;
        }

        ringObj.SetActive(showBaseCircle);

        // Anillo exterior fino azul oscuro para el cooldown de Parry/Escudo
        Transform existingParry = transform.Find("ParryCooldownCircle");
        GameObject parryObj = existingParry != null ? existingParry.gameObject : new GameObject("ParryCooldownCircle");
        parryObj.transform.SetParent(transform, false);
        parryObj.transform.localPosition = new Vector3(0f, 0.055f, 0f);
        parryObj.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        parryObj.transform.localScale = Vector3.one * baseCircleDiameter;

        if (!parryObj.TryGetComponent<SpriteRenderer>(out parryCircleRenderer) || parryCircleRenderer == null)
        {
            parryCircleRenderer = parryObj.AddComponent<SpriteRenderer>();
        }

        Shader shaderParry = Resources.Load<Shader>("Shaders/RadialCooldownRing") ?? Shader.Find("UI/RadialCooldownRing");
        if (shaderParry != null)
        {
            parryCircleRenderer.sprite = GetOrCreateSolidSprite();
            matParryRing = new Material(shaderParry);
            matParryRing.SetFloat(PropInnerRadius, 0.438f);
            matParryRing.SetFloat(PropOuterRadius, 0.482f);
            matParryRing.SetFloat(PropEmptyAlpha, 0.14f);
            matParryRing.SetFloat(PropInnerGlowAlpha, 0f);
            matParryRing.SetFloat(PropFill, 1f);
            parryCircleRenderer.material = matParryRing;
        }
        else
        {
            parryCircleRenderer.sprite = GetOrCreateRingSprite();
        }

        parryCircleRenderer.color = new Color(0.06f, 0.27f, 0.82f, 0.96f);
        parryCircleRenderer.sortingOrder = 2;
        parryObj.SetActive(showBaseCircle);
    }

    private static Sprite solidQuadSprite;
    private static Sprite GetOrCreateSolidSprite()
    {
        if (solidQuadSprite != null) return solidQuadSprite;
        Texture2D tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
        Color[] px = new Color[16];
        for (int i = 0; i < px.Length; i++) px[i] = Color.white;
        tex.SetPixels(px);
        tex.Apply();
        solidQuadSprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
        return solidQuadSprite;
    }

    public Color GetPlayerColor()
    {
        if (customCircleColor.a > 0.05f) return customCircleColor;
        int idx = Mathf.Clamp((int)playerID, 0, DefaultPlayerColors.Length - 1);
        return DefaultPlayerColors[idx];
    }

    private static Sprite GetOrCreateRingSprite()
    {
        if (baseRingSprite != null) return baseRingSprite;

        int size = 128;
        baseRingTexture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        baseRingTexture.filterMode = FilterMode.Bilinear;
        Color[] cols = new Color[size * size];

        Vector2 center = new Vector2(size * 0.5f, size * 0.5f);
        float radius = (size * 0.5f) - 4f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dist = Vector2.Distance(new Vector2(x, y), center);
                float norm = dist / radius;

                if (norm > 1f)
                {
                    cols[y * size + x] = Color.clear;
                }
                else if (norm >= 0.74f && norm <= 0.96f)
                {
                    
                    float edgeAlpha = 1f;
                    if (norm > 0.90f) edgeAlpha = Mathf.InverseLerp(0.96f, 0.90f, norm);
                    else if (norm < 0.78f) edgeAlpha = Mathf.InverseLerp(0.74f, 0.78f, norm);

                    cols[y * size + x] = new Color(1f, 1f, 1f, edgeAlpha * 0.95f);
                }
                else if (norm < 0.74f)
                {
                    
                    float innerGlow = Mathf.Lerp(0.20f, 0.08f, norm / 0.74f);
                    cols[y * size + x] = new Color(1f, 1f, 1f, innerGlow);
                }
                else
                {
                    cols[y * size + x] = Color.clear;
                }
            }
        }

        baseRingTexture.SetPixels(cols);
        baseRingTexture.Apply();
        baseRingSprite = Sprite.Create(baseRingTexture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        return baseRingSprite;
    }

    private void OnValidate()
    {
        if (baseCircleRenderer != null)
        {
            baseCircleRenderer.gameObject.SetActive(showBaseCircle);
            baseCircleRenderer.color = GetPlayerColor();
            baseCircleRenderer.transform.localScale = Vector3.one * baseCircleDiameter;
        }
    }
}
