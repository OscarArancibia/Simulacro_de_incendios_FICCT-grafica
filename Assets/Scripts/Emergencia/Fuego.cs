using System.Collections.Generic;
using UnityEngine;

// Un foco de fuego. Está apagado hasta que empieza la emergencia (o hasta que el incendio se propaga hasta aquí).
// Encendido:
// - Quema al jugador que entra en su zona (Box Collider con Is Trigger).
// - Crece con el tiempo. Mientras es pequeño se puede apagar con el extintor; cuando crece pasa a ser GRANDE y
//   ya no se apaga: obliga a evacuar.
// - Alrededor genera humo: el jugador pierde vida en el humo, más rápido de pie que agachado.
public class Fuego : MonoBehaviour
{
    public static readonly List<Fuego> Activos = new List<Fuego>();
    public static int Apagados { get; private set; }

    [Header("Partes del fuego")]
    [SerializeField] ParticleSystem llamas;
    [SerializeField] ParticleSystem humo;
    [SerializeField] Light luz;
    [SerializeField] AudioSource sonido;

    [Header("Luz")]
    [SerializeField] float intensidadLuz = 3f;
    [SerializeField] float velocidadParpadeo = 8f;

    [Header("Crecimiento")]
    [SerializeField] float escalaMaxima = 2.6f;        // multiplicador de su tamaño inicial
    [SerializeField] float segundosHastaMaximo = 45f;
    [SerializeField] float umbralGrande = 2.0f;        // desde este multiplicador ya no se puede apagar
    [SerializeField] bool empiezaGrande;               // focos que nacen grandes (no se apagan)

    [Header("Extintor")]
    [SerializeField] float resistencia = 2.5f;         // segundos de extintor que necesita (si es pequeño)

    [Header("Humo")]
    const float radioHumo = 3.5f;
    const float danoHumoDePie = 4f;         // vida por segundo
    const float danoHumoAgachado = 1f;

    bool encendido, apagado;
    SaludJugador jugadorDentro;   // el jugador, mientras esté dentro de la zona del fuego
    static SaludJugador salud;
    static ControladorPrimeraPersona controlador;
    Vector3 escalaInicial;
    float encendidoEn, vida;

    public bool Encendido => encendido;
    public bool Grande => encendido && (empiezaGrande || Crecimiento >= umbralGrande);
    float Crecimiento => transform.localScale.x / Mathf.Max(0.01f, escalaInicial.x);

    void Awake()
    {
        luz.enabled = false;
        escalaInicial = transform.localScale;
    }

    void OnDisable() => Activos.Remove(this);

    // La llama el evento "Al Iniciar Emergencia" del GestorEmergencia o el EscenarioIncendio al propagarse.
    public void Encender()
    {
        if (encendido || apagado) return;
        encendido = true;
        encendidoEn = Time.time;
        vida = resistencia;
        llamas.Play();
        humo.Play();
        luz.enabled = true;
        sonido.Play();
        Activos.Add(this);
        if (salud == null) salud = FindAnyObjectByType<SaludJugador>();
        if (controlador == null) controlador = FindAnyObjectByType<ControladorPrimeraPersona>();
    }

    public void Configurar(bool grande, float segundosCrecer)
    {
        empiezaGrande = grande;
        segundosHastaMaximo = segundosCrecer;
        escalaInicial = transform.localScale;
    }

    // Lo llama el extintor mientras le apunta. Devuelve false si el fuego es grande y no se puede apagar.
    public bool RecibirExtintor(float segundos)
    {
        if (!encendido) return true;
        if (Grande) return false;
        vida -= segundos;
        // Mientras lo apagan se achica.
        transform.localScale = Vector3.Lerp(transform.localScale, escalaInicial * 0.4f, segundos * 0.8f);
        if (vida <= 0f) Apagar();
        return true;
    }

    void Apagar()
    {
        encendido = false;
        apagado = true;
        Apagados++;
        llamas.Stop();
        humo.Stop();
        luz.enabled = false;
        sonido.Stop();
        Collider c = GetComponent<Collider>();
        if (c != null) c.enabled = false;
        jugadorDentro = null;
        Activos.Remove(this);
    }

    public static void ReiniciarConteo()
    {
        Activos.Clear();
        Apagados = 0;
    }

    void Update()
    {
        if (!encendido)
        {
            return;
        }

        // Crece hasta su tamaño máximo.
        float t = Mathf.Clamp01((Time.time - encendidoEn) / segundosHastaMaximo);
        float objetivo = Mathf.Lerp(1f, escalaMaxima, t);
        if (Crecimiento < objetivo)
            transform.localScale = Vector3.MoveTowards(transform.localScale, escalaInicial * objetivo, Time.deltaTime * 0.2f);

        // PerlinNoise da números entre 0 y 1 que cambian suave: la luz titila como una llama.
        float ruido = Mathf.PerlinNoise(Time.time * velocidadParpadeo, 0f);
        luz.intensity = intensidadLuz * Crecimiento * (0.6f + 0.4f * ruido);

        // Mientras el jugador siga dentro, lo mantiene en llamas.
        if (jugadorDentro != null)
        {
            jugadorDentro.Prender();
        }

        // Humo alrededor del foco (en el mismo piso): quita vida, menos si el jugador va agachado.
        if (salud != null && controlador != null)
        {
            Vector3 d = salud.transform.position - transform.position;
            float radio = Mathf.Min(radioHumo * Crecimiento, 7f);
            if (Mathf.Abs(d.y) < 2.2f && new Vector2(d.x, d.z).sqrMagnitude < radio * radio)
                salud.Humo(controlador.Agachado ? danoHumoAgachado : danoHumoDePie);
        }
    }

    // Unity llama a estas dos funciones cuando algo entra o sale del Box Collider con Is Trigger.
    void OnTriggerEnter(Collider otro)
    {
        SaludJugador s = otro.GetComponent<SaludJugador>();
        if (s != null)
        {
            jugadorDentro = s;
        }
    }

    void OnTriggerExit(Collider otro)
    {
        if (otro.GetComponent<SaludJugador>() != null)
        {
            jugadorDentro = null;
        }
    }
}
