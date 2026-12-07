using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using ZXing;
using ZXing.Common;
using ZXing.QrCode;
using ZXing.QrCode.Internal;

/// <summary>
/// Genera y muestra en un RawImage el código QR estilizado con la paleta marrón/naranja/rojo del menú
/// para que los móviles se conecten escaneándolo desde la app Controller_CC.
/// </summary>
public class QRCodeDisplay : MonoBehaviour
{
    [Header("Componentes UI")]
    [SerializeField] private RawImage qrRawImage;
    [SerializeField] private TMP_Text roomCodeText;
    [SerializeField] private TMP_Text serverUrlText;
    [SerializeField] private TMP_Text playersCountText;

    [Header("Configuración del QR")]
    [SerializeField] private int qrSize = 512;

    [Header("Estilo Visual (Paleta Menú)")]
    [SerializeField] private Color colorFondoQR = new Color(1f, 0.953f, 0.886f, 1f);          // Crema cálido (#FFF3E2)
    [SerializeField] private Color colorModuloSuperior = new Color(0.16f, 0.067f, 0.031f, 1f); // Marrón espresso (#291108)
    [SerializeField] private Color colorModuloInferior = new Color(0.34f, 0.105f, 0.055f, 1f); // Caoba rojizo (#571B0E)
    [SerializeField] private Color colorEsquinaExterior = new Color(0.68f, 0.17f, 0.07f, 1f);  // Rojo quemado (#AD2B12)
    [SerializeField] private Color colorEsquinaCentro = new Color(0.91f, 0.385f, 0.08f, 1f);   // Naranja Chaos (#E86214)
    [SerializeField] private Color colorMarcoNaranja = new Color(0.90f, 0.39f, 0.10f, 1f);     // Naranja marco
    [SerializeField] private Color colorMarcoRojo = new Color(0.74f, 0.19f, 0.09f, 1f);        // Rojo marco
    [SerializeField] private Color colorBordeOscuro = new Color(0.22f, 0.09f, 0.05f, 1f);      // Marrón oscuro
    [Range(0f, 0.48f)] [SerializeField] private float redondeoModulos = 0.30f;

    private Texture2D qrTexture;

    private void Start()
    {
        RefreshDisplay();

        if (NetworkServer.Instance != null)
        {
            NetworkServer.Instance.OnPlayersChanged += UpdatePlayersCount;
        }
    }

    private void OnDestroy()
    {
        if (NetworkServer.Instance != null)
        {
            NetworkServer.Instance.OnPlayersChanged -= UpdatePlayersCount;
        }

        if (qrTexture != null)
        {
            Destroy(qrTexture);
        }
    }

    public void RefreshDisplay()
    {
        var server = NetworkServer.Instance;
        if (server == null)
        {
            Debug.LogWarning("[QRCodeDisplay] No se encontró NetworkServer.Instance en la escena.");
            return;
        }

        if (qrRawImage != null)
        {
            if (qrTexture != null) Destroy(qrTexture);
            qrTexture = GenerateStyledQRTexture(server.QRPayload, qrSize);
            qrRawImage.texture = qrTexture;
            qrRawImage.color = Color.white;
        }

        if (roomCodeText != null)
        {
            roomCodeText.text = $"SALA: {server.RoomCode}";
        }

        if (serverUrlText != null)
        {
            serverUrlText.text = server.ConnectionURL;
        }

        UpdatePlayersCount();
    }

    private void UpdatePlayersCount()
    {
        if (playersCountText == null || NetworkServer.Instance == null) return;
        playersCountText.text = $"Mandos conectados: {NetworkServer.Instance.ConnectedPlayersCount} / 4";
    }

    private Texture2D GenerateStyledQRTexture(string content, int size)
    {
        var hints = new Dictionary<EncodeHintType, object>
        {
            { EncodeHintType.ERROR_CORRECTION, ErrorCorrectionLevel.M },
            { EncodeHintType.MARGIN, 0 }
        };

        var writer = new QRCodeWriter();
        BitMatrix matrix = writer.encode(content, BarcodeFormat.QR_CODE, 0, 0, hints);
        int modules = matrix.Width;

        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };

        Color[] pixels = new Color[size * size];

        float outerBorderFrac = 0.025f;
        float accentBorderFrac = 0.045f;
        float quietModules = 2.6f;
        float qrAreaPx = size * (1f - 2f * (outerBorderFrac + accentBorderFrac));
        float totalModules = modules + quietModules * 2f;
        float modulePx = qrAreaPx / totalModules;
        float qrOrigin = size * (outerBorderFrac + accentBorderFrac) + quietModules * modulePx;

        float outerRadius = size * 0.09f;
        float innerRadius = size * 0.065f;
        float halfSize = size * 0.5f;

        for (int py = 0; py < size; py++)
        {
            for (int px = 0; px < size; px++)
            {
                float cx = px + 0.5f - halfSize;
                float cy = py + 0.5f - halfSize;

                float distOuter = SdfRoundedBox(cx, cy, halfSize - 1f, halfSize - 1f, outerRadius);
                if (distOuter > 1f)
                {
                    pixels[py * size + px] = new Color(0f, 0f, 0f, 0f);
                    continue;
                }

                float outerAlpha = Mathf.Clamp01(1f - distOuter);
                float distRim = SdfRoundedBox(cx, cy, halfSize * (1f - outerBorderFrac * 2f), halfSize * (1f - outerBorderFrac * 2f), outerRadius * 0.85f);
                float distInner = SdfRoundedBox(cx, cy, halfSize * (1f - (outerBorderFrac + accentBorderFrac) * 2f), halfSize * (1f - (outerBorderFrac + accentBorderFrac) * 2f), innerRadius);

                if (distInner > 0.5f)
                {
                    float gradT = 1f - (py / (float)size);
                    Color marco = Color.Lerp(colorMarcoNaranja, colorMarcoRojo, gradT);
                    Color borde = distRim > 0f ? colorBordeOscuro : marco;
                    borde.a *= outerAlpha;
                    pixels[py * size + px] = borde;
                    continue;
                }

                float qx = (px + 0.5f - qrOrigin) / modulePx;
                float qy = ((size - 1 - py) + 0.5f - qrOrigin) / modulePx;

                int mx = Mathf.FloorToInt(qx);
                int my = Mathf.FloorToInt(qy);

                Color pixelColor = colorFondoQR;

                if (mx >= 0 && mx < modules && my >= 0 && my < modules && matrix[mx, my])
                {
                    float lx = (qx - mx) - 0.5f;
                    float ly = (qy - my) - 0.5f;

                    float cornerR = redondeoModulos;
                    float halfCell = 0.5f;
                    float distModule = SdfRoundedBox(lx, ly, halfCell, halfCell, cornerR);

                    float aa = 1.2f / Mathf.Max(1f, modulePx);
                    float mask = Mathf.Clamp01(0.5f - distModule / aa);

                    if (mask > 0.001f)
                    {
                        Color modColor = ObtenerColorModulo(mx, my, modules);
                        pixelColor = Color.Lerp(colorFondoQR, modColor, mask);
                    }
                }

                if (distInner > -0.5f)
                {
                    float borderBlend = Mathf.Clamp01(distInner + 0.5f);
                    float gradT = 1f - (py / (float)size);
                    Color marco = Color.Lerp(colorMarcoNaranja, colorMarcoRojo, gradT);
                    pixelColor = Color.Lerp(pixelColor, marco, borderBlend);
                }

                pixelColor.a *= outerAlpha;
                pixels[py * size + px] = pixelColor;
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();
        return tex;
    }

    private Color ObtenerColorModulo(int mx, int my, int modules)
    {
        int finderType = EvaluarFinderPattern(mx, my, modules);
        if (finderType == 2) return colorEsquinaCentro;
        if (finderType == 1) return colorEsquinaExterior;

        float t = my / Mathf.Max(1f, modules - 1f);
        return Color.Lerp(colorModuloSuperior, colorModuloInferior, t);
    }

    private static int EvaluarFinderPattern(int mx, int my, int modules)
    {
        if (mx < 7 && my < 7)
            return (mx >= 2 && mx <= 4 && my >= 2 && my <= 4) ? 2 : 1;

        if (mx >= modules - 7 && my < 7)
        {
            int lx = mx - (modules - 7);
            return (lx >= 2 && lx <= 4 && my >= 2 && my <= 4) ? 2 : 1;
        }

        if (mx < 7 && my >= modules - 7)
        {
            int ly = my - (modules - 7);
            return (mx >= 2 && mx <= 4 && ly >= 2 && ly <= 4) ? 2 : 1;
        }

        return 0;
    }

    private static float SdfRoundedBox(float px, float py, float halfW, float halfH, float r)
    {
        float rx = Mathf.Max(0f, halfW - r);
        float ry = Mathf.Max(0f, halfH - r);
        float dx = Mathf.Max(Mathf.Abs(px) - rx, 0f);
        float dy = Mathf.Max(Mathf.Abs(py) - ry, 0f);
        return Mathf.Sqrt(dx * dx + dy * dy) - r;
    }
}
