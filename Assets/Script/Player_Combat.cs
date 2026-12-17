using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Player_Movement))]
[RequireComponent(typeof(Player_TrashCollector))]
public class Player_Combat : MonoBehaviour
{
    [Header("Dash (Embestida)")]
    [SerializeField] private float fuerzaDash = 22f;
    [SerializeField] private float duracionDash = 0.25f;
    [SerializeField] private float cooldownDash = 2.5f;

    [Header("Parry (Defensa Activa)")]
    [SerializeField] private float duracionParry = 0.35f;
    [SerializeField] private float cooldownParry = 1.8f;

    [Header("Penalizaciones de Combate")]
    [SerializeField] private float duracionStunRobo = 0.6f;
    [SerializeField] private float duracionStunParry = 1.2f;
    [SerializeField] private float porcentajeRoboDash = 0.40f;
    [SerializeField] private float porcentajeRoboParry = 0.25f;
    [SerializeField] private float fuerzaEmpuje = 14f;

    private Player_Movement movimiento;
    private Player_TrashCollector recolector;
    private Rigidbody rb;

    private float tiempoDashRestante = 0f;
    private float tiempoCooldownDash = 0f;
    private float tiempoParryRestante = 0f;
    private float tiempoCooldownParry = 0f;

    private GameObject escudoVisual;
    private Renderer[] renderersJugador;
    private Color[] coloresOriginales;
    private static readonly Color ColorParry = new Color(0.15f, 0.78f, 1f, 1f);

    public bool EstaEnDash => tiempoDashRestante > 0f;
    public bool EstaEnParry => tiempoParryRestante > 0f;
    public event System.Action OnGolpeRecibido;
    public float DashProgresoListo => cooldownDash > 0f ? 1f - Mathf.Clamp01(tiempoCooldownDash / cooldownDash) : 1f;
    public float ParryProgresoListo => cooldownParry > 0f ? 1f - Mathf.Clamp01(tiempoCooldownParry / cooldownParry) : 1f;

    private void Awake()
    {
        movimiento = GetComponent<Player_Movement>();
        recolector = GetComponent<Player_TrashCollector>();
        rb = GetComponent<Rigidbody>();
        GuardarColoresOriginales();
        CrearEscudoVisual();
    }

    private void Update()
    {
        if (Time.timeScale == 0f) return;

        ActualizarTemporizadores();

        if (movimiento.EstaAturdido) return;

        if (LeerBotonDash() && tiempoCooldownDash <= 0f && !EstaEnDash && !EstaEnParry)
        {
            IniciarDash();
        }

        if (LeerBotonParry() && tiempoCooldownParry <= 0f && !EstaEnDash && !EstaEnParry)
        {
            IniciarParry();
        }
    }

    private void FixedUpdate()
    {
        if (EstaEnDash && rb != null)
        {
            Vector3 velActual = rb.linearVelocity;
            Vector3 impulso = transform.forward * fuerzaDash;
            // Evitar que al chocar con bordes de chatarra el jugador salga volando hacia arriba
            float velY = Mathf.Min(velActual.y, 0f);
            rb.linearVelocity = new Vector3(impulso.x, velY, impulso.z);
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        AnularSaltoPorChatarraEnDash(collision.collider);
        ProcesarColisionDash(collision.collider);
    }

    private void OnCollisionStay(Collision collision)
    {
        AnularSaltoPorChatarraEnDash(collision.collider);
        ProcesarColisionDash(collision.collider);
    }

    private void AnularSaltoPorChatarraEnDash(Collider other)
    {
        if (!EstaEnDash || rb == null) return;
        if (other.GetComponent<Trash>() != null || other.GetComponentInParent<Trash>() != null)
        {
            Vector3 v = rb.linearVelocity;
            if (v.y > 0f)
            {
                rb.linearVelocity = new Vector3(v.x, 0f, v.z);
            }
        }
    }

    private void ProcesarColisionDash(Collider other)
    {
        if (!EstaEnDash) return;

        Player_Combat rival = other.GetComponent<Player_Combat>() ?? other.GetComponentInParent<Player_Combat>();
        if (rival == null || rival == this) return;

        Vector3 dirImpacto = (rival.transform.position - transform.position);
        dirImpacto.y = 0f;
        if (dirImpacto.sqrMagnitude < 0.01f) dirImpacto = transform.forward;
        dirImpacto.Normalize();

        tiempoDashRestante = 0f;

        if (rival.EstaEnParry)
        {
            // El rival bloqueó con Parry: el atacante sale rechazado y pierde parte de su carga
            movimiento.AplicarAturdimiento(duracionStunParry);
            movimiento.AplicarImpulso(-dirImpacto * fuerzaEmpuje * 1.5f);
            recolector.SoltarChatarraPorRobo(porcentajeRoboParry, -dirImpacto);
            rival.CancelarCooldownParry();
            NotificarGolpeRecibido();
            AudioManager.ReproducirSFX(AudioManager.TipoSFX.Parry, 1.15f);
            Debug.Log($"[Combate] Jugador {rival.movimiento.PlayerIndex + 1} hizo PARRY a Jugador {movimiento.PlayerIndex + 1}");
        }
        else
        {
            // Embestida exitosa: aturde al rival y le roba chatarra
            rival.movimiento.AplicarAturdimiento(duracionStunRobo);
            rival.movimiento.AplicarImpulso(dirImpacto * fuerzaEmpuje);
            rival.recolector.SoltarChatarraPorRobo(porcentajeRoboDash, dirImpacto);
            rival.NotificarGolpeRecibido();
            AudioManager.ReproducirSFX(AudioManager.TipoSFX.Robo);
            Debug.Log($"[Combate] Jugador {movimiento.PlayerIndex + 1} embistió a Jugador {rival.movimiento.PlayerIndex + 1}");
        }
    }

    public void NotificarGolpeRecibido()
    {
        OnGolpeRecibido?.Invoke();
    }

    public void CancelarCooldownParry()
    {
        tiempoCooldownParry = 0f;
    }

    private void IniciarDash()
    {
        tiempoDashRestante = duracionDash;
        tiempoCooldownDash = cooldownDash;
        AudioManager.ReproducirSFX(AudioManager.TipoSFX.Dash);
        Debug.Log($"[Combate] Jugador {movimiento.PlayerIndex + 1} activó DASH");
    }

    private void IniciarParry()
    {
        tiempoParryRestante = duracionParry;
        tiempoCooldownParry = cooldownParry;
        AplicarFeedbackParry(true);
        AudioManager.ReproducirSFX(AudioManager.TipoSFX.Parry);
        Debug.Log($"[Combate] Jugador {movimiento.PlayerIndex + 1} activó PARRY");
    }

    private void ActualizarTemporizadores()
    {
        if (tiempoDashRestante > 0f)
        {
            tiempoDashRestante -= Time.deltaTime;
        }

        if (tiempoCooldownDash > 0f)
        {
            tiempoCooldownDash -= Time.deltaTime;
        }

        if (tiempoParryRestante > 0f)
        {
            tiempoParryRestante -= Time.deltaTime;
            if (escudoVisual != null)
            {
                float pulso = 2.0f + Mathf.Sin(Time.time * 35f) * 0.15f;
                escudoVisual.transform.localScale = Vector3.one * pulso;
            }
            if (tiempoParryRestante <= 0f)
            {
                AplicarFeedbackParry(false);
            }
        }

        if (tiempoCooldownParry > 0f)
        {
            tiempoCooldownParry -= Time.deltaTime;
        }
    }

    private bool LeerBotonDash()
    {
        if (GamepadMenuNavigator.HayMenuActivo) return false;
        int idx = movimiento.PlayerIndex;

        if (NetworkServer.Instance != null && NetworkServer.Instance.ConsumeAction(idx))
        {
            return true;
        }

        if (Gamepad.all.Count > idx && Gamepad.all[idx] != null && Gamepad.all[idx].buttonSouth.wasPressedThisFrame)
        {
            return true;
        }

        var kb = Keyboard.current;
        if (kb == null) return false;

        return idx switch
        {
            0 => kb.spaceKey.wasPressedThisFrame,
            1 => kb.rightShiftKey.wasPressedThisFrame,
            2 => kb.rightCtrlKey.wasPressedThisFrame,
            3 => kb.numpad0Key.wasPressedThisFrame,
            _ => false
        };
    }

    private bool LeerBotonParry()
    {
        if (GamepadMenuNavigator.HayMenuActivo) return false;
        int idx = movimiento.PlayerIndex;

        if (Gamepad.all.Count > idx && Gamepad.all[idx] != null && Gamepad.all[idx].buttonEast.wasPressedThisFrame)
        {
            return true;
        }

        var kb = Keyboard.current;
        if (kb == null) return false;

        return idx switch
        {
            0 => kb.eKey.wasPressedThisFrame,
            1 => kb.mKey.wasPressedThisFrame,
            2 => kb.oKey.wasPressedThisFrame,
            3 => kb.numpadEnterKey.wasPressedThisFrame,
            _ => false
        };
    }

    private void GuardarColoresOriginales()
    {
        renderersJugador = GetComponentsInChildren<Renderer>(true);
        coloresOriginales = new Color[renderersJugador.Length];

        for (int i = 0; i < renderersJugador.Length; i++)
        {
            if (renderersJugador[i] is SpriteRenderer sr)
            {
                coloresOriginales[i] = sr.color;
            }
            else if (renderersJugador[i].material != null && renderersJugador[i].material.HasProperty("_Color"))
            {
                coloresOriginales[i] = renderersJugador[i].material.color;
            }
            else
            {
                coloresOriginales[i] = Color.white;
            }
        }
    }

    private void AplicarFeedbackParry(bool activo)
    {
        if (escudoVisual != null)
        {
            escudoVisual.SetActive(activo);
        }

        if (renderersJugador == null) return;

        for (int i = 0; i < renderersJugador.Length; i++)
        {
            Renderer r = renderersJugador[i];
            if (r == null || (escudoVisual != null && r.gameObject == escudoVisual)) continue;

            if (r is SpriteRenderer sr)
            {
                sr.color = activo ? ColorParry : coloresOriginales[i];
            }
            else if (r.material != null && r.material.HasProperty("_Color"))
            {
                r.material.color = activo ? ColorParry : coloresOriginales[i];
            }
        }
    }

    private void CrearEscudoVisual()
    {
        escudoVisual = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        escudoVisual.name = "EscudoParry";
        escudoVisual.transform.SetParent(transform, false);
        escudoVisual.transform.localPosition = Vector3.up * 0.5f;
        escudoVisual.transform.localScale = Vector3.one * 2.1f;

        Collider col = escudoVisual.GetComponent<Collider>();
        if (col != null) Destroy(col);

        Renderer rend = escudoVisual.GetComponent<Renderer>();
        if (rend != null)
        {
            Shader shieldShader = Resources.Load<Shader>("Shaders/ParryShield") ?? Shader.Find("FX/ParryShield");
            if (shieldShader != null)
            {
                Material mat = new Material(shieldShader);
                mat.SetColor("_Color", new Color(0.15f, 0.78f, 1.0f, 0.24f));
                mat.SetColor("_RimColor", new Color(0.75f, 0.98f, 1.0f, 0.92f));
                mat.SetFloat("_RimPower", 2.0f);
                rend.material = mat;
            }
            else
            {
                Shader fallback = Shader.Find("Sprites/Default");
                Material mat = new Material(fallback);
                mat.color = new Color(0.18f, 0.80f, 1.0f, 0.35f);
                rend.material = mat;
            }
            rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rend.receiveShadows = false;
        }

        escudoVisual.SetActive(false);
    }
}
