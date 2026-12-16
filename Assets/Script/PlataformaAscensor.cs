using UnityEngine;

/// <summary>
/// Plataforma móvil estilo ascensor para Chaos Cleaners.
/// Baja (o se desplaza según 'desplazamiento'), espera un tiempo abajo y vuelve a la posición inicial.
/// Usa Rigidbody cinemático + MovePosition en FixedUpdate para transportar jugadores sin vibraciones.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class PlataformaAscensor : MonoBehaviour
{
    private enum EstadoAscensor
    {
        EsperandoInicial,
        Bajando,
        EsperandoAbajo,
        Subiendo,
        EsperandoArriba
    }

    [Header("Recorrido")]
    [Tooltip("Desplazamiento respecto a la posición inicial (ej: Y = -3.5 para bajar 3.5 metros).")]
    [SerializeField] private Vector3 desplazamiento = new Vector3(0f, -3.5f, 0f);

    [Header("Tiempos (segundos)")]
    [Tooltip("Retraso inicial antes de empezar el primer ciclo (útil para desfasar varias plataformas).")]
    [SerializeField] private float retrasoInicial = 0f;

    [Tooltip("Tiempo que permanece en la posición inicial (arriba) antes de volver a bajar.")]
    [SerializeField] private float tiempoEsperaArriba = 2.0f;

    [Tooltip("Tiempo que permanece abajo antes de subir.")]
    [SerializeField] private float tiempoEsperaAbajo = 3.0f;

    [Header("Velocidad y Suavizado")]
    [Tooltip("Duración del trayecto de bajada en segundos.")]
    [SerializeField] private float duracionBajada = 1.6f;

    [Tooltip("Duración del trayecto de subida en segundos.")]
    [SerializeField] private float duracionSubida = 1.6f;

    [Tooltip("Suaviza la aceleración y frenada al inicio/fin de cada trayecto.")]
    [SerializeField] private bool movimientoSuave = true;

    [Header("Modo de Activación")]
    [Tooltip("Si está activo, solo baja cuando un jugador pisa la plataforma.")]
    [SerializeField] private bool soloActivarAlPisar = false;

    private Rigidbody rb;
    private Vector3 posicionInicial;
    private Vector3 posicionDestino;
    private EstadoAscensor estado;
    private float temporizador;
    private bool jugadorEncima;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;
        rb.interpolation = RigidbodyInterpolation.Interpolate;

        posicionInicial = transform.position;
        posicionDestino = posicionInicial + desplazamiento;

        if (soloActivarAlPisar)
        {
            estado = EstadoAscensor.EsperandoArriba;
            temporizador = 0f;
        }
        else if (retrasoInicial > 0f)
        {
            estado = EstadoAscensor.EsperandoInicial;
            temporizador = retrasoInicial;
        }
        else
        {
            estado = EstadoAscensor.EsperandoArriba;
            temporizador = tiempoEsperaArriba;
        }
    }

    private void FixedUpdate()
    {
        switch (estado)
        {
            case EstadoAscensor.EsperandoInicial:
                temporizador -= Time.fixedDeltaTime;
                if (temporizador <= 0f)
                {
                    IniciarBajada();
                }
                break;

            case EstadoAscensor.EsperandoArriba:
                if (soloActivarAlPisar)
                {
                    if (jugadorEncima)
                    {
                        IniciarBajada();
                    }
                    break;
                }

                temporizador -= Time.fixedDeltaTime;
                if (temporizador <= 0f)
                {
                    IniciarBajada();
                }
                break;

            case EstadoAscensor.Bajando:
            {
                float dur = Mathf.Max(0.05f, duracionBajada);
                temporizador += Time.fixedDeltaTime;
                float t = Mathf.Clamp01(temporizador / dur);
                if (movimientoSuave) t = Mathf.SmoothStep(0f, 1f, t);

                rb.MovePosition(Vector3.Lerp(posicionInicial, posicionDestino, t));

                if (temporizador >= dur)
                {
                    rb.MovePosition(posicionDestino);
                    estado = EstadoAscensor.EsperandoAbajo;
                    temporizador = tiempoEsperaAbajo;
                }
                break;
            }

            case EstadoAscensor.EsperandoAbajo:
                temporizador -= Time.fixedDeltaTime;
                if (temporizador <= 0f)
                {
                    estado = EstadoAscensor.Subiendo;
                    temporizador = 0f;
                }
                break;

            case EstadoAscensor.Subiendo:
            {
                float dur = Mathf.Max(0.05f, duracionSubida);
                temporizador += Time.fixedDeltaTime;
                float t = Mathf.Clamp01(temporizador / dur);
                if (movimientoSuave) t = Mathf.SmoothStep(0f, 1f, t);

                rb.MovePosition(Vector3.Lerp(posicionDestino, posicionInicial, t));

                if (temporizador >= dur)
                {
                    rb.MovePosition(posicionInicial);
                    estado = EstadoAscensor.EsperandoArriba;
                    temporizador = tiempoEsperaArriba;
                }
                break;
            }
        }
    }

    private void IniciarBajada()
    {
        estado = EstadoAscensor.Bajando;
        temporizador = 0f;
    }

    private void OnCollisionStay(Collision collision)
    {
        if (!soloActivarAlPisar) return;
        if (collision.collider.GetComponentInParent<Player_Movement>() != null)
        {
            jugadorEncima = true;
        }
    }

    private void OnCollisionExit(Collision collision)
    {
        if (!soloActivarAlPisar) return;
        if (collision.collider.GetComponentInParent<Player_Movement>() != null)
        {
            jugadorEncima = false;
        }
    }

    private void OnDrawGizmosSelected()
    {
        Vector3 inicio = Application.isPlaying ? posicionInicial : transform.position;
        Vector3 fin = inicio + desplazamiento;

        Gizmos.color = new Color(0.25f, 0.92f, 1f, 0.85f);
        Gizmos.DrawLine(inicio, fin);
        Gizmos.DrawWireCube(fin, transform.lossyScale);
    }
}
