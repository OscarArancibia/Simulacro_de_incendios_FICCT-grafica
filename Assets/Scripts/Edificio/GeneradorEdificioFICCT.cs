using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
#endif

// Levanta el edificio de la FICCT.
// Planta baja: se construye desde DistribucionPB (tu distribución guardada desde la escena).
// Menú del componente:
//   "Guardar distribución desde la escena" -> copia lo que hay en EdificioFICCT_Generado a DistribucionPB.cs
//   "Generar edificio"                     -> reconstruye todo desde DistribucionPB + la escalera
//   "Generar solo escalera"                -> reemplaza solo la escalera
//   "Generar solo puertas"                 -> reemplaza solo las puertas (PuertasPB.cs)
//   "Generar solo mobiliario"              -> reemplaza solo los muebles (GeneradorEdificioFICCT.Mobiliario.cs)
//   "Generar solo piso 1"                  -> reemplaza solo el primer piso (GeneradorEdificioFICCT.Piso1.cs)
public partial class GeneradorEdificioFICCT : MonoBehaviour
{
    const float E = 0.05f;             // metros por unidad del boceto
    const float ALTURA_PISO = 3.5f;    // metros entre losas
    const float ALTURA_PARED = ALTURA_PISO - LOSA; // muro hasta la losa de arriba, sin franja
    const float GROSOR = 0.2f;         // metros
    const float PUERTA = 1.0f;         // ancho de cada hueco de puerta, metros
    const float LOSA = 0.2f;           // grosor de las losas
    const float PASO = 0.28f;          // profundidad de cada escalón, metros
    const float CONTRAHUELLA = 0.175f; // altura de cada escalón, metros
    const float DESCANSO = 1.2f;       // profundidad del descanso intermedio, metros
    const int PISOS = 1;               // solo planta baja               // Planta Baja + 4 pisos

    [SerializeField] Material materialPared;
    [SerializeField] Material materialPiso;
    [SerializeField] Material materialMadera;    // Mat_Pared_Madera para el cuarto del guardia
    [SerializeField] Material materialColumna;   // Mat_Columna (si no se asigna, usa matPantalla)
    [SerializeField] bool generarAlIniciar = false;

    [Header("Escalera de planta baja (menú del componente > Generar solo escalera)")]
    // Por defecto llena el recinto entre muros: x 25.5 -> 35.4, z 0.1 (fachada) -> 5.42 (muro de madera).
    [Tooltip("Centro de la escalera, en metros, relativo a este objeto. Y = nivel del piso.")]
    [SerializeField] Vector3 posicionEscalera = new Vector3(30.45f, 0f, 2.76f);
    [Tooltip("Ancho (X) y largo (Z) que ocupa la escalera completa, en metros.")]
    [SerializeField] Vector2 medidasEscalera = new Vector2(9.9f, 5.32f);
    [Tooltip("Giro en grados. Con 180 la entrada mira hacia el hall (+Z).")]
    [SerializeField] float giroEscalera = 180f;
    [Tooltip("Si está marcado, el primer tramo sube por la derecha de quien entra.")]
    [SerializeField] bool subirPorLaDerecha = false;
    [Tooltip("Ancho del primer tramo (el de la entrada). 0 = mitad del ancho. El segundo tramo ocupa el resto.")]
    [SerializeField] float anchoPrimerTramo = 2.85f;
    [Tooltip("Piso libre antes del primer escalón, dentro del área de la escalera.")]
    [SerializeField] float margenEntrada = 0f;
    [Tooltip("Pared del lado del primer tramo.")]
    [SerializeField] bool paredLadoTramo1 = true;
    [Tooltip("Pared del lado del segundo tramo.")]
    [SerializeField] bool paredLadoTramo2 = false;
    [Tooltip("Pared del fondo (detrás del descanso).")]
    [SerializeField] bool paredFondo = true;

    const string NOMBRE_ESCALERA = "Escalera_PB";
    const string NOMBRE_PUERTAS = "Puertas_PB";
    const float ALTO_PUERTA = 2.1f;    // altura del vano de puerta; encima va un dintel hasta el techo
    static readonly string[] PIEZAS_ESCALERA_VIEJA = { "Escalon", "Descanso escalera", "Barandilla", "Plataforma escalera" };

    Transform contenedor;
    Rect huella;                       // contorno del edificio en el plano XZ, en metros

    // Materiales de color creados en tiempo de generación.
    Material matOscuro, matPuerta, matMueble, matSilla, matBarandilla, matPantalla, matVentana, matNaranja;

    // Paredes del piso actual. Cada pared compartida se dibuja una sola vez.
    struct Seg
    {
        public bool vertical;
        public float linea, a, b;
        public Material mat;
        public bool hueco;
        public float ha, hb;
    }
    readonly Dictionary<string, Seg> segmentos = new Dictionary<string, Seg>();
    // Líneas de muro ya usadas en el piso. Paredes a menos de TOLERANCIA se funden en una sola.
    readonly List<float> lineasV = new List<float>();
    readonly List<float> lineasH = new List<float>();
    const float TOLERANCIA = 0.3f;     // metros: solo une paredes casi iguales (huecos de 5 cm)

    void Awake()
    {
        if (generarAlIniciar) Generar();
    }

    [ContextMenu("Generar edificio")]
    public void Generar()
    {
#if UNITY_EDITOR
        if (!Application.isPlaying && !EditorUtility.DisplayDialog("¿Regenerar todo el edificio?",
                "Esto borra y vuelve a crear TODO EdificioFICCT_Generado. Los cambios manuales que hiciste dentro se pierden.\n\nPara cambiar solo la escalera usa \"Generar solo escalera\".",
                "Regenerar todo", "Cancelar"))
            return;
#endif
        Transform viejo = transform.Find("EdificioFICCT_Generado");
        if (viejo != null) DestroyImmediate(viejo.gameObject);
        Transform escaleraVieja = transform.Find(NOMBRE_ESCALERA);
        if (escaleraVieja != null) DestroyImmediate(escaleraVieja.gameObject);

        GameObject raiz = new GameObject("EdificioFICCT_Generado");
        raiz.transform.SetParent(transform, false);
        contenedor = raiz.transform;

        CrearMateriales();
        huella = ARect(25, 25, 1070, 510);

        bool hayDistribucion = DistribucionPB.Piezas.Length > 0;
        for (int piso = 0; piso < PISOS; piso++)
        {
            if (piso == 0 && hayDistribucion) ConstruirDistribucionPB();
            else GenerarPiso(piso);
        }
        if (!hayDistribucion) GenerarExterior();
        ConstruirEscaleraPB();
        ConstruirPuertasPB();
        ConstruirMobiliarioPB();
        ConstruirPisos();
        ConstruirFachada();
        ConstruirExteriores();
    }

    // Planta baja tal como la dejaste en la escena (guardada en DistribucionPB.cs).
    void ConstruirDistribucionPB()
    {
        foreach (DistribucionPB.Pieza p in DistribucionPB.Piezas)
        {
            GameObject go;
            if (p.cubo)
            {
                go = Caja(p.nombre, new Vector3(p.px, p.py, p.pz), new Vector3(p.sx, p.sy, p.sz), MaterialPorClave(p.material));
            }
            else
            {
                go = new GameObject(p.nombre);
                go.transform.SetParent(contenedor, false);
                go.transform.localPosition = new Vector3(p.px, p.py, p.pz);
                go.transform.localScale = new Vector3(p.sx, p.sy, p.sz);
            }
            go.transform.localRotation = new Quaternion(p.rx, p.ry, p.rz, p.rw);
        }
    }

    readonly Dictionary<string, Material> materialesPorColor = new Dictionary<string, Material>();

    Material MaterialPorClave(string clave)
    {
        switch (clave)
        {
            case "Mat_Pared": return materialPared;
            case "Mat_Piso": return materialPiso;
            case "Mat_Pared_Madera": return materialMadera != null ? materialMadera : materialPared;
            case "Mat_Columna": return materialColumna != null ? materialColumna : matPantalla;
        }
        if (!string.IsNullOrEmpty(clave) && clave[0] == '#' && ColorUtility.TryParseHtmlString(clave, out Color c))
        {
            if (!materialesPorColor.TryGetValue(clave, out Material m))
            {
                m = CrearMaterial(c);
                materialesPorColor[clave] = m;
            }
            return m;
        }
#if UNITY_EDITOR
        // Otro material del proyecto: se busca por nombre.
        foreach (string guid in AssetDatabase.FindAssets(clave + " t:Material"))
        {
            Material m = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
            if (m != null && m.name == clave) return m;
        }
#endif
        return materialPared;
    }

    // Copia la planta baja que está en la escena (EdificioFICCT_Generado) a DistribucionPB.cs.
    // Así lo que acomodaste a mano queda guardado en el script de construcción.
    [ContextMenu("Guardar distribución desde la escena")]
    public void GuardarDistribucion()
    {
#if UNITY_EDITOR
        Transform gen = transform.Find("EdificioFICCT_Generado");
        if (gen == null)
        {
            EditorUtility.DisplayDialog("Guardar distribución", "No encontré EdificioFICCT_Generado bajo este objeto.", "OK");
            return;
        }

        CultureInfo inv = CultureInfo.InvariantCulture;
        string F(float v) => v.ToString("0.#####", inv) + "f";
        StringBuilder sb = new StringBuilder();
        sb.AppendLine("// GENERADO AUTOMÁTICAMENTE desde la escena con \"Guardar distribución desde la escena\".");
        sb.AppendLine("// Fecha: " + System.DateTime.Now.ToString("yyyy-MM-dd HH:mm", inv) + ". No lo edites a mano: acomoda en la escena y vuelve a guardar.");
        sb.AppendLine("public static class DistribucionPB");
        sb.AppendLine("{");
        sb.AppendLine("    public struct Pieza");
        sb.AppendLine("    {");
        sb.AppendLine("        public string nombre, material;");
        sb.AppendLine("        public bool cubo;");
        sb.AppendLine("        public float px, py, pz, rx, ry, rz, rw, sx, sy, sz;");
        sb.AppendLine("        public Pieza(string nombre, bool cubo, string material, float px, float py, float pz, float rx, float ry, float rz, float rw, float sx, float sy, float sz)");
        sb.AppendLine("        {");
        sb.AppendLine("            this.nombre = nombre; this.cubo = cubo; this.material = material;");
        sb.AppendLine("            this.px = px; this.py = py; this.pz = pz;");
        sb.AppendLine("            this.rx = rx; this.ry = ry; this.rz = rz; this.rw = rw;");
        sb.AppendLine("            this.sx = sx; this.sy = sy; this.sz = sz;");
        sb.AppendLine("        }");
        sb.AppendLine("    }");
        sb.AppendLine();
        sb.AppendLine("    public static readonly Pieza[] Piezas =");
        sb.AppendLine("    {");
        int total = 0;
        foreach (Transform t in gen)
        {
            if (System.Array.IndexOf(PIEZAS_ESCALERA_VIEJA, t.name) >= 0) continue;
            MeshFilter mf = t.GetComponent<MeshFilter>();
            bool cubo = mf != null && mf.sharedMesh != null;
            string clave = "";
            Renderer r = t.GetComponent<Renderer>();
            if (r != null && r.sharedMaterial != null)
            {
                Material m = r.sharedMaterial;
                clave = AssetDatabase.Contains(m) ? m.name : "#" + ColorUtility.ToHtmlStringRGBA(m.color);
            }
            Vector3 p = t.localPosition, s = t.localScale;
            Quaternion q = t.localRotation;
            string nombre = t.name.Replace("\\", "\\\\").Replace("\"", "\\\"");
            sb.AppendLine($"        new Pieza(\"{nombre}\", {(cubo ? "true" : "false")}, \"{clave}\", {F(p.x)}, {F(p.y)}, {F(p.z)}, {F(q.x)}, {F(q.y)}, {F(q.z)}, {F(q.w)}, {F(s.x)}, {F(s.y)}, {F(s.z)}),");
            total++;
        }
        sb.AppendLine("    };");
        sb.AppendLine("}");

        string rutaScript = AssetDatabase.GetAssetPath(MonoScript.FromMonoBehaviour(this));
        string ruta = Path.Combine(Path.GetDirectoryName(rutaScript), "DistribucionPB.cs");
        File.WriteAllText(ruta, sb.ToString(), new UTF8Encoding(true));
        AssetDatabase.Refresh();
        Debug.Log($"Distribución de planta baja guardada en {ruta} ({total} piezas).");
#endif
    }

    // Reemplaza solo la escalera de planta baja. No toca paredes, salas ni nada más de la escena.
    // Se puede deshacer con Ctrl+Z.
    [ContextMenu("Generar solo escalera")]
    public void GenerarSoloEscalera()
    {
        if (matBarandilla == null) CrearMateriales();

        List<GameObject> borrar = new List<GameObject>();
        Transform anterior = transform.Find(NOMBRE_ESCALERA);
        if (anterior != null) borrar.Add(anterior.gameObject);
        Transform generado = transform.Find("EdificioFICCT_Generado");
        if (generado != null)
        {
            foreach (Transform hijo in generado)
            {
                if (System.Array.IndexOf(PIEZAS_ESCALERA_VIEJA, hijo.name) >= 0) borrar.Add(hijo.gameObject);
            }
        }
        foreach (GameObject go in borrar)
        {
#if UNITY_EDITOR
            if (!Application.isPlaying) { Undo.DestroyObjectImmediate(go); continue; }
#endif
            DestroyImmediate(go);
        }

        ConstruirEscaleraPB();
    }

    // Reemplaza solo las puertas (y sus dinteles). Datos en PuertasPB.cs. Se puede deshacer con Ctrl+Z.
    [ContextMenu("Generar solo puertas")]
    public void GenerarSoloPuertas()
    {
        if (matBarandilla == null) CrearMateriales();
        ConstruirPuertasPB();
    }

    void BorrarObjeto(GameObject go)
    {
#if UNITY_EDITOR
        if (!Application.isPlaying) { Undo.DestroyObjectImmediate(go); return; }
#endif
        DestroyImmediate(go);
    }

    // Puertas de madera con bisagra en cada hueco de PuertasPB.
    void ConstruirPuertasPB()
    {
        if (matBarandilla == null) CrearMateriales();
        Transform vieja = transform.Find(NOMBRE_PUERTAS);
        if (vieja != null) BorrarObjeto(vieja.gameObject);

        GameObject grupo = new GameObject(NOMBRE_PUERTAS);
        grupo.transform.SetParent(transform, false);
#if UNITY_EDITOR
        if (!Application.isPlaying) Undo.RegisterCreatedObjectUndo(grupo, "Generar puertas");
#endif
        ConstruirPuertas(grupo.transform, PuertasPB.Puertas, 0f);
    }

    // Cada puerta: un dintel (pared sobre el vano) + un pivote en la bisagra con la hoja, manijas y PuertaInteractiva.
    // baseY = nivel del piso donde están las puertas.
    void ConstruirPuertas(Transform grupo, PuertasPB.Puerta[] puertas, float baseY)
    {
        Material madera = materialMadera != null ? materialMadera : matMueble;

        foreach (PuertasPB.Puerta p in puertas)
        {
            float ancho = Mathf.Abs(p.hasta - p.desde);
            float medio = (p.desde + p.hasta) / 2f;
            Vector3 eje = p.vertical ? Vector3.forward : Vector3.right;           // dirección de la pared
            Vector3 normal = p.vertical ? Vector3.right : Vector3.forward;        // perpendicular a la pared
            Vector3 centro = p.vertical ? new Vector3(p.linea, baseY, medio) : new Vector3(medio, baseY, p.linea);
            Material hoja = p.vidrio ? (matVidrio != null ? matVidrio : matVentana) : (p.estiloAula ? MatPuertaAula() : (p.emergencia ? MatRojo() : madera));

            // Dintel: cierra la pared desde la altura de la puerta hasta el techo.
            float altoDintel = ALTURA_PARED - ALTO_PUERTA;
            Vector3 tamDintel = p.vertical ? new Vector3(GROSOR, altoDintel, ancho) : new Vector3(ancho, altoDintel, GROSOR);
            Pieza(grupo, "Dintel " + p.nombre, centro + Vector3.up * (ALTO_PUERTA + altoDintel / 2f), tamDintel, p.vidrio ? (matMarco != null ? matMarco : matVentana) : materialPared);

            // Bisagra en un extremo del vano; la hoja se extiende hacia el otro extremo.
            float lado = p.bisagraAlFinal ? 1f : -1f;
            Vector3 bisagra = centro + eje * (lado * ancho / 2f);
            Vector3 dirHoja = -lado * eje;
            float giroBase = Mathf.Atan2(-dirHoja.z, dirHoja.x) * Mathf.Rad2Deg;   // lleva +X local hacia dirHoja

            GameObject pivote = new GameObject("Puerta " + p.nombre);
            pivote.transform.SetParent(grupo, false);
            pivote.transform.localPosition = bisagra;
            pivote.transform.localRotation = Quaternion.Euler(0f, giroBase, 0f);

            const float HOLGURA = 0.02f;
            float anchoHoja = ancho - 2f * HOLGURA;
            Pieza(pivote.transform, "Hoja", new Vector3(HOLGURA + anchoHoja / 2f, ALTO_PUERTA / 2f + 0.005f, 0f),
                  new Vector3(anchoHoja, ALTO_PUERTA - 0.02f, 0.05f), hoja);
            foreach (float cara in new[] { -1f, 1f })
            {
                Pieza(pivote.transform, "Manija", new Vector3(HOLGURA + anchoHoja - 0.1f, 1.0f, cara * 0.05f),
                      new Vector3(0.12f, 0.03f, 0.04f), matBarandilla);
            }

            // Sentido de apertura: hacia el lado indicado en los datos (hacia dentro del ambiente).
            Vector3 hojaAbierta = Quaternion.Euler(0f, giroBase + 90f, 0f) * Vector3.right;
            float angulo = Vector3.Dot(hojaAbierta, normal * p.abreHacia) > 0f ? 90f : -90f;

            if (p.estiloAula) DetallesPuertaAula(grupo, pivote.transform, p, centro, anchoHoja, ancho);

            PuertaInteractiva pi = pivote.AddComponent<PuertaInteractiva>();
            pi.Configurar(angulo, new Vector3(HOLGURA + anchoHoja / 2f, 1f, 0f));
        }
    }

    // Escalera en U de planta baja:
    // el tramo 1 arranca al ras del piso desde la entrada y sube hasta el descanso (a media altura, al fondo);
    // ahí gira y el tramo 2 regresa por el otro carril hasta ALTURA_PISO (donde empieza el piso 1).
    // Ejes locales: la entrada está en -Z y el descanso en +Z.
    void ConstruirEscaleraPB()
    {
        ConstruirEscalera(transform, NOMBRE_ESCALERA, 0f, true, true);
    }

    // maciza = escalones y descanso apoyados en el piso (planta baja).
    // En los pisos de arriba los tramos y el descanso son losas delgadas, para dejar altura libre al tramo de abajo.
    void ConstruirEscalera(Transform padre, string nombre, float baseY, bool maciza, bool conParedes)
    {
        if (matBarandilla == null) CrearMateriales();

        GameObject grupo = new GameObject(nombre);
        grupo.transform.SetParent(padre, false);
        grupo.transform.localPosition = posicionEscalera + Vector3.up * baseY;
        grupo.transform.localRotation = Quaternion.Euler(0f, giroEscalera, 0f);
#if UNITY_EDITOR
        if (!Application.isPlaying) Undo.RegisterCreatedObjectUndo(grupo, "Generar solo escalera");
#endif
        Transform g = grupo.transform;

        float W = medidasEscalera.x, L = medidasEscalera.y;
        float mitad = ALTURA_PISO / 2f;
        int n = Mathf.Max(4, Mathf.RoundToInt(mitad / CONTRAHUELLA));
        float contra = mitad / n;
        const float SEPARACION = 0.1f;
        float a1 = anchoPrimerTramo > 0.3f ? Mathf.Min(anchoPrimerTramo, W - SEPARACION - 0.3f) : (W - SEPARACION) / 2f;
        float a2 = W - SEPARACION - a1;
        float margen = Mathf.Max(0f, margenEntrada);
        float paso = Mathf.Min(PASO, (L - margen - DESCANSO) / n);
        float tramo = n * paso;
        float desc = L - margen - tramo;  // el resto del largo es descanso, sin dejar huecos
        float zFin = L / 2f - desc;       // fin del tramo 1 / borde del descanso
        float zIni = zFin - tramo;        // primer escalón, del lado de la entrada

        // s = lado del primer tramo. Cada tramo va pegado a su pared; entre ambos queda SEPARACION.
        float s = subirPorLaDerecha ? 1f : -1f;
        float x1 = s * (W / 2f - a1 / 2f);   // carril del tramo 1
        float x2 = -s * (W / 2f - a2 / 2f);  // carril del tramo 2

        // Tramo 1: en planta baja, escalones macizos que nacen en el piso; arriba, peldaños delgados.
        float grueso = contra + 0.15f;
        for (int i = 0; i < n; i++)
        {
            float alto = (i + 1) * contra;
            float z = zIni + (i + 0.5f) * paso;
            if (maciza) Pieza(g, "Escalon T1", new Vector3(x1, alto / 2f, z), new Vector3(a1, alto, paso), materialPiso);
            else Pieza(g, "Escalon T1", new Vector3(x1, alto - grueso / 2f, z), new Vector3(a1, grueso, paso), materialPiso);
        }
        // Piso libre antes del primer escalón (si hay margen).
        if (margen > 0.01f)
        {
            Pieza(g, "Piso entrada escalera", new Vector3(x1, -LOSA / 2f, -L / 2f + margen / 2f), new Vector3(a1, LOSA, margen), materialPiso);
        }

        // Descanso a media altura, en todo el ancho, al fondo (macizo en planta baja, losa arriba).
        if (maciza) Pieza(g, "Descanso", new Vector3(0f, mitad / 2f, L / 2f - desc / 2f), new Vector3(W, mitad, desc), materialPiso);
        else Pieza(g, "Descanso", new Vector3(0f, mitad - 0.125f, L / 2f - desc / 2f), new Vector3(W, 0.25f, desc), materialPiso);

        // Tramo 2: regresa hacia la entrada hasta ALTURA_PISO. Peldaños delgados: debajo queda libre.
        for (int j = 0; j < n; j++)
        {
            float alto = mitad + (j + 1) * contra;
            float z = zFin - (j + 0.5f) * paso;
            Pieza(g, "Escalon T2", new Vector3(x2, alto - grueso / 2f, z), new Vector3(a2, grueso, paso), materialPiso);
        }

        // Barandillas en el lado interior de cada tramo, con un poste en cada extremo.
        float ang = Mathf.Atan2(mitad, tramo) * Mathf.Rad2Deg;
        float largoBar = Mathf.Sqrt(tramo * tramo + mitad * mitad);
        float zMedio = zIni + tramo / 2f;
        float xi1 = s * (W / 2f - a1 + 0.05f);
        float xi2 = s * (W / 2f - a1 - SEPARACION - 0.05f);
        Pieza(g, "Barandilla T1", new Vector3(xi1, mitad / 2f + 0.9f, zMedio), new Vector3(0.05f, 0.05f, largoBar), matBarandilla, Quaternion.Euler(-ang, 0f, 0f));
        Pieza(g, "Barandilla T2", new Vector3(xi2, mitad + mitad / 2f + 0.9f, zMedio), new Vector3(0.05f, 0.05f, largoBar), matBarandilla, Quaternion.Euler(ang, 0f, 0f));
        Poste(g, xi1, zIni + paso / 2f, contra);
        Poste(g, xi1, zFin - paso / 2f, mitad);
        Poste(g, xi2, zFin - paso / 2f, mitad + contra);
        Poste(g, xi2, zIni + paso / 2f, ALTURA_PISO);

        // Paredes hasta la altura de los muros. La entrada (-Z) queda abierta.
        if (!conParedes) return;
        float yP = ALTURA_PARED / 2f;
        if (paredLadoTramo1)
            Pieza(g, "Pared escalera T1", new Vector3(s * (W / 2f + GROSOR / 2f), yP, 0f), new Vector3(GROSOR, ALTURA_PARED, L), materialPared);
        if (paredLadoTramo2)
            Pieza(g, "Pared escalera T2", new Vector3(-s * (W / 2f + GROSOR / 2f), yP, 0f), new Vector3(GROSOR, ALTURA_PARED, L), materialPared);
        if (paredFondo)
            Pieza(g, "Pared escalera fondo", new Vector3(0f, yP, L / 2f + GROSOR / 2f), new Vector3(W + 2f * GROSOR, ALTURA_PARED, GROSOR), materialPared);
    }

    void Poste(Transform g, float x, float z, float yBase)
    {
        Pieza(g, "Poste barandilla", new Vector3(x, yBase + 0.45f, z), new Vector3(0.05f, 0.9f, 0.05f), matBarandilla);
    }

    GameObject Pieza(Transform padre, string nombre, Vector3 centro, Vector3 tamanio, Material material)
    {
        return Pieza(padre, nombre, centro, tamanio, material, Quaternion.identity);
    }

    GameObject Pieza(Transform padre, string nombre, Vector3 centro, Vector3 tamanio, Material material, Quaternion rot)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = nombre;
        go.transform.SetParent(padre, false);
        go.transform.localPosition = centro;
        go.transform.localRotation = rot;
        go.transform.localScale = tamanio;
        if (material != null) go.GetComponent<Renderer>().sharedMaterial = material;
        return go;
    }

    void CrearMateriales()
    {
        matOscuro = CrearMaterial(new Color(0.22f, 0.24f, 0.27f));
        matPuerta = CrearMaterial(new Color(0.86f, 0.86f, 0.84f));
        matMueble = CrearMaterial(new Color(0.92f, 0.92f, 0.90f));
        matSilla = CrearMaterial(new Color(0.12f, 0.35f, 0.75f));
        matBarandilla = CrearMaterial(new Color(0.55f, 0.55f, 0.58f));
        matPantalla = CrearMaterial(new Color(0.05f, 0.05f, 0.07f));
        matVentana = CrearMaterial(new Color(0.55f, 0.72f, 0.82f));
        matNaranja = CrearMaterial(new Color(0.93f, 0.42f, 0.18f));
    }

    static Material CrearMaterial(Color color)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        Material m = new Material(shader);
        m.color = color;
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
        return m;
    }

    void GenerarPiso(int piso)
    {
        float y = piso * ALTURA_PISO;

        List<Rect> huecos = new List<Rect>();
        foreach (DatosFICCT.Hueco h in DatosFICCT.Huecos)
        {
            if (h.piso == piso) huecos.Add(ARect(h.x, h.y, h.w, h.h));
        }
        // En la planta baja la losa sigue completa: la escalera se apoya sobre el piso y deja libre el cuarto del guardia.
        GenerarLosa(y, piso == 0 ? new List<Rect>() : huecos);
        // Borde de losa alrededor del edificio: el piso de la planta baja es un poco mas grande.
        if (piso == 0)
        {
            Caja("Losa ampliada", new Vector3(26.125f, y - LOSA / 2f - 0.01f, 16.75f),
                 new Vector3(72.25f, LOSA, 33.5f), materialPiso);
        }

        // Cada hueco de un piso lleva una escalera en U que sube desde ese piso (tambien en la planta baja).
        {
            // La planta baja usa ConstruirEscaleraPB (configurable desde el Inspector).
            if (piso > 0)
            {
                foreach (Rect hueco in huecos)
                {
                    GenerarEscalera(hueco, y, false);
                }
            }
        }

        lineasV.Clear();
        lineasH.Clear();

        GenerarFachada(piso, y);
        if (piso > 0) DecorarFachada(y);

        foreach (DatosFICCT.Sala s in DatosFICCT.Salas)
        {
            if (s.piso == piso) GenerarSala(s, y);
        }

        VolcarParedes(y);
    }

    // Losa del piso: se parte en celdas para dejar libres los huecos de las escaleras.
    void GenerarLosa(float y, List<Rect> huecos)
    {
        SortedSet<float> xs = new SortedSet<float> { huella.xMin, huella.xMax };
        SortedSet<float> zs = new SortedSet<float> { huella.yMin, huella.yMax };
        foreach (Rect h in huecos)
        {
            xs.Add(h.xMin); xs.Add(h.xMax);
            zs.Add(h.yMin); zs.Add(h.yMax);
        }

        List<float> listaX = new List<float>(xs);
        List<float> listaZ = new List<float>(zs);

        for (int i = 0; i < listaX.Count - 1; i++)
        {
            for (int j = 0; j < listaZ.Count - 1; j++)
            {
                Rect celda = Rect.MinMaxRect(listaX[i], listaZ[j], listaX[i + 1], listaZ[j + 1]);
                if (EnAlgunHueco(celda.center, huecos)) continue;

                Caja("Losa",
                     new Vector3(celda.center.x, y - LOSA / 2f, celda.center.y),
                     new Vector3(celda.width, LOSA, celda.height),
                     materialPiso);
            }
        }
    }

    // Escalera en U con descanso a media altura (como en el edificio real):
    // el primer tramo sube hasta el descanso, el descanso ocupa el extremo del hueco
    // y el segundo tramo regresa por el otro carril hasta el piso de arriba.
    void GenerarEscalera(Rect hueco, float baseY, bool invertir = false)
    {
        bool ejeX = false; // la escalera siempre sube en sentido norte-sur
        float largo = ejeX ? hueco.width : hueco.height;
        float ancho = ejeX ? hueco.height : hueco.width;
        float inicio = ejeX ? hueco.xMin : hueco.yMin;
        // Si se invierte, la escalera arranca desde el extremo opuesto del hueco.
        float M(float u) => invertir ? inicio + largo - (u - inicio) : u;
        float sgn = invertir ? -1f : 1f;
        float centroCruce = (ejeX ? hueco.yMin : hueco.xMin) + ancho / 2f;

        float mitad = ALTURA_PISO / 2f;
        int n = Mathf.Max(4, Mathf.RoundToInt(mitad / CONTRAHUELLA));
        float contra = mitad / n;
        float tramo = n * PASO;
        float total = tramo + DESCANSO;
        float u0 = inicio + Mathf.Max(0f, (largo - total) / 2f);

        float carrilAncho = (ancho - 0.1f) / 2f;
        float carrilA = centroCruce - (carrilAncho / 2f + 0.05f);
        float carrilB = centroCruce + (carrilAncho / 2f + 0.05f);

        // Tramo 1: sube de baseY a la altura del descanso.
        for (int i = 0; i < n; i++)
        {
            float alto = (i + 1) * contra;
            float u = u0 + (i + 0.5f) * PASO;
            EscalonEscalera(ejeX, M(u), carrilA, carrilAncho, baseY, alto);
        }

        // Descanso a media altura.
        float uDesc = u0 + tramo + DESCANSO / 2f;
        Vector3 centroDesc = ejeX
            ? new Vector3(M(uDesc), baseY + mitad / 2f, centroCruce)
            : new Vector3(centroCruce, baseY + mitad / 2f, M(uDesc));
        Vector3 tamDesc = ejeX
            ? new Vector3(DESCANSO, mitad, ancho)
            : new Vector3(ancho, mitad, DESCANSO);
        Caja("Descanso escalera", centroDesc, tamDesc, materialPiso);

        // Tramo 2: regresa por el otro carril, subiendo de la mitad al piso de arriba.
        for (int j = 0; j < n; j++)
        {
            float alto = mitad + (j + 1) * contra;
            float u = u0 + tramo - (j + 0.5f) * PASO;
            EscalonEscalera(ejeX, M(u), carrilB, carrilAncho, baseY, alto);
        }

        // Barandillas inclinadas en los bordes de cada tramo.
        float angulo = Mathf.Atan2(mitad, tramo) * Mathf.Rad2Deg;
        float largoBarandilla = Mathf.Sqrt(tramo * tramo + mitad * mitad);
        float uMedio = u0 + tramo / 2f;
        for (int tr = 0; tr < 2; tr++)
        {
            float carril = tr == 0 ? carrilA : carrilB;
            float yBase = tr == 0 ? baseY : baseY + mitad;
            float ang = tr == 0 ? angulo : -angulo;
            Quaternion rot;
            if (ejeX) rot = Quaternion.Euler(0f, 0f, sgn * (tr == 0 ? ang : -ang));
            else rot = Quaternion.Euler(sgn * (tr == 0 ? -angulo : angulo), 0f, 0f);

            foreach (int lado in new[] { -1, 1 })
            {
                float across = carril + lado * (carrilAncho / 2f - 0.03f);
                float y = yBase + mitad / 2f + 0.9f;
                Vector3 medio = ejeX
                    ? new Vector3(M(uMedio), y, across)
                    : new Vector3(across, y, M(uMedio));
                Vector3 tam = ejeX
                    ? new Vector3(largoBarandilla, 0.05f, 0.05f)
                    : new Vector3(0.05f, 0.05f, largoBarandilla);
                CajaRot("Barandilla", medio, tam, rot, matBarandilla);
            }
        }
        // Plataformas a nivel de piso al inicio de la escalera (abajo y arriba),
        // para poder pisar al entrar y al llegar al piso de arriba.
        float largoPlat = u0 - inicio;
        if (largoPlat > 0.01f)
        {
            float uc = inicio + largoPlat / 2f;
            foreach (float yPiso in new[] { baseY, baseY + ALTURA_PISO })
            {
                Vector3 c = ejeX
                    ? new Vector3(M(uc), yPiso - LOSA / 2f, centroCruce)
                    : new Vector3(centroCruce, yPiso - LOSA / 2f, M(uc));
                Vector3 t = ejeX
                    ? new Vector3(largoPlat, LOSA, ancho)
                    : new Vector3(ancho, LOSA, largoPlat);
                Caja("Plataforma escalera", c, t, materialPiso);
            }
        }
    }

    // Un escalón sólido: ocupa desde baseY hasta baseY + alto, en la posición u del tramo.
    void EscalonEscalera(bool ejeX, float u, float carril, float anchoCarril, float baseY, float alto)
    {
        // Peldaños delgados: el espacio debajo queda libre.
        float grueso = alto; // escalones macizos, como en la foto
        Vector3 centro = ejeX
            ? new Vector3(u, baseY + alto - grueso / 2f, carril)
            : new Vector3(carril, baseY + alto - grueso / 2f, u);
        Vector3 tam = ejeX
            ? new Vector3(PASO, grueso, anchoCarril)
            : new Vector3(anchoCarril, grueso, PASO);
        Caja("Escalon", centro, tam, materialPiso);
    }

    // Según el tipo de sala: paredes, ascensor, mobiliario de aula o de auditorio.
    void GenerarSala(DatosFICCT.Sala s, float y)
    {
        Rect r = ARect(s.x, s.y, s.w, s.h);

        // Escaleras y terraza son áreas abiertas, sin paredes.
        if (s.nombre.StartsWith("Escalera") || s.nombre == "Terraza") return;

        if (s.nombre == "Ascensores")
        {
            GenerarAscensor(r, y);
            return;
        }

        Material mat = s.nombre == "Oficina del guardia" && materialMadera != null ? materialMadera : materialPared;
        AgregarParedSala(r.xMin, r.yMin, r.xMax, r.yMin, mat, s.puerta == Lado.Norte);
        AgregarParedSala(r.xMin, r.yMax, r.xMax, r.yMax, mat, s.puerta == Lado.Sur);
        bool vidrio = s.nombre == "Kiosco" || s.nombre == "Sala de descanso info";
        AgregarParedSala(r.xMin, r.yMin, r.xMin, r.yMax, vidrio ? matVentana : mat, s.puerta == Lado.Oeste);
        AgregarParedSala(r.xMax, r.yMin, r.xMax, r.yMax, mat, s.puerta == Lado.Este);

        if (s.nombre.StartsWith("Aula") || s.nombre.StartsWith("Lab "))
        {
            GenerarMobiliario(r, y);
        }
        else if (s.nombre == "Auditorio")
        {
            GenerarAuditorio(r, y);
        }
    }

    // Caja del ascensor: paredes oscuras sin hueco y dos puertas claras en la entrada (lado sur).
    void GenerarAscensor(Rect r, float y)
    {
        AgregarPared(r.xMin, r.yMin, r.xMax, r.yMin, matOscuro);
        AgregarPared(r.xMin, r.yMax, r.xMax, r.yMax, matOscuro);
        AgregarPared(r.xMin, r.yMin, r.xMin, r.yMax, matOscuro);
        AgregarPared(r.xMax, r.yMin, r.xMax, r.yMax, matOscuro);

        // Las puertas miran a las escaleras (lado de menor Z).
        float zPuerta = r.yMin - GROSOR / 2f - 0.03f;
        foreach (float dx in new[] { -0.6f, 0.6f })
        {
            Caja("Puerta ascensor",
                 new Vector3(r.center.x + dx, y + 1.1f, zPuerta),
                 new Vector3(1.0f, 2.2f, 0.06f),
                 matPuerta);
        }
    }

    // Mesas, sillas y computadoras: 2 columnas por 3 filas.
    void GenerarMobiliario(Rect r, float y)
    {
        for (int fila = 0; fila < 3; fila++)
        {
            for (int col = 0; col < 2; col++)
            {
                float cx = r.center.x + (col == 0 ? -1f : 1f);
                float cz = r.yMin + 1.5f + fila * 1.5f;

                Caja("Mesa", new Vector3(cx, y + 0.75f, cz), new Vector3(1.1f, 0.04f, 0.55f), matMueble);
                Caja("Mesa base", new Vector3(cx, y + 0.36f, cz), new Vector3(0.08f, 0.72f, 0.5f), matOscuro);

                Caja("PC pantalla", new Vector3(cx, y + 1.15f, cz - 0.12f), new Vector3(0.5f, 0.32f, 0.03f), matPantalla);
                Caja("PC soporte", new Vector3(cx, y + 0.9f, cz - 0.12f), new Vector3(0.05f, 0.26f, 0.05f), matOscuro);
                Caja("PC CPU", new Vector3(cx + 0.42f, y + 0.95f, cz), new Vector3(0.18f, 0.36f, 0.36f), matOscuro);

                Caja("Silla asiento", new Vector3(cx, y + 0.45f, cz + 0.6f), new Vector3(0.42f, 0.06f, 0.42f), matSilla);
                Caja("Silla respaldo", new Vector3(cx, y + 0.75f, cz + 0.79f), new Vector3(0.42f, 0.45f, 0.05f), matSilla);
            }
        }
    }

    // Auditorio: pizarra en el muro norte, atril al frente y 10 filas de 10 sillas.
    void GenerarAuditorio(Rect r, float y)
    {
        Caja("Pizarra", new Vector3(r.center.x, y + 1.6f, r.yMin + 0.12f), new Vector3(2.5f, 1.2f, 0.05f), matPuerta);
        Caja("Atril", new Vector3(r.center.x + 1.5f, y + 0.55f, r.yMin + 1.2f), new Vector3(0.5f, 1.1f, 0.4f), matOscuro);

        for (int fila = 0; fila < 10; fila++)
        {
            for (int col = 0; col < 10; col++)
            {
                float x = r.xMin + 0.9f + col * 0.75f;
                float z = r.yMin + 3.0f + fila * 0.95f;

                Caja("Silla auditorio asiento", new Vector3(x, y + 0.45f, z), new Vector3(0.45f, 0.06f, 0.45f), matSilla);
                Caja("Silla auditorio respaldo", new Vector3(x, y + 0.75f, z + 0.23f), new Vector3(0.45f, 0.45f, 0.05f), matSilla);
            }
        }
    }

    // Planta baja abierta: columnas a lo largo de las fachadas norte y sur.
    void GenerarColumnasPB(float y)
    {
        Rect h = huella;
        for (float x = h.xMin + 0.5f; x <= h.xMax - 0.5f; x += 6f)
        {
            Caja("Columna PB", new Vector3(x, y + ALTURA_PISO / 2f - LOSA / 2f, h.yMin + 0.3f), new Vector3(0.4f, ALTURA_PISO - LOSA, 0.4f), matPantalla);
            Caja("Columna PB", new Vector3(x, y + ALTURA_PISO / 2f - LOSA / 2f, h.yMax - 0.3f), new Vector3(0.4f, ALTURA_PISO - LOSA, 0.4f), matPantalla);
        }
    }

    // Fachada tipo 236: bandas de ventanas en cada piso y marcos naranjas en las esquinas.
    void DecorarFachada(float y)
    {
        Rect h = huella;
        float cx = (h.xMin + h.xMax) / 2f, cz = (h.yMin + h.yMax) / 2f;
        float ancho = h.width, largo = h.height;
        float yv = y + 1.0f, alt = 1.4f;

        Caja("Ventanas N", new Vector3(cx, yv + alt / 2f, h.yMax + 0.13f), new Vector3(ancho * 0.9f, alt, 0.05f), matVentana);
        Caja("Ventanas S", new Vector3(cx, yv + alt / 2f, h.yMin - 0.13f), new Vector3(ancho * 0.9f, alt, 0.05f), matVentana);
        Caja("Ventanas E", new Vector3(h.xMax + 0.13f, yv + alt / 2f, cz), new Vector3(0.05f, alt, largo * 0.9f), matVentana);
        Caja("Ventanas O", new Vector3(h.xMin - 0.13f, yv + alt / 2f, cz), new Vector3(0.05f, alt, largo * 0.9f), matVentana);

        foreach (float x in new[] { h.xMin, h.xMax })
        {
            foreach (float z in new[] { h.yMin, h.yMax })
            {
                Caja("Marco naranja", new Vector3(x, y + ALTURA_PISO / 2f, z), new Vector3(0.5f, ALTURA_PISO - LOSA, 0.5f), matNaranja);
            }
        }
    }

    // Muros exteriores. En la planta baja hay salida de emergencia (oeste) y entrada principal (este).
    void GenerarFachada(int piso, float y)
    {
        Rect h = huella;

        if (piso == 0)
        {
            // Salida de emergencia: 2 m en el muro oeste, a la altura del pasillo lateral.
            AgregarPared(h.xMin, h.yMin, h.xMin, h.yMax, materialPared, true, WZ(220), WZ(220) + 2f);

            // Entrada principal: el muro este se abre en el frente de la entrada y queda con 4 columnas.
            float centro = WZ(272);
            AgregarPared(h.xMax, h.yMin, h.xMax, h.yMax, materialPared, true, centro - 1f, centro + 1f);
            Material matCol = materialColumna != null ? materialColumna : matPantalla;
            foreach (float zc in new[] { WZ(200), WZ(248), WZ(288), WZ(336) })
            {
                Caja("Columna entrada", new Vector3(h.xMax - 0.5f, y + ALTURA_PISO / 2f - LOSA / 2f, zc),
                     new Vector3(0.4f, ALTURA_PISO - LOSA, 0.4f), matCol);
            }
        }
        else
        {
            AgregarPared(h.xMin, h.yMin, h.xMin, h.yMax, materialPared);
            AgregarPared(h.xMax, h.yMin, h.xMax, h.yMax, materialPared);
        }

        AgregarPared(h.xMin, h.yMin, h.xMax, h.yMin, materialPared);
        // En la planta baja, el muro del frente se cambia por columnas con espacio entre ellas.
        if (piso == 0) GenerarColumnasFrente(h, y);
        else AgregarPared(h.xMin, h.yMax, h.xMax, h.yMax, materialPared);
    }

    void GenerarColumnasFrente(Rect h, float y)
    {
        Material mat = materialColumna != null ? materialColumna : matPantalla;
        for (float x = h.xMin + 2f; x < h.xMax - 1f; x += 4f)
        {
            Caja("Columna frente", new Vector3(x, y + ALTURA_PISO / 2f - LOSA / 2f, h.yMax - 0.3f),
                 new Vector3(0.4f, ALTURA_PISO - LOSA, 0.4f), mat);
        }
    }

    // Terreno, patio de encuentro y el punto al que se dirigen las personas al sonar la alarma.
    void GenerarExterior()
    {
        Caja("Terreno", new Vector3(27f, -0.6f, 5f), new Vector3(100f, 1f, 60f), materialPiso);
        Caja("Patio", new Vector3(26.75f, -0.09f, -4f), new Vector3(69.5f, 0.02f, 8f), materialPiso);

        GameObject punto = new GameObject("PuntoEncuentro");
        punto.transform.SetParent(contenedor, false);
        punto.transform.localPosition = new Vector3(26.75f, 0f, -4f);
    }

    // Registra una pared. Si otra sala ya la registró, se usa una sola vez (sin doble grosor).
    void AgregarPared(float xa, float za, float xb, float zb, Material mat, bool conHueco = false, float ha = 0f, float hb = 0f)
    {
        bool vertical = Mathf.Approximately(xa, xb);
        float linea = AjustarLinea(vertical, vertical ? xa : za);
        float a = vertical ? Mathf.Min(za, zb) : Mathf.Min(xa, xb);
        float b = vertical ? Mathf.Max(za, zb) : Mathf.Max(xa, xb);

        if (b - a < 0.01f) return;

        string clave = (vertical ? "V" : "H") + Mathf.Round(linea * 100f) + "|" + Mathf.Round(a * 100f) + "|" + Mathf.Round(b * 100f);
        Seg nuevo = new Seg { vertical = vertical, linea = linea, a = a, b = b, mat = mat, hueco = conHueco, ha = ha, hb = hb };

        if (segmentos.TryGetValue(clave, out Seg previo))
        {
            // Si alguna sala necesita la puerta en esa pared, se conserva el hueco.
            if (!previo.hueco && conHueco) segmentos[clave] = nuevo;
            return;
        }
        segmentos[clave] = nuevo;
    }

    // Devuelve la línea ya usada si hay una a menos de TOLERANCIA; si no, registra la nueva.
    float AjustarLinea(bool vertical, float linea)
    {
        List<float> lista = vertical ? lineasV : lineasH;
        foreach (float l in lista)
        {
            if (Mathf.Abs(l - linea) <= TOLERANCIA) return l;
        }
        lista.Add(linea);
        return linea;
    }

    // Pared de una sala: si tiene puerta, se deja un hueco centrado de PUERTA metros.
    void AgregarParedSala(float xa, float za, float xb, float zb, Material mat, bool conPuerta)
    {
        if (!conPuerta)
        {
            AgregarPared(xa, za, xb, zb, mat);
            return;
        }

        bool vertical = Mathf.Approximately(xa, xb);
        float a = vertical ? Mathf.Min(za, zb) : Mathf.Min(xa, xb);
        float b = vertical ? Mathf.Max(za, zb) : Mathf.Max(xa, xb);
        float centro = (a + b) / 2f;

        AgregarPared(xa, za, xb, zb, mat, true, centro - PUERTA / 2f, centro + PUERTA / 2f);
    }

    // Construye las paredes registradas del piso, con sus huecos de puerta.
    void VolcarParedes(float y)
    {
        foreach (Seg s in segmentos.Values)
        {
            bool conHueco = s.hueco && s.ha > s.a && s.hb < s.b && s.hb > s.ha;
            if (!conHueco)
            {
                MuroLinea(s.vertical, s.linea, s.a, s.b, y, s.mat);
                continue;
            }
            MuroLinea(s.vertical, s.linea, s.a, s.ha, y, s.mat);
            MuroLinea(s.vertical, s.linea, s.hb, s.b, y, s.mat);
        }
        segmentos.Clear();
    }

    void MuroLinea(bool vertical, float linea, float a, float b, float y, Material mat)
    {
        if (vertical) Muro(linea, a, linea, b, y, mat);
        else Muro(a, linea, b, linea, y, mat);
    }

    // Muro entre dos puntos (horizontal o vertical en el plano XZ).
    void Muro(float xa, float za, float xb, float zb, float y, Material material)
    {
        bool vertical = Mathf.Approximately(xa, xb);
        float largo = vertical ? Mathf.Abs(zb - za) : Mathf.Abs(xb - xa);
        if (largo < 0.01f) return;

        Vector3 centro = new Vector3((xa + xb) / 2f, y + ALTURA_PARED / 2f, (za + zb) / 2f);
        Vector3 tamanio = vertical
            ? new Vector3(GROSOR, ALTURA_PARED, largo)
            : new Vector3(largo, ALTURA_PARED, GROSOR);

        Caja("Pared", centro, tamanio, material);
    }

    // Crea un cubo con collider, que sirve para muros, escalones, mesas, sillas y terreno.
    GameObject Caja(string nombre, Vector3 centro, Vector3 tamanio, Material material)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = nombre;
        go.transform.SetParent(contenedor, false);
        go.transform.localPosition = centro;
        go.transform.localScale = tamanio;
        if (material != null) go.GetComponent<Renderer>().sharedMaterial = material;
        return go;
    }

    GameObject CajaRot(string nombre, Vector3 centro, Vector3 tamanio, Quaternion rotacion, Material material)
    {
        GameObject go = Caja(nombre, centro, tamanio, material);
        go.transform.localRotation = rotacion;
        return go;
    }

    static bool EnAlgunHueco(Vector2 punto, List<Rect> huecos)
    {
        foreach (Rect h in huecos)
        {
            if (h.Contains(punto)) return true;
        }
        return false;
    }

    // Pasa coordenadas del boceto (x, y) a metros en Unity (x, z).
    static float WX(float x) => (x - 25f) * E;
    static float WZ(float y) => (y - 25f) * E;
    static Rect ARect(float x, float y, float w, float h) =>
        Rect.MinMaxRect(WX(x), WZ(y), WX(x + w), WZ(y + h));
}
