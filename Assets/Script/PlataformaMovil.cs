using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Plataforma móvil simple para bloquear/habilitar pasos o partes de un puente periódicamente.
/// Al llegar al destino gira hacia un lado para que cualquier jugador encima caiga, y luego vuelve a su posición y rotación iniciales.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class PlataformaMovil : MonoBehaviour
{
    private enum Estado
    {
        EsperandoInicio,
        MoviendoADestino,
        GirandoEnDestino,
        EsperandoDestino,
        Enderezando,
        VolviendoAInicio
    }

    [Header("Movimiento")]
    [Tooltip("Cuánto se mueve desde la posición inicial (ej: Y = -3 para hundirse 3 metros).")]
    [SerializeField] private Vector3 desplazamiento = new Vector3(0f, -3f, 0f);

    [Tooltip("Velocidad de traslación en metros/segundo.")]
    [SerializeField] private float velocidad = 3f;

    [Header("Giro al Lajar / Tirar Jugadores")]
    [Tooltip("Rotación en grados al llegar al destino (ej: Z = -90 gira a la derecha).")]
    [SerializeField] private Vector3 giroAlLlegar = new Vector3(0f, 0f, -90f);

    [Tooltip("Velocidad de giro en grados/segundo.")]
    [SerializeField] private float velocidadGiro = 220f;

    [Tooltip("Empuje lateral aplicado a los jugadores encima al empezar a girar.")]
    [SerializeField] private float fuerzaEmpujeCaida = 6.5f;

    [Tooltip("Si está activo, desactiva el Collider de la plataforma siempre que esté en la parte más baja / destino.")]
    [SerializeField] private bool desactivarColliderEnDestino = true;

    [Header("Tiempos (segundos)")]
    [Tooltip("Segundos que permanece en la posición inicial.")]
    [SerializeField] private float tiempoEnInicio = 3f;

    [Tooltip("Segundos que permanece girada en el destino antes de volver.")]
    [SerializeField] private float tiempoEnDestino = 2.5f;

    [Tooltip("Retraso inicial para desfasar varias plataformas.")]
    [SerializeField] private float retrasoInicial = 0f;

    private Rigidbody rb;
    private Collider colPlataforma;
    private Vector3 posInicio;
    private Vector3 posDestino;
    private Quaternion rotInicio;
    private Quaternion rotDestino;
    private Estado estado;
    private float esperaRestante;
    private readonly HashSet<Player_Movement> jugadoresEncima = new HashSet<Player_Movement>();

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;
        rb.interpolation = RigidbodyInterpolation.Interpolate;

        colPlataforma = GetComponent<Collider>();

        posInicio = transform.position;
        posDestino = posInicio + desplazamiento;
        rotInicio = transform.rotation;
        rotDestino = rotInicio * Quaternion.Euler(giroAlLlegar);

        estado = Estado.EsperandoInicio;
        esperaRestante = Mathf.Max(0f, retrasoInicial + tiempoEnInicio);
    }

    private void FixedUpdate()
    {
        switch (estado)
        {
            case Estado.EsperandoInicio:
                esperaRestante -= Time.fixedDeltaTime;
                if (esperaRestante <= 0f) estado = Estado.MoviendoADestino;
                break;

            case Estado.MoviendoADestino:
            {
                Vector3 sig = Vector3.MoveTowards(rb.position, posDestino, velocidad * Time.fixedDeltaTime);
                rb.MovePosition(sig);
                if (Vector3.SqrMagnitude(sig - posDestino) < 0.0001f)
                {
                    rb.MovePosition(posDestino);
                    SoltarJugadoresEncima();
                    if (desactivarColliderEnDestino && colPlataforma != null)
                    {
                        colPlataforma.enabled = false;
                    }
                    estado = Estado.GirandoEnDestino;
                }
                break;
            }

            case Estado.GirandoEnDestino:
            {
                Quaternion sigRot = Quaternion.RotateTowards(rb.rotation, rotDestino, velocidadGiro * Time.fixedDeltaTime);
                rb.MoveRotation(sigRot);

                if (Quaternion.Angle(sigRot, rotDestino) < 0.1f)
                {
                    rb.MoveRotation(rotDestino);
                    esperaRestante = tiempoEnDestino;
                    estado = Estado.EsperandoDestino;
                }
                break;
            }

            case Estado.EsperandoDestino:
                esperaRestante -= Time.fixedDeltaTime;
                if (esperaRestante <= 0f) estado = Estado.Enderezando;
                break;

            case Estado.Enderezando:
            {
                Quaternion sigRot = Quaternion.RotateTowards(rb.rotation, rotInicio, velocidadGiro * Time.fixedDeltaTime);
                rb.MoveRotation(sigRot);
                if (Quaternion.Angle(sigRot, rotInicio) < 0.1f)
                {
                    rb.MoveRotation(rotInicio);
                    if (colPlataforma != null) colPlataforma.enabled = true;
                    estado = Estado.VolviendoAInicio;
                }
                break;
            }

            case Estado.VolviendoAInicio:
            {
                Vector3 sig = Vector3.MoveTowards(rb.position, posInicio, velocidad * Time.fixedDeltaTime);
                rb.MovePosition(sig);
                if (Vector3.SqrMagnitude(sig - posInicio) < 0.0001f)
                {
                    rb.MovePosition(posInicio);
                    esperaRestante = tiempoEnInicio;
                    estado = Estado.EsperandoInicio;
                }
                break;
            }
        }
    }

    private void SoltarJugadoresEncima()
    {
        if (jugadoresEncima.Count == 0) return;

        // Dirección lateral hacia donde inclina la plataforma
        Vector3 dirCaida = (rotDestino * Vector3.up);
        dirCaida.y = 0f;
        if (dirCaida.sqrMagnitude < 0.01f) dirCaida = transform.right;
        dirCaida.Normalize();

        foreach (Player_Movement mov in jugadoresEncima)
        {
            if (mov == null) continue;
            mov.AplicarAturdimiento(0.35f);
            mov.AplicarImpulso(dirCaida * fuerzaEmpujeCaida + Vector3.down * 2.5f);
        }
        jugadoresEncima.Clear();
    }

    private void OnCollisionStay(Collision collision)
    {
        Player_Movement mov = collision.collider.GetComponentInParent<Player_Movement>();
        if (mov != null)
        {
            jugadoresEncima.Add(mov);
        }
    }

    private void OnCollisionExit(Collision collision)
    {
        Player_Movement mov = collision.collider.GetComponentInParent<Player_Movement>();
        if (mov != null)
        {
            jugadoresEncima.Remove(mov);
        }
    }

    private void OnDrawGizmosSelected()
    {
        Vector3 inicio = Application.isPlaying ? posInicio : transform.position;
        Vector3 fin = inicio + desplazamiento;
        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(inicio, fin);
        Gizmos.DrawWireCube(fin, transform.lossyScale);
    }
}
