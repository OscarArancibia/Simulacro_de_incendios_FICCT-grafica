using UnityEngine;
using UnityEngine.AI;

// Derrumbe que bloquea un pasillo durante la emergencia. Al activarse aparecen los escombros (con colisión) y se
// activa un NavMeshObstacle con "carve": corta el NavMesh y las personas que iban por ahí recalculan su ruta.
public class Derrumbe : MonoBehaviour
{
    [SerializeField] GameObject escombros;
    [SerializeField] NavMeshObstacle obstaculo;
    [SerializeField] ParticleSystem polvo;
    [SerializeField] AudioSource sonido;

    public static bool Activo { get; private set; }

    void Awake()
    {
        Activo = false;
        if (escombros != null) escombros.SetActive(false);
        if (obstaculo != null)
        {
            obstaculo.carving = true;
            obstaculo.carveOnlyStationary = false;
            obstaculo.enabled = false;
        }
    }

    public void Activar()
    {
        Activo = true;
        if (escombros != null) escombros.SetActive(true);
        if (obstaculo != null) obstaculo.enabled = true;
        if (polvo != null) polvo.Play();
        if (sonido != null) sonido.Play();
        // Todas las personas que están evacuando vuelven a pedir su ruta con el NavMesh ya cortado.
        foreach (RutinaPersona p in FindObjectsByType<RutinaPersona>()) p.RecalcularRuta();
    }

    public void Configurar(GameObject escombros, NavMeshObstacle obstaculo, ParticleSystem polvo, AudioSource sonido)
    {
        this.escombros = escombros;
        this.obstaculo = obstaculo;
        this.polvo = polvo;
        this.sonido = sonido;
    }
}
