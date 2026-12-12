using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;

// Misión secundaria: rescatar a los gatos de la facultad (Ing. Kevin e Ing. Blanca).
// - Están en los pisos 3 y 4. Maúllan cada pocos segundos (sonido 3D) para que el jugador los encuentre.
// - Con E (a menos de 2 m) el jugador los carga en brazos; puede llevar a los dos.
// - Al salir del edificio con ellos, quedan a salvo en el piso junto al jugador.
// - Si el fuego los alcanza antes del rescate (varios segundos dentro de las llamas), la misión se pierde.
public class Gato : MonoBehaviour
{
    public enum Raza { AtigradoGris, Siames }

    [SerializeField] string nombreMostrado = "Ing. Kevin";
    [SerializeField] Raza raza = Raza.AtigradoGris;
    [SerializeField, Range(1f, 1.6f)] float gordura = 1f;      // ancho del cuerpo (Kevin es gordito)
    [SerializeField] float tamano = 1.3f;                        // un poco más grande que un gato real, para verlo bien
    [SerializeField] Material[] materiales;                      // 0 principal, 1 oscuro, 2 rosa, 3 ojos, 4 blanco
    [SerializeField] float distanciaRescate = 2f;
    [SerializeField] Rect huellaEdificio = new Rect(0.1f, 0.1f, 62.4f, 25.4f);

    public static readonly List<Gato> Todos = new List<Gato>();
    public static int Rescatados
    {
        get { int n = 0; foreach (Gato g in Todos) if (g != null && g.estado == Estado.Rescatado) n++; return n; }
    }
    public string Nombre => nombreMostrado;

    enum Estado { Esperando, EnBrazos, Rescatado, Perdido }
    Estado estado;
    Transform jugador, camara, cola, cabeza, modelo;
    TextMeshPro aviso;
    AudioSource audioMaullido;
    float siguienteMaullido, exposicion, siguienteRevision;
    Vector3 escalaModelo;
    float desfaseAnim;
    Vector3 posEnBrazos;

    // ------------------------------------------------------------------ construcción del modelo (desde el editor)
    public void Configurar(string nombre, Raza r, float gord, Material[] mats)
    {
        nombreMostrado = nombre; raza = r; gordura = gord; materiales = mats;
        Construir();
    }

    public void Construir()
    {
        Transform viejo = transform.Find("Modelo");
        if (viejo != null) DestroyImmediate(viejo.gameObject);
        modelo = new GameObject("Modelo").transform;
        modelo.SetParent(transform, false);
        modelo.localScale = Vector3.one * tamano;

        bool siames = raza == Raza.Siames;
        Material pelo = M(0), oscuro = M(1), rosa = M(2), ojos = M(3), blanco = M(4);
        float g = gordura;

        // Cuerpo (mirando hacia +Z) y panza
        Parte("Cuerpo", PrimitiveType.Sphere, new Vector3(0f, 0.25f, 0f), new Vector3(0.30f * g, 0.27f * Mathf.Lerp(1f, g, 0.5f), 0.55f), pelo);
        if (g > 1.15f) Parte("Panza", PrimitiveType.Sphere, new Vector3(0f, 0.19f, 0.02f), new Vector3(0.30f * g, 0.2f, 0.42f), pelo);
        // Patas
        for (int i = 0; i < 4; i++)
        {
            float x = (i % 2 == 0 ? -1f : 1f) * 0.09f * g;
            float z = i < 2 ? 0.16f : -0.16f;
            Parte("Pata", PrimitiveType.Cylinder, new Vector3(x, 0.07f, z), new Vector3(0.075f, 0.07f, 0.075f), siames ? oscuro : pelo);
            Parte("Patita", PrimitiveType.Sphere, new Vector3(x, 0.02f, z + 0.02f), new Vector3(0.085f, 0.045f, 0.1f), siames ? oscuro : blanco);
        }
        // Cabeza
        cabeza = Parte("Cabeza", PrimitiveType.Sphere, new Vector3(0f, 0.43f, 0.3f), new Vector3(0.24f * Mathf.Lerp(1f, g, 0.4f), 0.22f, 0.22f), pelo).transform;
        Hijo(cabeza, "Hocico", PrimitiveType.Sphere, new Vector3(0f, -0.2f, 0.42f), new Vector3(0.5f, 0.42f, 0.35f), siames ? oscuro : blanco);
        Hijo(cabeza, "Nariz", PrimitiveType.Sphere, new Vector3(0f, -0.08f, 0.6f), new Vector3(0.14f, 0.1f, 0.08f), siames ? M(1) : rosa);
        for (int s = -1; s <= 1; s += 2)
        {
            Hijo(cabeza, "Ojo", PrimitiveType.Sphere, new Vector3(0.22f * s, 0.1f, 0.42f), new Vector3(0.2f, 0.2f, 0.12f), ojos);
            Hijo(cabeza, "Pupila", PrimitiveType.Sphere, new Vector3(0.22f * s, 0.1f, 0.48f), new Vector3(0.06f, 0.15f, 0.04f), oscuro);
            GameObject oreja = Hijo(cabeza, "Oreja", PrimitiveType.Cube, new Vector3(0.27f * s, 0.5f, 0.05f), new Vector3(0.24f, 0.24f, 0.06f), siames ? oscuro : pelo);
            oreja.transform.localRotation = Quaternion.Euler(0f, 0f, 45f + 12f * s);
            Hijo(cabeza, "OrejaDentro", PrimitiveType.Cube, new Vector3(0.27f * s, 0.47f, 0.085f), new Vector3(0.14f, 0.14f, 0.02f), rosa)
                .transform.localRotation = Quaternion.Euler(0f, 0f, 45f + 12f * s);
        }
        if (siames)   // máscara oscura de siamés
            Hijo(cabeza, "Mascara", PrimitiveType.Sphere, new Vector3(0f, -0.1f, 0.38f), new Vector3(0.55f, 0.55f, 0.35f), oscuro);
        else          // rayas de atigrado en la frente y el lomo
        {
            for (int k = -1; k <= 1; k++)
                Hijo(cabeza, "RayaFrente", PrimitiveType.Cube, new Vector3(0.1f * k, 0.42f, 0.3f), new Vector3(0.04f, 0.25f, 0.06f), oscuro)
                    .transform.localRotation = Quaternion.Euler(-35f, 0f, 0f);
            for (int k = 0; k < 4; k++)
                Parte("RayaLomo", PrimitiveType.Cube, new Vector3(0f, 0.375f + 0.01f * Mathf.Sin(k), -0.15f + 0.1f * k), new Vector3(0.2f * g, 0.03f, 0.035f), oscuro);
        }
        // Cola: tres segmentos encadenados que se mueven
        cola = new GameObject("Cola").transform;
        cola.SetParent(modelo, false);
        cola.localPosition = new Vector3(0f, 0.3f, -0.26f);
        Transform padre = cola;
        for (int k = 0; k < 3; k++)
        {
            Transform seg = new GameObject("Segmento").transform;
            seg.SetParent(padre, false);
            seg.localPosition = k == 0 ? Vector3.zero : new Vector3(0f, 0f, -0.12f);
            seg.localRotation = Quaternion.Euler(-25f, 0f, 0f);
            Hijo(seg, "Pelo", PrimitiveType.Capsule, new Vector3(0f, 0f, -0.06f), new Vector3(0.06f, 0.08f, 0.06f), siames || k == 2 ? oscuro : pelo)
                .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            padre = seg;
        }
    }

    Material M(int i) => materiales != null && i < materiales.Length ? materiales[i] : null;

    GameObject Parte(string n, PrimitiveType tipo, Vector3 pos, Vector3 esc, Material mat) => Hijo(modelo, n, tipo, pos, esc, mat);

    static GameObject Hijo(Transform padre, string n, PrimitiveType tipo, Vector3 pos, Vector3 esc, Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(tipo);
        go.name = n;
        Collider c = go.GetComponent<Collider>();
        if (c != null) DestroyImmediate(c);
        go.transform.SetParent(padre, false);
        go.transform.localPosition = pos;
        go.transform.localScale = esc;
        Renderer r = go.GetComponent<Renderer>();
        if (mat != null) r.sharedMaterial = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return go;
    }

    // ------------------------------------------------------------------ juego
    void Awake()
    {
        modelo = transform.Find("Modelo");
        if (modelo == null) Construir();
        cola = modelo.Find("Cola");
        cabeza = modelo.Find("Cabeza");
        escalaModelo = modelo.localScale;
        desfaseAnim = Random.Range(0f, 10f);
    }

    void OnEnable() => Todos.Add(this);
    void OnDisable() => Todos.Remove(this);

    void Start()
    {
        ControladorPrimeraPersona c = FindAnyObjectByType<ControladorPrimeraPersona>();
        if (c != null) jugador = c.transform;
        if (Camera.main != null) camara = Camera.main.transform;

        aviso = new GameObject("Aviso").AddComponent<TextMeshPro>();
        aviso.transform.SetParent(transform, false);
        aviso.transform.localPosition = new Vector3(0f, 1.05f, 0f);
        aviso.fontSize = 2.2f;
        aviso.alignment = TextAlignmentOptions.Center;
        aviso.color = new Color(1f, 0.85f, 0.3f);
        aviso.outlineWidth = 0.25f;
        aviso.outlineColor = Color.black;
        aviso.rectTransform.sizeDelta = new Vector2(6f, 1.5f);

        audioMaullido = gameObject.AddComponent<AudioSource>();
        audioMaullido.clip = CrearMaullido(raza == Raza.AtigradoGris ? 0.82f : 1.15f);
        audioMaullido.spatialBlend = 1f;
        audioMaullido.minDistance = 2f;
        audioMaullido.maxDistance = 25f;
        audioMaullido.volume = 0.9f;
        siguienteMaullido = Time.time + Random.Range(1f, 4f);
    }

    void Update()
    {
        if (estado == Estado.Perdido) return;
        Animar();

        if (estado != Estado.EnBrazos && estado != Estado.Rescatado && Time.time >= siguienteMaullido)
        {
            audioMaullido.pitch = Random.Range(0.92f, 1.08f);
            audioMaullido.Play();
            siguienteMaullido = Time.time + Random.Range(GestorEmergencia.Activa ? 3f : 7f, GestorEmergencia.Activa ? 6f : 14f);
        }

        switch (estado)
        {
            case Estado.Esperando:
                RevisarFuego();
                if (jugador == null) break;
                float d = Vector3.Distance(jugador.position, transform.position);
                bool cerca = d <= distanciaRescate;
                aviso.text = cerca ? $"{nombreMostrado}\n<size=75%>[E] Rescatar</size>" : (d < 9f ? $"¡Miau!\n<size=70%>{nombreMostrado}</size>" : "");
                if (cerca && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame) Cargar();
                break;

            case Estado.EnBrazos:
                MantenerFueraDeParedes();
                if (jugador != null && FueraDelEdificio(jugador.position)) Rescatar();
                break;
        }

        if (aviso != null && aviso.text.Length > 0 && camara != null)
            aviso.transform.rotation = Quaternion.LookRotation(aviso.transform.position - camara.position);
    }

    void Animar()
    {
        float t = Time.time + desfaseAnim;
        if (cola != null) cola.localRotation = Quaternion.Euler(-10f + 8f * Mathf.Sin(t * 1.3f), 35f * Mathf.Sin(t * 2.1f), 0f);
        if (modelo != null && estado != Estado.EnBrazos)   // respiración
            modelo.localScale = new Vector3(escalaModelo.x * (1f + 0.025f * Mathf.Sin(t * 3f)), escalaModelo.y, escalaModelo.z);
        if (cabeza != null && jugador != null && estado == Estado.Esperando)
        {
            Vector3 a = transform.InverseTransformPoint(jugador.position);
            float giro = Mathf.Clamp(Mathf.Atan2(a.x, a.z) * Mathf.Rad2Deg, -50f, 50f);
            cabeza.localRotation = Quaternion.Slerp(cabeza.localRotation, Quaternion.Euler(0f, giro, 0f), Time.deltaTime * 3f);
        }
    }

    void Cargar()
    {
        estado = Estado.EnBrazos;
        aviso.text = "";
        Transform ancla = camara != null ? camara : jugador;
        transform.SetParent(ancla, false);
        int lado = 0;
        foreach (Gato g in Todos) if (g != this && g.estado == Estado.EnBrazos) lado++;
        posEnBrazos = new Vector3(lado == 0 ? -0.24f : -0.05f, -0.36f, 0.42f + 0.06f * lado);
        transform.localPosition = posEnBrazos;
        transform.localRotation = Quaternion.Euler(0f, 70f, 0f);
        transform.localScale = Vector3.one * 0.32f;
        audioMaullido.Play();
        Mensajes.Mostrar(raza == Raza.AtigradoGris
            ? $"¡Tienes al {nombreMostrado}! (uf, pesa...) Sácalo del edificio"
            : $"¡Tienes a la {nombreMostrado}! Sácala del edificio", 3.5f);
    }

    // En brazos: si entre la cámara y el gato hay una pared, lo acerca al pecho para que no la atraviese.
    void MantenerFueraDeParedes()
    {
        Transform ancla = transform.parent;
        if (ancla == null) return;
        Vector3 deseado = ancla.TransformPoint(posEnBrazos);
        Vector3 dir = deseado - ancla.position;
        float dist = dir.magnitude + 0.15f;   // 0.15 = medio gato
        Vector3 local = posEnBrazos;
        foreach (RaycastHit h in Physics.SphereCastAll(ancla.position, 0.08f, dir.normalized, dist, ~0, QueryTriggerInteraction.Ignore))
        {
            if (h.collider.transform.IsChildOf(jugador)) continue;
            float f = Mathf.Clamp01((h.distance - 0.15f) / dir.magnitude);
            local = Vector3.Lerp(new Vector3(0f, -0.3f, 0.12f), posEnBrazos, f);
            break;
        }
        transform.localPosition = Vector3.Lerp(transform.localPosition, local, Time.deltaTime * 20f);
    }

    void Rescatar()
    {
        estado = Estado.Rescatado;
        transform.SetParent(null, true);
        Vector3 p = jugador.position + jugador.right * (0.8f + 0.5f * Rescatados) + jugador.forward * 0.6f;
        // Lo deja en un punto libre del NavMesh (nunca dentro de una pared o columna).
        if (NavMesh.SamplePosition(p, out NavMeshHit nh, 3f, NavMesh.AllAreas)) p = nh.position;
        else if (NavMesh.SamplePosition(jugador.position, out nh, 3f, NavMesh.AllAreas)) p = nh.position;
        transform.position = p;
        transform.rotation = Quaternion.Euler(0f, jugador.eulerAngles.y + 180f, 0f);
        transform.localScale = Vector3.one;
        Mensajes.Mostrar($"¡{nombreMostrado} a salvo! ({Rescatados}/{Todos.Count} gatos)", 3.5f);
        aviso.text = $"<size=70%>{nombreMostrado}</size>\n<color=#5CFF7A>a salvo</color>";
    }

    // Si se queda en las llamas, el fuego lo alcanza: la misión ya no se puede cumplir.
    void RevisarFuego()
    {
        if (Time.time < siguienteRevision) return;
        siguienteRevision = Time.time + 0.25f;
        bool enLlamas = false;
        foreach (Fuego f in Fuego.Activos)
        {
            if (f == null || !f.Encendido) continue;
            Vector3 d = f.transform.position - transform.position;
            if (Mathf.Abs(d.y) > 2f) continue;
            d.y = 0f;
            if (d.magnitude < 0.6f + 0.5f * f.transform.localScale.x) { enLlamas = true; break; }
        }
        exposicion = enLlamas ? exposicion + 0.25f : Mathf.Max(0f, exposicion - 0.25f);
        if (exposicion >= 6f)
        {
            estado = Estado.Perdido;
            Mensajes.Mostrar($"¡El fuego alcanzó al {nombreMostrado}!", 4f);
            if (modelo != null) modelo.gameObject.SetActive(false);
            if (aviso != null) aviso.text = "";
        }
    }

    bool FueraDelEdificio(Vector3 p) => p.y < 1f && !huellaEdificio.Contains(new Vector2(p.x, p.z));

    // Maullido sintético: "mi-a-u" = tono que sube y baja, con armónicos y vibrato.
    static AudioClip CrearMaullido(float tono)
    {
        const int frecuencia = 44100;
        float dur = 0.75f;
        int n = (int)(frecuencia * dur);
        float[] datos = new float[n];
        float fase = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)n;
            float f0 = tono * (480f + 420f * Mathf.Sin(Mathf.PI * Mathf.Pow(t, 0.8f))) * (1f + 0.02f * Mathf.Sin(i * 0.0035f));
            fase += 2f * Mathf.PI * f0 / frecuencia;
            float env = Mathf.Clamp01(t * 12f) * Mathf.Clamp01((1f - t) * 4f);
            float s = Mathf.Sin(fase) + 0.5f * Mathf.Sin(2f * fase) + 0.3f * Mathf.Sin(3f * fase) + 0.12f * Mathf.Sin(5f * fase);
            datos[i] = 0.28f * env * s;
        }
        AudioClip clip = AudioClip.Create("Maullido", n, 1, frecuencia, false);
        clip.SetData(datos, 0);
        return clip;
    }
}
