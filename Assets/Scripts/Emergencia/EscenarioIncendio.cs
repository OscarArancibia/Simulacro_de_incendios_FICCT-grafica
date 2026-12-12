using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Escenario del incendio (objeto "Incendio"). Al sonar la alarma (GestorEmergencia.AlIniciar):
// - Suenan las alarmas (sirenas por piso con sonido 3D y una general).
// - Se cortan las luces normales (luminarias del techo) y se encienden solo las luces de emergencia.
// - Las señales de salida (material de Shader Graph) pasan a estado "emergencia": parpadean.
// - Se encienden los focos iniciales y el fuego se PROPAGA: cada pocos segundos aparece un foco nuevo en una zona
//   cercana a un fuego activo (corrutina). Cada foco además crece; cuando es grande ya no se apaga.
// - A los 'segundosDerrumbe' se derrumba el pasillo del piso 2: NavMeshObstacle con carve corta el NavMesh y las
//   personas recalculan su ruta; las señales de esa zona pasan a "salida bloqueada" (rojo parpadeante).
// Si el jugador apaga todos los focos activos, la propagación se detiene: el incendio queda mitigado.
public class EscenarioIncendio : MonoBehaviour
{
    [System.Serializable]
    public struct Foco
    {
        public Fuego fuego;
        public float segundosDespues;   // tras el inicio de la emergencia
    }

    public static EscenarioIncendio Instancia { get; private set; }

    [Header("Fuego")]
    [SerializeField] Foco[] focos;
    [SerializeField] GameObject prefabFuego;
    [SerializeField] Vector3[] zonasPropagacion;         // puntos del mundo donde puede aparecer fuego nuevo
    [SerializeField] float intervaloPropagacion = 6f;
    [SerializeField] float distanciaPropagacion = 12f;
    [SerializeField] int maximoFocos = 32;

    [Header("Alarmas")]
    [SerializeField] AudioSource[] alarmas;

    [Header("Ruta bloqueada")]
    [SerializeField] Derrumbe derrumbe;
    [SerializeField] float segundosDerrumbe = 35f;

    [Header("Señales e iluminación")]
    [SerializeField] Material senalGeneral;              // material de Shader Graph de las señales de salida
    [SerializeField] Material senalZonaBloqueada;        // las señales que apuntan al pasillo que se derrumba
    [SerializeField] Renderer[] lucesNormales;           // tubos de las luminarias
    [SerializeField] Material luzApagada;
    [SerializeField] Light[] lucesEmergencia;
    [SerializeField] Renderer[] lamparasEmergencia;
    [SerializeField] Material lamparaEncendida;

    readonly List<Vector3> libres = new List<Vector3>();
    Material senalGeneralRT, senalZonaRT;
    bool iniciado;
    int creados;

    public bool Iniciado => iniciado;
    public bool PropagacionTerminada { get; private set; }
    public bool Mitigado => iniciado && PropagacionTerminada && Fuego.Activos.Count == 0;
    public int FocosTotales => creados;

    void Awake()
    {
        Instancia = this;
        Fuego.ReiniciarConteo();
        // Copias de los materiales de las señales para cambiar su estado sin tocar los archivos del proyecto.
        senalGeneralRT = Copiar(senalGeneral);
        senalZonaRT = Copiar(senalZonaBloqueada);
        foreach (Renderer r in FindObjectsByType<Renderer>(FindObjectsInactive.Include))
        {
            if (senalGeneral != null && r.sharedMaterial == senalGeneral) r.sharedMaterial = senalGeneralRT;
            else if (senalZonaBloqueada != null && r.sharedMaterial == senalZonaBloqueada) r.sharedMaterial = senalZonaRT;
        }
        EstadoSenales(0f, 0f);
        foreach (Light l in lucesEmergencia) if (l != null) l.enabled = false;
        if (zonasPropagacion != null) libres.AddRange(zonasPropagacion);
    }

    static Material Copiar(Material m) => m != null ? new Material(m) : null;

    void EstadoSenales(float general, float zona)
    {
        if (senalGeneralRT != null) senalGeneralRT.SetFloat("_Estado", general);
        if (senalZonaRT != null) senalZonaRT.SetFloat("_Estado", zona);
    }

    void OnEnable() => GestorEmergencia.AlIniciar += Iniciar;
    void OnDisable() => GestorEmergencia.AlIniciar -= Iniciar;

    void Iniciar()
    {
        if (iniciado) return;
        iniciado = true;
        foreach (AudioSource a in alarmas)
            if (a != null) a.Play();

        // Corte de luz: se apagan las luminarias y quedan solo las de emergencia.
        foreach (Renderer r in lucesNormales)
            if (r != null && luzApagada != null) r.sharedMaterial = luzApagada;
        foreach (Light l in lucesEmergencia) if (l != null) l.enabled = true;
        foreach (Renderer r in lamparasEmergencia) if (r != null && lamparaEncendida != null) r.sharedMaterial = lamparaEncendida;
        RenderSettings.ambientSkyColor *= 0.35f;
        RenderSettings.ambientEquatorColor *= 0.35f;
        RenderSettings.ambientGroundColor *= 0.35f;
        EstadoSenales(1f, 1f);

        StartCoroutine(FocosIniciales());
        StartCoroutine(Propagar());
        if (derrumbe != null) StartCoroutine(Derrumbar());
    }

    IEnumerator FocosIniciales()
    {
        float inicio = Time.time;
        Foco[] orden = (Foco[])focos.Clone();
        System.Array.Sort(orden, (a, b) => a.segundosDespues.CompareTo(b.segundosDespues));
        foreach (Foco f in orden)
        {
            float falta = inicio + f.segundosDespues - Time.time;
            if (falta > 0f) yield return new WaitForSeconds(falta);
            if (f.fuego != null) { f.fuego.Encender(); creados++; }
        }
    }

    // Cada 'intervalo' segundos aparece fuego en la zona libre más cercana a algún fuego activo.
    IEnumerator Propagar()
    {
        yield return new WaitForSeconds(intervaloPropagacion);
        while (creados < maximoFocos && libres.Count > 0)
        {
            if (Fuego.Activos.Count == 0)
            {
                // Sin fuego activo no hay de dónde propagarse: el incendio quedó controlado.
                if (TodosLosInicialesEncendidos()) break;
            }
            else
            {
                Fuego origen = Fuego.Activos[Random.Range(0, Fuego.Activos.Count)];
                int mejor = -1;
                float dMejor = distanciaPropagacion;
                for (int i = 0; i < libres.Count; i++)
                {
                    Vector3 d = libres[i] - origen.transform.position;
                    if (Mathf.Abs(d.y) > 4f) continue;   // mismo piso o el de arriba/abajo
                    float dist = d.magnitude;
                    if (dist < dMejor) { dMejor = dist; mejor = i; }
                }
                if (mejor >= 0)
                {
                    CrearFoco(libres[mejor]);
                    libres.RemoveAt(mejor);
                }
            }
            yield return new WaitForSeconds(intervaloPropagacion * Random.Range(0.7f, 1.2f));
        }
        PropagacionTerminada = true;
    }

    bool TodosLosInicialesEncendidos() => creados >= focos.Length;

    void CrearFoco(Vector3 pos)
    {
        if (prefabFuego == null) return;
        GameObject go = Instantiate(prefabFuego, pos, Quaternion.identity, transform);
        go.name = "Fuego propagado";
        go.transform.localScale = Vector3.one * Random.Range(0.9f, 1.3f);
        Fuego f = go.GetComponent<Fuego>();
        f.Configurar(false, Random.Range(30f, 45f));
        f.Encender();
        creados++;
    }

    IEnumerator Derrumbar()
    {
        yield return new WaitForSeconds(segundosDerrumbe);
        derrumbe.Activar();
        EstadoSenales(1f, 2f);
        Mensajes.Mostrar("¡Se derrumbó el pasillo del piso 2! Busca otra salida");
    }
}
