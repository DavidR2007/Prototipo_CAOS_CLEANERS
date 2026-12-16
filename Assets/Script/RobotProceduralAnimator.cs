using UnityEngine;

/// <summary>
/// Animaciones procedurales sencillas para dar vida al robot (idle, movimiento, dash, cepillos, ruedas y pop al recoger).
/// Funciona con las partes de ChaosCleanerBot.fbx y también aplica squash/stretch sutil al cuerpo si faltan partes.
/// </summary>
public class RobotProceduralAnimator : MonoBehaviour
{
    [Header("Intensidad de Animación")]
    [SerializeField] private float amplitudRespiracion = 0.022f;
    [SerializeField] private float velocidadRespiracion = 3.2f;
    [SerializeField] private float inclinacionAvance = 7.5f;
    [SerializeField] private float velocidadCepillosIdle = 120f;
    [SerializeField] private float velocidadCepillosMove = 520f;

    private Rigidbody rb;
    private Player_Combat combat;
    private Player_TrashCollector collector;

    private Transform modeloRaiz;
    private Transform cabeza;
    private Transform cepilloIzq;
    private Transform cepilloDer;
    private Transform ruedaIzq;
    private Transform ruedaDer;
    private Transform brazoIzq;
    private Transform brazoDer;
    private Transform antena;

    private Vector3 escalaBaseModelo = Vector3.one;
    private Quaternion rotBaseCabeza;
    private Quaternion rotBaseBrazoIzq;
    private Quaternion rotBaseBrazoDer;
    private Quaternion rotBaseAntena;

    private float popTimer;
    private float faseIdle;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        combat = GetComponent<Player_Combat>();
        collector = GetComponent<Player_TrashCollector>();
        faseIdle = Random.Range(0f, Mathf.PI * 2f);

        BuscarPartes();
    }

    private void OnEnable()
    {
        if (collector != null)
        {
            collector.OnBasuraRecogida += AlRecogerBasura;
        }
    }

    private void OnDisable()
    {
        if (collector != null)
        {
            collector.OnBasuraRecogida -= AlRecogerBasura;
        }
    }

    private void BuscarPartes()
    {
        modeloRaiz = transform.Find("ChaosCleanerBot");
        if (modeloRaiz == null)
        {
            foreach (Transform hijo in transform)
            {
                if (hijo.name.IndexOf("Bot", System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    modeloRaiz = hijo;
                    break;
                }
            }
        }

        if (modeloRaiz != null)
        {
            escalaBaseModelo = modeloRaiz.localScale;
        }

        cabeza = BuscarHijo("Cabeza_Domo");
        cepilloIzq = BuscarHijo("Cepillo_Izquierdo");
        cepilloDer = BuscarHijo("Cepillo_Derecho");
        ruedaIzq = BuscarHijo("Rueda_Izquierda");
        ruedaDer = BuscarHijo("Rueda_Derecha");
        brazoIzq = BuscarHijo("Brazo_Izquierdo");
        brazoDer = BuscarHijo("Brazo_Derecho");
        antena = BuscarHijo("Antena_Mastil");

        if (cabeza != null) rotBaseCabeza = cabeza.localRotation;
        if (brazoIzq != null) rotBaseBrazoIzq = brazoIzq.localRotation;
        if (brazoDer != null) rotBaseBrazoDer = brazoDer.localRotation;
        if (antena != null) rotBaseAntena = antena.localRotation;
    }

    private Transform BuscarHijo(string nombre)
    {
        Transform[] todos = GetComponentsInChildren<Transform>(includeInactive: true);
        for (int i = 0; i < todos.Length; i++)
        {
            if (todos[i].name == nombre) return todos[i];
        }
        return null;
    }

    private void AlRecogerBasura()
    {
        popTimer = 0.24f;
    }

    private void LateUpdate()
    {
        if (Time.timeScale == 0f) return;

        float dt = Time.deltaTime;
        float velHorizontal = 0f;
        if (rb != null)
        {
            Vector3 v = rb.linearVelocity;
            v.y = 0f;
            velHorizontal = v.magnitude;
        }

        float factorVel = Mathf.Clamp01(velHorizontal / 10f);
        bool enDash = combat != null && combat.EstaEnDash;

        // 1. Respiración idle + inclinación sutil al avanzar + pop elástico al recoger
        if (modeloRaiz != null)
        {
            float resp = Mathf.Sin((Time.time + faseIdle) * velocidadRespiracion) * amplitudRespiracion;
            float pop = 0f;
            if (popTimer > 0f)
            {
                popTimer = Mathf.Max(0f, popTimer - dt);
                float u = 1f - (popTimer / 0.24f);
                pop = Mathf.Sin(u * Mathf.PI) * 0.12f;
            }

            Vector3 escalaObjetivo = new Vector3(
                escalaBaseModelo.x * (1f - resp * 0.5f - pop * 0.4f),
                escalaBaseModelo.y * (1f + resp + pop),
                escalaBaseModelo.z * (1f - resp * 0.5f + (enDash ? 0.10f : 0f))
            );
            modeloRaiz.localScale = Vector3.Lerp(modeloRaiz.localScale, escalaObjetivo, dt * 14f);

            float pitch = enDash ? inclinacionAvance * 1.9f : inclinacionAvance * factorVel;
            float roll = Mathf.Sin(Time.time * 9f) * 2.2f * factorVel;
            Quaternion rotObjetivo = Quaternion.Euler(pitch, 0f, roll);
            modeloRaiz.localRotation = Quaternion.Slerp(modeloRaiz.localRotation, rotObjetivo, dt * 10f);
        }

        // 2. Cabeza: leve giro curioso en idle / al moverse
        if (cabeza != null)
        {
            float yawCabeza = Mathf.Sin((Time.time + faseIdle) * 1.4f) * (1f - factorVel * 0.6f) * 6f;
            cabeza.localRotation = rotBaseCabeza * Quaternion.Euler(0f, yawCabeza, 0f);
        }

        // 3. Cepillos frontales girando (más rápido al moverse)
        float velCepillo = Mathf.Lerp(velocidadCepillosIdle, velocidadCepillosMove, factorVel);
        if (cepilloIzq != null) cepilloIzq.Rotate(Vector3.up, velCepillo * dt, Space.Self);
        if (cepilloDer != null) cepilloDer.Rotate(Vector3.up, -velCepillo * dt, Space.Self);

        // 4. Ruedas girando según la velocidad real
        float velRueda = velHorizontal * 75f;
        if (ruedaIzq != null) ruedaIzq.Rotate(Vector3.up, velRueda * dt, Space.Self);
        if (ruedaDer != null) ruedaDer.Rotate(Vector3.up, velRueda * dt, Space.Self);

        // 5. Brazos: balanceo alterno al andar o hacia delante en Dash
        if (brazoIzq != null && brazoDer != null)
        {
            float swing = enDash ? -25f : Mathf.Sin(Time.time * 10f) * 10f * factorVel;
            brazoIzq.localRotation = rotBaseBrazoIzq * Quaternion.Euler(swing, 0f, 0f);
            brazoDer.localRotation = rotBaseBrazoDer * Quaternion.Euler(enDash ? -25f : -swing, 0f, 0f);
        }

        // 6. Antena con ligero bamboleo
        if (antena != null)
        {
            float cabeceo = -factorVel * 12f + Mathf.Sin(Time.time * 7f) * 4f * factorVel;
            antena.localRotation = rotBaseAntena * Quaternion.Euler(cabeceo, 0f, 0f);
        }
    }
}
