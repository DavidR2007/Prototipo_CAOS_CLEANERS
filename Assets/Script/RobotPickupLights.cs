using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Enciende y hace parpadear las pequeñas luces LED del modelo del robot (ej: ChaosCleanerBot.fbx)
/// cuando recoge basura. Busca automáticamente hijos con "Luz_LED" o "LED" en el nombre.
/// </summary>
public class RobotPickupLights : MonoBehaviour
{
    [Header("Colores y Brillo")]
    [SerializeField] private Color colorApagado = new Color(0.10f, 0.18f, 0.14f);
    [SerializeField] private Color colorEncendido = new Color(0.25f, 1.00f, 0.45f);
    [SerializeField] private Color colorGolpe = new Color(1.00f, 0.16f, 0.14f);
    [SerializeField] private float intensidadEmision = 3.2f;
    [SerializeField] private float duracionDestello = 0.85f;

    [Header("Luz Puntual Opcional")]
    [SerializeField] private bool usarPointLight = true;
    [SerializeField] private float intensidadLuz = 3.5f;
    [SerializeField] private float intensidadLuzGolpe = 9.0f;
    [SerializeField] private float rangoLuz = 4.2f;

    [Header("Partículas Leves al Recoger")]
    [SerializeField] private int particulasPorRecogida = 5;
    [SerializeField] private int maxParticulasSimultaneas = 18;
    [SerializeField] private float cooldownParticulas = 0.14f;

    private readonly List<Renderer> renderersLed = new List<Renderer>();
    private Material matLedInstancia;
    private Material matParticulas;
    private Light luzPuntual;
    private ParticleSystem sistemaParticulas;
    private Player_TrashCollector collector;
    private Player_Combat combat;
    private Coroutine rutinaDestello;
    private float ultimoBurstParticulas = -10f;
    private bool suscritoEventos;

    private void Awake()
    {
        ResolverReferencias();
        BuscarLucesLED();
        CrearMaterialYPointLight();
        AplicarIntensidad(0f, colorEncendido, intensidadLuz);
    }

    private void Start()
    {
        ResolverReferencias();
        SuscribirEventos();
    }

    private void OnEnable()
    {
        ResolverReferencias();
        SuscribirEventos();
    }

    private void OnDisable()
    {
        DesuscribirEventos();
    }

    private void ResolverReferencias()
    {
        if (collector == null) collector = GetComponent<Player_TrashCollector>() ?? GetComponentInParent<Player_TrashCollector>();
        if (combat == null) combat = GetComponent<Player_Combat>() ?? GetComponentInParent<Player_Combat>();
    }

    private void SuscribirEventos()
    {
        if (suscritoEventos) return;
        if (collector != null) collector.OnBasuraRecogida += AlRecogerBasura;
        if (combat != null) combat.OnGolpeRecibido += AlRecibirGolpe;
        if (collector != null || combat != null) suscritoEventos = true;
    }

    private void DesuscribirEventos()
    {
        if (!suscritoEventos) return;
        if (collector != null) collector.OnBasuraRecogida -= AlRecogerBasura;
        if (combat != null) combat.OnGolpeRecibido -= AlRecibirGolpe;
        suscritoEventos = false;
    }

    private void OnDestroy()
    {
        if (matLedInstancia != null) Destroy(matLedInstancia);
        if (matParticulas != null) Destroy(matParticulas);
    }

    private void BuscarLucesLED()
    {
        renderersLed.Clear();
        Renderer[] todos = GetComponentsInChildren<Renderer>(includeInactive: true);
        foreach (Renderer r in todos)
        {
            if (r == null) continue;
            string n = r.gameObject.name;
            if (n.IndexOf("Luz_LED", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                n.IndexOf("LED", System.StringComparison.OrdinalIgnoreCase) >= 0)
            {
                renderersLed.Add(r);
            }
        }
    }

    private void CrearMaterialYPointLight()
    {
        Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        matLedInstancia = new Material(sh);
        matLedInstancia.EnableKeyword("_EMISSION");

        foreach (Renderer r in renderersLed)
        {
            r.sharedMaterial = matLedInstancia;
        }

        if (usarPointLight)
        {
            GameObject luzObj = new GameObject("Luz_Pickup_LED");
            luzObj.transform.SetParent(transform, false);
            luzObj.transform.localPosition = new Vector3(0f, 1.35f, 0f);
            luzPuntual = luzObj.AddComponent<Light>();
            luzPuntual.type = LightType.Point;
            luzPuntual.color = colorEncendido;
            luzPuntual.range = rangoLuz;
            luzPuntual.intensity = 0f;
        }

        CrearSistemaParticulasLeves();
    }

    private void CrearSistemaParticulasLeves()
    {
        GameObject psObj = new GameObject("Particulas_Pickup_Leves");
        psObj.transform.SetParent(transform, false);
        psObj.transform.localPosition = new Vector3(0f, 0.95f, 0f);

        sistemaParticulas = psObj.AddComponent<ParticleSystem>();
        sistemaParticulas.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = sistemaParticulas.main;
        main.playOnAwake = false;
        main.loop = false;
        main.duration = 0.5f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.28f, 0.48f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(1.4f, 2.8f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.14f);
        main.startColor = new ParticleSystem.MinMaxGradient(colorEncendido, new Color(0.85f, 1f, 0.6f, 1f));
        main.gravityModifier = -0.25f;
        main.maxParticles = Mathf.Max(5, maxParticulasSimultaneas);
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        var emission = sistemaParticulas.emission;
        emission.enabled = false;

        var shape = sistemaParticulas.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.35f;

        var sizeOverLifetime = sistemaParticulas.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        AnimationCurve curve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0f));
        sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, curve);

        ParticleSystemRenderer psRend = psObj.GetComponent<ParticleSystemRenderer>();
        Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Particles/Standard Unlit");
        if (sh != null)
        {
            matParticulas = new Material(sh);
            matParticulas.SetColor("_BaseColor", colorEncendido);
            matParticulas.SetColor("_Color", colorEncendido);
            psRend.sharedMaterial = matParticulas;
        }
    }

    private void AlRecogerBasura()
    {
        if (rutinaDestello != null) StopCoroutine(rutinaDestello);
        rutinaDestello = StartCoroutine(RutinaDestello(colorEncendido, duracionDestello, intensidadLuz));

        EmitirParticulas(colorEncendido, particulasPorRecogida, respetarCooldown: true);
    }

    private void AlRecibirGolpe()
    {
        if (rutinaDestello != null) StopCoroutine(rutinaDestello);
        rutinaDestello = StartCoroutine(RutinaDestello(colorGolpe, 0.75f, intensidadLuzGolpe));

        EmitirParticulas(colorGolpe, 7, respetarCooldown: false);
    }

    private void EmitirParticulas(Color color, int cantidad, bool respetarCooldown)
    {
        if (sistemaParticulas == null) return;
        if (respetarCooldown && Time.time - ultimoBurstParticulas < cooldownParticulas) return;
        if (respetarCooldown) ultimoBurstParticulas = Time.time;

        var main = sistemaParticulas.main;
        main.startColor = new ParticleSystem.MinMaxGradient(color, Color.Lerp(color, Color.white, 0.35f));
        if (matParticulas != null)
        {
            matParticulas.SetColor("_BaseColor", color);
            matParticulas.SetColor("_Color", color);
        }
        sistemaParticulas.Emit(cantidad);
    }

    private IEnumerator RutinaDestello(Color colorObjetivo, float duracion, float maxLuz)
    {
        float t = 0f;
        while (t < duracion)
        {
            t += Time.deltaTime;
            float u = Mathf.Clamp01(t / duracion);
            // Dos pulsos rápidos al inicio y luego desvanecimiento suave
            float pulso = u < 0.35f
                ? 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(u * Mathf.PI * 6f))
                : 1f - ((u - 0.35f) / 0.65f);

            AplicarIntensidad(Mathf.Clamp01(pulso), colorObjetivo, maxLuz);
            yield return null;
        }

        AplicarIntensidad(0f, colorObjetivo, maxLuz);
        rutinaDestello = null;
    }

    private void AplicarIntensidad(float factor, Color colorObjetivo, float maxLuz)
    {
        if (matLedInstancia != null)
        {
            Color baseCol = Color.Lerp(colorApagado, colorObjetivo, factor);
            matLedInstancia.SetColor("_BaseColor", baseCol);
            matLedInstancia.SetColor("_Color", baseCol);
            matLedInstancia.SetColor("_EmissionColor", colorObjetivo * (intensidadEmision * factor));
        }

        if (luzPuntual != null)
        {
            luzPuntual.color = colorObjetivo;
            luzPuntual.intensity = maxLuz * factor;
        }
    }
}
