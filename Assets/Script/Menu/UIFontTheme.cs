using UnityEngine;
using TMPro;
#if UNITY_EDITOR
using UnityEditor;
#endif

[CreateAssetMenu(fileName = "UIFontTheme", menuName = "CAOS Cleaners/UI Font Theme")]
public class UIFontTheme : ScriptableObject
{
    private const string RutaResource = "UI/UIFontTheme";
    private const string RutaEditorTitulo = "Assets/IMPORTS/Skyden_Games/Free_Casual_GUI/Demo/Fonts/Baloo/Baloo-Regular SDF.asset";
    private const string RutaEditorTexto = "Assets/IMPORTS/SlimUI/Modern Menu 1/Fonts/RUBIK-MEDIUM SDF.asset";

    [SerializeField] private TMP_FontAsset fuenteTitulo;
    [SerializeField] private TMP_FontAsset fuenteTexto;

    private static UIFontTheme instancia;
    private static TMP_FontAsset cacheTitulo;
    private static TMP_FontAsset cacheTexto;

    public static TMP_FontAsset FuenteTitulo
    {
        get
        {
            AsegurarCargado();
            return cacheTitulo;
        }
    }

    public static TMP_FontAsset FuenteTexto
    {
        get
        {
            AsegurarCargado();
            return cacheTexto;
        }
    }

    public static void AplicarFuenteTitulo(TMP_Text texto)
    {
        if (texto == null) return;
        TMP_FontAsset fuente = FuenteTitulo;
        if (fuente != null)
        {
            texto.font = fuente;
        }
    }

    public static void AplicarFuenteTexto(TMP_Text texto)
    {
        if (texto == null) return;
        TMP_FontAsset fuente = FuenteTexto;
        if (fuente != null)
        {
            texto.font = fuente;
        }
    }

    private static void AsegurarCargado()
    {
        if (instancia == null)
        {
            instancia = Resources.Load<UIFontTheme>(RutaResource);
        }

        if (instancia != null)
        {
            if (cacheTitulo == null) cacheTitulo = instancia.fuenteTitulo;
            if (cacheTexto == null) cacheTexto = instancia.fuenteTexto;
        }

#if UNITY_EDITOR
        if (cacheTitulo == null)
        {
            cacheTitulo = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(RutaEditorTitulo);
        }
        if (cacheTexto == null)
        {
            cacheTexto = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(RutaEditorTexto);
        }
#endif
    }
}
