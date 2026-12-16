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
    [SerializeField] private float intensidadEmision = 3.2f;
    [SerializeField] private float duracionDestello = 0.85f;

    [Header("Luz Puntual Opcional")]
    [SerializeField] private bool usarPointLight = true;
    [SerializeField] private float intensidadLuz = 2.4f;
    [SerializeField] private float rangoLuz = 2.8f;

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
    private Coroutine rutinaDestello;
    private float ultimoBurstParticulas = -10f;

    private void Awake()
    {
        collector = GetComponent<Player_TrashCollector>() ?? GetComponentInParent<Player_TrashCollector>();
        BuscarLucesLED();
        CrearMaterialYPointLight();
        AplicarIntensidad(0f);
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
        rutinaDestello = StartCoroutine(RutinaDestello());

        if (sistemaParticulas != null && Time.time - ultimoBurstParticulas >= cooldownParticulas)
        {
            ultimoBurstParticulas = Time.time;
            sistemaParticulas.Emit(particulasPorRecogida);
        }
    }

    private IEnumerator RutinaDestello()
    {
        float t = 0f;
        while (t < duracionDestello)
        {
            t += Time.deltaTime;
            float u = Mathf.Clamp01(t / duracionDestello);
            // Dos pulsos rápidos al inicio y luego desvanecimiento suave
            float pulso = u < 0.35f
                ? 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(u * Mathf.PI * 6f))
                : 1f - ((u - 0.35f) / 0.65f);

            AplicarIntensidad(Mathf.Clamp01(pulso));
            yield return null;
        }

        AplicarIntensidad(0f);
        rutinaDestello = null;
    }

    private void AplicarIntensidad(float factor)
    {
        if (matLedInstancia != null)
        {
            Color baseCol = Color.Lerp(colorApagado, colorEncendido, factor);
            matLedInstancia.SetColor("_BaseColor", baseCol);
            matLedInstancia.SetColor("_Color", baseCol);
            matLedInstancia.SetColor("_EmissionColor", colorEncendido * (intensidadEmision * factor));
        }

        if (luzPuntual != null)
        {
            luzPuntual.intensity = intensidadLuz * factor;
        }
    }
}
