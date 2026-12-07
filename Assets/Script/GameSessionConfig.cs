public static class GameSessionConfig
{
    public static bool ConfiguradoDesdeLobby { get; set; } = false;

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
