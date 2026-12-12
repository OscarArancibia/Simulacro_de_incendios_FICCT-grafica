using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

// Exteriores del módulo 236 (menú del componente > "Generar exteriores"; también lo hace "Generar edificio").
// Todo queda en "Exteriores", en coordenadas del edificio (x = largo, z = profundidad; la fachada con las
// columnas gruesas de la planta baja está en z = 25.4).
//
// 1) Escalera de emergencia (parte de atrás, junto al muro del 236): estructura metálica negra con un descanso
//    frente a la puerta roja del final del pasillo de aulas en cada piso, tramos de ida y vuelta entre pisos,
//    barandas y letreros "PISO N".
// 2) Estacionamiento (según la maqueta): piso de adoquín rojizo a lo largo de la fachada de las columnas, cajones
//    en diagonal pintados de amarillo, autos, acera con reja, barrera de ingreso junto al bloque de entrada,
//    galería techada de calamina sobre la acera, calle con sus líneas, postes de luz, jardineras y árboles.
public partial class GeneradorEdificioFICCT
{
    const string NOMBRE_EXTERIORES = "Exteriores";

    // Puerta de emergencia en el muro del 236, al final del pasillo de aulas (z 10.25..13.45).
    const float EM_PUERTA_Z0 = 11.35f, EM_PUERTA_Z1 = 12.35f;
    // Escalera de emergencia: descanso frente a la puerta (z 10.6..13.1), tramos hacia +Z y descanso intermedio.
    const float EM_X_MURO = -0.15f, EM_X_EXT = -2.85f, EM_X_SEP = -1.5f;
    const float EM_Z_DESCANSO0 = 10.6f, EM_Z_DESCANSO1 = 13.1f, EM_Z_MEDIO1 = 17.1f;

    // Estacionamiento.
    const float EST_Z0 = 25.5f, EST_Z_ACERA = 34.0f, EST_Z_REJA = 35.5f, EST_Z_CALLE = 38.5f, EST_Z_FIN = 46.5f;
    const float EST_X0 = -3f, EST_X1 = 66f;
    const float EST_ENTRADA0 = 52.5f, EST_ENTRADA1 = 58.5f;   // ingreso vehicular con barrera

    Material matMetalNegro, matAdoquin, matAsfalto, matAcera, matAmarillo, matCopa, matTronco, matLuzCalle;

    [ContextMenu("Generar exteriores")]
    public void GenerarSoloExteriores()
    {
        ConstruirExteriores();
    }

    void ConstruirExteriores()
    {
        if (matBarandilla == null) CrearMateriales();
        if (matVidrio == null) CrearMaterialesFachada();
        if (matMaderaMueble == null) CrearMaterialesMobiliario();
        CrearMaterialesExterior();

        Transform vieja = transform.Find(NOMBRE_EXTERIORES);
        if (vieja != null) BorrarObjeto(vieja.gameObject);
        GameObject raiz = new GameObject(NOMBRE_EXTERIORES);
        raiz.transform.SetParent(transform, false);
#if UNITY_EDITOR
        if (!Application.isPlaying) Undo.RegisterCreatedObjectUndo(raiz, "Generar exteriores");
#endif
        EscaleraEmergencia(Grupo(raiz.transform, "Escalera de emergencia"));
        Estacionamiento(Grupo(raiz.transform, "Estacionamiento"));
    }

    void CrearMaterialesExterior()
    {
        matMetalNegro = CrearMaterial(new Color(0.08f, 0.08f, 0.09f));
        matAsfalto = CrearMaterial(new Color(0.17f, 0.17f, 0.19f));
        matAcera = CrearMaterial(new Color(0.72f, 0.71f, 0.68f));
        matAmarillo = CrearMaterial(new Color(0.95f, 0.78f, 0.1f));
        matCopa = CrearMaterial(new Color(0.18f, 0.42f, 0.15f));
        matTronco = CrearMaterial(new Color(0.35f, 0.24f, 0.15f));
        matLuzCalle = CrearMaterial(new Color(1f, 0.97f, 0.85f));
        matLuzCalle.EnableKeyword("_EMISSION");
        matLuzCalle.SetColor("_EmissionColor", new Color(1f, 0.95f, 0.8f) * 1.5f);

        // Adoquín rojizo (ladrillo de 20 x 10 cm trabado).
        const int N = 64;
        Texture2D tex = new Texture2D(N, N, TextureFormat.RGBA32, true) { name = "Adoquín" };
        Color a = new Color(0.66f, 0.40f, 0.33f), b = new Color(0.60f, 0.36f, 0.30f), junta = new Color(0.45f, 0.30f, 0.26f);
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                int fila = y / 16, desfase = (fila % 2) * 16;
                bool j = y % 16 == 0 || (x + desfase) % 32 == 0;
                tex.SetPixel(x, y, j ? junta : (((x + desfase) / 32 + fila) % 2 == 0 ? a : b));
            }
        tex.wrapMode = TextureWrapMode.Repeat;
        tex.Apply();
        matAdoquin = CrearMaterial(Color.white);
        matAdoquin.mainTexture = tex;
        matAdoquin.mainTextureScale = new Vector2((EST_X1 - EST_X0) / 0.4f, (EST_Z_ACERA - EST_Z0) / 0.4f);
    }

    // ================================================================== Escalera de emergencia

    void EscaleraEmergencia(Transform g)
    {
        const int N = 10;
        float contra = (ALTURA_PISO / 2f) / N, paso = (EM_Z_MEDIO1 - 1.2f - EM_Z_DESCANSO1) / N;   // 0.175 x 0.28
        float zMedio0 = EM_Z_DESCANSO1 + N * paso;
        float xA0 = EM_X_SEP + 0.05f, xA1 = EM_X_MURO - 0.1f;           // carril junto al muro: baja hacia +Z
        float xB0 = EM_X_EXT + 0.1f, xB1 = EM_X_SEP - 0.05f;            // carril exterior: baja hacia -Z
        Material rejilla = matMetal;

        for (int n = 1; n <= PISOS_ARRIBA; n++)
        {
            float y = n * ALTURA_PISO;
            Transform p = Grupo(g, "Piso " + n);

            // Descanso frente a la puerta y descanso intermedio (media altura más abajo).
            Pieza(p, "Descanso", new Vector3((EM_X_EXT + EM_X_MURO) / 2f, y - 0.06f, (EM_Z_DESCANSO0 + EM_Z_DESCANSO1) / 2f),
                  new Vector3(EM_X_MURO - EM_X_EXT, 0.12f, EM_Z_DESCANSO1 - EM_Z_DESCANSO0), rejilla);
            Pieza(p, "Descanso intermedio", new Vector3((EM_X_EXT + EM_X_MURO) / 2f, y - ALTURA_PISO / 2f - 0.06f, (zMedio0 + EM_Z_MEDIO1) / 2f),
                  new Vector3(EM_X_MURO - EM_X_EXT, 0.12f, EM_Z_MEDIO1 - zMedio0), rejilla);

            // Tramo A (junto al muro): del descanso del piso al intermedio. Tramo B (exterior): del intermedio al piso de abajo.
            for (int i = 0; i < N; i++)
            {
                float zA = EM_Z_DESCANSO1 + (i + 0.5f) * paso;
                Pieza(p, "Peldaño A", new Vector3((xA0 + xA1) / 2f, y - (i + 1) * contra - 0.025f, zA), new Vector3(xA1 - xA0, 0.05f, paso), rejilla);
                float zB = zMedio0 - (i + 0.5f) * paso;
                Pieza(p, "Peldaño B", new Vector3((xB0 + xB1) / 2f, y - ALTURA_PISO / 2f - (i + 1) * contra - 0.025f, zB), new Vector3(xB1 - xB0, 0.05f, paso), rejilla);
            }
            // Zancas negras inclinadas a los costados de cada tramo.
            float largo = Mathf.Sqrt((N * paso) * (N * paso) + (N * contra) * (N * contra));
            float ang = Mathf.Atan2(N * contra, N * paso) * Mathf.Rad2Deg;
            float zm = (EM_Z_DESCANSO1 + zMedio0) / 2f;
            foreach (float x in new[] { xA0 - 0.03f, xA1 + 0.03f })
                Pieza(p, "Zanca A", new Vector3(x, y - ALTURA_PISO / 4f - 0.1f, zm), new Vector3(0.05f, 0.25f, largo), matMetalNegro, Quaternion.Euler(ang, 0f, 0f));
            foreach (float x in new[] { xB0 - 0.03f, xB1 + 0.03f })
                Pieza(p, "Zanca B", new Vector3(x, y - ALTURA_PISO * 0.75f - 0.1f, zm), new Vector3(0.05f, 0.25f, largo), matMetalNegro, Quaternion.Euler(-ang, 0f, 0f));

            // Barandas: bordes libres de los descansos y pasamanos inclinados en los tramos.
            Baranda(Grupo(p, "Baranda descanso"), true, EM_X_EXT + 0.03f, EM_Z_DESCANSO0, EM_Z_DESCANSO1, y);
            Baranda(Grupo(p, "Baranda descanso"), false, EM_Z_DESCANSO0 + 0.03f, EM_X_EXT, EM_X_MURO, y);
            Baranda(Grupo(p, "Baranda intermedio"), true, EM_X_EXT + 0.03f, zMedio0, EM_Z_MEDIO1, y - ALTURA_PISO / 2f);
            Baranda(Grupo(p, "Baranda intermedio"), false, EM_Z_MEDIO1 - 0.03f, EM_X_EXT, EM_X_MURO, y - ALTURA_PISO / 2f);
            PasamanosInclinado(p, EM_X_EXT + 0.03f, zm, y - ALTURA_PISO * 0.75f, largo, -ang);   // exterior del tramo B
            PasamanosInclinado(p, EM_X_SEP, zm, y - ALTURA_PISO / 4f, largo, ang);               // entre tramos (lado A)

            // Letrero "PISO N" junto a la puerta, en el muro del 236.
            Pieza(p, "Placa piso", new Vector3(-GROSOR / 2f - 0.01f, y + 2.35f, EM_PUERTA_Z0 - 0.55f), new Vector3(0.02f, 0.26f, 0.6f), matPantalla);
            Texto(p, "<b>PISO " + n + "</b>", new Vector3(-GROSOR / 2f - 0.025f, y + 2.35f, EM_PUERTA_Z0 - 0.55f), 90f, new Vector2(0.55f, 0.2f), Color.white);
            // En el último piso no llega tramo desde arriba: baranda donde estaría su llegada.
            if (n == PISOS_ARRIBA) Baranda(Grupo(p, "Baranda llegada"), false, EM_Z_DESCANSO1 - 0.03f, EM_X_EXT, EM_X_SEP, y);
            // Letrero verde sobre la puerta, del lado del pasillo.
            Pieza(p, "Salida emergencia", new Vector3(0.13f, y + 2.35f, (EM_PUERTA_Z0 + EM_PUERTA_Z1) / 2f), new Vector3(0.04f, 0.22f, 0.9f), MatVerdeSalida());
            Texto(p, "<b>SALIDA DE EMERGENCIA</b>", new Vector3(0.155f, y + 2.35f, (EM_PUERTA_Z0 + EM_PUERTA_Z1) / 2f), 270f, new Vector2(0.85f, 0.15f), Color.white);
        }

        // Columnas negras de la estructura, desde el suelo hasta arriba del último descanso.
        float alto = PISOS_ARRIBA * ALTURA_PISO + 1.1f;
        foreach (Vector2 c in new[] { new Vector2(EM_X_EXT, EM_Z_DESCANSO0), new Vector2(EM_X_EXT, EM_Z_MEDIO1),
                                      new Vector2(EM_X_MURO - 0.05f, EM_Z_DESCANSO0), new Vector2(EM_X_MURO - 0.05f, EM_Z_MEDIO1) })
            Pieza(g, "Columna", new Vector3(c.x, alto / 2f, c.y), new Vector3(0.16f, alto, 0.16f), matMetalNegro);
        // Losa de llegada en el suelo, al pie del último tramo.
        Pieza(g, "Llegada", new Vector3((EM_X_EXT + EM_X_MURO) / 2f, 0.01f, (EM_Z_DESCANSO0 + EM_Z_DESCANSO1) / 2f - 0.3f),
              new Vector3(EM_X_MURO - EM_X_EXT + 0.6f, 0.04f, EM_Z_DESCANSO1 - EM_Z_DESCANSO0 + 0.6f), matAcera);
    }

    // Pasamanos de madera inclinado (a lo largo de Z) con barras metálicas debajo.
    void PasamanosInclinado(Transform g, float x, float zMedio, float yMedio, float largo, float angulo)
    {
        Transform t = Grupo(g, "Pasamanos tramo");
        Quaternion r = Quaternion.Euler(angulo, 0f, 0f);
        Pieza(t, "Pasamanos", new Vector3(x, yMedio + 0.95f, zMedio), new Vector3(0.06f, 0.06f, largo), matMaderaMueble, r);
        foreach (float d in new[] { 0.35f, 0.65f })
            Pieza(t, "Barra", new Vector3(x, yMedio + d, zMedio), new Vector3(0.03f, 0.03f, largo), matBarandilla, r);
    }

    // ================================================================== Estacionamiento

    void Estacionamiento(Transform g)
    {
        // Piso de adoquín entre la fachada y la acera.
        Pieza(g, "Adoquín", new Vector3((EST_X0 + EST_X1) / 2f, 0f, (EST_Z0 + EST_Z_ACERA) / 2f),
              new Vector3(EST_X1 - EST_X0, 0.04f, EST_Z_ACERA - EST_Z0), matAdoquin);

        // Cajones en diagonal (45°) pintados de amarillo, junto a la fachada de las columnas.
        Transform cajones = Grupo(g, "Cajones");
        const float ANCHO_CAJON = 2.7f, LARGO_LINEA = 5.0f;
        float dz = LARGO_LINEA * Mathf.Cos(45f * Mathf.Deg2Rad), dx = LARGO_LINEA * Mathf.Sin(45f * Mathf.Deg2Rad);
        float pasoCajon = ANCHO_CAJON / Mathf.Sin(45f * Mathf.Deg2Rad);   // separación de líneas medida a lo largo de la fachada
        for (float x = 1.5f; x + dx < EST_ENTRADA0 - 1f; x += pasoCajon)
        {
            Pieza(cajones, "Línea", new Vector3(x + dx / 2f, 0.025f, EST_Z0 + 0.4f + dz / 2f), new Vector3(0.1f, 0.01f, LARGO_LINEA), matAmarillo, Quaternion.Euler(0f, 45f, 0f));
            if (x + pasoCajon + dx < EST_ENTRADA0 - 1f)
                Pieza(cajones, "Tope", new Vector3(x + pasoCajon / 2f + 0.55f, 0.07f, EST_Z0 + 0.95f), new Vector3(0.12f, 0.1f, 0.9f), matAmarillo, Quaternion.Euler(0f, -45f, 0f));
        }

        // Autos estacionados en algunos cajones (de frente hacia el edificio).
        Material[] colores = { CrearMaterial(new Color(0.7f, 0.08f, 0.08f)), CrearMaterial(new Color(0.92f, 0.92f, 0.92f)),
                               CrearMaterial(new Color(0.1f, 0.1f, 0.12f)), CrearMaterial(new Color(0.6f, 0.62f, 0.66f)),
                               CrearMaterial(new Color(0.12f, 0.25f, 0.5f)) };
        int[] ocupados = { 1, 2, 4, 6, 7, 9, 11 };
        for (int i = 0; i < ocupados.Length; i++)
        {
            float x = 1.5f + (ocupados[i] + 0.5f) * pasoCajon + dx / 2f;
            Auto(g, new Vector3(x, 0f, EST_Z0 + 0.4f + dz / 2f), 225f, colores[i % colores.Length]);
        }
        Auto(g, new Vector3(44.0f, 0f, 31.9f), 90f, colores[1]);   // uno circulando hacia la salida

        // Acera de concreto con cordón, reja hacia la calle e ingreso vehicular con barrera.
        Transform acera = Grupo(g, "Acera");
        foreach (Vector2 r in new[] { new Vector2(EST_X0, EST_ENTRADA0), new Vector2(EST_ENTRADA1, EST_X1) })
            Pieza(acera, "Acera", new Vector3((r.x + r.y) / 2f, 0.075f, (EST_Z_ACERA + EST_Z_CALLE) / 2f), new Vector3(r.y - r.x, 0.15f, EST_Z_CALLE - EST_Z_ACERA), matAcera);
        Pieza(acera, "Rampa ingreso", new Vector3((EST_ENTRADA0 + EST_ENTRADA1) / 2f, 0.01f, (EST_Z_ACERA + EST_Z_CALLE) / 2f),
              new Vector3(EST_ENTRADA1 - EST_ENTRADA0, 0.04f, EST_Z_CALLE - EST_Z_ACERA), matAsfalto);
        // Sin reja: el estacionamiento es abierto hacia la acera.
        Barrera(Grupo(g, "Barrera de ingreso"));

        // Galería techada de calamina sobre la acera (como en la maqueta), con bancas.
        Galeria(Grupo(g, "Galería techada"), 12f, 50f);

        // Calle asfaltada con líneas amarillas de borde y línea central blanca discontinua.
        Transform calle = Grupo(g, "Calle");
        float xc0 = EST_X0 - 20f, xc1 = EST_X1 + 20f;
        Pieza(calle, "Asfalto", new Vector3((xc0 + xc1) / 2f, -0.2f, (EST_Z_CALLE + EST_Z_FIN) / 2f), new Vector3(xc1 - xc0, 0.4f, EST_Z_FIN - EST_Z_CALLE), matAsfalto);
        foreach (float z in new[] { EST_Z_CALLE + 0.25f, EST_Z_FIN - 0.25f })
            Pieza(calle, "Borde amarillo", new Vector3((xc0 + xc1) / 2f, 0.005f, z), new Vector3(xc1 - xc0, 0.01f, 0.12f), matAmarillo);
        for (float x = xc0 + 1f; x < xc1 - 1f; x += 6f)
            Pieza(calle, "Línea central", new Vector3(x + 1.5f, 0.005f, (EST_Z_CALLE + EST_Z_FIN) / 2f), new Vector3(3f, 0.01f, 0.12f), MatBlanco());
        Pieza(calle, "Acera opuesta", new Vector3((xc0 + xc1) / 2f, -0.05f, EST_Z_FIN + 1.5f), new Vector3(xc1 - xc0, 0.3f, 3f), matAcera);

        // Postes de luz, jardineras con árboles en la esquina del ingreso y árboles junto al muro del 236.
        for (float x = 4f; x < EST_X1; x += 13f)
            if (x < EST_ENTRADA0 - 0.5f || x > EST_ENTRADA1 + 0.5f)
                PosteLuz(g, new Vector3(x, 0.15f, EST_Z_ACERA + 0.4f));
        Jardinera(g, new Vector3(62.5f, 0f, 27.6f), new Vector2(3.5f, 2.6f));
        Jardinera(g, new Vector3(62.5f, 0f, 32.0f), new Vector2(3.5f, 2.6f));
        foreach (Vector3 p in new[] { new Vector3(-5.5f, 0f, 27f), new Vector3(-6f, 0f, 33f), new Vector3(-6.5f, 0f, 21f), new Vector3(68.5f, 0f, 36.5f) })
            Arbol(g, p, 1f);
    }

    // Auto sencillo: carrocería, cabina con vidrios oscuros, ruedas y luces. Mira hacia +Z local.
    void Auto(Transform padre, Vector3 pos, float giro, Material pintura)
    {
        Transform t = Mueble(padre, "Auto", pos, giro);
        Pieza(t, "Carrocería", new Vector3(0f, 0.6f, 0f), new Vector3(1.75f, 0.6f, 4.3f), pintura);
        Pieza(t, "Cabina", new Vector3(0f, 1.15f, -0.25f), new Vector3(1.55f, 0.55f, 2.2f), pintura);
        Pieza(t, "Parabrisas", new Vector3(0f, 1.15f, 0.86f), new Vector3(1.45f, 0.48f, 0.03f), matPantalla);
        Pieza(t, "Luneta", new Vector3(0f, 1.15f, -1.36f), new Vector3(1.45f, 0.45f, 0.03f), matPantalla);
        foreach (float sgn in new[] { -1f, 1f })
            Pieza(t, "Ventanas", new Vector3(sgn * 0.78f, 1.15f, -0.25f), new Vector3(0.02f, 0.42f, 2.0f), matPantalla);
        foreach (float x in new[] { -0.8f, 0.8f })
            foreach (float z in new[] { -1.35f, 1.35f })
                Pieza(t, "Rueda", new Vector3(x, 0.33f, z), new Vector3(0.24f, 0.66f, 0.66f), matMetalNegro);
        foreach (float x in new[] { -0.6f, 0.6f })
        {
            Pieza(t, "Faro", new Vector3(x, 0.7f, 2.16f), new Vector3(0.35f, 0.15f, 0.02f), matLuzCalle);
            Pieza(t, "Stop", new Vector3(x, 0.72f, -2.16f), new Vector3(0.35f, 0.12f, 0.02f), MatRojo());
        }
    }

    // Reja metálica a lo largo de la acera, del lado de la calle.
    void Reja(Transform g, float x0, float x1)
    {
        float z = EST_Z_REJA;
        Pieza(g, "Riel superior", new Vector3((x0 + x1) / 2f, 1.95f, z), new Vector3(x1 - x0, 0.05f, 0.05f), matMetalNegro);
        Pieza(g, "Riel inferior", new Vector3((x0 + x1) / 2f, 0.3f, z), new Vector3(x1 - x0, 0.05f, 0.05f), matMetalNegro);
        for (float x = x0; x <= x1 + 0.01f; x += 2.5f)
            Pieza(g, "Poste reja", new Vector3(x, 1.05f, z), new Vector3(0.08f, 1.9f, 0.08f), matMetalNegro);
        for (float x = x0 + 0.15f; x < x1; x += 0.15f)
            Pieza(g, "Barrote", new Vector3(x, 1.12f, z), new Vector3(0.02f, 1.6f, 0.02f), matMetalNegro);
    }

    // Barrera de ingreso: caseta, gabinete del motor y brazo a franjas rojas y blancas.
    void Barrera(Transform g)
    {
        float x = EST_ENTRADA0 - 0.3f, z = EST_Z_REJA;
        Pieza(g, "Gabinete", new Vector3(x, 0.55f, z), new Vector3(0.4f, 1.1f, 0.35f), matAmarillo);
        float largo = EST_ENTRADA1 - EST_ENTRADA0 + 0.2f;
        int franjas = 10;
        for (int i = 0; i < franjas; i++)
            Pieza(g, "Brazo", new Vector3(x + 0.2f + largo * (i + 0.5f) / franjas, 1.0f, z), new Vector3(largo / franjas, 0.08f, 0.06f), i % 2 == 0 ? MatRojo() : MatBlanco());
        Pieza(g, "Apoyo", new Vector3(EST_ENTRADA1 + 0.2f, 0.45f, z), new Vector3(0.1f, 0.9f, 0.1f), matMetalNegro);
        // Caseta del guardia.
        Pieza(g, "Caseta", new Vector3(EST_ENTRADA0 - 2.0f, 1.2f, z - 1.3f), new Vector3(1.8f, 2.4f, 1.6f), matFachada);
        Pieza(g, "Ventana caseta", new Vector3(EST_ENTRADA0 - 1.09f, 1.4f, z - 1.3f), new Vector3(0.02f, 0.8f, 1.1f), matVidrio);
        Pieza(g, "Techo caseta", new Vector3(EST_ENTRADA0 - 2.0f, 2.45f, z - 1.3f), new Vector3(2.1f, 0.1f, 1.9f), matCalamina);
    }

    // Galería techada sobre la acera: postes metálicos y techo de calamina a dos aguas, con bancas debajo.
    void Galeria(Transform g, float x0, float x1)
    {
        float zc = (EST_Z_REJA + EST_Z_CALLE) / 2f + 0.15f, ancho = 2.6f, alero = 2.6f, cumbre = 3.1f;
        for (float x = x0; x <= x1 + 0.01f; x += 4f)
            foreach (float s in new[] { -1f, 1f })
                Pieza(g, "Poste galería", new Vector3(x, alero / 2f + 0.15f, zc + s * (ancho / 2f - 0.2f)), new Vector3(0.1f, alero, 0.1f), matMetal);
        float pendiente = Mathf.Atan2(cumbre - alero, ancho / 2f) * Mathf.Rad2Deg;
        float anchoFaldon = Mathf.Sqrt((ancho / 2f) * (ancho / 2f) + (cumbre - alero) * (cumbre - alero)) + 0.2f;
        foreach (float s in new[] { -1f, 1f })
            Pieza(g, "Faldón", new Vector3((x0 + x1) / 2f, (alero + cumbre) / 2f + 0.15f, zc + s * ancho / 4f),
                  new Vector3(x1 - x0 + 0.6f, 0.04f, anchoFaldon), matCalamina, Quaternion.Euler(s * pendiente, 0f, 0f));
        Pieza(g, "Cumbrera", new Vector3((x0 + x1) / 2f, cumbre + 0.17f, zc), new Vector3(x1 - x0 + 0.6f, 0.08f, 0.15f), matMetal);
        for (float x = x0 + 2f; x < x1 - 1f; x += 8f)
            Banca(g, new Vector3(x, 0.15f, zc + ancho / 2f - 0.6f), 180f, 2.0f);
    }

    // Poste de luz con brazo hacia el estacionamiento y luminaria encendida.
    void PosteLuz(Transform g, Vector3 pos)
    {
        Transform t = Mueble(g, "Poste de luz", pos, 0f);
        Pieza(t, "Poste", new Vector3(0f, 3.25f, 0f), new Vector3(0.14f, 6.5f, 0.14f), matMetal);
        Pieza(t, "Brazo", new Vector3(0f, 6.4f, -0.8f), new Vector3(0.08f, 0.08f, 1.6f), matMetal);
        Pieza(t, "Luminaria", new Vector3(0f, 6.32f, -1.5f), new Vector3(0.35f, 0.1f, 0.6f), matLuzCalle);
    }

    // Jardinera con cordón amarillo, pasto, arbustos y un árbol.
    void Jardinera(Transform g, Vector3 pos, Vector2 tam)
    {
        Transform t = Mueble(g, "Jardinera", pos, 0f);
        Pieza(t, "Cordón", new Vector3(0f, 0.15f, 0f), new Vector3(tam.x, 0.3f, tam.y), matAmarillo);
        Pieza(t, "Tierra", new Vector3(0f, 0.31f, 0f), new Vector3(tam.x - 0.2f, 0.04f, tam.y - 0.2f), matPlanta);
        Esfera(t, "Arbusto", new Vector3(-tam.x / 4f, 0.65f, 0f), 0.9f, matCopa);
        Esfera(t, "Arbusto", new Vector3(tam.x / 4f, 0.6f, 0.2f), 0.8f, matPlanta);
        Arbol(t, new Vector3(0f, 0.3f, -0.2f), 0.7f);
    }

    // Árbol: tronco y copa de varias esferas.
    void Arbol(Transform g, Vector3 pos, float escala)
    {
        Transform t = Mueble(g, "Árbol", pos, (pos.x * 37f) % 360f);
        float h = 4.5f * escala;
        Pieza(t, "Tronco", new Vector3(0f, h / 2f, 0f), new Vector3(0.35f, h, 0.35f) * Mathf.Max(escala, 0.7f), matTronco);
        Esfera(t, "Copa", new Vector3(0f, h + 0.8f * escala, 0f), 4.2f * escala, matCopa);
        Esfera(t, "Copa", new Vector3(1.3f * escala, h + 0.2f * escala, 0.6f * escala), 3.0f * escala, matPlanta);
        Esfera(t, "Copa", new Vector3(-1.1f * escala, h + 0.4f * escala, -0.8f * escala), 3.2f * escala, matCopa);
    }

    void Esfera(Transform padre, string nombre, Vector3 centro, float diametro, Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = nombre;
        go.transform.SetParent(padre, false);
        go.transform.localPosition = centro;
        go.transform.localScale = Vector3.one * diametro;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        Collider c = go.GetComponent<Collider>();
        if (c != null)
        {
            if (Application.isPlaying) Destroy(c);
            else DestroyImmediate(c);
        }
    }
}
