using UnityEngine;

// Extintor que se puede recoger (tecla E). Tiene física: cuando está en el suelo o se suelta/lanza (tecla Q),
// cae, rebota y rueda con su Rigidbody. Mientras el jugador lo lleva, va en su mano (kinemático).
[RequireComponent(typeof(Rigidbody))]
public class Extintor : MonoBehaviour
{
    [SerializeField] float cargaMaxima = 14f;   // segundos de descarga
    float carga;
    Rigidbody rb;
    Collider[] colisionadores;

    public float Carga => carga;
    public float CargaMaxima => cargaMaxima;
    public bool Vacio => carga <= 0f;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        colisionadores = GetComponentsInChildren<Collider>();
        carga = cargaMaxima;
    }

    public void Gastar(float segundos) => carga = Mathf.Max(0f, carga - segundos);
    public void Recargar() => carga = cargaMaxima;

    public void Tomar(Transform mano)
    {
        rb.isKinematic = true;
        foreach (Collider c in colisionadores) c.enabled = false;
        transform.SetParent(mano, false);
        transform.localPosition = Vector3.zero;
        transform.localRotation = Quaternion.identity;
    }

    public void Soltar(Vector3 velocidad)
    {
        transform.SetParent(null, true);
        foreach (Collider c in colisionadores) c.enabled = true;
        rb.isKinematic = false;
        rb.linearVelocity = velocidad;
        rb.angularVelocity = Random.insideUnitSphere * 3f;
    }
}
