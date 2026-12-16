using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Aplica un filtro gris a los botones cuando no están en hover (ratón) ni seleccionados (mando/teclado),
/// restaurando su color base y animando su icono al tener el foco.
/// </summary>
[RequireComponent(typeof(Selectable))]
public class UIButtonFocusTint : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
{
    public enum EfectoIcono
    {
        Auto,
        Ninguno,
        RotarContinuo,
        PulsoYLadeo,
        DeslizarSalida,
        FlotarYBalanceo,
        LadeoSuave
    }

    [Header("Filtro Gris (Sin Foco)")]
    [Range(0f, 1f)] [SerializeField] private float saturacionInactivo = 0.08f;
    [Range(0f, 1.5f)] [SerializeField] private float brilloInactivo = 0.70f;

    [Header("Animación de Foco")]
    [SerializeField] private float velocidadTransicion = 14f;
    [SerializeField] private float escalaEnFoco = 1.04f;

    [Header("Animación del Icono")]
    [Tooltip("Opcional: si se deja vacío, detecta automáticamente el Image/RawImage hijo del botón")]
    [SerializeField] private RectTransform iconoObjetivo;
    [SerializeField] private EfectoIcono efectoIcono = EfectoIcono.Auto;
    [SerializeField] private float velocidadRotacionRueda = -75f;

    private static Shader shaderFiltroGris;
    private static bool hookEscenaRegistrado;

    private Selectable selectable;
    private Graphic[] graficosImagen;
    private readonly List<Material> materialesInstanciados = new List<Material>();
    private Vector3 escalaOriginal = Vector3.one;

    private Vector2 iconoPosOriginal;
    private Quaternion iconoRotOriginal = Quaternion.identity;
    private Vector3 iconoEscalaOriginal = Vector3.one;
    private EfectoIcono efectoResuelto = EfectoIcono.Ninguno;
    private float direccionDeslizamiento = 1f;
    private float tiempoAnimIcono;
    private float velocidadGiroActual;

    private bool isHovered;
    private bool isSelected;
    private float factorFocoActual;
    private bool inicializado;

    private static readonly int PropSaturation = Shader.PropertyToID("_Saturation");
    private static readonly int PropBrightness = Shader.PropertyToID("_Brightness");

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void RegistrarAutoAplicacion()
    {
        if (hookEscenaRegistrado) return;
        hookEscenaRegistrado = true;
        SceneManager.sceneLoaded += OnSceneLoaded;
        AplicarATodosLosBotonesEscena();
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        AplicarATodosLosBotonesEscena();
    }

    public static void AplicarATodosLosBotonesEscena()
    {
        Button[] botones = FindObjectsByType<Button>(FindObjectsInactive.Include);
        foreach (Button btn in botones)
        {
            if (btn == null) continue;
            if (btn.GetComponent<UIButtonFocusTint>() == null)
            {
                btn.gameObject.AddComponent<UIButtonFocusTint>();
            }
        }

        Toggle[] toggles = FindObjectsByType<Toggle>(FindObjectsInactive.Include);
        foreach (Toggle tgl in toggles)
        {
            if (tgl == null) continue;
            if (tgl.GetComponent<UIButtonFocusTint>() == null)
            {
                tgl.gameObject.AddComponent<UIButtonFocusTint>();
            }
        }
    }

    private void Awake()
    {
        Inicializar();
    }

    private void OnEnable()
    {
        Inicializar();
        SincronizarSeleccionEventSystem();
        factorFocoActual = EstaEnFoco() ? 1f : 0f;
        tiempoAnimIcono = 0f;
        velocidadGiroActual = 0f;
        AplicarEstadoVisual(factorFocoActual);
        RestaurarIconoInstantaneo();
    }

    private void OnDisable()
    {
        isHovered = false;
        isSelected = false;
        factorFocoActual = 0f;
        velocidadGiroActual = 0f;
        AplicarEstadoVisual(0f);
        RestaurarIconoInstantaneo();
        transform.localScale = escalaOriginal;
    }

    private void OnDestroy()
    {
        foreach (Material mat in materialesInstanciados)
        {
            if (mat != null) Destroy(mat);
        }
        materialesInstanciados.Clear();
    }

    private void Update()
    {
        SincronizarSeleccionEventSystem();

        bool enFoco = EstaEnFoco();
        float objetivo = enFoco ? 1f : 0f;
        if (!Mathf.Approximately(factorFocoActual, objetivo))
        {
            factorFocoActual = Mathf.MoveTowards(factorFocoActual, objetivo, Time.unscaledDeltaTime * velocidadTransicion);
            AplicarEstadoVisual(factorFocoActual);
        }

        ActualizarAnimacionIcono(enFoco);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        isHovered = true;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isHovered = false;
    }

    public void OnSelect(BaseEventData eventData)
    {
        isSelected = true;
    }

    public void OnDeselect(BaseEventData eventData)
    {
        isSelected = false;
    }

    private void Inicializar()
    {
        if (inicializado) return;
        inicializado = true;

        selectable = GetComponent<Selectable>();
        escalaOriginal = transform.localScale;

        if (shaderFiltroGris == null)
        {
            shaderFiltroGris = Resources.Load<Shader>("Shaders/ButtonGreyFilter") ?? Shader.Find("UI/ButtonGreyFilter");
        }

        if (gameObject.name.StartsWith("Tarjeta_P"))
        {
            saturacionInactivo = 0.92f;
            brilloInactivo = 0.94f;
            escalaEnFoco = 1.015f;
        }

        Graphic[] todos = GetComponentsInChildren<Graphic>(true);
        var lista = new List<Graphic>();

        foreach (Graphic g in todos)
        {
            if (g is Image || g is RawImage)
            {
                lista.Add(g);
                if (shaderFiltroGris != null)
                {
                    Material mat = new Material(shaderFiltroGris);
                    g.material = mat;
                    materialesInstanciados.Add(mat);
                }
            }
        }

        graficosImagen = lista.ToArray();
        InicializarIcono();
    }

    private void InicializarIcono()
    {
        if (iconoObjetivo == null)
        {
            iconoObjetivo = BuscarIconoAutomatico();
        }

        if (iconoObjetivo != null)
        {
            iconoPosOriginal = iconoObjetivo.anchoredPosition;
            iconoRotOriginal = iconoObjetivo.localRotation;
            iconoEscalaOriginal = iconoObjetivo.localScale;
        }

        efectoResuelto = ResolverEfectoIcono();
    }

    private RectTransform BuscarIconoAutomatico()
    {
        Graphic bg = selectable != null ? selectable.targetGraphic : null;
        RectTransform candidatoSecundario = null;

        foreach (Graphic g in GetComponentsInChildren<Graphic>(true))
        {
            if (!(g is Image || g is RawImage)) continue;
            if (g == bg || g.gameObject == gameObject) continue;

            string nombre = g.gameObject.name.ToLowerInvariant();
            if (nombre.Contains("bg") || nombre.Contains("fondo") || nombre.Contains("border") ||
                nombre.Contains("borde") || nombre.Contains("shadow") || nombre.Contains("sombra"))
            {
                continue;
            }

            if (nombre.Contains("icon") || nombre.Contains("ico") || nombre.Contains("gear") ||
                nombre.Contains("rueda") || nombre.Contains("tuerca") || nombre.Contains("img"))
            {
                return g.rectTransform;
            }

            if (candidatoSecundario == null)
            {
                candidatoSecundario = g.rectTransform;
            }
        }

        return candidatoSecundario;
    }

    private EfectoIcono ResolverEfectoIcono()
    {
        if (efectoIcono != EfectoIcono.Auto) return efectoIcono;

        string contexto = gameObject.name.ToLowerInvariant();
        if (iconoObjetivo != null)
        {
            contexto += " " + iconoObjetivo.name.ToLowerInvariant();
        }

        // No animar la barra de color ni el contenido de las tarjetas o toggles del Lobby
        if (GetComponent<Toggle>() != null || contexto.Contains("tarjeta_") || contexto.Contains("barracolor") || contexto.Contains("switch_"))
            return EfectoIcono.Ninguno;

        if (ContieneAlguno(contexto, "option", "opcion", "setting", "ajuste", "config", "gear", "rueda", "tuerca"))
            return EfectoIcono.RotarContinuo;

        if (ContieneAlguno(contexto, "restart", "reiniciar", "retry", "reset", "refresh"))
        {
            velocidadRotacionRueda = Mathf.Abs(velocidadRotacionRueda);
            return EfectoIcono.RotarContinuo;
        }

        if (ContieneAlguno(contexto, "play", "jugar", "empezar", "start", "resume", "reanudar", "continuar"))
            return EfectoIcono.PulsoYLadeo;

        if (ContieneAlguno(contexto, "back", "volver", "return", "atras"))
        {
            direccionDeslizamiento = -1f;
            return EfectoIcono.DeslizarSalida;
        }

        if (ContieneAlguno(contexto, "quit", "exit", "salir", "close", "cerrar"))
        {
            direccionDeslizamiento = 1f;
            return EfectoIcono.DeslizarSalida;
        }

        if (ContieneAlguno(contexto, "credit", "info", "help", "ayuda", "trofeo", "rank"))
            return EfectoIcono.FlotarYBalanceo;

        return EfectoIcono.LadeoSuave;
    }

    private static bool ContieneAlguno(string texto, params string[] palabras)
    {
        foreach (string p in palabras)
        {
            if (texto.Contains(p)) return true;
        }
        return false;
    }

    private void ActualizarAnimacionIcono(bool enFoco)
    {
        if (iconoObjetivo == null || efectoResuelto == EfectoIcono.Ninguno) return;

        float dt = Time.unscaledDeltaTime;

        if (efectoResuelto == EfectoIcono.RotarContinuo)
        {
            float velObjetivo = enFoco ? velocidadRotacionRueda : 0f;
            velocidadGiroActual = Mathf.MoveTowards(velocidadGiroActual, velObjetivo, dt * 260f);
            if (Mathf.Abs(velocidadGiroActual) > 0.1f)
            {
                iconoObjetivo.Rotate(0f, 0f, velocidadGiroActual * dt);
            }

            Vector3 escObj = iconoEscalaOriginal * (enFoco ? 1.08f : 1f);
            iconoObjetivo.localScale = Vector3.Lerp(iconoObjetivo.localScale, escObj, dt * 10f);
            return;
        }

        if (!enFoco)
        {
            tiempoAnimIcono = 0f;
            iconoObjetivo.anchoredPosition = Vector2.Lerp(iconoObjetivo.anchoredPosition, iconoPosOriginal, dt * 12f);
            iconoObjetivo.localRotation = Quaternion.Slerp(iconoObjetivo.localRotation, iconoRotOriginal, dt * 12f);
            iconoObjetivo.localScale = Vector3.Lerp(iconoObjetivo.localScale, iconoEscalaOriginal, dt * 12f);
            return;
        }

        tiempoAnimIcono += dt;

        switch (efectoResuelto)
        {
            case EfectoIcono.PulsoYLadeo:
            {
                float pulso = 1.08f + Mathf.Sin(tiempoAnimIcono * 6.5f) * 0.06f;
                float angulo = Mathf.Sin(tiempoAnimIcono * 4.5f) * 6f;
                iconoObjetivo.localScale = iconoEscalaOriginal * pulso;
                iconoObjetivo.localRotation = iconoRotOriginal * Quaternion.Euler(0f, 0f, angulo);
                break;
            }
            case EfectoIcono.DeslizarSalida:
            {
                float desplazamiento = 5f + Mathf.Sin(tiempoAnimIcono * 5f) * 3f;
                Vector2 posObj = iconoPosOriginal + new Vector2(desplazamiento * direccionDeslizamiento, 0f);
                iconoObjetivo.anchoredPosition = Vector2.Lerp(iconoObjetivo.anchoredPosition, posObj, dt * 12f);
                iconoObjetivo.localRotation = iconoRotOriginal * Quaternion.Euler(0f, 0f, -6f * direccionDeslizamiento);
                iconoObjetivo.localScale = Vector3.Lerp(iconoObjetivo.localScale, iconoEscalaOriginal * 1.06f, dt * 10f);
                break;
            }
            case EfectoIcono.FlotarYBalanceo:
            {
                float flotaY = Mathf.Sin(tiempoAnimIcono * 4.2f) * 4.5f;
                float balanceo = Mathf.Sin(tiempoAnimIcono * 2.8f) * 8f;
                iconoObjetivo.anchoredPosition = iconoPosOriginal + new Vector2(0f, flotaY);
                iconoObjetivo.localRotation = iconoRotOriginal * Quaternion.Euler(0f, 0f, balanceo);
                iconoObjetivo.localScale = Vector3.Lerp(iconoObjetivo.localScale, iconoEscalaOriginal * 1.08f, dt * 10f);
                break;
            }
            case EfectoIcono.LadeoSuave:
            {
                float tilt = Mathf.Sin(tiempoAnimIcono * 4.5f) * 7f;
                iconoObjetivo.localRotation = iconoRotOriginal * Quaternion.Euler(0f, 0f, tilt);
                iconoObjetivo.localScale = Vector3.Lerp(iconoObjetivo.localScale, iconoEscalaOriginal * 1.08f, dt * 10f);
                break;
            }
        }
    }

    private void RestaurarIconoInstantaneo()
    {
        if (iconoObjetivo == null) return;
        iconoObjetivo.anchoredPosition = iconoPosOriginal;
        if (efectoResuelto != EfectoIcono.RotarContinuo)
        {
            iconoObjetivo.localRotation = iconoRotOriginal;
        }
        iconoObjetivo.localScale = iconoEscalaOriginal;
    }

    private void SincronizarSeleccionEventSystem()
    {
        if (EventSystem.current == null) return;
        bool esSeleccionActual = EventSystem.current.currentSelectedGameObject == gameObject;
        if (esSeleccionActual != isSelected)
        {
            isSelected = esSeleccionActual;
        }
    }

    private bool EstaEnFoco()
    {
        if (selectable != null && !selectable.IsInteractable()) return false;
        return isHovered || isSelected;
    }

    private void AplicarEstadoVisual(float t)
    {
        float sat = Mathf.Lerp(saturacionInactivo, 1f, t);
        float brillo = Mathf.Lerp(brilloInactivo, 1f, t);

        if (materialesInstanciados.Count > 0)
        {
            foreach (Material mat in materialesInstanciados)
            {
                if (mat == null) continue;
                mat.SetFloat(PropSaturation, sat);
                mat.SetFloat(PropBrightness, brillo);
            }
        }
        else if (graficosImagen != null)
        {
            Color fallbackTint = Color.Lerp(new Color(0.55f, 0.55f, 0.55f, 1f), Color.white, t);
            foreach (Graphic g in graficosImagen)
            {
                if (g != null) g.color = fallbackTint;
            }
        }

        float escala = Mathf.Lerp(1f, escalaEnFoco, t);
        transform.localScale = escalaOriginal * escala;
    }
}
