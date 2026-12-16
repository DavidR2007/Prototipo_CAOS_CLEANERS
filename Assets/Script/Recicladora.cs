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

    [Header("Partículas de Reciclaje")]
    [SerializeField] private ParticleSystem particulasReciclaje;

    private readonly Dictionary<Player_TrashCollector, float> progresoJugadores = new Dictionary<Player_TrashCollector, float>();
    private readonly List<Player_TrashCollector> bufferJugadores = new List<Player_TrashCollector>();
    private Vector3 centroLocalIzquierdo;
    private Vector3 centroLocalDerecho;
    private bool hayAlguienReciclando;
    private Material matParticulasAuto;

    private void Start()
    {
        InicializarRodillos();
        AsegurarParticulasReciclaje();
        ActualizarVisual(0f, null, 1f);
    }

    private void OnDestroy()
    {
        if (matParticulasAuto != null) Destroy(matParticulasAuto);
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
                    if (particulasReciclaje != null) particulasReciclaje.Emit(18);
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
        ActualizarParticulasReciclaje();
    }

    private void AsegurarParticulasReciclaje()
    {
        if (particulasReciclaje != null) return;

        GameObject fxObj = new GameObject("Particulas_Reciclaje");
        fxObj.transform.SetParent(transform, false);

        if (rodilloIzquierdo != null && rodilloDerecho != null)
        {
            Vector3 pIzq = rodilloIzquierdo.TransformPoint(centroLocalIzquierdo);
            Vector3 pDer = rodilloDerecho.TransformPoint(centroLocalDerecho);
            fxObj.transform.position = (pIzq + pDer) * 0.5f + Vector3.up * 0.25f;
        }
        else
        {
            fxObj.transform.localPosition = new Vector3(0f, 0.9f, 0f);
        }

        particulasReciclaje = fxObj.AddComponent<ParticleSystem>();
        particulasReciclaje.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = particulasReciclaje.main;
        main.playOnAwake = false;
        main.loop = true;
        main.duration = 1f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.75f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(2.2f, 4.5f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.18f);
        main.gravityModifier = 0.65f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 80;
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(0.32f, 0.95f, 1.0f, 1f),
            new Color(1.0f, 0.80f, 0.22f, 1f)
        );

        var emission = particulasReciclaje.emission;
        emission.rateOverTime = 26f;

        var shape = particulasReciclaje.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 32f;
        shape.radius = 0.45f;
        shape.rotation = new Vector3(-90f, 0f, 0f);

        var sizeOverLifetime = particulasReciclaje.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        AnimationCurve curve = new AnimationCurve(
            new Keyframe(0f, 1f),
            new Keyframe(1f, 0f)
        );
        sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, curve);

        var rend = fxObj.GetComponent<ParticleSystemRenderer>();
        if (rend != null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit")
                ?? Shader.Find("Particles/Standard Unlit")
                ?? Shader.Find("Sprites/Default");
            if (shader != null)
            {
                matParticulasAuto = new Material(shader);
                rend.sharedMaterial = matParticulasAuto;
            }
        }
    }

    private void ActualizarParticulasReciclaje()
    {
        if (particulasReciclaje == null) return;

        if (hayAlguienReciclando)
        {
            if (!particulasReciclaje.isPlaying)
            {
                particulasReciclaje.Play();
            }
        }
        else if (particulasReciclaje.isPlaying)
        {
            particulasReciclaje.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }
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
                textoEstado.text = $"P{jugador.PlayerIndex + 1} recycling... {porcentaje}% (x{multiplicador:0.##})";
            }
        }
    }
}
