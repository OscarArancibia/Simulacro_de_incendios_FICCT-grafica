using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

// FICCT > Simulacro > 5. Preparar incendio y emergencia
// Arma todo lo de la emergencia en la escena:
// - Incendio: focos iniciales (rápidos), zonas de propagación en aulas y pasillos de los 4 pisos, alarmas con sonido.
// - Extintores (con Rigidbody) en cada piso y en la caseta; el jugador recibe UsarExtintor.
// - Derrumbe del pasillo del piso 2 (NavMeshObstacle con carve) y un foco grande sobre él.
// - Señales de salida con el material de Shader Graph "SenalSalida" (normal / emergencia / salida bloqueada).
// - Luces de emergencia por piso; al empezar la emergencia se apagan las luminarias normales.
// - Punto médico con cruz de salud en la caseta del guardia.
// - GestorPartida: HUD y pantalla de resultados.
public static class EmergenciaEditor
{
    const float PISO = 3.5f;
    const string SHADER_SENAL = "Shader Graphs/SenalSalida";

    [MenuItem("FICCT/Simulacro/5. Preparar incendio y emergencia")]
    public static void Preparar()
    {
        GeneradorEdificioFICCT gen = Object.FindAnyObjectByType<GeneradorEdificioFICCT>();
        GameObject prefabFuego = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Fuego.prefab");
        AudioClip alarma = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Alarma.wav");
        AudioClip sonidoFuego = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Fuego.wav");
        if (gen == null || prefabFuego == null || alarma == null) { Debug.LogError("Falta el edificio, el prefab Fuego o Alarma.wav."); return; }
        Transform ed = gen.transform;
        Vector3 W(float x, float y, float z) => ed.TransformPoint(new Vector3(x, y, z));

        // ---------------------------------------------------------------- Materiales
        Material senal = Mat("Mat_SenalSalida", Shader.Find(SHADER_SENAL));
        Material senalZona = Mat("Mat_SenalSalida_Zona", Shader.Find(SHADER_SENAL));
        Material luzApagada = Mat("Mat_LuzApagada", Shader.Find("Universal Render Pipeline/Lit"), new Color(0.35f, 0.36f, 0.38f));
        Material lampOff = Mat("Mat_LamparaEmergencia_Apagada", Shader.Find("Universal Render Pipeline/Lit"), new Color(0.85f, 0.85f, 0.8f));
        Material lampOn = Mat("Mat_LamparaEmergencia_Encendida", Shader.Find("Universal Render Pipeline/Lit"), new Color(1f, 0.95f, 0.7f));
        lampOn.EnableKeyword("_EMISSION");
        lampOn.SetColor("_EmissionColor", new Color(1f, 0.92f, 0.6f) * 3f);
        Material rojo = Mat("Mat_ExtintorRojo", Shader.Find("Universal Render Pipeline/Lit"), new Color(0.78f, 0.05f, 0.04f));
        Material negro = Mat("Mat_ExtintorNegro", Shader.Find("Universal Render Pipeline/Lit"), new Color(0.06f, 0.06f, 0.06f));
        Material blanco = Mat("Mat_CruzBlanco", Shader.Find("Universal Render Pipeline/Lit"), Color.white);
        Material escombro = Mat("Mat_Escombro", Shader.Find("Universal Render Pipeline/Lit"), new Color(0.45f, 0.43f, 0.4f));
        if (senal == null || senal.shader == null || senal.shader.name != SHADER_SENAL)
            Debug.LogWarning("No se encontró el Shader Graph SenalSalida; revisa Assets/Shaders/SenalSalida.shadergraph.");
        senalZona.SetFloat("_Estado", 0f);

        // ---------------------------------------------------------------- Raíz
        GameObject viejo = GameObject.Find("Incendio");
        if (viejo != null) Undo.DestroyObjectImmediate(viejo);
        GameObject raiz = new GameObject("Incendio");
        Undo.RegisterCreatedObjectUndo(raiz, "Incendio");
        raiz.AddComponent<Unity.AI.Navigation.NavMeshModifier>().ignoreFromBuild = true;   // nada del incendio entra al NavMesh
        Transform focosT = Hijo(raiz.transform, "Focos");
        Transform alarmasT = Hijo(raiz.transform, "Alarmas");
        Transform lucesT = Hijo(raiz.transform, "Luces de emergencia");
        Transform extT = Hijo(raiz.transform, "Extintores");

        // ---------------------------------------------------------------- Focos iniciales (rápidos)
        var datos = new (float x, int piso, float z, float escala, float t, bool grande, string nombre)[]
        {
            (17.1f, 2, 2.5f, 1.7f, 0f,  false, "Aula 24 (origen)"),
            (15.6f, 2, 6.5f, 1.2f, 5f,  false, "Aula 24 pupitres"),
            (22.6f, 3, 2.5f, 1.5f, 9f,  false, "Aula 32"),
            (13.0f, 2, 10.6f, 1.0f, 14f, false, "Pasillo piso 2"),
            (6.2f,  1, 2.5f, 1.3f, 18f, false, "Zona de descanso piso 1"),
            (19.5f, 3, 10.6f, 1.0f, 22f, false, "Pasillo piso 3"),
            (17.1f, 4, 2.5f, 1.4f, 26f, false, "Laboratorio 44"),
            (20.8f, 2, 11.85f, 1.9f, 31f, true,  "Derrumbe piso 2 (grande)"),
        };
        var focos = new List<(Fuego f, float t)>();
        foreach (var d in datos)
        {
            GameObject f = (GameObject)PrefabUtility.InstantiatePrefab(prefabFuego, focosT);
            f.name = $"Fuego - {d.nombre}";
            f.transform.position = W(d.x, d.piso * PISO, d.z);
            f.transform.localScale = Vector3.one * d.escala;
            Fuego fu = f.GetComponent<Fuego>();
            SerializedObject so = new SerializedObject(fu);
            so.FindProperty("empiezaGrande").boolValue = d.grande;
            so.FindProperty("segundosHastaMaximo").floatValue = 35f;
            so.ApplyModifiedPropertiesWithoutUndo();
            focos.Add((fu, d.t));
        }

        // ---------------------------------------------------------------- Zonas de propagación
        List<Vector3> zonas = new List<Vector3>();
        float[] norte = { 5.6f, 10.6f, 16.1f, 21.6f };
        float[] sur = { 6.1f, 11.6f, 17.1f, 22.6f };
        for (int n = 1; n <= 4; n++)
        {
            float y = n * PISO;
            foreach (float x in norte) { zonas.Add(W(x, y, 21.5f)); zonas.Add(W(x, y, 16.5f)); }
            foreach (float x in sur) { zonas.Add(W(x, y, 3.0f)); zonas.Add(W(x, y, 7.5f)); }
            for (float x = 3f; x <= 23f; x += 5f) zonas.Add(W(x, y, 10.6f));
            zonas.Add(W(37f, y, 4f)); zonas.Add(W(42f, y, 20f));          // ambientes junto al hall
        }
        for (float x = 6f; x <= 22f; x += 8f) zonas.Add(W(x, 0f, 5f));    // planta baja

        // ---------------------------------------------------------------- Alarmas
        List<AudioSource> fuentes = new List<AudioSource>();
        Material matAlarma = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materiales/Mat_Alarma.mat");
        for (int n = 0; n <= 4; n++)
            foreach (float x in new[] { 10f, 38f })
            {
                GameObject a = new GameObject($"Sirena piso {n} x{x:0}");
                a.transform.SetParent(alarmasT, false);
                a.transform.position = W(x, n * PISO + 2.9f, 11.85f);
                AudioSource s = a.AddComponent<AudioSource>();
                s.clip = alarma; s.loop = true; s.playOnAwake = false; s.volume = 0.9f;
                s.spatialBlend = 1f; s.rolloffMode = AudioRolloffMode.Linear; s.minDistance = 4f; s.maxDistance = 30f;
                fuentes.Add(s);
                Caja(a.transform, "Sirena", Vector3.zero, new Vector3(0.25f, 0.15f, 0.25f), matAlarma);
            }
        GameObject general = new GameObject("Alarma general");
        general.transform.SetParent(alarmasT, false);
        AudioSource g = general.AddComponent<AudioSource>();
        g.clip = alarma; g.loop = true; g.playOnAwake = false; g.volume = 0.25f; g.spatialBlend = 0f;
        fuentes.Add(g);

        // ---------------------------------------------------------------- Luces de emergencia
        List<Light> luces = new List<Light>();
        List<Renderer> lamparas = new List<Renderer>();
        for (int n = 0; n <= 4; n++)
        {
            float y = n * PISO;
            foreach (Vector3 p in new[] { new Vector3(4f, y + 2.75f, 10.4f), new Vector3(16f, y + 2.75f, 13.3f), new Vector3(29f, y + 2.75f, 9.4f), new Vector3(42f, y + 2.75f, 9.4f), new Vector3(55f, y + 2.75f, 9.4f) })
            {
                GameObject l = new GameObject("Luz de emergencia");
                l.transform.SetParent(lucesT, false);
                l.transform.position = ed.TransformPoint(p);
                Caja(l.transform, "Cuerpo", Vector3.zero, new Vector3(0.4f, 0.14f, 0.12f), lampOff);
                lamparas.Add(Caja(l.transform, "Foco", new Vector3(-0.12f, -0.09f, 0f), new Vector3(0.1f, 0.06f, 0.1f), lampOff));
                lamparas.Add(Caja(l.transform, "Foco", new Vector3(0.12f, -0.09f, 0f), new Vector3(0.1f, 0.06f, 0.1f), lampOff));
                Light luz = new GameObject("Luz").AddComponent<Light>();
                luz.transform.SetParent(l.transform, false);
                luz.transform.localPosition = new Vector3(0f, -0.3f, 0f);
                luz.type = LightType.Point; luz.range = 9f; luz.intensity = 2.2f; luz.color = new Color(1f, 0.9f, 0.7f);
                luz.shadows = LightShadows.None; luz.enabled = false;
                luces.Add(luz);
            }
        }

        // ---------------------------------------------------------------- Señales de salida (Shader Graph)
        int senales = 0;
        foreach (Renderer r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include))
        {
            bool esSenal = (r.name == "Caja" && r.transform.parent != null && r.transform.parent.name == "Letrero SALIDA") || r.name == "Salida emergencia";
            if (!esSenal) continue;
            Vector3 local = ed.InverseTransformPoint(r.transform.position);
            bool zona = Mathf.Abs(local.y - 2 * PISO - 2.95f) < 0.8f && local.x < 21f && r.name == "Caja";   // piso 2, lado del derrumbe
            Undo.RecordObject(r, "Señal");
            r.sharedMaterial = zona ? senalZona : senal;
            senales++;
        }

        // ---------------------------------------------------------------- Luminarias normales
        List<Renderer> tubos = new List<Renderer>();
        foreach (Renderer r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include))
            if (r.name == "Tubo") tubos.Add(r);

        // ---------------------------------------------------------------- Extintores
        List<Vector3> posExt = new List<Vector3>();
        for (int n = 0; n <= 4; n++)
        {
            posExt.Add(W(34.9f, n * PISO + 0.35f, 6.8f));      // junto al gabinete contra incendios
            if (n >= 1) posExt.Add(W(2.0f, n * PISO + 0.35f, 10.6f));   // al fondo del pasillo, cerca de la salida de emergencia
            if (n >= 1) posExt.Add(W(14.0f, n * PISO + 0.35f, 13.1f));  // a media altura del pasillo
        }
        posExt.Add(W(50.2f, 0.35f, 32.6f));                     // caseta del guardia
        foreach (Vector3 p in posExt) CrearExtintor(extT, p, rojo, negro);

        // ---------------------------------------------------------------- Derrumbe (piso 2, pasillo de aulas)
        GameObject der = new GameObject("Derrumbe pasillo piso 2");
        der.transform.SetParent(raiz.transform, false);
        der.transform.position = W(20.9f, 2 * PISO, 11.85f);
        der.transform.rotation = ed.rotation;
        GameObject esc = new GameObject("Escombros");
        esc.transform.SetParent(der.transform, false);
        Random.InitState(9);
        for (int i = 0; i < 14; i++)
        {
            Vector3 c = new Vector3(Random.Range(-0.8f, 0.8f), Random.Range(0.2f, 1.3f), Random.Range(-1.5f, 1.5f));
            Vector3 t = new Vector3(Random.Range(0.4f, 1.1f), Random.Range(0.3f, 0.8f), Random.Range(0.5f, 1.4f));
            GameObject b = Caja(esc.transform, "Escombro", c, t, escombro).gameObject;
            b.transform.localRotation = Quaternion.Euler(Random.Range(-25f, 25f), Random.Range(0f, 90f), Random.Range(-25f, 25f));
            b.AddComponent<BoxCollider>();
        }
        foreach (float z in new[] { -0.9f, 0.7f })
        {
            GameObject v = Caja(esc.transform, "Viga caída", new Vector3(0f, 1.2f, z), new Vector3(0.3f, 0.3f, 3.2f), escombro).gameObject;
            v.transform.localRotation = Quaternion.Euler(28f, 70f, 0f);
            v.AddComponent<BoxCollider>();
        }
        NavMeshObstacle obs = der.AddComponent<NavMeshObstacle>();
        obs.shape = NavMeshObstacleShape.Box;
        obs.center = new Vector3(0f, 1f, 0f);
        obs.size = new Vector3(2.2f, 2f, 3.4f);
        obs.carving = true;
        ParticleSystem polvo = new GameObject("Polvo").AddComponent<ParticleSystem>();
        polvo.transform.SetParent(der.transform, false);
        polvo.transform.localPosition = new Vector3(0f, 1f, 0f);
        polvo.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var pm = polvo.main; pm.playOnAwake = false; pm.loop = false; pm.duration = 2f; pm.startLifetime = 3f; pm.startSpeed = 2.5f;
        pm.startSize = new ParticleSystem.MinMaxCurve(0.8f, 1.8f); pm.startColor = new Color(0.55f, 0.52f, 0.48f, 0.7f); pm.maxParticles = 300;
        var pe = polvo.emission; pe.rateOverTime = 0f; pe.SetBursts(new[] { new ParticleSystem.Burst(0f, 200) });
        var psh = polvo.shape; psh.shapeType = ParticleSystemShapeType.Box; psh.scale = new Vector3(2f, 1f, 3f);
        ParticleSystemRenderer pr = polvo.GetComponent<ParticleSystemRenderer>();
        Material humo = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materiales/Mat_Humo.mat");
        if (humo != null) pr.sharedMaterial = humo;
        AudioSource ds = der.AddComponent<AudioSource>();
        ds.clip = sonidoFuego; ds.playOnAwake = false; ds.spatialBlend = 1f; ds.maxDistance = 30f; ds.volume = 1f;
        Derrumbe derrumbe = der.AddComponent<Derrumbe>();
        derrumbe.Configurar(esc, obs, polvo, ds);

        // ---------------------------------------------------------------- Punto médico en la caseta
        GameObject med = new GameObject("Punto médico (caseta)");
        med.transform.SetParent(raiz.transform, false);
        med.transform.position = W(50.5f, 0.15f, 33.2f);
        SphereCollider sc = med.AddComponent<SphereCollider>();
        sc.isTrigger = true; sc.radius = 3.2f; sc.center = new Vector3(0f, 1f, 0f);
        med.AddComponent<PuntoMedio>();
        Transform cruz = Hijo(med.transform, "Cruz de salud");
        cruz.localPosition = new Vector3(0f, 3.6f, 1.1f);
        Caja(cruz, "Poste", new Vector3(0f, -0.9f, 0f), new Vector3(0.08f, 1.6f, 0.08f), negro);
        Caja(cruz, "Panel", Vector3.zero, new Vector3(1.2f, 1.2f, 0.06f), blanco);
        Caja(cruz, "Cruz vertical", Vector3.zero, new Vector3(0.32f, 0.95f, 0.08f), rojo);
        Caja(cruz, "Cruz horizontal", Vector3.zero, new Vector3(0.95f, 0.32f, 0.08f), rojo);
        // Cruz pintada en el piso.
        Caja(med.transform, "Cruz piso V", new Vector3(0f, -0.13f, -1.2f), new Vector3(0.6f, 0.02f, 1.8f), rojo);
        Caja(med.transform, "Cruz piso H", new Vector3(0f, -0.13f, -1.2f), new Vector3(1.8f, 0.02f, 0.6f), rojo);
        Light lm = new GameObject("Luz cruz").AddComponent<Light>();
        lm.transform.SetParent(cruz, false);
        lm.transform.localPosition = new Vector3(0f, 0f, -0.6f);
        lm.type = LightType.Point; lm.range = 5f; lm.intensity = 1.5f; lm.color = new Color(1f, 0.4f, 0.4f); lm.shadows = LightShadows.None;

        // ---------------------------------------------------------------- Escenario del incendio
        EscenarioIncendio escn = raiz.AddComponent<EscenarioIncendio>();
        SerializedObject se = new SerializedObject(escn);
        SerializedProperty sf = se.FindProperty("focos");
        sf.arraySize = focos.Count;
        for (int i = 0; i < focos.Count; i++)
        {
            sf.GetArrayElementAtIndex(i).FindPropertyRelative("fuego").objectReferenceValue = focos[i].f;
            sf.GetArrayElementAtIndex(i).FindPropertyRelative("segundosDespues").floatValue = focos[i].t;
        }
        se.FindProperty("prefabFuego").objectReferenceValue = prefabFuego;
        SetVectores(se.FindProperty("zonasPropagacion"), zonas);
        se.FindProperty("intervaloPropagacion").floatValue = 5f;
        se.FindProperty("maximoFocos").intValue = 34;
        SetObjetos(se.FindProperty("alarmas"), fuentes);
        se.FindProperty("derrumbe").objectReferenceValue = derrumbe;
        se.FindProperty("segundosDerrumbe").floatValue = 30f;
        se.FindProperty("senalGeneral").objectReferenceValue = senal;
        se.FindProperty("senalZonaBloqueada").objectReferenceValue = senalZona;
        SetObjetos(se.FindProperty("lucesNormales"), tubos);
        se.FindProperty("luzApagada").objectReferenceValue = luzApagada;
        SetObjetos(se.FindProperty("lucesEmergencia"), luces);
        SetObjetos(se.FindProperty("lamparasEmergencia"), lamparas);
        se.FindProperty("lamparaEncendida").objectReferenceValue = lampOn;
        se.ApplyModifiedPropertiesWithoutUndo();

        // ---------------------------------------------------------------- Jugador y partida
        ControladorPrimeraPersona j = Object.FindAnyObjectByType<ControladorPrimeraPersona>();
        if (j != null && j.GetComponent<UsarExtintor>() == null) Undo.AddComponent<UsarExtintor>(j.gameObject);
        GameObject partida = GameObject.Find("Partida");
        if (partida == null) { partida = new GameObject("Partida"); Undo.RegisterCreatedObjectUndo(partida, "Partida"); }
        if (partida.GetComponent<GestorPartida>() == null) partida.AddComponent<GestorPartida>();

        EditorSceneManager.MarkSceneDirty(raiz.scene);
        Debug.Log($"Emergencia lista: {focos.Count} focos iniciales, {zonas.Count} zonas de propagación, {fuentes.Count} alarmas, " +
                  $"{luces.Count} luces de emergencia, {senales} señales, {tubos.Count} luminarias, {posExt.Count} extintores, derrumbe y punto médico.");
    }

    static Material Mat(string nombre, Shader shader, Color? color = null)
    {
        string ruta = $"Assets/Materiales/{nombre}.mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (m == null)
        {
            if (shader == null) return null;
            m = new Material(shader);
            AssetDatabase.CreateAsset(m, ruta);
        }
        else if (shader != null && m.shader != shader) m.shader = shader;
        if (color.HasValue)
        {
            m.color = color.Value;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color.Value);
        }
        EditorUtility.SetDirty(m);
        return m;
    }

    static Transform Hijo(Transform padre, string nombre)
    {
        Transform t = new GameObject(nombre).transform;
        t.SetParent(padre, false);
        return t;
    }

    static Renderer Caja(Transform padre, string nombre, Vector3 pos, Vector3 tam, Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = nombre;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(padre, false);
        go.transform.localPosition = pos;
        go.transform.localScale = tam;
        Renderer r = go.GetComponent<Renderer>();
        if (mat != null) r.sharedMaterial = mat;
        return r;
    }

    static void CrearExtintor(Transform padre, Vector3 pos, Material rojo, Material negro)
    {
        GameObject e = new GameObject("Extintor");
        e.transform.SetParent(padre, false);
        e.transform.position = pos;
        GameObject cuerpo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        cuerpo.name = "Cuerpo";
        Object.DestroyImmediate(cuerpo.GetComponent<Collider>());
        cuerpo.transform.SetParent(e.transform, false);
        cuerpo.transform.localScale = new Vector3(0.18f, 0.27f, 0.18f);
        cuerpo.GetComponent<Renderer>().sharedMaterial = rojo;
        Caja(e.transform, "Válvula", new Vector3(0f, 0.31f, 0f), new Vector3(0.07f, 0.08f, 0.07f), negro);
        Caja(e.transform, "Manija", new Vector3(0.04f, 0.37f, 0f), new Vector3(0.14f, 0.025f, 0.04f), negro);
        Caja(e.transform, "Manguera", new Vector3(0.0f, 0.2f, 0.11f), new Vector3(0.03f, 0.25f, 0.03f), negro);
        Caja(e.transform, "Etiqueta", new Vector3(0f, 0f, 0.088f), new Vector3(0.1f, 0.12f, 0.01f), AssetDatabase.LoadAssetAtPath<Material>("Assets/Materiales/Mat_CruzBlanco.mat"));
        CapsuleCollider c = e.AddComponent<CapsuleCollider>();
        c.radius = 0.1f; c.height = 0.75f; c.center = new Vector3(0f, 0.08f, 0f);
        Rigidbody rb = e.AddComponent<Rigidbody>();
        rb.mass = 6f;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        e.AddComponent<Extintor>();
        e.AddComponent<Unity.AI.Navigation.NavMeshModifier>().ignoreFromBuild = true;
    }

    static void SetVectores(SerializedProperty p, List<Vector3> v)
    {
        p.arraySize = v.Count;
        for (int i = 0; i < v.Count; i++) p.GetArrayElementAtIndex(i).vector3Value = v[i];
    }

    static void SetObjetos<T>(SerializedProperty p, List<T> v) where T : Object
    {
        p.arraySize = v.Count;
        for (int i = 0; i < v.Count; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = v[i];
    }
}
