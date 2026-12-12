using UnityEngine;
using UnityEngine.InputSystem;

// En el jugador. Recoger un extintor cercano con E, descargarlo con el clic izquierdo (o F) y soltarlo/lanzarlo con Q.
// Al descargar sale una nube de polvo (partículas) y se lanza un raycast (SphereCast) desde la cámara: si toca un
// fuego pequeño lo va apagando; si es grande avisa que hay que evacuar.
public class UsarExtintor : MonoBehaviour
{
    [SerializeField] Transform camara;
    [SerializeField] float alcance = 6f;
    [SerializeField] float anguloChorro = 28f;
    [SerializeField] float distanciaRecoger = 2.2f;

    Extintor enMano;
    Transform mano;
    ParticleSystem polvo;
    AudioSource sonido;

    public Extintor EnMano => enMano;
    public bool Descargando { get; private set; }

    void Start()
    {
        if (camara == null) camara = GetComponentInChildren<Camera>().transform;
        mano = new GameObject("Mano extintor").transform;
        mano.SetParent(camara, false);
        mano.localPosition = new Vector3(0.32f, -0.38f, 0.6f);
        mano.localRotation = Quaternion.Euler(0f, -8f, 0f);
        polvo = CrearPolvo();
    }

    ParticleSystem CrearPolvo()
    {
        GameObject go = new GameObject("Polvo extintor");
        go.transform.SetParent(camara, false);
        go.transform.localPosition = new Vector3(0.2f, -0.2f, 0.8f);
        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.playOnAwake = false;
        main.loop = true;
        main.startLifetime = 0.9f;
        main.startSpeed = 7f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.25f, 0.7f);
        main.startColor = new Color(0.95f, 0.95f, 0.95f, 0.6f);
        main.gravityModifier = 0.15f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 600;
        var em = ps.emission;
        em.rateOverTime = 120f;
        var sh = ps.shape;
        sh.shapeType = ParticleSystemShapeType.Cone;
        sh.angle = 9f;
        sh.radius = 0.03f;
        var sz = ps.sizeOverLifetime;
        sz.enabled = true;
        sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 2.2f));
        var col = ps.colorOverLifetime;
        col.enabled = true;
        Gradient gr = new Gradient();
        gr.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(0.85f, 0.85f, 0.85f), 1f) },
                   new[] { new GradientAlphaKey(0.7f, 0f), new GradientAlphaKey(0f, 1f) });
        col.color = gr;
        ParticleSystemRenderer r = go.GetComponent<ParticleSystemRenderer>();
        Shader sh2 = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (sh2 != null)
        {
            Material m = new Material(sh2);
            m.SetFloat("_Surface", 1f);
            m.SetColor("_BaseColor", new Color(1f, 1f, 1f, 0.6f));
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = 3000;
            m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            r.sharedMaterial = m;
        }
        sonido = go.AddComponent<AudioSource>();
        sonido.loop = true;
        sonido.playOnAwake = false;
        sonido.volume = 0.5f;
        sonido.clip = CrearRuido();
        return ps;
    }

    // Siseo del extintor generado por código (ruido blanco suave).
    static AudioClip CrearRuido()
    {
        const int f = 22050;
        float[] d = new float[f];
        System.Random r = new System.Random(7);
        float prev = 0f;
        for (int i = 0; i < f; i++)
        {
            prev = prev * 0.6f + ((float)r.NextDouble() * 2f - 1f) * 0.4f;
            d[i] = prev * 0.5f;
        }
        AudioClip c = AudioClip.Create("Siseo", f, 1, f, false);
        c.SetData(d, 0);
        return c;
    }

    void Update()
    {
        Keyboard k = Keyboard.current;
        Mouse m = Mouse.current;
        if (k == null) return;

        if (enMano == null && k.eKey.wasPressedThisFrame) Recoger();
        if (enMano != null && k.qKey.wasPressedThisFrame)
        {
            Descargar(false);
            enMano.Soltar(camara.forward * 6f + Vector3.up * 1.5f);
            enMano = null;
            Mensajes.Mostrar("Soltaste el extintor");
            return;
        }

        bool disparar = enMano != null && !enMano.Vacio && ((m != null && m.leftButton.isPressed) || k.fKey.isPressed);
        Descargar(disparar);
        if (!disparar) return;

        enMano.Gastar(Time.deltaTime);
        if (enMano.Vacio) Mensajes.Mostrar("El extintor está vacío");

        // Chorro en cono: afecta a los fuegos que están delante (ángulo < 28°), a menos de "alcance"
        // y sin pared en medio (raycast que ignora triggers). Así también se apunta a fuegos en el piso.
        bool pequeño = false, grande = false;
        Vector3 origen = camara.position;
        for (int iF = Fuego.Activos.Count - 1; iF >= 0; iF--)
        {
            Fuego f = Fuego.Activos[iF];
            if (f == null || !f.Encendido) continue;
            Vector3 centro = f.transform.position + Vector3.up * 0.4f;
            Vector3 hacia = centro - origen;
            float d = hacia.magnitude;
            if (d > alcance || Vector3.Angle(camara.forward, hacia) > anguloChorro) continue;
            if (HayParedEnMedio(origen, hacia / d, d - 0.5f)) continue;
            if (f.RecibirExtintor(Time.deltaTime)) pequeño = true; else grande = true;
        }
        if (grande && !pequeño) Mensajes.Mostrar("¡Ese fuego es demasiado grande! Evacúa");
    }

    // Ignora el propio extintor en la mano, al jugador y a los fuegos: solo cuentan paredes/puertas/muebles.
    bool HayParedEnMedio(Vector3 origen, Vector3 dir, float distancia)
    {
        if (distancia <= 0f) return false;
        foreach (RaycastHit h in Physics.RaycastAll(origen, dir, distancia, ~0, QueryTriggerInteraction.Ignore))
        {
            Transform t = h.collider.transform;
            if (t.IsChildOf(transform)) continue;
            if (enMano != null && t.IsChildOf(enMano.transform)) continue;
            if (h.collider.GetComponentInParent<Fuego>() != null) continue;
            return true;
        }
        return false;
    }

    void Descargar(bool si)
    {
        Descargando = si;
        if (si && !polvo.isPlaying) { polvo.Play(); sonido.Play(); }
        if (!si && polvo.isPlaying) { polvo.Stop(); sonido.Stop(); }
    }

    void Recoger()
    {
        Extintor mejor = null;
        float dMejor = distanciaRecoger;
        foreach (Extintor e in FindObjectsByType<Extintor>())
        {
            if (e.transform.parent == mano) continue;
            float d = Vector3.Distance(e.transform.position, camara.position);
            if (d < dMejor) { dMejor = d; mejor = e; }
        }
        if (mejor == null) return;
        enMano = mejor;
        enMano.Tomar(mano);
        Mensajes.Mostrar("Extintor listo: clic izquierdo (o F) para usarlo, Q para soltarlo");
    }
}
