using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class Recicladora : MonoBehaviour
{
    [Header("Tiempos de Reciclaje")]
    [SerializeField] private float tiempoBase = 1.5f;
    [SerializeField] private float tiempoExtraPorPieza = 0.15f;
    [SerializeField] private float tiempoMaximo = 4.0f;

    [Header("Multiplicador por Carga (Riesgo / Recompensa)")]
    [SerializeField] private int umbralMedio = 30;
    [SerializeField] private float multiplicadorMedio = 1.25f;

    [SerializeField] private int umbralAlto = 60;
    [SerializeField] private float multiplicadorAlto = 1.5f;

    [SerializeField] private int umbralMaximo = 100;
    [SerializeField] private float multiplicadorMaximo = 2.0f;

    [Header("Animación de Rodillos")]
    [SerializeField] private float velocidadGiroReposo = 140f;
    [SerializeField] private float velocidadGiroReciclando = 360f;
    [SerializeField] private Transform rodilloIzquierdo;
    [SerializeField] private Transform rodilloDerecho;

    [Header("UI Opcional en Escena")]
    [SerializeField] private TMP_Text textoEstado;
    [SerializeField] private Image barraProgreso;

    private readonly Dictionary<Player_TrashCollector, float> progresoJugadores = new Dictionary<Player_TrashCollector, float>();
    private readonly List<Player_TrashCollector> bufferJugadores = new List<Player_TrashCollector>();
    private Vector3 centroLocalIzquierdo;
    private Vector3 centroLocalDerecho;
    private bool hayAlguienReciclando;

    private void Start()
    {
        InicializarRodillos();
        ActualizarVisual(0f, null, 1f);
    }

    private void OnTriggerEnter(Collider other)
    {
        Player_TrashCollector jugador = other.GetComponent<Player_TrashCollector>() ?? other.GetComponentInParent<Player_TrashCollector>();
        if (jugador != null && !progresoJugadores.ContainsKey(jugador))
        {
            progresoJugadores.Add(jugador, 0f);
        }
    }

    private void OnTriggerExit(Collider other)
    {
        Player_TrashCollector jugador = other.GetComponent<Player_TrashCollector>() ?? other.GetComponentInParent<Player_TrashCollector>();
        if (jugador != null && progresoJugadores.ContainsKey(jugador))
        {
            progresoJugadores.Remove(jugador);
            if (progresoJugadores.Count == 0)
            {
                ActualizarVisual(0f, null, 1f);
            }
        }
    }

    private void Update()
    {
        hayAlguienReciclando = false;

        if (progresoJugadores.Count > 0)
        {
            bufferJugadores.Clear();
            bufferJugadores.AddRange(progresoJugadores.Keys);

            Player_TrashCollector jugadorVisible = null;
            float mejorProgreso = 0f;
            float multiplicadorVisible = 1f;

            foreach (var jugador in bufferJugadores)
            {
                if (jugador == null)
                {
                    progresoJugadores.Remove(jugador);
                    continue;
                }

                if (!jugador.TieneChatarraPendiente)
                {
                    progresoJugadores[jugador] = 0f;
                    continue;
                }

                hayAlguienReciclando = true;

                float tiempoNecesario = CalcularTiempoReciclaje(jugador.PiezasPendientes);
                float acumulado = progresoJugadores[jugador] + Time.deltaTime;
                float porcentaje = Mathf.Clamp01(acumulado / tiempoNecesario);
                float multiplicador = CalcularMultiplicador(jugador.ChatarraPendiente);

                if (acumulado >= tiempoNecesario)
                {
                    int puntosGanados = jugador.AsegurarChatarra(multiplicador);
                    progresoJugadores[jugador] = 0f;
                    AudioManager.ReproducirSFX(AudioManager.TipoSFX.Reciclar);
                    Debug.Log($"[Recicladora] Jugador {jugador.PlayerIndex + 1} aseguró +{puntosGanados} pts (x{multiplicador:0.##})");
                    ActualizarVisual(0f, null, 1f);
                    continue;
                }

                progresoJugadores[jugador] = acumulado;

                if (porcentaje >= mejorProgreso)
                {
                    mejorProgreso = porcentaje;
                    jugadorVisible = jugador;
                    multiplicadorVisible = multiplicador;
                }
            }

            if (jugadorVisible != null)
            {
                ActualizarVisual(mejorProgreso, jugadorVisible, multiplicadorVisible);
            }
        }

        AnimarRodillos();
    }

    private void InicializarRodillos()
    {
        if (rodilloIzquierdo == null)
        {
            rodilloIzquierdo = BuscarHijoPorNombre("Recicladora_RodilloIzquierdo");
        }
        if (rodilloDerecho == null)
        {
            rodilloDerecho = BuscarHijoPorNombre("Recicladora_RodilloDerecho");
        }

        centroLocalIzquierdo = ObtenerCentroLocalMalla(rodilloIzquierdo);
        centroLocalDerecho = ObtenerCentroLocalMalla(rodilloDerecho);
    }

    private Transform BuscarHijoPorNombre(string nombre)
    {
        Transform[] hijos = GetComponentsInChildren<Transform>(true);
        foreach (var t in hijos)
        {
            if (t.name == nombre) return t;
        }
        return null;
    }

    private static Vector3 ObtenerCentroLocalMalla(Transform objetivo)
    {
        if (objetivo == null) return Vector3.zero;
        MeshFilter mf = objetivo.GetComponent<MeshFilter>();
        if (mf != null && mf.sharedMesh != null)
        {
            return mf.sharedMesh.bounds.center;
        }
        return Vector3.zero;
    }

    private void AnimarRodillos()
    {
        float velocidad = hayAlguienReciclando ? velocidadGiroReciclando : velocidadGiroReposo;
        float paso = velocidad * Time.deltaTime;

        if (rodilloIzquierdo != null)
        {
            Vector3 pivote = rodilloIzquierdo.TransformPoint(centroLocalIzquierdo);
            rodilloIzquierdo.RotateAround(pivote, rodilloIzquierdo.forward, -paso);
        }

        if (rodilloDerecho != null)
        {
            Vector3 pivote = rodilloDerecho.TransformPoint(centroLocalDerecho);
            rodilloDerecho.RotateAround(pivote, rodilloDerecho.forward, paso);
        }
    }

    public float CalcularMultiplicador(int chatarraPendiente)
    {
        if (chatarraPendiente >= umbralMaximo) return multiplicadorMaximo;
        if (chatarraPendiente >= umbralAlto) return multiplicadorAlto;
        if (chatarraPendiente >= umbralMedio) return multiplicadorMedio;
        return 1.0f;
    }

    private float CalcularTiempoReciclaje(int cantidadPiezas)
    {
        float total = tiempoBase + Mathf.Max(0, cantidadPiezas - 1) * tiempoExtraPorPieza;
        return Mathf.Min(total, tiempoMaximo);
    }

    private void ActualizarVisual(float progreso, Player_TrashCollector jugador, float multiplicador)
    {
        if (barraProgreso != null)
        {
            barraProgreso.fillAmount = progreso;
        }

        if (textoEstado != null)
        {
            if (jugador == null || progreso <= 0f)
            {
                textoEstado.text = "";
            }
            else
            {
                int porcentaje = Mathf.RoundToInt(progreso * 100f);
                textoEstado.text = $"P{jugador.PlayerIndex + 1} reciclando... {porcentaje}% (x{multiplicador:0.##})";
            }
        }
    }
}
