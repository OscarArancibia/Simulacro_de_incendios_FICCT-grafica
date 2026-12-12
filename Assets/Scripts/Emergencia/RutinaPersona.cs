using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;

// Comportamiento de cada persona del simulacro (se mueve con NavMeshAgent).
// - Antes de la alarma: rutina propia. Va de un punto a otro (su aula, el pasillo, otra aula), espera un rato y sigue.
// - Al sonar la alarma (GestorEmergencia.AlIniciar): evacúa. Cada una tiene su velocidad y su ruta: unas bajan por la
//   escalera principal y otras salen por la puerta de emergencia hacia la escalera exterior; luego van al punto de
//   encuentro (cada una a un lugar un poco distinto para no amontonarse).
// - Las "desorientadas" se quedan quietas mirando a todos lados y piden ayuda. Cuando el jugador se acerca y presiona E,
//   lo siguen; al salir del edificio (o al llegar cerca del punto de encuentro) siguen solas hasta el punto de encuentro.
[RequireComponent(typeof(NavMeshAgent))]
public class RutinaPersona : MonoBehaviour
{
    public enum Tipo { Normal, Apurada, Lenta, Desorientada }
    enum Estado { Rutina, Esperando, Evacuando, Quieta, Siguiendo, Llego, Quemada }

    [SerializeField] Tipo tipo = Tipo.Normal;
    [SerializeField] Vector3[] puntosRutina;            // puntos del mundo que recorre antes de la alarma
    [SerializeField] Vector3[] rutaEvacuacion;          // puntos intermedios de su ruta de salida (puede estar vacío)
    [SerializeField] Vector3[] rutaAlternativa;         // si su ruta queda bloqueada (derrumbe), sale por aquí
    [SerializeField] Transform puntoEncuentro;
    [SerializeField] Vector3 desfaseEncuentro;          // dónde se para dentro del punto de encuentro
    [SerializeField] float velocidadRutina = 1.4f;
    [SerializeField] float velocidadEvacuacion = 3.5f;
    [SerializeField] Vector2 esperaRutina = new Vector2(2f, 7f);
    [SerializeField] Color color = Color.white;
    [SerializeField] Renderer cuerpo;

    [Header("Desorientada")]
    [SerializeField] float distanciaGuiar = 2.5f;
    [SerializeField] Rect huellaEdificio = new Rect(0.1f, 0.1f, 62.4f, 25.4f);   // x, z del edificio en el mundo

    NavMeshAgent agente;
    Estado estado;
    float esperarHasta, siguienteRepath;
    int paso;
    Transform jugador;
    TextMeshPro aviso;

    public bool Desorientada => tipo == Tipo.Desorientada;
    public Vector3[] RutaEvacuacion => rutaEvacuacion;
    public Vector3 DestinoFinal => (puntoEncuentro != null ? puntoEncuentro.position : transform.position) + desfaseEncuentro;
    public bool Llego => estado == Estado.Llego;
    public bool Quemada => estado == Estado.Quemada;

    // Personas quemadas en esta partida (si llegan a 2, el simulacro falla).
    public static int Quemadas { get; private set; }
    public static void ReiniciarQuemadas() => Quemadas = 0;
    const float segundosParaQuemarse = 5f;   // tiempo seguido dentro de las llamas
    float exposicion, siguienteRevisionFuego;
    public string EstadoActual => estado + (estado == Estado.Evacuando ? $" tramo {paso}" : "");

    void Awake()
    {
        agente = GetComponent<NavMeshAgent>();
        if (cuerpo != null)
        {
            MaterialPropertyBlock mpb = new MaterialPropertyBlock();
            mpb.SetColor("_BaseColor", color);
            mpb.SetColor("_Color", color);
            cuerpo.SetPropertyBlock(mpb);
        }
    }

    void OnEnable() => GestorEmergencia.AlIniciar += AlIniciarEmergencia;
    void OnDisable() => GestorEmergencia.AlIniciar -= AlIniciarEmergencia;

    void Start()
    {
        ControladorPrimeraPersona c = FindAnyObjectByType<ControladorPrimeraPersona>();
        if (c != null) jugador = c.transform;
        if (puntoEncuentro == null)
        {
            GameObject p = GameObject.Find("PuntoEncuentro");
            if (p != null) puntoEncuentro = p.transform;
        }
        agente.speed = velocidadRutina;
        estado = Estado.Esperando;
        esperarHasta = Time.time + Random.Range(0f, esperaRutina.y);
        if (GestorEmergencia.Activa) AlIniciarEmergencia();
    }

    void AlIniciarEmergencia()
    {
        if (estado == Estado.Evacuando || estado == Estado.Llego || estado == Estado.Siguiendo || estado == Estado.Quemada) return;
        if (tipo == Tipo.Desorientada)
        {
            estado = Estado.Quieta;
            agente.ResetPath();
            CrearAviso("¡Ayuda!\n[E] Guiar");
            return;
        }
        EmpezarEvacuacion();
    }

    void EmpezarEvacuacion()
    {
        estado = Estado.Evacuando;
        agente.speed = velocidadEvacuacion;
        agente.stoppingDistance = 0.3f;
        paso = 0;
        ultimaPos = transform.position;
        quietaDesde = Time.time;
        intentos = 0;
        IrAlPasoActual();
    }

    void IrAlPasoActual()
    {
        if (rutaEvacuacion != null && paso < rutaEvacuacion.Length) Ir(rutaEvacuacion[paso]);
        else if (puntoEncuentro != null) Ir(puntoEncuentro.position + desfaseEncuentro);
    }

    void Ir(Vector3 destino)
    {
        if (!agente.isOnNavMesh) return;
        if (NavMesh.SamplePosition(destino, out NavMeshHit hit, 2.5f, NavMesh.AllAreas)) destino = hit.position;
        agente.SetDestination(destino);
    }

    bool LlegoAlDestino()
    {
        return agente.isOnNavMesh && !agente.pathPending && agente.remainingDistance <= Mathf.Max(agente.stoppingDistance, 0.6f);
    }

    void Update()
    {
        if (estado == Estado.Quemada) return;
        RevisarFuego();
        if (estado == Estado.Quemada) return;
        switch (estado)
        {
            case Estado.Esperando:
                if (Time.time >= esperarHasta && puntosRutina != null && puntosRutina.Length > 0)
                {
                    Ir(puntosRutina[Random.Range(0, puntosRutina.Length)]);
                    estado = Estado.Rutina;
                }
                break;

            case Estado.Rutina:
                if (LlegoAlDestino())
                {
                    estado = Estado.Esperando;
                    esperarHasta = Time.time + Random.Range(esperaRutina.x, esperaRutina.y);
                }
                break;

            case Estado.Evacuando:
                // Si una ruta queda bloqueada (NavMeshObstacle con carve), el camino calculado queda incompleto:
                // cambia a su ruta alternativa (por ejemplo, la escalera de emergencia).
                if (!agente.pathPending && agente.hasPath && agente.pathStatus != NavMeshPathStatus.PathComplete) CambiarARutaAlternativa();
                RevisarAtascada();
                if (LlegoAlDestino())
                {
                    if (rutaEvacuacion != null && paso < rutaEvacuacion.Length)
                    {
                        paso++;
                        IrAlPasoActual();
                    }
                    else estado = Estado.Llego;
                }
                break;

            case Estado.Quieta:
                transform.Rotate(0f, Mathf.Sin(Time.time * 1.3f) * 60f * Time.deltaTime, 0f);   // mira a todos lados
                if (jugador != null && Vector3.Distance(jugador.position, transform.position) <= distanciaGuiar
                    && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
                {
                    estado = Estado.Siguiendo;
                    agente.speed = velocidadEvacuacion;
                    agente.stoppingDistance = 1.6f;
                    if (aviso != null) aviso.text = "Te sigo";
                }
                break;

            case Estado.Siguiendo:
                if (Time.time >= siguienteRepath && jugador != null)
                {
                    siguienteRepath = Time.time + 0.25f;
                    Ir(jugador.position);
                }
                // Sigue al jugador hasta que salen del edificio; recién afuera camina sola al punto de encuentro.
                if (FueraDelEdificio())
                {
                    if (aviso != null) Destroy(aviso.gameObject);
                    rutaEvacuacion = null;
                    EmpezarEvacuacion();
                }
                break;
        }
        if (aviso != null && Camera.main != null)
            aviso.transform.rotation = Quaternion.LookRotation(aviso.transform.position - Camera.main.transform.position);
    }

    // La llama el derrumbe: vuelve a pedir el camino del tramo actual con el NavMesh ya cortado.
    public void RecalcularRuta()
    {
        if (estado == Estado.Evacuando) IrAlPasoActual();
    }

    void CambiarARutaAlternativa()
    {
        if (rutaAlternativa == null || rutaAlternativa.Length == 0) return;
        rutaEvacuacion = rutaAlternativa;
        rutaAlternativa = null;
        paso = 0;
        IrAlPasoActual();
    }

    // Si lleva unos segundos sin avanzar (puerta cerrada, otra persona en el vano, ruta parcial),
    // abre las puertas cercanas y vuelve a pedir la ruta; si sigue igual, pasa al siguiente tramo.
    Vector3 ultimaPos;
    float quietaDesde, intentos;
    void RevisarAtascada()
    {
        if ((transform.position - ultimaPos).sqrMagnitude > 0.04f)
        {
            ultimaPos = transform.position;
            quietaDesde = Time.time;
            intentos = 0;
            return;
        }
        if (Time.time - quietaDesde < 2.5f) return;
        quietaDesde = Time.time;
        intentos++;
        foreach (PuertaInteractiva p in FindObjectsByType<PuertaInteractiva>())
            if ((p.transform.position - transform.position).sqrMagnitude < 9f) p.Abrir();
        if (intentos >= 3 && rutaEvacuacion != null && paso < rutaEvacuacion.Length) paso++;
        IrAlPasoActual();
    }

    bool FueraDelEdificio()
    {
        Vector3 p = transform.position;
        return p.y < 1f && !huellaEdificio.Contains(new Vector2(p.x, p.z));
    }

    void CrearAviso(string texto)
    {
        GameObject go = new GameObject("Aviso");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = new Vector3(0f, 2.4f, 0f);
        aviso = go.AddComponent<TextMeshPro>();
        aviso.text = texto;
        aviso.fontSize = 3f;
        aviso.alignment = TextAlignmentOptions.Center;
        aviso.color = new Color(1f, 0.85f, 0.2f);
        aviso.rectTransform.sizeDelta = new Vector2(3f, 1f);
    }

    // Lo usa la herramienta del editor para configurar cada persona.
    public void ConfigurarAlternativa(Vector3[] ruta) => rutaAlternativa = ruta;

    public void Configurar(Tipo tipo, Vector3[] rutina, Vector3[] ruta, Transform encuentro, Vector3 desfase,
                           float vRutina, float vEvacuacion, Color color, Renderer cuerpo)
    {
        this.tipo = tipo;
        puntosRutina = rutina;
        rutaEvacuacion = ruta;
        puntoEncuentro = encuentro;
        desfaseEncuentro = desfase;
        velocidadRutina = vRutina;
        velocidadEvacuacion = vEvacuacion;
        this.color = color;
        this.cuerpo = cuerpo;
    }

    // Si la persona se queda dentro de las llamas (no del humo) unos segundos, se quema.
    void RevisarFuego()
    {
        if (estado == Estado.Llego || Time.time < siguienteRevisionFuego) return;
        siguienteRevisionFuego = Time.time + 0.25f;
        bool enLlamas = false;
        Vector3 p = transform.position;
        foreach (Fuego f in Fuego.Activos)
        {
            if (f == null || !f.Encendido) continue;
            Vector3 d = f.transform.position - p;
            if (Mathf.Abs(d.y) > 2f) continue;
            d.y = 0f;
            if (d.magnitude < 0.6f + 0.5f * f.transform.localScale.x) { enLlamas = true; break; }
        }
        exposicion = enLlamas ? exposicion + 0.25f : Mathf.Max(0f, exposicion - 0.25f);
        if (exposicion >= segundosParaQuemarse) Quemarse();
    }

    void Quemarse()
    {
        estado = Estado.Quemada;
        Quemadas++;
        if (agente.isOnNavMesh) agente.isStopped = true;
        agente.enabled = false;
        // Queda tendida en el piso y ennegrecida.
        transform.rotation = Quaternion.Euler(90f, transform.eulerAngles.y, 0f);
        transform.position += Vector3.up * 0.25f;
        foreach (Renderer r in GetComponentsInChildren<Renderer>())
        {
            if (r is ParticleSystemRenderer) continue;
            MaterialPropertyBlock mpb = new MaterialPropertyBlock();
            r.GetPropertyBlock(mpb);
            mpb.SetColor("_BaseColor", new Color(0.12f, 0.08f, 0.06f));
            mpb.SetColor("_Color", new Color(0.12f, 0.08f, 0.06f));
            r.SetPropertyBlock(mpb);
        }
        if (aviso != null) Destroy(aviso.gameObject);
        Mensajes.Mostrar($"¡Una persona se quemó! ({Quemadas}/2)", 4f);
        Debug.Log($"{name} se quemó ({Quemadas}).");
    }
}
