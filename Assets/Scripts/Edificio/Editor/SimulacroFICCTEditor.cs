using System.Collections.Generic;
using System.Text;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

// Herramientas del simulacro (menú FICCT > Simulacro):
// 1) Hornear NavMesh del edificio completo (planta baja, 4 pisos, escaleras, escalera de emergencia y exteriores).
//    Las puertas y las personas no se hornean: las puertas se abren solas cuando pasa alguien.
// 2) Colocar 22 personas repartidas en aulas, laboratorios y pisos, con rutina, velocidad y ruta distintas
//    (2 desorientadas que esperan al jugador).
// 3) Verificar que cada persona tenga ruta completa hasta el punto de encuentro.
// 4) Ajustar los límites del escenario y el tiempo antes de la alarma.
public static class SimulacroFICCTEditor
{
    const string NAVMESH_ASSET = "Assets/Scenes/Escenario/NavMesh-Navegacion.asset";
    const string PREFAB_PERSONA = "Assets/Prefabs/Persona.prefab";
    const float PISO = 3.5f;

    [MenuItem("FICCT/Simulacro/1. Hornear NavMesh")]
    public static void HornearNavMesh()
    {
        GameObject nav = GameObject.Find("Navegacion");
        if (nav == null)
        {
            nav = new GameObject("Navegacion");
            Undo.RegisterCreatedObjectUndo(nav, "Navegacion");
        }
        NavMeshSurface s = nav.GetComponent<NavMeshSurface>();
        if (s == null) s = Undo.AddComponent<NavMeshSurface>(nav);
        s.collectObjects = CollectObjects.All;
        s.useGeometry = NavMeshCollectGeometry.PhysicsColliders;

        // Puertas, personas y jugador fuera del horneado.
        foreach (PuertaInteractiva p in Object.FindObjectsByType<PuertaInteractiva>(FindObjectsInactive.Include))
            Ignorar(p.gameObject);
        foreach (NavMeshAgent a in Object.FindObjectsByType<NavMeshAgent>(FindObjectsInactive.Include))
            Ignorar(a.gameObject);
        ControladorPrimeraPersona j = Object.FindAnyObjectByType<ControladorPrimeraPersona>();
        if (j != null) Ignorar(j.gameObject);

        s.BuildNavMesh();
        if (s.navMeshData == null)
        {
            Debug.LogError("No se pudo hornear el NavMesh.");
            return;
        }
        if (AssetDatabase.LoadAssetAtPath<Object>(NAVMESH_ASSET) != null) AssetDatabase.DeleteAsset(NAVMESH_ASSET);
        AssetDatabase.CreateAsset(s.navMeshData, NAVMESH_ASSET);
        AssetDatabase.SaveAssets();
        EditorUtility.SetDirty(s);
        EditorSceneManager.MarkSceneDirty(s.gameObject.scene);

        NavMeshTriangulation t = NavMesh.CalculateTriangulation();
        Debug.Log($"NavMesh horneado: {t.vertices.Length} vértices, {t.indices.Length / 3} triángulos.");
    }

    static void Ignorar(GameObject go)
    {
        NavMeshModifier m = go.GetComponent<NavMeshModifier>();
        if (m == null) m = Undo.AddComponent<NavMeshModifier>(go);
        m.ignoreFromBuild = true;
    }

    struct Puesto
    {
        public int piso; public Vector2 aula; public Vector2 pasillo; public string donde;
        public Puesto(int piso, float ax, float az, float px, string donde) { this.piso = piso; aula = new Vector2(ax, az); pasillo = new Vector2(px, 11.85f); this.donde = donde; }
    }

    [MenuItem("FICCT/Simulacro/2. Colocar personas")]
    public static void ColocarPersonas()
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB_PERSONA);
        GeneradorEdificioFICCT gen = Object.FindAnyObjectByType<GeneradorEdificioFICCT>();
        GameObject encuentro = GameObject.Find("PuntoEncuentro");
        if (prefab == null || gen == null || encuentro == null)
        {
            Debug.LogError("Falta el prefab Persona, el edificio o el PuntoEncuentro.");
            return;
        }
        Transform ed = gen.transform;

        GameObject viejo = GameObject.Find("Personas");
        if (viejo != null) Undo.DestroyObjectImmediate(viejo);
        GameObject grupo = new GameObject("Personas");
        Undo.RegisterCreatedObjectUndo(grupo, "Personas");

        // Aulas (centro del pasillo entre pupitres) en coordenadas del edificio. Norte: z ~19.5; sur: z ~5.
        List<Puesto> puestos = new List<Puesto>
        {
            new Puesto(0, 20f, 12f, 30f, "Planta baja hall"), new Puesto(0, 40f, 12f, 30f, "Planta baja pasillo"),
            new Puesto(1, 21.6f, 19.5f, 21.6f, "Aula 11"), new Puesto(1, 16.1f, 19.5f, 16.1f, "Aula 13"), new Puesto(1, 17.1f, 5f, 17.1f, "Aula 14"),
            new Puesto(1, 6f, 4f, 6f, "Zona de descanso P1"), new Puesto(1, 11.6f, 5f, 11.6f, "Aula 16"),
            new Puesto(2, 21.6f, 19.5f, 21.6f, "Aula 21"), new Puesto(2, 10.6f, 19.5f, 10.6f, "Aula 25"), new Puesto(2, 22.6f, 5f, 22.6f, "Aula 22"),
            new Puesto(2, 17.1f, 5f, 17.1f, "Aula 24"), new Puesto(2, 6f, 4f, 6f, "Zona de descanso P2"),
            new Puesto(3, 21.6f, 19.5f, 21.6f, "Aula 31"), new Puesto(3, 16.1f, 19.5f, 16.1f, "Aula 33"), new Puesto(3, 6.1f, 5f, 6.1f, "Sala Redes"),
            new Puesto(3, 11.6f, 5f, 11.6f, "Aula 36"), new Puesto(3, 22.6f, 5f, 22.6f, "Aula 32"),
            new Puesto(4, 21.6f, 19.5f, 21.6f, "Laboratorio 41"), new Puesto(4, 10.6f, 19.5f, 10.6f, "Laboratorio 45"), new Puesto(4, 6.1f, 5f, 6.1f, "Lab. robótica"),
            new Puesto(4, 17.1f, 5f, 17.1f, "Laboratorio 44"), new Puesto(4, 52f, 12f, 47f, "Auditorio"),
        };

        Color[] colores = { new Color(0.85f, 0.2f, 0.2f), new Color(0.2f, 0.45f, 0.85f), new Color(0.25f, 0.7f, 0.3f),
                            new Color(0.95f, 0.75f, 0.15f), new Color(0.6f, 0.3f, 0.75f), new Color(0.95f, 0.5f, 0.15f),
                            new Color(0.2f, 0.7f, 0.75f), new Color(0.85f, 0.4f, 0.6f) };
        Random.State estadoAnterior = Random.state;
        Random.InitState(236);
        int creadas = 0;
        for (int i = 0; i < puestos.Count; i++)
        {
            Puesto p = puestos[i];
            float y = p.piso * PISO;
            Vector3 W(float x, float z) => ed.TransformPoint(new Vector3(x, y, z));

            // Todos los puntos deben estar en el piso (no sobre una mesa) y conectados con el pasillo de su piso.
            Vector3 refPasillo = Ajustar(W(p.pasillo.x, p.pasillo.y), y + ed.position.y, Vector3.zero);
            Vector3 inicio = Ajustar(W(p.aula.x + Random.Range(-0.4f, 0.4f), p.aula.y + Random.Range(-1f, 1f)), y + ed.position.y, refPasillo);
            // Rutina: su aula, el pasillo frente a ella, otro punto del pasillo y una aula vecina.
            Vector3[] rutina =
            {
                inicio,
                refPasillo,
                Ajustar(W(Mathf.Clamp(p.pasillo.x + Random.Range(-8f, 8f), 2f, 40f), p.pasillo.y + Random.Range(-0.8f, 0.8f)), y + ed.position.y, refPasillo),
                Ajustar(W(p.aula.x + (p.aula.y > 12f ? -5.5f : 5.5f), p.aula.y), y + ed.position.y, refPasillo),
            };

            // Tipo y velocidad: no todas iguales.
            RutinaPersona.Tipo tipo = RutinaPersona.Tipo.Normal;
            float vEvac = Random.Range(3.0f, 3.8f);
            if (i == 9 || i == 15 || i == 18) { tipo = RutinaPersona.Tipo.Desorientada; vEvac = 3.2f; }   // 3 atrapadas: Aula 22, Aula 36 y Lab. 45
            else if (i % 5 == 1) { tipo = RutinaPersona.Tipo.Apurada; vEvac = Random.Range(4.6f, 5.4f); }
            else if (i % 5 == 3) { tipo = RutinaPersona.Tipo.Lenta; vEvac = Random.Range(1.8f, 2.4f); }

            // Ruta: en los pisos de arriba, unas por la escalera de emergencia (puerta roja del fondo del pasillo)
            // y otras por la escalera principal; en la planta baja salen directo.
            // La ruta va por tramos cortos (un piso a la vez) para que cada cálculo del NavMesh sea completo.
            List<Vector3> rutaEmergencia = new List<Vector3>();
            rutaEmergencia.Add(W(1.2f, 11.85f));                                           // frente a la puerta de emergencia
            for (int k = p.piso; k >= 1; k--)
                rutaEmergencia.Add(ed.TransformPoint(new Vector3(-0.8f, k * PISO, 12.3f))); // descansos de la escalera exterior
            rutaEmergencia.Add(ed.TransformPoint(new Vector3(-2.15f, 0f, 12f)));            // pie de la escalera exterior
            List<Vector3> rutaPrincipal = new List<Vector3>();
            for (int k = p.piso; k >= 0; k--)
                rutaPrincipal.Add(ed.TransformPoint(new Vector3(29f, k * PISO, 7.5f)));    // hall de la escalera principal, piso por piso

            bool porEmergencia = p.piso >= 1 && p.aula.x < 30f && i % 2 == 0;
            List<Vector3> ruta = porEmergencia ? rutaEmergencia : rutaPrincipal;
            List<Vector3> alternativa = p.piso >= 1 && p.aula.x < 30f ? (porEmergencia ? rutaPrincipal : rutaEmergencia) : null;

            Vector3 desfase = new Vector3(Random.Range(-7f, 7f), 0f, Random.Range(-1.0f, 1.0f));

            GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, grupo.transform);
            go.name = $"Persona {i + 1:00} - {p.donde}" + (tipo != RutinaPersona.Tipo.Normal ? $" ({tipo})" : "");
            go.transform.position = inicio;
            go.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);

            NavMeshAgent ag = go.GetComponent<NavMeshAgent>();
            ag.speed = 1.4f;
            ag.angularSpeed = 360f;
            ag.acceleration = 10f;
            ag.avoidancePriority = 30 + i;
            ag.radius = 0.28f;
            if (go.GetComponent<NavMeshModifier>() == null) go.AddComponent<NavMeshModifier>().ignoreFromBuild = true;

            Renderer cuerpo = go.GetComponentInChildren<Renderer>();
            RutinaPersona r = go.GetComponent<RutinaPersona>();
            if (r == null) r = go.AddComponent<RutinaPersona>();
            float vRut = tipo == RutinaPersona.Tipo.Lenta ? 1.0f : Random.Range(1.2f, 1.6f);
            r.Configurar(tipo, rutina, ruta.ToArray(), encuentro.transform, desfase, vRut, vEvac,
                         tipo == RutinaPersona.Tipo.Desorientada ? new Color(1f, 1f, 1f) : colores[i % colores.Length], cuerpo);
            r.ConfigurarAlternativa(alternativa != null ? alternativa.ToArray() : new Vector3[0]);
            EditorUtility.SetDirty(r);
            creadas++;
        }
        Random.state = estadoAnterior;
        EditorSceneManager.MarkSceneDirty(grupo.scene);
        Debug.Log($"Se colocaron {creadas} personas.");
    }

    // Busca, alrededor de 'p', un punto del NavMesh a la altura del piso (no encima de un mueble) y, si se da
    // 'referencia', que tenga ruta completa hasta ella.
    static Vector3 Ajustar(Vector3 p, float alturaPiso, Vector3 referencia)
    {
        NavMeshPath path = new NavMeshPath();
        for (float r = 0f; r <= 4.01f; r += 0.5f)
        {
            int pasos = r < 0.01f ? 1 : Mathf.CeilToInt(2f * Mathf.PI * r / 0.5f);
            for (int k = 0; k < pasos; k++)
            {
                float a = k * Mathf.PI * 2f / pasos;
                Vector3 c = new Vector3(p.x + Mathf.Cos(a) * r, alturaPiso, p.z + Mathf.Sin(a) * r);
                if (!NavMesh.SamplePosition(c, out NavMeshHit hit, 0.4f, NavMesh.AllAreas)) continue;
                if (Mathf.Abs(hit.position.y - alturaPiso) > 0.3f) continue;
                if (referencia != Vector3.zero &&
                    (!NavMesh.CalculatePath(hit.position, referencia, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete))
                    continue;
                return hit.position;
            }
        }
        Debug.LogWarning($"No encontré un punto libre cerca de {p}");
        return NavMesh.SamplePosition(p, out NavMeshHit h2, 2f, NavMesh.AllAreas) ? h2.position : p;
    }

    [MenuItem("FICCT/Simulacro/3. Verificar rutas")]
    public static void VerificarRutas()
    {
        StringBuilder sb = new StringBuilder();
        int ok = 0, total = 0;
        NavMeshPath path = new NavMeshPath();
        foreach (RutinaPersona r in Object.FindObjectsByType<RutinaPersona>())
        {
            total++;
            List<Vector3> tramos = new List<Vector3> { r.transform.position };
            if (r.RutaEvacuacion != null) tramos.AddRange(r.RutaEvacuacion);
            tramos.Add(r.DestinoFinal);
            string fallo = null;
            for (int t = 0; t + 1 < tramos.Count && fallo == null; t++)
            {
                bool a = NavMesh.SamplePosition(tramos[t], out NavMeshHit ha, 1.5f, NavMesh.AllAreas);
                bool b = NavMesh.SamplePosition(tramos[t + 1], out NavMeshHit hb, 2.5f, NavMesh.AllAreas);
                if (!a || !b) fallo = $"tramo {t}: punto fuera del NavMesh";
                else if (!NavMesh.CalculatePath(ha.position, hb.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete)
                    fallo = $"tramo {t}: {path.status}";
            }
            if (fallo == null) ok++;
            sb.AppendLine($"{(fallo == null ? "OK " : "XX ")} {r.name} {fallo}");
        }
        Debug.Log($"{ok}/{total} con ruta completa al punto de encuentro.\n" + sb);
    }

    [MenuItem("FICCT/Simulacro/4. Ajustar límites y alarma")]
    public static void AjustarLimitesYAlarma()
    {
        LimiteEscenario lim = Object.FindAnyObjectByType<LimiteEscenario>();
        if (lim != null)
        {
            SerializedObject so = new SerializedObject(lim);
            so.FindProperty("limites").boundsValue = new Bounds(new Vector3(31f, 7f, 12f), new Vector3(108f, 26f, 76f));
            so.ApplyModifiedProperties();
        }
        GestorEmergencia g = Object.FindAnyObjectByType<GestorEmergencia>();
        if (g != null)
        {
            SerializedObject so = new SerializedObject(g);
            so.FindProperty("segundosAntesDeEmpezar").floatValue = 40f;
            so.ApplyModifiedProperties();
        }
        // Punto de encuentro en el estacionamiento (carril de circulación, frente a la fachada de las columnas).
        GameObject pe = GameObject.Find("PuntoEncuentro");
        GeneradorEdificioFICCT gen = Object.FindAnyObjectByType<GeneradorEdificioFICCT>();
        if (pe != null && gen != null)
        {
            Undo.RecordObject(pe.transform, "Punto de encuentro");
            pe.transform.position = gen.transform.TransformPoint(new Vector3(24f, 0.03f, 31.9f));
        }
        EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        Debug.Log("Punto de encuentro en el estacionamiento. Límites del escenario ampliados (incluye estacionamiento y calle) y la alarma suena a los 40 s.");
    }
}
