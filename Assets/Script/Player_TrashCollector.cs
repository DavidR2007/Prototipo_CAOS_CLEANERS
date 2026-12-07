using UnityEngine;

public class Player_TrashCollector : MonoBehaviour
{
    [Header("Capacidad de Carga")]
    [SerializeField] private int cargaMaximaReferencia = 100;

    [Header("Chatarra Soltada al Recibir Robo (Opcional)")]
    [SerializeField] private GameObject prefabChatarraSuelta;
    [SerializeField] private float inmunidadRecogidaTrasRobo = 0.6f;

    private int chatarraPendiente = 0;
    private int piezasPendientes = 0;
    private int chatarraAsegurada = 0;
    private float tiempoSinRecoger = 0f;
    private Player_Movement playerMovement;

    public int PlayerIndex => playerMovement != null ? playerMovement.PlayerIndex : 0;
    public int ChatarraPendiente => chatarraPendiente;
    public int PiezasPendientes => piezasPendientes;
    public int ChatarraAsegurada => chatarraAsegurada;
    public bool TieneChatarraPendiente => chatarraPendiente > 0;
    public float ProporcionCarga => cargaMaximaReferencia > 0
        ? Mathf.Clamp01((float)chatarraPendiente / cargaMaximaReferencia)
        : 0f;

    private void Awake()
    {
        playerMovement = GetComponent<Player_Movement>();
    }

    private void Update()
    {
        if (tiempoSinRecoger > 0f)
        {
            tiempoSinRecoger -= Time.deltaTime;
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (tiempoSinRecoger > 0f) return;

        Trash basura = other.GetComponent<Trash>() ?? other.GetComponentInParent<Trash>();
        if (basura == null) return;

        if (chatarraPendiente < basura.cargaMinimaRequerida)
        {
            basura.MostrarBloqueoPorTamano(chatarraPendiente, transform);
            Vector3 empuje = (transform.position - basura.transform.position);
            empuje.y = 0f;
            if (empuje.sqrMagnitude > 0.01f && playerMovement != null)
            {
                playerMovement.AplicarImpulso(empuje.normalized * 4.5f);
            }
            return;
        }

        int puntosRecogidos = basura.Recoger();
        chatarraPendiente += puntosRecogidos;
        piezasPendientes++;
        AudioManager.ReproducirSFX(AudioManager.TipoSFX.Recoger);

        GestorPuntos.ActualizarPendiente(PlayerIndex, chatarraPendiente);
    }

    public int AsegurarChatarra(float multiplicador = 1f)
    {
        if (chatarraPendiente <= 0) return 0;

        int puntosFinales = Mathf.RoundToInt(chatarraPendiente * multiplicador);
        chatarraAsegurada += puntosFinales;
        chatarraPendiente = 0;
        piezasPendientes = 0;

        GestorPuntos.ActualizarPendiente(PlayerIndex, 0);
        GestorPuntos.SumarPuntos(PlayerIndex, puntosFinales);

        return puntosFinales;
    }

    public void PerderChatarraPendiente()
    {
        chatarraPendiente = 0;
        piezasPendientes = 0;
        GestorPuntos.ActualizarPendiente(PlayerIndex, 0);
    }

    public int SoltarChatarraPorRobo(float porcentaje, Vector3 direccionImpacto)
    {
        if (chatarraPendiente <= 0) return 0;

        int puntosPerdidos = Mathf.Max(10, Mathf.RoundToInt(chatarraPendiente * Mathf.Clamp01(porcentaje)));
        puntosPerdidos = Mathf.Min(puntosPerdidos, chatarraPendiente);

        chatarraPendiente -= puntosPerdidos;
        piezasPendientes = Mathf.Max(0, Mathf.CeilToInt(chatarraPendiente / 10f));
        tiempoSinRecoger = inmunidadRecogidaTrasRobo;

        GestorPuntos.ActualizarPendiente(PlayerIndex, chatarraPendiente);

        int cantidadPiezas = Mathf.Clamp(puntosPerdidos / 10, 1, 6);
        int puntosPorPieza = Mathf.Max(1, puntosPerdidos / cantidadPiezas);

        for (int i = 0; i < cantidadPiezas; i++)
        {
            CrearPiezaSuelta(puntosPorPieza, direccionImpacto, i, cantidadPiezas);
        }

        return puntosPerdidos;
    }

    private void CrearPiezaSuelta(int valorPuntos, Vector3 direccionBase, int indice, int total)
    {
        float angulo = (indice / (float)total) * 360f + Random.Range(-20f, 20f);
        Vector3 dirSalida = Quaternion.Euler(0f, angulo, 0f) * (direccionBase.sqrMagnitude > 0.01f ? direccionBase.normalized : Vector3.forward);
        Vector3 posSpawn = transform.position + dirSalida * 1.3f + Vector3.up * 0.8f;

        GameObject pieza;
        float escala = Mathf.Clamp(0.45f + valorPuntos * 0.015f, 0.45f, 1.35f);
        if (prefabChatarraSuelta != null)
        {
            pieza = Instantiate(prefabChatarraSuelta, posSpawn, Random.rotation);
            pieza.transform.localScale = prefabChatarraSuelta.transform.localScale * escala;
        }
        else
        {
            pieza = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pieza.transform.position = posSpawn;
            pieza.transform.localScale = Vector3.one * escala;

            var rend = pieza.GetComponent<Renderer>();
            if (rend != null)
            {
                rend.material.color = new Color(1f, 0.7f, 0.2f);
            }
        }

        Trash trash = pieza.GetComponent<Trash>() ?? pieza.AddComponent<Trash>();
        trash.puntos = valorPuntos;
        trash.cargaMinimaRequerida = 0;

        Rigidbody rbPieza = pieza.GetComponent<Rigidbody>() ?? pieza.AddComponent<Rigidbody>();
        rbPieza.mass = Mathf.Clamp(1f + valorPuntos * 0.08f, 1f, 8f);
        float impulsoSalida = Mathf.Clamp(7.5f - rbPieza.mass * 0.45f, 3.8f, 7.5f);
        rbPieza.AddForce((dirSalida + Vector3.up * 0.9f) * impulsoSalida * rbPieza.mass, ForceMode.Impulse);
    }
}
