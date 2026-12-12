using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

// Fachada exterior y techo del Módulo 236 (según la maqueta de la facultad y las fotos).
// Menú del componente > "Generar fachada y techo" (también lo hace "Generar edificio"). Queda en "Fachada y techo".
// - Fachadas largas: retícula blanca de parasoles (aletas cada 3.9 m y losas salientes en cada piso).
// - Planta baja: columnas gruesas a lo largo del frente.
// - Extremo oeste: muro gris de concreto con el número 236.
// - Bloque de ingreso (este): marco gris oscuro y pórtico de dos columnas que sube hasta el piso 2.
// - Torre gris (escaleras/ascensor de la maqueta) entre el bloque largo y el de ingreso.
// - Techo: losa, pretil, calamina a dos aguas sobre el bloque largo y a cuatro aguas sobre el de ingreso, tanque de agua.
public partial class GeneradorEdificioFICCT
{
    const string NOMBRE_FACHADA = "Fachada y techo";
    const float MODULO = 3.9f;                       // separación de las aletas (62.4 / 16)
    const float X_TORRE0 = 43.95f, X_TORRE1 = 45.75f; // torre gris entre ambos bloques

    Material matVidrio, matConcreto, matFachada, matMarco, matGrisOscuro, matCalamina;

    void CrearMaterialesFachada()
    {
        matConcreto = CrearMaterial(new Color(0.56f, 0.57f, 0.58f));
        matFachada = CrearMaterial(new Color(0.95f, 0.95f, 0.93f));
        matMarco = CrearMaterial(new Color(0.30f, 0.32f, 0.34f));
        matGrisOscuro = CrearMaterial(new Color(0.24f, 0.25f, 0.27f));
        matVidrio = CrearVidrio(new Color(0.62f, 0.78f, 0.88f, 0.32f));
        matCalamina = CrearCalamina(new Color(0.66f, 0.27f, 0.20f));
    }

    // Vidrio transparente (URP Lit en modo Transparent).
    static Material CrearVidrio(Color color)
    {
        Material m = CrearMaterial(color);
        if (m.HasProperty("_Surface"))
        {
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
            m.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            m.SetFloat("_Smoothness", 0.9f);
        }
        return m;
    }

    // Calamina ondulada: textura de franjas claras y oscuras que se repite cada 12 cm.
    static Material CrearCalamina(Color color)
    {
        Material m = CrearMaterial(color);
        Texture2D tex = new Texture2D(4, 1, TextureFormat.RGBA32, false) { name = "Ondas calamina" };
        tex.SetPixels(new[] { new Color(1f, 1f, 1f), new Color(0.82f, 0.82f, 0.82f), new Color(0.62f, 0.62f, 0.62f), new Color(0.82f, 0.82f, 0.82f) });
        tex.wrapMode = TextureWrapMode.Repeat;
        tex.filterMode = FilterMode.Bilinear;
        tex.Apply();
        m.mainTexture = tex;
        if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
        m.SetFloat("_Smoothness", 0.45f);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0.35f);
        return m;
    }

    [ContextMenu("Generar fachada y techo")]
    public void GenerarSoloFachada()
    {
        ConstruirFachada();
    }

    void ConstruirFachada()
    {
        if (matBarandilla == null) CrearMateriales();
        if (matVidrio == null) CrearMaterialesFachada();

        Transform vieja = transform.Find(NOMBRE_FACHADA);
        if (vieja != null) BorrarObjeto(vieja.gameObject);
        GameObject raiz = new GameObject(NOMBRE_FACHADA);
        raiz.transform.SetParent(transform, false);
#if UNITY_EDITOR
        if (!Application.isPlaying) Undo.RegisterCreatedObjectUndo(raiz, "Generar fachada");
#endif
        Transform r = raiz.transform;

        Reticula(Grupo(r, "Retícula de parasoles"));
        ColumnasPlantaBaja(Grupo(r, "Columnas planta baja"));
        VentanasPlantaBaja(Grupo(r, "Ventanas planta baja"));
        Torre(Grupo(r, "Torre gris"));
        BloqueIngreso(Grupo(r, "Bloque de ingreso"));
        Numero236(Grupo(r, "Número 236"));
        Techo(Grupo(r, "Techo"));
        AjustarLuzAmbiente();
    }

    // Luz ambiente más clara para que los interiores techados no queden en penumbra.
    static void AjustarLuzAmbiente()
    {
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.78f, 0.80f, 0.84f);
        RenderSettings.ambientEquatorColor = new Color(0.62f, 0.62f, 0.62f);
        RenderSettings.ambientGroundColor = new Color(0.42f, 0.40f, 0.38f);
    }

    // Aletas verticales cada 3.9 m y losas salientes en cada piso, en ambas fachadas largas (pisos 1 a 4).
    void Reticula(Transform g)
    {
        float y0 = ALTURA_PISO, y1 = (PISOS_ARRIBA + 1) * ALTURA_PISO;
        const float SALIDA = 0.6f;
        foreach (float zMuro in new[] { 0f, P1_ZF })
        {
            float fuera = zMuro <= 0.001f ? -1f : 1f;
            float zc = zMuro + fuera * (GROSOR / 2f + SALIDA / 2f);
            int modulos = Mathf.RoundToInt(LARGO / MODULO);
            for (int i = 0; i <= modulos; i++)
            {
                float x = Mathf.Min(i * MODULO, LARGO);
                if (x > X_TORRE0 - 0.2f && x < X_TORRE1 + 0.2f) continue;       // ahí va la torre gris
                Pieza(g, "Aleta", new Vector3(x, (y0 + y1) / 2f, zc), new Vector3(0.22f, y1 - y0, SALIDA), matFachada);
            }
            for (int k = 1; k <= PISOS_ARRIBA + 1; k++)
                Pieza(g, "Losa saliente", new Vector3(LARGO / 2f, k * ALTURA_PISO - 0.1f, zc), new Vector3(LARGO + 0.22f, 0.2f, SALIDA), matFachada);
        }
    }

    // Ventanas de la planta baja sobre la cara exterior del muro del fondo (z = 0): una por módulo de 3.9 m.
    void VentanasPlantaBaja(Transform g)
    {
        const float ANCHO = 2.6f, ALTO = 1.5f, ANTEPECHO = 1.0f, Z = -GROSOR / 2f - 0.03f;
        int modulos = Mathf.RoundToInt(LARGO / MODULO);
        for (int i = 0; i < modulos; i++)
        {
            float x = (i + 0.5f) * MODULO;
            if (x > X_TORRE0 - 1.5f && x < X_TORRE1 + 1.5f) continue;
            float yc = ANTEPECHO + ALTO / 2f;
            Pieza(g, "Vidrio PB", new Vector3(x, yc, Z), new Vector3(ANCHO, ALTO, 0.02f), matPantalla);
            Pieza(g, "Marco PB", new Vector3(x, ANTEPECHO + ALTO + 0.04f, Z - 0.02f), new Vector3(ANCHO + 0.16f, 0.08f, 0.06f), matMarco);
            Pieza(g, "Marco PB", new Vector3(x, ANTEPECHO - 0.04f, Z - 0.04f), new Vector3(ANCHO + 0.3f, 0.08f, 0.12f), matFachada);
            foreach (float dx in new[] { -ANCHO / 2f - 0.04f, 0f, ANCHO / 2f + 0.04f })
                Pieza(g, "Marco PB", new Vector3(x + dx, yc, Z - 0.02f), new Vector3(0.06f, ALTO, 0.06f), matMarco);
            Pieza(g, "Travesaño PB", new Vector3(x, ANTEPECHO + 1.0f, Z - 0.02f), new Vector3(ANCHO, 0.04f, 0.05f), matMarco);
        }
    }

    // Columnas gruesas a lo largo del frente de la planta baja (bajo la fila norte de los pisos).
    void ColumnasPlantaBaja(Transform g)
    {
        int modulos = Mathf.RoundToInt(LARGO / MODULO);
        for (int i = 1; i < modulos; i++)
        {
            float x = i * MODULO;
            if (x > X_TORRE0 - 0.4f && x < X_TORRE1 + 0.4f) continue;
            Pieza(g, "Columna", new Vector3(x, ALTURA_PARED / 2f, P1_ZF - 0.45f), new Vector3(0.6f, ALTURA_PARED, 0.9f), matFachada);
        }
    }

    // Torre gris de concreto entre el bloque largo y el de ingreso: baja por ambas fachadas y sobresale del techo.
    void Torre(Transform g)
    {
        float alto = (PISOS_ARRIBA + 1) * ALTURA_PISO + 0.9f;
        float ancho = X_TORRE1 - X_TORRE0, xc = (X_TORRE0 + X_TORRE1) / 2f;
        Pieza(g, "Torre fondo", new Vector3(xc, alto / 2f, -0.5f), new Vector3(ancho, alto, 0.8f), matConcreto);
        Pieza(g, "Torre frente", new Vector3(xc, alto / 2f, P1_LOSA_Z + 0.4f), new Vector3(ancho, alto, 0.8f), matConcreto);
        // Ventanas angostas de la torre.
        for (int k = 1; k <= PISOS_ARRIBA; k++)
        {
            float y = k * ALTURA_PISO + 1.0f;
            Pieza(g, "Ventana torre", new Vector3(xc, y + 0.8f, -0.91f), new Vector3(0.35f, 1.6f, 0.02f), matPantalla);
            Pieza(g, "Ventana torre", new Vector3(xc, y + 0.8f, P1_LOSA_Z + 0.81f), new Vector3(0.35f, 1.6f, 0.02f), matPantalla);
        }
    }

    // Bloque de ingreso: marco gris oscuro en las esquinas y arriba; pórtico de dos columnas en la entrada.
    void BloqueIngreso(Transform g)
    {
        float alto = (PISOS_ARRIBA + 1) * ALTURA_PISO + 0.9f;
        foreach (float z in new[] { 0.3f, P1_LOSA_Z - 0.4f })
            Pieza(g, "Marco esquina", new Vector3(LARGO + 0.25f, alto / 2f, z), new Vector3(0.7f, alto, 1.0f), matGrisOscuro);
        Pieza(g, "Marco superior", new Vector3(LARGO + 0.25f, alto - 0.45f, P1_LOSA_Z / 2f), new Vector3(0.7f, 0.9f, P1_LOSA_Z + 0.2f), matGrisOscuro);
        Pieza(g, "Marco lateral fondo", new Vector3((X_TORRE1 + LARGO) / 2f, alto - 0.45f, -0.35f), new Vector3(LARGO - X_TORRE1, 0.9f, 0.5f), matGrisOscuro);
        Pieza(g, "Marco lateral frente", new Vector3((X_TORRE1 + LARGO) / 2f, alto - 0.45f, P1_LOSA_Z + 0.25f), new Vector3(LARGO - X_TORRE1, 0.9f, 0.5f), matGrisOscuro);

        // Pórtico: dos columnas oscuras desde el suelo hasta la losa del piso 2, con viga arriba.
        float altoPortico = 2f * ALTURA_PISO;
        foreach (float z in new[] { 8.3f, 15.4f })
            Pieza(g, "Columna pórtico", new Vector3(LARGO - 0.05f, altoPortico / 2f, z), new Vector3(0.9f, altoPortico, 0.9f), matGrisOscuro);
        Pieza(g, "Viga pórtico", new Vector3(LARGO - 0.05f, altoPortico - 0.25f, 11.85f), new Vector3(0.9f, 0.5f, 8.0f), matGrisOscuro);
    }

    // Número 236 en el muro gris del extremo oeste (mirando hacia afuera).
    void Numero236(Transform g)
    {
        GameObject go = new GameObject("236");
        go.transform.SetParent(g, false);
        go.transform.localPosition = new Vector3(-GROSOR / 2f - 0.03f, (PISOS_ARRIBA + 1) * ALTURA_PISO - 2.2f, 20.5f);
        go.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
        TMPro.TextMeshPro tmp = go.AddComponent<TMPro.TextMeshPro>();
        tmp.text = "236";
        tmp.fontSize = 24f;
        tmp.fontStyle = TMPro.FontStyles.Bold;
        tmp.alignment = TMPro.TextAlignmentOptions.Center;
        tmp.color = Color.white;
        tmp.rectTransform.sizeDelta = new Vector2(8f, 3f);
    }

    // ------------------------------------------------------------------ Techo

    void Techo(Transform g)
    {
        float y = (PISOS_ARRIBA + 1) * ALTURA_PISO;
        LosaRect(g, Rect.MinMaxRect(0f, 0f, LARGO, P1_LOSA_Z), y);

        // Pretil de concreto alrededor.
        const float PRETIL = 0.9f, E = 0.25f;
        Pieza(g, "Pretil", new Vector3(LARGO / 2f, y + PRETIL / 2f, E / 2f), new Vector3(LARGO, PRETIL, E), matConcreto);
        Pieza(g, "Pretil", new Vector3(LARGO / 2f, y + PRETIL / 2f, P1_LOSA_Z - E / 2f), new Vector3(LARGO, PRETIL, E), matConcreto);
        Pieza(g, "Pretil", new Vector3(E / 2f, y + PRETIL / 2f, P1_LOSA_Z / 2f), new Vector3(E, PRETIL, P1_LOSA_Z), matConcreto);
        Pieza(g, "Pretil", new Vector3(LARGO - E / 2f, y + PRETIL / 2f, P1_LOSA_Z / 2f), new Vector3(E, PRETIL, P1_LOSA_Z), matConcreto);

        // Calamina: dos aguas sobre el bloque largo y cuatro aguas sobre el bloque de ingreso.
        TechoMesh(g, "Techo dos aguas", Rect.MinMaxRect(0.4f, 0.4f, X_TORRE0 - 0.2f, P1_LOSA_Z - 0.4f), y + 0.1f, 1.8f, false);
        TechoMesh(g, "Techo cuatro aguas", Rect.MinMaxRect(X_TORRE1 + 0.3f, 0.4f, LARGO - 0.3f, P1_LOSA_Z - 0.4f), y + 0.1f, 2.4f, true);

        // Torre gris sobre el techo y tanque de agua encima.
        float alto = 3.2f, xc = (X_TORRE0 + X_TORRE1) / 2f;
        Pieza(g, "Torre sobre techo", new Vector3(xc, y + alto / 2f, P1_LOSA_Z / 2f), new Vector3(X_TORRE1 - X_TORRE0, alto, P1_LOSA_Z - 0.2f), matConcreto);
        float yt = y + alto;
        foreach (float dx in new[] { -0.6f, 0.6f })
            foreach (float dz in new[] { -0.9f, 0.9f })
                Pieza(g, "Pata tanque", new Vector3(xc + dx, yt + 0.6f, 17.5f + dz), new Vector3(0.2f, 1.2f, 0.2f), matConcreto);
        Pieza(g, "Tanque de agua", new Vector3(xc, yt + 1.2f + 0.8f, 17.5f), new Vector3(1.6f, 1.6f, 2.4f), matConcreto);
        Pieza(g, "Sala de máquinas", new Vector3(xc, yt + 0.6f, 6.0f), new Vector3(1.4f, 1.2f, 2.0f), matGrisOscuro);
    }

    // Techo de calamina: a dos aguas (cumbrera de punta a punta) o a cuatro aguas.
    // La cumbrera va a lo largo del lado más largo del rectángulo. Se ve por ambas caras.
    void TechoMesh(Transform g, string nombre, Rect r, float y, float alto, bool cuatroAguas)
    {
        bool cumbreraEnX = r.width >= r.height;
        float corto = cumbreraEnX ? r.height : r.width;
        float retiro = cuatroAguas ? corto / 2f : 0f;
        Vector3 A = new Vector3(r.xMin, y, r.yMin), B = new Vector3(r.xMax, y, r.yMin);
        Vector3 C = new Vector3(r.xMax, y, r.yMax), D = new Vector3(r.xMin, y, r.yMax);
        Vector3 R0, R1;
        if (cumbreraEnX)
        {
            R0 = new Vector3(r.xMin + retiro, y + alto, r.center.y);
            R1 = new Vector3(r.xMax - retiro, y + alto, r.center.y);
        }
        else
        {
            R0 = new Vector3(r.center.x, y + alto, r.yMin + retiro);
            R1 = new Vector3(r.center.x, y + alto, r.yMax - retiro);
        }

        List<Vector3> v = new List<Vector3>();
        List<Vector2> uv = new List<Vector2>();
        List<int> t = new List<int>();
        const float ONDA = 0.12f;
        // Cada triángulo se agrega por ambas caras; las ondas corren pendiente abajo (u a lo largo del alero).
        void Tri(Vector3 a, Vector3 b, Vector3 c, bool aleroEnX)
        {
            foreach (bool invertir in new[] { false, true })
            {
                int i0 = v.Count;
                Vector3[] p = invertir ? new[] { a, c, b } : new[] { a, b, c };
                foreach (Vector3 q in p)
                {
                    v.Add(q);
                    uv.Add(new Vector2((aleroEnX ? q.x : q.z) / ONDA, 0.5f));
                }
                t.Add(i0); t.Add(i0 + 1); t.Add(i0 + 2);
            }
        }
        if (cumbreraEnX)
        {
            Tri(A, R0, B, true); Tri(B, R0, R1, true);          // faldón sur
            Tri(C, R1, D, true); Tri(D, R1, R0, true);          // faldón norte
            Tri(D, R0, A, false); Tri(B, R1, C, false);         // testeros (triángulos de los extremos)
        }
        else
        {
            Tri(A, D, R0, false); Tri(D, R1, R0, false);        // faldón oeste
            Tri(B, R0, C, false); Tri(C, R0, R1, false);        // faldón este
            Tri(A, R0, B, true); Tri(D, C, R1, true);           // testeros
        }

        Mesh mesh = new Mesh { name = nombre };
        mesh.SetVertices(v);
        mesh.SetUVs(0, uv);
        mesh.SetTriangles(t, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        GameObject go = new GameObject(nombre);
        go.transform.SetParent(g, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = matCalamina;
    }
}
