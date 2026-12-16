using UnityEngine;
using TMPro;

public class Trash : MonoBehaviour
{
    public int puntos = 10;
    public int cargaMinimaRequerida = 0;

    private float ultimoAviso = -10f;

    public int Recoger()
    {
        Destroy(gameObject);
        return puntos;
    }

    public void Recoger(int playerIndex)
    {
        Recoger();
    }

    public void MostrarBloqueoPorTamano(int cargaActual, Transform jugador = null)
    {
        if (Time.time - ultimoAviso < 0.75f) return;
        ultimoAviso = Time.time;

        Vector3 origenAviso = jugador != null
            ? jugador.position + Vector3.up * 2.2f
            : transform.position + Vector3.up * 1.8f;

        CrearAvisoFlotante($"Need {cargaMinimaRequerida - cargaActual} more!", origenAviso);
        StartCoroutine(SacudirBrevemente());
    }

    private void CrearAvisoFlotante(string mensaje, Vector3 posicion)
    {
        GameObject aviso = new GameObject("AvisoTamano");
        aviso.transform.position = posicion;

        TextMeshPro tmp = aviso.AddComponent<TextMeshPro>();
        UIFontTheme.AplicarFuenteTexto(tmp);
        if (tmp.font != null && tmp.font.material != null)
        {
            tmp.fontSharedMaterial = tmp.font.material;
        }
        tmp.text = mensaje;
        tmp.fontSize = 5.5f;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = new Color(1f, 0.25f, 0.2f);
        tmp.fontStyle = FontStyles.Bold;
        tmp.outlineWidth = 0.18f;
        tmp.outlineColor = new Color32(15, 10, 12, 255);

        RectTransform rt = tmp.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(8f, 2f);

        MeshRenderer mr = tmp.GetComponent<MeshRenderer>();
        if (mr != null) mr.sortingOrder = 50;

        aviso.AddComponent<AvisoFlotante>();
    }

    private System.Collections.IEnumerator SacudirBrevemente()
    {
        Vector3 origen = transform.localPosition;
        float t = 0f;
        while (t < 0.2f)
        {
            t += Time.deltaTime;
            float offset = Mathf.Sin(t * 70f) * 0.08f;
            transform.localPosition = origen + new Vector3(offset, 0f, 0f);
            yield return null;
        }
        transform.localPosition = origen;
    }
}

public class AvisoFlotante : MonoBehaviour
{
    private float vida = 0.9f;
    private Camera cam;
    private TextMeshPro tmp;

    private void Awake()
    {
        cam = Camera.main ?? FindAnyObjectByType<Camera>();
        tmp = GetComponent<TextMeshPro>();
        OrientarACamara();
    }

    private void Update()
    {
        vida -= Time.deltaTime;
        transform.position += Vector3.up * (1.1f * Time.deltaTime);

        OrientarACamara();

        if (tmp != null && vida < 0.35f)
        {
            Color c = tmp.color;
            c.a = Mathf.Clamp01(vida / 0.35f);
            tmp.color = c;
        }

        if (vida <= 0f)
        {
            Destroy(gameObject);
        }
    }

    private void OrientarACamara()
    {
        if (cam == null) cam = Camera.main ?? FindAnyObjectByType<Camera>();
        if (cam != null)
        {
            transform.rotation = Quaternion.LookRotation(cam.transform.forward, cam.transform.up);
        }
    }
}
