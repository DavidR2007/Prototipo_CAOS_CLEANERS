using UnityEngine;

public static class GameSessionConfig
{
    private const string PREF_NEED_TUTORIAL = "Setting_NeedTutorial";
    private const string PREF_CHAOS_MODE = "Setting_ChaosMode";

    public static bool ConfiguradoDesdeLobby { get; set; } = false;

    public static bool NeedTutorial
    {
        get => PlayerPrefs.GetInt(PREF_NEED_TUTORIAL, 0) == 1;
        set
        {
            PlayerPrefs.SetInt(PREF_NEED_TUTORIAL, value ? 1 : 0);
            PlayerPrefs.Save();
        }
    }

    public static bool ChaosMode
    {
        get => PlayerPrefs.GetInt(PREF_CHAOS_MODE, 0) == 1;
        set
        {
            PlayerPrefs.SetInt(PREF_CHAOS_MODE, value ? 1 : 0);
            PlayerPrefs.Save();
        }
    }

    private static readonly bool[] jugadoresActivos = new bool[4] { false, false, false, false };

    public static void Resetear()
    {
        ConfiguradoDesdeLobby = false;
        for (int i = 0; i < jugadoresActivos.Length; i++)
        {
            jugadoresActivos[i] = false;
        }
    }

    public static void SetJugadorActivo(int playerIndex, bool activo)
    {
        if (playerIndex >= 0 && playerIndex < jugadoresActivos.Length)
        {
            jugadoresActivos[playerIndex] = activo;
        }
    }

    public static bool EstaJugadorActivo(int playerIndex)
    {
        if (!ConfiguradoDesdeLobby) return true;
        if (playerIndex >= 0 && playerIndex < jugadoresActivos.Length)
        {
            return jugadoresActivos[playerIndex];
        }
        return false;
    }

    public static int ContarActivos()
    {
        int total = 0;
        for (int i = 0; i < jugadoresActivos.Length; i++)
        {
            if (jugadoresActivos[i]) total++;
        }
        return total;
    }
}
