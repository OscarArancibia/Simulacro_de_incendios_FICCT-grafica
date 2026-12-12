using UnityEngine;

// Punto médico (cruz de salud) en la caseta del guardia del estacionamiento: punto medio seguro.
// Mientras el jugador está en la zona recupera vida y recarga el extintor que lleve.
[RequireComponent(typeof(SphereCollider))]
public class PuntoMedio : MonoBehaviour
{
    [SerializeField] float curacionPorSegundo = 20f;
    public static bool Visitado;

    void OnTriggerStay(Collider otro)
    {
        SaludJugador s = otro.GetComponent<SaludJugador>();
        if (s == null) return;
        if (!Visitado) Mensajes.Mostrar("Punto médico: recuperas vida y recargas el extintor");
        Visitado = true;
        s.Curar(curacionPorSegundo * Time.deltaTime);
        UsarExtintor u = otro.GetComponent<UsarExtintor>();
        if (u != null && u.EnMano != null) u.EnMano.Recargar();
    }
}
