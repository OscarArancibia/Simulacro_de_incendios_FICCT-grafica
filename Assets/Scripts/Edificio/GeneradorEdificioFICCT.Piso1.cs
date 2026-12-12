using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

// Pisos 1 a 4 del Módulo 236 (planta baja + 4 pisos = 5 niveles).
// Menú del componente > "Generar pisos 1 a 4" (también lo hace "Generar edificio").
// Cada piso queda en Pisos/Piso N, colocado a la altura N * ALTURA_PISO: dentro del piso todo se arma con y = 0.
//
// Coordenadas en metros, relativas a "Edificio FICCT":
//   x 0 (muro gris del "236") -> 44.85 (fin del bloque largo) -> 62.4 (frente del bloque de ingreso)
//   z 0 (fachada del fondo) -> 25.4 (fachada del frente)
//   Fila sur z 0..8.2 | pasillo z 8.2..15.5 | fila norte z 15.5..25.4
// Al subir la escalera, a la izquierda queda el pasillo largo con todas las aulas; a la derecha (ascensores y
// bloque de ingreso) solo hay oficinas.
// Fila norte (derecha del pasillo mirando al fondo): baño de mujeres + 4 aulas (la del fondo, más chica)
//   + pasillo corto con la oficina de puerta de vidrio detrás del ascensor + 2 ambientes.
// Fila sur (izquierda): baño de hombres + zona de descanso (pisos 1 y 2) o un aula más (pisos 3 y 4) + 3 aulas
//   + escalera + 1 ambiente.  Pisos 1 y 2: 7 aulas; pisos 3 y 4: 8.
// Piso 1: el bloque de ingreso es el balcón techado. Pisos 2 a 4: ambientes a cada lado del pasillo.
public partial class GeneradorEdificioFICCT
{
    const string NOMBRE_PISOS = "Pisos";
    const int PISOS_ARRIBA = 4;
    const float LARGO = 62.4f;          // largo real del módulo (medido en el satélite)
    const float X_BLOQUE = 44.85f;      // inicio del bloque de ingreso

    const float P1_ZS = 8.2f;           // pared de la fila sur al pasillo
    const float P1_ZN = 15.5f;          // pared de la fila norte al pasillo
    // Pasillo de las aulas (más angosto que el hall de la escalera y del bloque de ingreso): 3.2 m.
    const float AULA_ZS = 10.25f;       // frente de baño de hombres, zona de descanso y aulas del fondo
    const float AULA_ZN = 13.45f;       // frente de baño de mujeres y aulas del frente
    const float P1_ZA = 16.9f;          // frente del aula chica y del ambiente que envuelven el ascensor
    const float P1_ZF = 25.4f;          // fachada del frente
    const float P1_LOSA_Z = 25.5f;

    // Hueco de la escalera en cada losa (entre las paredes de la escalera, hasta donde llega el segundo tramo).
    static readonly Rect HuecoEscaleraP1 = Rect.MinMaxRect(25.5f, 0f, 35.4f, 5.42f);

    const float ASC_X0 = 30.35f, ASC_X1 = 34.87f, ASC_Z0 = 15.5f, ASC_Z1 = 17.5f;
    const float X_DIV = 32.61f;         // divisoria detrás del ascensor
    const float Z_OFICINA = 18.4f;      // frente de vidrio de la oficina detrás del pasillo corto junto al ascensor
    const float PUERTA_AULA = 1.6f;     // puerta doble de las aulas
    const float X_MEDIO_BLOQUE = 53.6f; // divisoria de las oficinas del bloque de ingreso

    // Pared de vidrio con puerta doble entre el pasillo y el balcón (piso 1).
    const float VZ0 = 10.85f, VZ1 = 12.85f;

    enum TipoSala { Bano, Aula, Laboratorio, EspacioComun, DescansoRedes, Robotica, Oficina, Reuniones, Auditorio }

    // Tipos de paño de fachada.
    const int FACH_VENTANAS = 0, FACH_VENTANAS_ALTAS = 1, FACH_CIEGO = 2, FACH_LAMAS = 3;

    struct SalaPiso
    {
        public string nombre;
        public TipoSala tipo;
        public float x0, x1, z0, z1;     // rectángulo de la sala
        public bool norte;               // fila norte (pasillo en z0) o sur (pasillo en z1)
        public float zPasillo;           // línea de la pared hacia el pasillo
        public float[] puertas;          // centros de las puertas sobre zPasillo; vacío = abierta al pasillo
        public float fx0, fx1;           // tramo de fachada (puede ser más largo que la sala si va en L)
        public bool sinOeste, sinEste;   // sin pared a ese lado (sala en L detrás del ascensor)
        public bool frenteVidrio;        // frente al pasillo de vidrio, con puerta de vidrio (oficinas)
        public string numero;            // número de la placa de la puerta ("236-31"); vacío = sin placa
        public string letrero;           // letrero azul sobre la puerta (direcciones, decanato); vacío = sin letrero
    }

    SalaPiso Sala(string nombre, TipoSala tipo, float x0, float x1, bool norte, float zPasillo, params float[] puertas)
    {
        return new SalaPiso
        {
            nombre = nombre, tipo = tipo, x0 = x0, x1 = x1, norte = norte, zPasillo = zPasillo,
            z0 = norte ? zPasillo : 0f, z1 = norte ? P1_ZF : zPasillo, puertas = puertas, fx0 = x0, fx1 = x1,
        };
    }

    SalaPiso Oficina(string nombre, float x0, float x1, bool norte, float puerta)
    {
        SalaPiso s = Sala(nombre, TipoSala.Oficina, x0, x1, norte, norte ? P1_ZN : P1_ZS, puerta);
        s.letrero = nombre;
        return s;
    }

    // Aula con una sola puerta doble, cerca de la punta que da hacia la escalera, y su placa "236-N#".
    SalaPiso SalaAula(string pre, int n, int k, TipoSala tipo, float x0, float x1, bool norte, float zPasillo)
    {
        SalaPiso s = Sala(pre + (n * 10 + k), tipo, x0, x1, norte, zPasillo, x1 - 1.25f);
        s.numero = "236-" + n + k;
        return s;
    }

    // Distribución de cada piso. Numeración: piso N -> aulas N7, N5, N3, N1 (frente) y N6, N4, N2 (fondo).
    List<SalaPiso> SalasDelPiso(int n)
    {
        bool labs = n == 4;
        TipoSala tAula = labs ? TipoSala.Laboratorio : TipoSala.Aula;
        string pre = labs ? "Laboratorio " : "Aula ";
        List<SalaPiso> l = new List<SalaPiso>();

        // Fila norte (frente). Cuatro aulas de 5.5 m (la del fondo, junto al baño, más chica), una puerta doble cada una.
        l.Add(Sala("Baño mujeres", TipoSala.Bano, 0f, 3.4f, true, AULA_ZN, 1.7f));
        l.Add(SalaAula(pre, n, 7, tAula, 3.4f, 7.9f, true, AULA_ZN));
        l.Add(SalaAula(pre, n, 5, tAula, 7.9f, 13.4f, true, AULA_ZN));
        l.Add(SalaAula(pre, n, 3, tAula, 13.4f, 18.9f, true, AULA_ZN));
        l.Add(SalaAula(pre, n, 1, tAula, 18.9f, 24.4f, true, AULA_ZN));
        // Junto al ascensor: pasillo corto que termina en la oficina de puerta de vidrio (sigue detrás del ascensor).
        SalaPiso ofi = Sala("Oficina " + n + "0", TipoSala.Oficina, 24.4f, ASC_X0, true, Z_OFICINA, 29.5f);
        ofi.fx1 = X_DIV; ofi.sinEste = true; ofi.frenteVidrio = true;
        l.Add(ofi);
        // Al otro lado del ascensor, igual: pasillo corto y oficina con puerta de vidrio.
        SalaPiso ambA = Sala("Ambiente " + n + "A", TipoSala.Oficina, ASC_X1, 39.82f, true, Z_OFICINA, 35.7f);
        ambA.fx0 = X_DIV; ambA.sinOeste = true; ambA.frenteVidrio = true;
        l.Add(ambA);
        l.Add(Sala("Ambiente " + n + "B", TipoSala.Oficina, 39.82f, X_BLOQUE, true, P1_ZN, 42.3f));

        // Fila sur (fondo). Junto al baño de hombres: zona de descanso abierta (pisos 1 y 2) o un aula más.
        l.Add(Sala("Baño hombres", TipoSala.Bano, 0f, 3.4f, false, AULA_ZS, 1.7f));
        if (n == 3) { SalaPiso r = SalaAula("Sala de descanso Redes ", n, 8, TipoSala.DescansoRedes, 3.4f, 8.9f, false, AULA_ZS); r.nombre = "Sala de descanso Redes"; l.Add(r); }
        else if (n == 4) { SalaPiso r = SalaAula("Laboratorio de robótica ", n, 8, TipoSala.Robotica, 3.4f, 8.9f, false, AULA_ZS); r.nombre = "Laboratorio de robótica"; l.Add(r); }
        else l.Add(Sala("Zona de descanso", TipoSala.EspacioComun, 3.4f, 8.9f, false, AULA_ZS));
        l.Add(SalaAula(pre, n, 6, tAula, 8.9f, 14.4f, false, AULA_ZS));
        l.Add(SalaAula(pre, n, 4, tAula, 14.4f, 19.9f, false, AULA_ZS));
        l.Add(SalaAula(pre, n, 2, tAula, 19.9f, 25.4f, false, AULA_ZS));
        l.Add(Sala("Ambiente " + n + "C", TipoSala.Oficina, 35.5f, X_BLOQUE, false, P1_ZS, 40.2f));

        // Bloque de ingreso: piso 1 balcón; piso 2 direcciones de carrera; piso 3 decanato (tras puertas de vidrio);
        // piso 4, un ambiente a cada lado.
        if (n == 2)
        {
            // Direcciones de carrera. Entrando por las puertas de vidrio: a la izquierda la sala de reuniones,
            // a la derecha Sistemas (con asientos de espera); más adelante Redes (izquierda) e Informática (derecha).
            // Al medio, la escalera interna que sube al decanato; arranca entre Redes e Informática.
            SalaPiso reu = Oficina("Sala de reuniones", X_BLOQUE, X_MEDIO_BLOQUE, true, 46.2f);
            reu.tipo = TipoSala.Reuniones;
            l.Add(reu);
            l.Add(Oficina("Dirección de Redes y Telecomunicaciones", X_MEDIO_BLOQUE, LARGO, true, 55.0f));
            l.Add(Oficina("Dirección de Ing. de Sistemas", X_BLOQUE, X_MEDIO_BLOQUE, false, 46.2f));
            l.Add(Oficina("Dirección de Ing. Informática", X_MEDIO_BLOQUE, LARGO, false, 55.0f));
        }
        else if (n == 3)
        {
            l.Add(Oficina("Decanato", X_BLOQUE, X_MEDIO_BLOQUE, true, 46.2f));
            l.Add(Oficina("Vicedecanato", X_MEDIO_BLOQUE, LARGO, true, 55.0f));
            l.Add(Oficina("Secretaría del Decanato", X_BLOQUE, X_MEDIO_BLOQUE, false, 46.2f));
            SalaPiso reu = Oficina("Sala de reuniones", X_MEDIO_BLOQUE, LARGO, false, 55.0f);
            reu.tipo = TipoSala.Reuniones;
            l.Add(reu);
        }
        else if (n == 4)
        {
            // Auditorio: todo el bloque de ingreso, una sola sala tras las puertas de vidrio.
            l.Add(new SalaPiso
            {
                nombre = "Auditorio", tipo = TipoSala.Auditorio, x0 = X_BLOQUE, x1 = LARGO, z0 = 0f, z1 = P1_ZF,
                norte = true, zPasillo = P1_ZN, puertas = new float[0], fx0 = X_BLOQUE, fx1 = LARGO, sinOeste = true,
            });
        }
        return l;
    }

    [ContextMenu("Generar pisos 1 a 4")]
    public void GenerarSoloPisos()
    {
        ConstruirPisos();
    }

    void ConstruirPisos()
    {
        if (matBarandilla == null) CrearMateriales();
        if (matMaderaMueble == null) CrearMaterialesMobiliario();
        if (matVidrio == null) CrearMaterialesFachada();

        foreach (string viejo in new[] { "Piso1", NOMBRE_PISOS })
        {
            Transform t = transform.Find(viejo);
            if (t != null) BorrarObjeto(t.gameObject);
        }

        GameObject raiz = new GameObject(NOMBRE_PISOS);
        raiz.transform.SetParent(transform, false);
#if UNITY_EDITOR
        if (!Application.isPlaying) Undo.RegisterCreatedObjectUndo(raiz, "Generar pisos");
#endif
        for (int n = 1; n <= PISOS_ARRIBA; n++)
        {
            Transform piso = Grupo(raiz.transform, "Piso " + n);
            piso.localPosition = new Vector3(0f, n * ALTURA_PISO, 0f);
            ConstruirPiso(piso, n);
        }
    }

    void ConstruirPiso(Transform piso, int n)
    {
        List<SalaPiso> salas = SalasDelPiso(n);

        LosaPiso(Grupo(piso, "Losa"), n);
        List<PuertasPB.Puerta> puertas = new List<PuertasPB.Puerta>();
        ParedesPiso(Grupo(piso, "Paredes"), salas, n, puertas);
        FachadaPiso(Grupo(piso, "Fachada"), salas, n);
        AscensorPiso(Grupo(piso, "Ascensor"));
        ConstruirPuertas(Grupo(piso, "Puertas"), puertas.ToArray(), 0f);

        // La escalera sigue subiendo hasta el piso 4; en el último piso, baranda alrededor del hueco.
        if (n < PISOS_ARRIBA) ConstruirEscalera(piso, "Escalera", 0f, false, false);
        // Escalera interna de las direcciones de carrera (piso 2) al decanato (piso 3).
        if (n == 2) EscaleraInterna(Grupo(piso, "Escalera interna"));
        if (n == 3) BarandaHuecoInterno(Grupo(piso, "Baranda escalera interna"));
        if (n == PISOS_ARRIBA) Baranda(Grupo(piso, "Baranda escalera"), false, HuecoEscaleraP1.yMax + 0.05f, 30.5f, HuecoEscaleraP1.xMax, 0f);

        if (n == 1) TerrazaEstructura(Grupo(piso, "Balcón"));
        MobiliarioPiso(Grupo(piso, "Mobiliario"), salas, n);
        LetrerosPiso(Grupo(piso, "Letreros y detalles"), salas, n);
    }

    Transform Grupo(Transform padre, string nombre)
    {
        GameObject go = new GameObject(nombre);
        go.transform.SetParent(padre, false);
        return go.transform;
    }

    // Losa del piso (cara superior en y = 0 del piso), con el hueco de la escalera.
    void LosaPiso(Transform g, int n)
    {
        Rect h = HuecoEscaleraP1;
        LosaBaldosa(g, Rect.MinMaxRect(0f, 0f, h.xMin, h.yMax));
        LosaBaldosa(g, Rect.MinMaxRect(h.xMax, 0f, LARGO, h.yMax));
        if (n != 3)
        {
            LosaBaldosa(g, Rect.MinMaxRect(0f, h.yMax, LARGO, P1_LOSA_Z));
            return;
        }
        // Piso 3: además, el hueco de la escalera interna que sube desde las direcciones de carrera.
        Rect e = HuecoEscaleraInterna;
        LosaBaldosa(g, Rect.MinMaxRect(0f, h.yMax, e.xMin, P1_LOSA_Z));
        LosaBaldosa(g, Rect.MinMaxRect(e.xMax, h.yMax, LARGO, P1_LOSA_Z));
        LosaBaldosa(g, Rect.MinMaxRect(e.xMin, h.yMax, e.xMax, e.yMin));
        LosaBaldosa(g, Rect.MinMaxRect(e.xMin, e.yMax, e.xMax, P1_LOSA_Z));
    }

    void LosaRect(Transform g, Rect r, float y)
    {
        Pieza(g, "Losa", new Vector3(r.center.x, y - LOSA / 2f, r.center.y), new Vector3(r.width, LOSA, r.height), materialPiso);
    }

    // Losa de piso con baldosas claras de 60 cm (cada losa lleva su material para que la baldosa no se estire).
    void LosaBaldosa(Transform g, Rect r)
    {
        Pieza(g, "Losa", new Vector3(r.center.x, -LOSA / 2f, r.center.y), new Vector3(r.width, LOSA, r.height), MatBaldosa(r.width, r.height));
    }

    // ------------------------------------------------------------------ Paredes interiores

    // Junta tramos de pared por línea (sin duplicar paredes compartidas) y abre los vanos de puerta.
    class LineasPared
    {
        public readonly Dictionary<(bool, float), List<Vector2>> tramos = new Dictionary<(bool, float), List<Vector2>>();
        public readonly Dictionary<(bool, float), List<Vector2>> vanos = new Dictionary<(bool, float), List<Vector2>>();

        static (bool, float) Clave(bool vertical, float linea) => (vertical, Mathf.Round(linea * 100f) / 100f);

        public void Tramo(bool vertical, float linea, float a, float b) => Agregar(tramos, vertical, linea, a, b);
        public void Vano(bool vertical, float linea, float a, float b) => Agregar(vanos, vertical, linea, a, b);

        static void Agregar(Dictionary<(bool, float), List<Vector2>> d, bool v, float linea, float a, float b)
        {
            var k = Clave(v, linea);
            if (!d.TryGetValue(k, out var lista)) d[k] = lista = new List<Vector2>();
            lista.Add(new Vector2(Mathf.Min(a, b), Mathf.Max(a, b)));
        }

        public static List<Vector2> Unir(List<Vector2> lista)
        {
            List<Vector2> orden = new List<Vector2>(lista);
            orden.Sort((p, q) => p.x.CompareTo(q.x));
            List<Vector2> res = new List<Vector2>();
            foreach (Vector2 t in orden)
            {
                if (res.Count > 0 && t.x <= res[res.Count - 1].y + 0.01f)
                    res[res.Count - 1] = new Vector2(res[res.Count - 1].x, Mathf.Max(res[res.Count - 1].y, t.y));
                else res.Add(t);
            }
            return res;
        }

        public static List<Vector2> Restar(List<Vector2> tramos, List<Vector2> vanos)
        {
            List<Vector2> res = new List<Vector2>(tramos);
            if (vanos == null) return res;
            foreach (Vector2 v in vanos)
            {
                List<Vector2> nuevo = new List<Vector2>();
                foreach (Vector2 t in res)
                {
                    if (v.y <= t.x || v.x >= t.y) { nuevo.Add(t); continue; }
                    if (v.x > t.x) nuevo.Add(new Vector2(t.x, v.x));
                    if (v.y < t.y) nuevo.Add(new Vector2(v.y, t.y));
                }
                res = nuevo;
            }
            return res;
        }
    }

    static bool EsFachada(bool vertical, float linea)
    {
        return vertical ? (linea <= 0.001f || linea >= LARGO - 0.001f) : (linea <= 0.001f || linea >= P1_ZF - 0.001f);
    }

    void ParedesPiso(Transform g, List<SalaPiso> salas, int n, List<PuertasPB.Puerta> puertas)
    {
        LineasPared lp = new LineasPared();
        foreach (SalaPiso s in salas)
        {
            if (!s.sinOeste && !EsFachada(true, s.x0)) lp.Tramo(true, s.x0, s.z0, s.z1);
            if (!s.sinEste && !EsFachada(true, s.x1)) lp.Tramo(true, s.x1, s.z0, s.z1);
            if (s.puertas.Length == 0) continue;                   // abierta al pasillo
            int abre = s.norte ? 1 : -1;
            if (s.frenteVidrio)
            {
                // Frente de vidrio con puerta de vidrio; las paredes laterales llegan hasta el frente.
                float c = s.puertas[0];
                ParedP1(g, "Vidrio oficina", false, s.zPasillo, s.x0 - (s.sinOeste ? GROSOR / 2f : 0f), c - PUERTA / 2f, 0f, matVidrio);
                ParedP1(g, "Vidrio oficina", false, s.zPasillo, c + PUERTA / 2f, s.x1 + GROSOR / 2f, 0f, matVidrio);
                puertas.Add(new PuertasPB.Puerta(s.nombre, false, s.zPasillo, c - PUERTA / 2f, c + PUERTA / 2f, abre, false, true));
                lp.Tramo(true, s.sinOeste ? s.x0 : s.x1, ASC_Z1, s.zPasillo);   // cierra entre el ascensor y el vidrio
                continue;
            }
            lp.Tramo(false, s.zPasillo, s.x0, s.x1);
            bool aula = !string.IsNullOrEmpty(s.numero);
            for (int i = 0; i < s.puertas.Length; i++)
            {
                string nom = s.nombre + (i > 0 ? " (" + (i + 1) + ")" : "");
                if (aula) PuertaDoble(lp, puertas, nom, s.zPasillo, s.puertas[i], abre);
                else PuertaP1(lp, puertas, nom, false, s.zPasillo, s.puertas[i], abre);
            }
        }
        lp.Tramo(true, X_DIV, ASC_Z1, P1_ZF);                       // divisoria detrás del ascensor

        foreach (var par in lp.tramos)
        {
            bool vertical = par.Key.Item1;
            float linea = par.Key.Item2;
            List<Vector2> unidos = LineasPared.Unir(par.Value);
            // Las paredes horizontales se alargan medio grosor en cada punta para cerrar las esquinas.
            if (!vertical)
                for (int i = 0; i < unidos.Count; i++)
                    unidos[i] = new Vector2(unidos[i].x - GROSOR / 2f, unidos[i].y + GROSOR / 2f);
            lp.vanos.TryGetValue(par.Key, out List<Vector2> vanos);
            foreach (Vector2 t in LineasPared.Restar(unidos, vanos))
            {
                ParedP1(g, "Pared", vertical, linea, t.x, t.y, 0f, materialPared);
                // Zócalo gris a ambos lados de la pared.
                foreach (float lado in new[] { -1f, 1f })
                    TramoLinea(g, "Zócalo", vertical, linea, t.x, t.y, 0f, 0.1f, 0.012f, lado * (GROSOR / 2f + 0.006f), MatZocalo());
            }
        }

        // Pared de vidrio con puerta doble entre el pasillo y el bloque de ingreso
        // (balcón en el piso 1; direcciones de carrera en el 2; decanato en el 3; auditorio en el 4).
        if (n <= 4)
        {
            ParedP1(g, "Vidrio balcón", true, X_BLOQUE, P1_ZS, VZ0, 0f, matVidrio);
            ParedP1(g, "Vidrio balcón", true, X_BLOQUE, VZ1, P1_ZN, 0f, matVidrio);
            puertas.Add(new PuertasPB.Puerta("Balcón izquierda", true, X_BLOQUE, VZ0, (VZ0 + VZ1) / 2f, 1, false, true));
            puertas.Add(new PuertasPB.Puerta("Balcón derecha", true, X_BLOQUE, (VZ0 + VZ1) / 2f, VZ1, 1, true, true));
        }
    }

    // Puerta doble de aula (dos hojas de madera oscura que abren hacia dentro), como las del módulo.
    void PuertaDoble(LineasPared lp, List<PuertasPB.Puerta> puertas, string nombre, float linea, float centro, int abreHacia)
    {
        float a = centro - PUERTA_AULA / 2f, b = centro + PUERTA_AULA / 2f;
        lp.Vano(false, linea, a, b);
        PuertasPB.Puerta izq = new PuertasPB.Puerta(nombre + " izq", false, linea, a, centro, abreHacia) { estiloAula = true };
        PuertasPB.Puerta der = new PuertasPB.Puerta(nombre + " der", false, linea, centro, b, abreHacia, true) { estiloAula = true };
        puertas.Add(izq);
        puertas.Add(der);
    }

    void PuertaP1(LineasPared lp, List<PuertasPB.Puerta> puertas, string nombre, bool vertical, float linea, float centro, int abreHacia)
    {
        float a = centro - PUERTA / 2f, b = centro + PUERTA / 2f;
        lp.Vano(vertical, linea, a, b);
        puertas.Add(new PuertasPB.Puerta(nombre, vertical, linea, a, b, abreHacia));
    }

    void ParedP1(Transform g, string nombre, bool vertical, float linea, float a, float b, float y, Material mat)
    {
        TramoLinea(g, nombre, vertical, linea, a, b, y, y + ALTURA_PARED, GROSOR, 0f, mat);
    }

    // Pieza a lo largo de una línea de pared: de a a b, entre las alturas y0 e y1, con espesor y desplazamiento normal.
    void TramoLinea(Transform g, string nombre, bool vertical, float linea, float a, float b, float y0, float y1, float espesor, float desplaz, Material m)
    {
        float largo = b - a, alto = y1 - y0;
        if (largo < 0.01f || alto < 0.01f) return;
        float c = (a + b) / 2f, yc = (y0 + y1) / 2f;
        Vector3 pos = vertical ? new Vector3(linea + desplaz, yc, c) : new Vector3(c, yc, linea + desplaz);
        Vector3 tam = vertical ? new Vector3(espesor, alto, largo) : new Vector3(largo, alto, espesor);
        Pieza(g, nombre, pos, tam, m);
    }

    // ------------------------------------------------------------------ Fachada de cada piso (muros exteriores con ventanas)

    void FachadaPiso(Transform g, List<SalaPiso> salas, int n)
    {
        foreach (SalaPiso s in salas)
        {
            int tipo = s.tipo == TipoSala.Bano ? FACH_VENTANAS_ALTAS : FACH_VENTANAS;
            // Fachada larga de cada sala.
            ParedFachada(g, "Fachada " + s.nombre, false, s.norte ? P1_ZF : 0f, s.fx0, s.fx1, tipo, n);
            if (s.tipo == TipoSala.Auditorio) ParedFachada(g, "Fachada fondo " + s.nombre, false, 0f, s.fx0, s.fx1, tipo, n);
            // Extremos del edificio: muro gris del "236" (oeste) y frente del bloque de ingreso (este).
            if (s.x0 <= 0.001f) ParedFachada(g, "Muro 236 " + s.nombre, true, 0f, s.z0, s.z1, FACH_CIEGO, n);
            if (s.x1 >= LARGO - 0.001f) ParedFachada(g, "Frente " + s.nombre, true, LARGO, s.z0, s.z1, FACH_VENTANAS, n);
        }
        ParedFachada(g, "Fachada escalera", false, 0f, 25.4f, 35.5f, FACH_VENTANAS, n);
        // Fin del pasillo de las aulas (muro del 236): puerta roja de emergencia hacia la escalera exterior.
        ParedFachada(g, "Muro 236 pasillo", true, 0f, AULA_ZS, EM_PUERTA_Z0, FACH_CIEGO, n);
        ParedFachada(g, "Muro 236 pasillo", true, 0f, EM_PUERTA_Z1, AULA_ZN, FACH_CIEGO, n);
        PuertasPB.Puerta em = new PuertasPB.Puerta("Salida de emergencia", true, 0f, EM_PUERTA_Z0, EM_PUERTA_Z1, -1) { emergencia = true };
        ConstruirPuertas(g, new[] { em }, 0f);
        if (n == 2 || n == 3) ParedFachada(g, "Fin del pasillo", true, LARGO, P1_ZS, P1_ZN, FACH_LAMAS, n);
    }

    // Muro exterior: antepecho, dintel y pilares de muro; vidrio transparente con montantes;
    // algunos equipos de aire acondicionado colgados por fuera.
    void ParedFachada(Transform g, string nombre, bool vertical, float linea, float a, float b, int tipo, int n)
    {
        // Las fachadas largas se alargan medio grosor en las esquinas del edificio.
        if (!vertical)
        {
            if (a <= 0.001f) a -= GROSOR / 2f;
            if (b >= LARGO - 0.001f) b += GROSOR / 2f;
        }
        float fuera = linea <= 0.001f ? -1f : 1f;
        Material muro = tipo == FACH_CIEGO ? matConcreto : matFachada;
        if (tipo == FACH_CIEGO)
        {
            TramoLinea(g, nombre, vertical, linea, a, b, 0f, ALTURA_PARED, GROSOR, 0f, muro);
            return;
        }

        float antepecho = tipo == FACH_VENTANAS_ALTAS ? 1.8f : (tipo == FACH_LAMAS ? 0.3f : 0.9f);
        float dintel = 2.6f;
        const float PILAR = 0.3f;
        TramoLinea(g, nombre, vertical, linea, a, b, 0f, antepecho, GROSOR, 0f, muro);
        TramoLinea(g, nombre, vertical, linea, a, b, dintel, ALTURA_PARED, GROSOR, 0f, muro);
        TramoLinea(g, nombre, vertical, linea, a, a + PILAR, antepecho, dintel, GROSOR, 0f, muro);
        TramoLinea(g, nombre, vertical, linea, b - PILAR, b, antepecho, dintel, GROSOR, 0f, muro);

        float ga = a + PILAR, gb = b - PILAR;
        if (gb - ga < 0.2f) return;
        TramoLinea(g, "Vidrio", vertical, linea, ga, gb, antepecho, dintel, 0.03f, 0f, matVidrio);
        int paños = Mathf.Max(1, Mathf.RoundToInt((gb - ga) / 1.3f));
        for (int i = 1; i < paños; i++)
        {
            float x = ga + i * (gb - ga) / paños;
            TramoLinea(g, "Montante", vertical, linea, x - 0.025f, x + 0.025f, antepecho, dintel, 0.08f, 0f, matMarco);
        }
        TramoLinea(g, "Travesaño", vertical, linea, ga, gb, antepecho + 1.1f, antepecho + 1.14f, 0.08f, 0f, matMarco);

        // Lamas horizontales por fuera (fin del pasillo en el frente del bloque de ingreso).
        if (tipo == FACH_LAMAS)
        {
            for (float yl = 0.35f; yl < ALTURA_PARED - 0.1f; yl += 0.2f)
                TramoLinea(g, "Lama", vertical, linea, a, b, yl, yl + 0.04f, 0.3f, fuera * 0.35f, matFachada);
            return;
        }

        // Aire acondicionado colgado bajo algunas ventanas (patrón fijo, para que no cambie al regenerar).
        if (tipo == FACH_VENTANAS && gb - ga > 2f)
        {
            int h = Mathf.Abs(Mathf.RoundToInt(a * 7f + n * 13f + linea * 3f)) % 3;
            if (h != 0)
            {
                float x = h == 1 ? ga + 0.9f : gb - 0.9f;
                float desp = fuera * (GROSOR / 2f + 0.2f);
                Vector3 pos = vertical ? new Vector3(linea + desp, 0.5f, x) : new Vector3(x, 0.5f, linea + desp);
                Vector3 tam = vertical ? new Vector3(0.38f, 0.6f, 0.85f) : new Vector3(0.85f, 0.6f, 0.38f);
                Pieza(g, "Condensador aire", pos, tam, matPorcelana);
                Vector3 rejilla = vertical ? new Vector3(linea + desp + fuera * 0.2f, 0.5f, x) : new Vector3(x, 0.5f, linea + desp + fuera * 0.2f);
                Vector3 tamR = vertical ? new Vector3(0.02f, 0.42f, 0.42f) : new Vector3(0.42f, 0.42f, 0.02f);
                Pieza(g, "Ventilador", rejilla, tamR, matOscuro);
            }
        }
    }

    // ------------------------------------------------------------------ Ascensor y balcón (estructura)

    void AscensorPiso(Transform g)
    {
        // El frente va entre las paredes laterales, sin pisar las paredes del pasillo que llegan a sus puntas.
        ParedP1(g, "Pared ascensor", false, ASC_Z0, ASC_X0 + GROSOR / 2f, ASC_X1 - GROSOR / 2f, 0f, matOscuro);
        ParedP1(g, "Pared ascensor", false, ASC_Z1, ASC_X0, ASC_X1, 0f, matOscuro);
        ParedP1(g, "Pared ascensor", true, ASC_X0, ASC_Z0, ASC_Z1, 0f, matOscuro);
        ParedP1(g, "Pared ascensor", true, ASC_X1, ASC_Z0, ASC_Z1, 0f, matOscuro);
        float zc = ASC_Z0 - GROSOR / 2f;
        foreach (float x in new[] { 31.6f, 33.6f })
        {
            // Puerta de dos hojas color crema con marco.
            Pieza(g, "Marco ascensor", new Vector3(x, 1.15f, zc - 0.03f), new Vector3(1.3f, 2.3f, 0.06f), MatCrema());
            foreach (float d in new[] { -0.24f, 0.24f })
                Pieza(g, "Hoja ascensor", new Vector3(x + d, 1.05f, zc - 0.07f), new Vector3(0.47f, 2.1f, 0.03f), matPuerta);
            Pieza(g, "Botonera", new Vector3(x + 0.85f, 1.15f, zc - 0.02f), new Vector3(0.12f, 0.3f, 0.03f), matMetal);
            Pieza(g, "Botón", new Vector3(x + 0.85f, 1.18f, zc - 0.04f), new Vector3(0.04f, 0.04f, 0.01f), matPantalla);
        }
    }

    // Balcón techado del piso 1 (bloque de ingreso): columnas blancas y baranda de madera con barras de acero
    // en los tres lados abiertos. El pórtico oscuro de la entrada lo pone la fachada.
    void TerrazaEstructura(Transform g)
    {
        foreach (Vector2 c in new[] { new Vector2(53.6f, 0.45f), new Vector2(53.6f, 24.95f), new Vector2(61.95f, 0.45f), new Vector2(61.95f, 24.95f) })
            Pieza(g, "Columna balcón", new Vector3(c.x, ALTURA_PARED / 2f, c.y), new Vector3(0.7f, ALTURA_PARED, 0.7f), matFachada);
        BarandaMadera(g, true, LARGO - 0.1f, 0.8f, 24.6f);
        BarandaMadera(g, false, 0.1f, X_BLOQUE + 0.2f, 61.6f);
        BarandaMadera(g, false, P1_ZF, X_BLOQUE + 0.2f, 61.6f);
    }

    // Baranda del balcón: pasamanos de madera a 1 m y barras horizontales de acero, postes cada 1.5 m.
    void BarandaMadera(Transform g, bool vertical, float linea, float a, float b)
    {
        Transform t = Grupo(g, "Baranda");
        TramoLinea(t, "Pasamanos", vertical, linea, a, b, 0.96f, 1.04f, 0.14f, 0f, matMaderaMueble);
        foreach (float yb in new[] { 0.25f, 0.45f, 0.65f, 0.85f })
            TramoLinea(t, "Barra", vertical, linea, a, b, yb, yb + 0.03f, 0.03f, 0f, matMetal);
        int postes = Mathf.Max(2, Mathf.CeilToInt((b - a) / 1.5f) + 1);
        for (int i = 0; i < postes; i++)
        {
            float u = a + i * (b - a) / (postes - 1);
            TramoLinea(t, "Poste", vertical, linea, u - 0.025f, u + 0.025f, 0f, 0.96f, 0.05f, 0f, matMetal);
        }
    }

    // Baranda metálica: postes cada 1.5 m como máximo, pasamanos a 1 m y travesaño a 0.5 m.
    void Baranda(Transform g, bool vertical, float linea, float a, float b, float y)
    {
        Transform t = Grupo(g, "Baranda");
        float largo = b - a, c = (a + b) / 2f;
        Vector3 P(float u, float alto) => vertical ? new Vector3(linea, y + alto, u) : new Vector3(u, y + alto, linea);
        Vector3 T(float l, float h, float e) => vertical ? new Vector3(e, h, l) : new Vector3(l, h, e);

        Pieza(t, "Pasamanos", P(c, 1.0f), T(largo, 0.06f, 0.08f), matBarandilla);
        Pieza(t, "Travesaño", P(c, 0.5f), T(largo, 0.04f, 0.04f), matBarandilla);
        int postes = Mathf.Max(2, Mathf.CeilToInt(largo / 1.5f) + 1);
        for (int i = 0; i < postes; i++)
        {
            float u = a + i * largo / (postes - 1);
            Pieza(t, "Poste", P(u, 0.5f), new Vector3(0.05f, 1.0f, 0.05f), matBarandilla);
        }
    }
}
