using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Menú de Pausa en partida para Chaos Cleaners.
/// Cumple con la normativa académica de ENTI-UB (Sección 6.9 de la Guía).
/// 
/// Características:
/// - Se abre/cierra pulsando Escape en Teclado o el botón Start/Menu en Gamepad.
/// - Congela y reanuda el tiempo de físicas (Time.timeScale).
/// - Permite reanudar, reiniciar la partida, abrir opciones o salir al menú principal.
/// </summary>
public class PauseMenu : MonoBehaviour
{
    [Header("Paneles UI")]
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private GameObject optionsPanel;

    [Header("Primer Botón Seleccionado (Soporte Mando)")]
    [SerializeField] private Button firstPauseButton;
    [SerializeField] private Button firstOptionsButton;

    [Header("Navegación")]
    [Tooltip("Nombre de la escena del Menú Principal")]
    [SerializeField] private string mainMenuSceneName = "MAIN_MENU";

    [Header("Animación de Tarjeta (Abajo -> Arriba)")]
    [SerializeField] private float duracionEntrada = 0.28f;
    [SerializeField] private float duracionSalida = 0.20f;
    [SerializeField] private float distanciaDeslizamiento = 650f;

    private bool isPaused = false;
    private RectTransform pausePanelRt;
    private CanvasGroup pausePanelCg;
    private Vector2 pausePanelPosOriginal;
    private bool panelInicializado = false;
    private Coroutine rutinaAnimacion;

    public bool IsOptionsOpen => optionsPanel != null && optionsPanel.activeSelf;

    public bool IsPaused => isPaused;

    private void Awake()
    {
        InicializarAnimacionPanel();
    }

    private void Start()
    {
        InicializarAnimacionPanel();
        CloseAllPanels();
        Time.timeScale = 1f;
    }

    private void InicializarAnimacionPanel()
    {
        if (panelInicializado || pausePanel == null) return;
        panelInicializado = true;

        pausePanelRt = pausePanel.GetComponent<RectTransform>();
        if (pausePanelRt != null)
        {
            pausePanelPosOriginal = pausePanelRt.anchoredPosition;
        }

        pausePanelCg = pausePanel.GetComponent<CanvasGroup>();
        if (pausePanelCg == null)
        {
            pausePanelCg = pausePanel.AddComponent<CanvasGroup>();
        }
    }

    private void Update()
    {
        CheckPauseInput();
    }

    private void CheckPauseInput()
    {
        if (GameTimer.Instance != null && GameTimer.Instance.PartidaTerminada) return;

        bool pausePressed = false;

        // Teclado (Tecla Escape)
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            pausePressed = true;
        }

        // Mandos conectados (Botón Start / Options / Menu)
        if (!pausePressed && Gamepad.current != null && Gamepad.current.startButton.wasPressedThisFrame)
        {
            pausePressed = true;
        }

        // Petición de pausa desde el mando móvil (Controller_CC)
        if (!pausePressed && NetworkServer.Instance != null && NetworkServer.Instance.ConsumePauseRequest())
        {
            pausePressed = true;
        }

        if (pausePressed)
        {
            // Si está en opciones, volver al menú de pausa; de lo contrario alternar pausa
            if (optionsPanel != null && optionsPanel.activeSelf)
            {
                CloseOptions();
            }
            else
            {
                TogglePause();
            }
        }
    }

    public void TogglePause()
    {
        InicializarAnimacionPanel();
        isPaused = !isPaused;
        Time.timeScale = isPaused ? 0f : 1f;

        if (optionsPanel != null) optionsPanel.SetActive(false);

        if (isPaused)
        {
            if (pausePanel != null)
            {
                pausePanel.SetActive(true);
                pausePanel.transform.SetAsLastSibling();
                LanzarAnimacionTarjeta(abrir: true);
            }
            SelectButton(firstPauseButton);
        }
        else
        {
            if (pausePanel != null && pausePanel.activeSelf)
            {
                LanzarAnimacionTarjeta(abrir: false);
            }
        }

        NetworkServer.Instance?.BroadcastPaused(isPaused);
        AudioManager.Instance?.SetPauseMusicMode(isPaused);
    }

    public void ResumeGame()
    {
        InicializarAnimacionPanel();
        isPaused = false;
        Time.timeScale = 1f;
        if (optionsPanel != null) optionsPanel.SetActive(false);
        if (pausePanel != null && pausePanel.activeSelf)
        {
            LanzarAnimacionTarjeta(abrir: false);
        }
        NetworkServer.Instance?.BroadcastPaused(false);
        AudioManager.Instance?.SetPauseMusicMode(false);
    }

    public void RestartMatch()
    {
        Time.timeScale = 1f;
        ScreenTransitionOverlay.CargarEscena(SceneManager.GetActiveScene().name);
    }

    public void OpenOptions()
    {
        ScreenTransitionOverlay.CambiarPanel(() =>
        {
            if (pausePanel != null) pausePanel.SetActive(false);
            if (optionsPanel != null)
            {
                optionsPanel.SetActive(true);
                optionsPanel.transform.SetAsLastSibling();
            }
            SelectButton(firstOptionsButton);
        });
    }

    public void CloseOptions()
    {
        ScreenTransitionOverlay.CambiarPanel(() =>
        {
            if (optionsPanel != null) optionsPanel.SetActive(false);
            if (pausePanel != null)
            {
                pausePanel.SetActive(true);
                pausePanel.transform.SetAsLastSibling();
            }
            SelectButton(firstPauseButton);
        });
    }

    public void QuitToMainMenu()
    {
        Time.timeScale = 1f;
        ScreenTransitionOverlay.CargarEscena(mainMenuSceneName, fallbackBuildIndex: 0);
    }

    private void LanzarAnimacionTarjeta(bool abrir)
    {
        if (rutinaAnimacion != null)
        {
            StopCoroutine(rutinaAnimacion);
        }
        rutinaAnimacion = StartCoroutine(AnimarTarjeta(abrir));
    }

    private IEnumerator AnimarTarjeta(bool abrir)
    {
        if (pausePanelRt == null)
        {
            if (!abrir && pausePanel != null) pausePanel.SetActive(false);
            yield break;
        }

        Vector2 posAbajo = pausePanelPosOriginal + Vector2.down * distanciaDeslizamiento;
        Vector2 origen = abrir ? posAbajo : pausePanelRt.anchoredPosition;
        Vector2 destino = abrir ? pausePanelPosOriginal : posAbajo;
        float alphaOrigen = abrir ? 0f : (pausePanelCg != null ? pausePanelCg.alpha : 1f);
        float alphaDestino = abrir ? 1f : 0f;
        float duracion = Mathf.Max(0.05f, abrir ? duracionEntrada : duracionSalida);

        float t = 0f;
        while (t < duracion)
        {
            t += Time.unscaledDeltaTime;
            float u = Mathf.Clamp01(t / duracion);
            float ease = abrir
                ? 1f - Mathf.Pow(1f - u, 3f) // EaseOutCubic suave hacia arriba
                : u * u;                     // EaseInQuad al bajar

            pausePanelRt.anchoredPosition = Vector2.LerpUnclamped(origen, destino, ease);
            if (pausePanelCg != null)
            {
                pausePanelCg.alpha = Mathf.Lerp(alphaOrigen, alphaDestino, u);
            }
            yield return null;
        }

        pausePanelRt.anchoredPosition = abrir ? pausePanelPosOriginal : pausePanelPosOriginal;
        if (pausePanelCg != null) pausePanelCg.alpha = 1f;

        if (!abrir && pausePanel != null)
        {
            pausePanel.SetActive(false);
        }

        rutinaAnimacion = null;
    }

    private void CloseAllPanels()
    {
        if (rutinaAnimacion != null)
        {
            StopCoroutine(rutinaAnimacion);
            rutinaAnimacion = null;
        }
        if (pausePanelRt != null) pausePanelRt.anchoredPosition = pausePanelPosOriginal;
        if (pausePanelCg != null) pausePanelCg.alpha = 1f;
        if (pausePanel != null) pausePanel.SetActive(false);
        if (optionsPanel != null) optionsPanel.SetActive(false);
    }

    private void SelectButton(Button btn)
    {
        if (btn != null && EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
            EventSystem.current.SetSelectedGameObject(btn.gameObject);
        }
    }
}
