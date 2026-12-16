using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Garantiza navegación completa con mando (D-Pad / Stick / A / B) en cualquier menú:
/// Menú Principal, Opciones, Lobby, Pausa In-Game, Panel de Victoria y Consola Admin.
/// </summary>
public class GamepadMenuNavigator : MonoBehaviour
{
    private static GamepadMenuNavigator instancia;
    private static readonly List<Selectable> bufferSelectables = new List<Selectable>();

    public static bool HayMenuActivo
    {
        get
        {
            if (Time.timeScale == 0f) return true;
            if (AdminDebugConsole.EstaAbierta) return true;
            if (VictoryPodiumManager.EstaActivo) return true;
            if (GameTimer.Instance != null && GameTimer.Instance.PartidaTerminada) return true;
            PauseMenu pause = FindAnyObjectByType<PauseMenu>();
            if (pause != null && (pause.IsPaused || pause.IsOptionsOpen)) return true;
            return false;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoInicializar()
    {
        if (instancia != null) return;
        GameObject go = new GameObject("GamepadMenuNavigator");
        instancia = go.AddComponent<GamepadMenuNavigator>();
        DontDestroyOnLoad(go);
    }

    private void Awake()
    {
        if (instancia != null && instancia != this)
        {
            Destroy(gameObject);
            return;
        }
        instancia = this;
        DontDestroyOnLoad(gameObject);
    }

    private void Update()
    {
        EventSystem es = EventSystem.current;
        if (es == null) return;
        es.sendNavigationEvents = true;

        Gamepad gp = Gamepad.current;
        if (gp == null) return;

        // Soporte botón B (East) para volver/cerrar en opciones o menú de pausa in-game
        if (gp.buttonEast.wasPressedThisFrame)
        {
            PauseMenu pause = FindAnyObjectByType<PauseMenu>();
            if (pause != null)
            {
                if (pause.IsOptionsOpen)
                {
                    pause.CloseOptions();
                    return;
                }
                if (pause.IsPaused)
                {
                    pause.ResumeGame();
                    return;
                }
            }
        }

        // Si el mando intenta navegar o confirmar pero no hay ningún botón seleccionado, seleccionar el primero válido
        bool hayInputNavegacion =
            gp.dpad.ReadValue().sqrMagnitude > 0.1f ||
            gp.leftStick.ReadValue().sqrMagnitude > 0.25f ||
            gp.buttonSouth.wasPressedThisFrame;

        GameObject actual = es.currentSelectedGameObject;
        bool seleccionValida = actual != null && actual.activeInHierarchy;
        if (seleccionValida)
        {
            Selectable selActual = actual.GetComponent<Selectable>();
            if (selActual == null || !selActual.IsInteractable())
            {
                seleccionValida = false;
            }
        }

        if (!seleccionValida && hayInputNavegacion)
        {
            SeleccionarPrimerElementoVisible(es);
        }
    }

    public static void SeleccionarPrimerElementoVisible(EventSystem es = null)
    {
        if (es == null) es = EventSystem.current;
        if (es == null) return;

        Selectable mejor = EncontrarPrimerSelectableTopmost();
        if (mejor != null)
        {
            es.SetSelectedGameObject(null);
            es.SetSelectedGameObject(mejor.gameObject);
        }
    }

    private static Selectable EncontrarPrimerSelectableTopmost()
    {
        Canvas[] canvases = FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        System.Array.Sort(canvases, (a, b) => b.sortingOrder.CompareTo(a.sortingOrder));

        foreach (Canvas c in canvases)
        {
            if (c == null || !c.isActiveAndEnabled) continue;

            bufferSelectables.Clear();
            c.GetComponentsInChildren(false, bufferSelectables);

            Selectable candidato = null;
            for (int i = 0; i < bufferSelectables.Count; i++)
            {
                Selectable s = bufferSelectables[i];
                if (s == null || !s.IsActive() || !s.IsInteractable()) continue;
                if (s.navigation.mode == Navigation.Mode.None) continue;

                // Priorizar botones o toggles visibles
                if (s is Button || s is Toggle || s is Slider)
                {
                    return s;
                }
                if (candidato == null) candidato = s;
            }

            if (candidato != null) return candidato;
        }

        return null;
    }
}
