using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Genera humo/vapor tóxico sutil en las fosas de ácido (ej. map_3 "Scrap Reactor").
/// Se auto-activa al cargar map_3 o cuando se coloca en la escena.
/// </summary>
public class ToxicPitSmoke : MonoBehaviour
{
    [SerializeField] private Color colorHumo = new Color(0.32f, 0.96f, 0.42f, 0.24f);
    [SerializeField] private float tasaEmision = 16f;
    [SerializeField] private float alturaEmision = -1.35f;

    private Material matHumo;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void RegistrarAutoHumo()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        IntentarCrearEnEscena(SceneManager.GetActiveScene().name);
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        IntentarCrearEnEscena(scene.name);
    }

    private static void IntentarCrearEnEscena(string sceneName)
    {
        if (!sceneName.Equals("map_3", System.StringComparison.OrdinalIgnoreCase)) return;
        if (FindAnyObjectByType<ToxicPitSmoke>() != null) return;

        GameObject go = new GameObject("Humo_Foso_Toxico");
        go.AddComponent<ToxicPitSmoke>();
    }

    private void Awake()
    {
        CrearEmisorHumo();
    }

    private void OnDestroy()
    {
        if (matHumo != null) Destroy(matHumo);
    }

    private void CrearEmisorHumo()
    {
        GameObject psObj = new GameObject("Particulas_HumoToxico");
        psObj.transform.SetParent(transform, false);
        psObj.transform.localPosition = new Vector3(0f, alturaEmision, 0f);

        ParticleSystem ps = psObj.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.loop = true;
        main.duration = 5f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(2.6f, 4.2f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.25f, 0.65f);
        main.startSize = new ParticleSystem.MinMaxCurve(2.2f, 3.8f);
        main.startColor = new ParticleSystem.MinMaxGradient(
            colorHumo,
            new Color(colorHumo.r * 0.7f, colorHumo.g, colorHumo.b * 0.85f, colorHumo.a * 0.65f)
        );
        main.gravityModifier = -0.05f;
        main.maxParticles = 70;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        var emission = ps.emission;
        emission.enabled = true;
        emission.rateOverTime = tasaEmision;

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(17f, 0.2f, 17f);

        var colorOverLife = ps.colorOverLifetime;
        colorOverLife.enabled = true;
        Gradient grad = new Gradient();
        grad.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(0f, 1f) }
        );
        colorOverLife.color = new ParticleSystem.MinMaxGradient(grad);

        var sizeOverLife = ps.sizeOverLifetime;
        sizeOverLife.enabled = true;
        sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.75f), new Keyframe(1f, 1.35f)));

        ParticleSystemRenderer rend = psObj.GetComponent<ParticleSystemRenderer>();
        Shader sh = Shader.Find("Sprites/Default");
        if (sh != null)
        {
            matHumo = new Material(sh);
            matHumo.mainTexture = CrearTexturaHumoSuave(64);
            rend.sharedMaterial = matHumo;
        }

        ps.Play();
    }

    private static Texture2D CrearTexturaHumoSuave(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
        Color[] px = new Color[size * size];
        float half = size * 0.5f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f - half) / half;
                float dy = (y + 0.5f - half) / half;
                float dist = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Pow(Mathf.Clamp01(1f - dist), 2.2f);
                px[y * size + x] = new Color(1f, 1f, 1f, a);
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        return tex;
    }
}
