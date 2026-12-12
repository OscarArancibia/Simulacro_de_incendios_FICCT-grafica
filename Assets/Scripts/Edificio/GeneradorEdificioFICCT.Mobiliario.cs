using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

// Mobiliario de la planta baja (sillas, computadoras, sofás, TV, pizarras, estantes, bancas...).
// Menú del componente > "Generar solo mobiliario" (también lo hace "Generar edificio").
// Todo queda bajo "Mobiliario_PB", con un grupo por ambiente; se puede deshacer con Ctrl+Z.
//
// Coordenadas en metros, relativas a "Edificio FICCT" (las mismas de DistribucionPB y PuertasPB).
// Giro de cada mueble: hacia dónde mira su frente (quien se sienta mira hacia ahí).
//   0 = +Z, 90 = +X, 180 = -Z, 270 = -X.
// Un mueble pegado a una pared mira hacia dentro del ambiente.
public partial class GeneradorEdificioFICCT
{
    const string NOMBRE_MOBILIARIO = "Mobiliario_PB";

    Material matTela, matCuero, matMaderaMueble, matPorcelana, matEspejo, matPlanta, matMaceta, matPizarra, matMetal;
    Material[] matLibros;

    void CrearMaterialesMobiliario()
    {
        matTela = CrearMaterial(new Color(0.20f, 0.30f, 0.42f));
        matCuero = CrearMaterial(new Color(0.45f, 0.28f, 0.18f));
        matMaderaMueble = CrearMaterial(new Color(0.55f, 0.38f, 0.22f));
        matPorcelana = CrearMaterial(new Color(0.96f, 0.96f, 0.97f));
        matEspejo = CrearMaterial(new Color(0.72f, 0.84f, 0.90f));
        matPlanta = CrearMaterial(new Color(0.18f, 0.50f, 0.22f));
        matMaceta = CrearMaterial(new Color(0.60f, 0.30f, 0.18f));
        matPizarra = CrearMaterial(new Color(0.97f, 0.97f, 0.97f));
        matMetal = CrearMaterial(new Color(0.60f, 0.62f, 0.65f));
        matLibros = new[]
        {
            CrearMaterial(new Color(0.65f, 0.15f, 0.15f)),
            CrearMaterial(new Color(0.15f, 0.30f, 0.60f)),
            CrearMaterial(new Color(0.20f, 0.50f, 0.25f)),
            CrearMaterial(new Color(0.85f, 0.65f, 0.20f)),
        };
    }

    [ContextMenu("Generar solo mobiliario")]
    public void GenerarSoloMobiliario()
    {
        ConstruirMobiliarioPB();
    }

    void ConstruirMobiliarioPB()
    {
        if (matBarandilla == null) CrearMateriales();
        CrearMaterialesMobiliario();

        Transform viejo = transform.Find(NOMBRE_MOBILIARIO);
        if (viejo != null) BorrarObjeto(viejo.gameObject);

        GameObject raiz = new GameObject(NOMBRE_MOBILIARIO);
        raiz.transform.SetParent(transform, false);
#if UNITY_EDITOR
        if (!Application.isPlaying) Undo.RegisterCreatedObjectUndo(raiz, "Generar mobiliario");
#endif
        Transform r = raiz.transform;

        AmbienteCIInformatica(Ambiente(r, "C.I. de Informática"));
        AmbienteCIRedes(Ambiente(r, "C.I. de Redes"));
        AmbienteCISistemas(Ambiente(r, "C.I. de Sistemas"));
        AmbienteBiblioteca(Ambiente(r, "Biblioteca"));
        AmbienteSalaDescanso(Ambiente(r, "Sala de descanso info"));
        AmbienteKiosco(Ambiente(r, "Kiosco"));
        AmbienteCajas(Ambiente(r, "Cajas de la facultad"));
        AmbienteSalaProfesores(Ambiente(r, "Sala de profesores"));
        AmbienteBanoMujeres(Ambiente(r, "Baño mujeres"));
        AmbienteBanoHombres(Ambiente(r, "Baño hombres"));
        AmbienteBancasHall(Ambiente(r, "Bancas del hall"));
    }

    Transform Ambiente(Transform raiz, string nombre)
    {
        GameObject go = new GameObject(nombre);
        go.transform.SetParent(raiz, false);
        return go.transform;
    }

    // ------------------------------------------------------------------ Ambientes

    // Centros internos: recepción con PC, zona de descanso con sofás y TV, mesa de estudio y pizarra.
    // C.I. de Informática: x 9.5..14.15, z 0.1..9.0. Puerta en la pared oeste (z 4.1..5.1).
    void AmbienteCIInformatica(Transform a)
    {
        ZonaSofasTV(a, 11.8f, 0.1f, 9.5f, 14.15f);
        MesaEstudio(a, 12.3f, 5.4f);
        PuestoPC(a, new Vector3(11.8f, 0f, 8.1f), 180f);                 // recepción, de espaldas a la pared norte
        Pizarra(a, new Vector3(9.5f, 0f, 7.0f), 90f, 1.8f);
        Planta(a, new Vector3(13.7f, 0f, 8.55f));
        Planta(a, new Vector3(9.95f, 0f, 3.5f));
    }

    // C.I. de Redes: x 9.5..14.15, z 9.2..17.6. Puerta en la pared norte (x 11.3..12.3).
    void AmbienteCIRedes(Transform a)
    {
        ZonaSofasTV(a, 11.8f, 9.2f, 9.5f, 14.15f);
        MesaEstudio(a, 11.0f, 14.3f);
        PuestoPC(a, new Vector3(13.2f, 0f, 15.4f), 270f);                // recepción, de espaldas a la pared este
        Pizarra(a, new Vector3(9.5f, 0f, 15.9f), 90f, 1.6f);
        Planta(a, new Vector3(9.95f, 0f, 17.15f));
    }

    // C.I. de Sistemas: x 21.55..25.3, z 0.1..9.14. Puerta en la pared este (z 8.14..9.1).
    void AmbienteCISistemas(Transform a)
    {
        ZonaSofasTV(a, 23.4f, 0.1f, 21.55f, 25.3f, 2.0f, 1.4f);
        MesaEstudio(a, 23.4f, 5.3f);
        PuestoPC(a, new Vector3(22.45f, 0f, 7.6f), 90f);                 // recepción, de espaldas a la pared oeste
        Planta(a, new Vector3(24.85f, 0f, 6.6f));
    }

    // Biblioteca: x 14.35..21.35, z 0.1..17.6. Puerta en la pared norte (x 17.35..18.35).
    void AmbienteBiblioteca(Transform a)
    {
        foreach (float z in new[] { 2.6f, 7.0f, 11.4f })
        {
            Estante(a, new Vector3(14.55f, 0f, z), 90f, 4.0f);
            Estante(a, new Vector3(21.15f, 0f, z), 270f, 4.0f);
        }
        Estante(a, new Vector3(17.85f, 0f, 0.3f), 0f, 5.6f);

        foreach (float z in new[] { 4.0f, 7.6f, 11.2f })
        {
            Mesa(a, new Vector3(17.85f, 0f, z), 0f, 1.0f, 2.0f, 0.75f, matMaderaMueble);
            foreach (float dz in new[] { -0.6f, 0f, 0.6f })
            {
                Silla(a, new Vector3(17.1f, 0f, z + dz), 90f);
                Silla(a, new Vector3(18.6f, 0f, z + dz), 270f);
            }
        }

        PuestoPC(a, new Vector3(20.1f, 0f, 15.4f), 270f);                 // mostrador de préstamo
        PuestoPC(a, new Vector3(14.65f, 0f, 14.6f), 270f);                // PCs de consulta contra la pared oeste
        PuestoPC(a, new Vector3(14.65f, 0f, 16.0f), 270f);
        Planta(a, new Vector3(20.9f, 0f, 17.15f));
    }

    // Sala de descanso info: x 6.1..9.3, z 0.1..13.8. Puerta en la pared oeste (z 6.5..7.5).
    void AmbienteSalaDescanso(Transform a)
    {
        TV(a, new Vector3(9.1f, 0f, 2.8f), 270f);
        Sofa(a, new Vector3(6.55f, 0f, 2.8f), 90f, 2.2f, matTela);
        Sofa(a, new Vector3(7.7f, 0f, 0.55f), 0f, 1.6f, matTela);
        Mesa(a, new Vector3(7.75f, 0f, 2.8f), 0f, 0.55f, 1.0f, 0.42f, matMaderaMueble);

        foreach (float z in new[] { 9.8f, 12.0f })
        {
            Mesa(a, new Vector3(7.7f, 0f, z), 0f, 0.8f, 0.8f, 0.75f, matMueble);
            Silla(a, new Vector3(7.05f, 0f, z), 90f);
            Silla(a, new Vector3(8.35f, 0f, z), 270f);
        }

        // Máquina expendedora contra la pared este.
        Transform m = Mueble(a, "Máquina expendedora", new Vector3(8.9f, 0f, 13.35f), 270f);
        Pieza(m, "Cuerpo", new Vector3(0f, 0.9f, 0f), new Vector3(0.9f, 1.8f, 0.8f), matNaranja);
        Pieza(m, "Vitrina", new Vector3(-0.1f, 1.15f, 0.41f), new Vector3(0.55f, 0.9f, 0.02f), matVentana);
        Planta(a, new Vector3(6.55f, 0f, 13.35f));
    }

    // Kiosco: x 6.1..9.3, z 14.0..17.6. Puerta en la pared oeste (z 15.3..16.3).
    void AmbienteKiosco(Transform a)
    {
        Mostrador(a, new Vector3(7.8f, 0f, 15.8f), 270f, 2.0f);
        Pieza(a, "Caja registradora", new Vector3(7.8f, 1.19f, 15.1f), new Vector3(0.3f, 0.2f, 0.3f), matOscuro);
        Estante(a, new Vector3(9.1f, 0f, 16.4f), 270f, 2.2f, 1.8f);

        Transform f = Mueble(a, "Refrigerador", new Vector3(8.95f, 0f, 14.4f), 270f);
        Pieza(f, "Cuerpo", new Vector3(0f, 0.95f, 0f), new Vector3(0.7f, 1.9f, 0.6f), matMueble);
        Pieza(f, "Puerta vidrio", new Vector3(0f, 1.0f, 0.31f), new Vector3(0.6f, 1.6f, 0.02f), matVentana);
    }

    // Cajas de la facultad: x 21.55..25.3, z 9.34..17.6. Puerta en la pared norte (x 22.9..23.9).
    // Ventanillas al medio: los cajeros (al sur) atienden hacia la puerta (al norte).
    void AmbienteCajas(Transform a)
    {
        PuestoPC(a, new Vector3(22.3f, 0f, 12.6f), 0f);
        PuestoPC(a, new Vector3(23.7f, 0f, 12.6f), 0f);
        Pieza(a, "Ventanilla", new Vector3(23.0f, 0.55f, 12.95f), new Vector3(2.9f, 1.1f, 0.08f), matMaderaMueble);
        Pieza(a, "Vidrio ventanilla", new Vector3(23.0f, 1.55f, 12.95f), new Vector3(2.9f, 0.9f, 0.03f), matVentana);

        Transform ar = Mueble(a, "Archivero", new Vector3(24.6f, 0f, 9.64f), 0f);
        Pieza(ar, "Cuerpo", new Vector3(0f, 0.65f, 0f), new Vector3(0.5f, 1.3f, 0.6f), matMetal);

        foreach (float z in new[] { 14.4f, 14.95f, 15.5f, 16.05f })
            Silla(a, new Vector3(21.9f, 0f, z), 90f);                     // sillas de espera
        Planta(a, new Vector3(24.85f, 0f, 17.15f));
    }

    // Sala de profesores: x 35.6..44.75, z 0.1..8.1. Puerta en la pared oeste (z 7.1..8.1).
    void AmbienteSalaProfesores(Transform a)
    {
        Mesa(a, new Vector3(40.2f, 0f, 4.4f), 0f, 3.2f, 1.2f, 0.75f, matMaderaMueble);
        foreach (float x in new[] { 39.0f, 39.8f, 40.6f, 41.4f })
        {
            Silla(a, new Vector3(x, 0f, 5.25f), 180f);
            Silla(a, new Vector3(x, 0f, 3.55f), 0f);
        }
        Silla(a, new Vector3(38.25f, 0f, 4.4f), 90f);
        Silla(a, new Vector3(42.15f, 0f, 4.4f), 270f);

        foreach (float x in new[] { 37.2f, 38.8f, 41.6f, 43.2f })
            PuestoPC(a, new Vector3(x, 0f, 0.4f), 180f);                  // escritorios contra la pared sur

        Pizarra(a, new Vector3(40.2f, 0f, 8.1f), 180f, 2.4f);
        Sofa(a, new Vector3(44.3f, 0f, 6.6f), 270f, 2.0f, matCuero);
        Planta(a, new Vector3(36.05f, 0f, 6.4f));
    }

    // Baño mujeres: x 0.1..3.0, z 0.1..6.4. Puerta en la pared norte (x 1.05..2.05).
    void AmbienteBanoMujeres(Transform a)
    {
        Cubiculos(a, new Vector3(1.55f, 0f, 0.1f), 0f, 2.9f, 3, 1.5f);
        Lavamanos(a, new Vector3(2.75f, 0f, 3.4f), 270f, 2.0f, 2);
    }

    // Baño hombres: x 0.1..3.0, z 12.2..17.6. Puerta en la pared sur (x 1.05..2.05).
    void AmbienteBanoHombres(Transform a)
    {
        Cubiculos(a, new Vector3(1.55f, 0f, 17.6f), 180f, 2.9f, 3, 1.5f);
        Lavamanos(a, new Vector3(2.75f, 0f, 14.9f), 270f, 2.0f, 2);
    }

    // Bancas largas de madera del hall (posiciones marcadas en el boceto del usuario).
    // Tres en fila junto a la entrada, alineadas y con la misma separación; una cuarta donde iba la oficina.
    void AmbienteBancasHall(Transform a)
    {
        const float LARGO = 7.0f;
        foreach (float x in new[] { 41.0f, 44.65f, 48.3f })
            BancaDoble(a, new Vector3(x, 0f, 20.4f), 90f, LARGO);
        BancaDoble(a, new Vector3(48.3f, 0f, 5.5f), 90f, LARGO);
    }

    // ------------------------------------------------------------------ Conjuntos

    // TV en la pared sur del ambiente (zSur = cara interior), sofá enfrente y dos sofás a los lados.
    void ZonaSofasTV(Transform a, float xCentro, float zSur, float xOeste, float xEste, float largoSofa = 2.2f, float largoLateral = 1.6f)
    {
        TV(a, new Vector3(xCentro, 0f, zSur + 0.2f), 0f);
        Mesa(a, new Vector3(xCentro, 0f, zSur + 1.5f), 0f, 1.0f, 0.55f, 0.42f, matMaderaMueble);
        Sofa(a, new Vector3(xCentro, 0f, zSur + 2.8f), 180f, largoSofa, matTela);
        Sofa(a, new Vector3(xOeste + 0.45f, 0f, zSur + 1.5f), 90f, largoLateral, matTela);
        Sofa(a, new Vector3(xEste - 0.45f, 0f, zSur + 1.5f), 270f, largoLateral, matTela);
    }

    // Mesa de estudio de 0.8 x 1.6 m (larga en Z) con dos sillas por lado.
    void MesaEstudio(Transform a, float x, float z)
    {
        Mesa(a, new Vector3(x, 0f, z), 0f, 0.8f, 1.6f, 0.75f, matMueble);
        foreach (float dz in new[] { -0.4f, 0.4f })
        {
            Silla(a, new Vector3(x - 0.65f, 0f, z + dz), 90f);
            Silla(a, new Vector3(x + 0.65f, 0f, z + dz), 270f);
        }
    }

    // ------------------------------------------------------------------ Muebles

    // Contenedor de un mueble: su origen está en el piso y su frente mira hacia +Z local.
    Transform Mueble(Transform padre, string nombre, Vector3 pos, float giro)
    {
        GameObject go = new GameObject(nombre);
        go.transform.SetParent(padre, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.Euler(0f, giro, 0f);
        return go.transform;
    }

    void Silla(Transform padre, Vector3 pos, float giro)
    {
        Transform t = Mueble(padre, "Silla", pos, giro);
        Pieza(t, "Asiento", new Vector3(0f, 0.45f, 0f), new Vector3(0.44f, 0.05f, 0.44f), matSilla);
        Pieza(t, "Respaldo", new Vector3(0f, 0.72f, -0.2f), new Vector3(0.44f, 0.5f, 0.04f), matSilla);
        foreach (float x in new[] { -0.19f, 0.19f })
            foreach (float z in new[] { -0.19f, 0.19f })
                Pieza(t, "Pata", new Vector3(x, 0.215f, z), new Vector3(0.03f, 0.43f, 0.03f), matMetal);
    }

    // Mesa: 'ancho' en X local, 'prof' en Z local.
    void Mesa(Transform padre, Vector3 pos, float giro, float ancho, float prof, float alto, Material tapa)
    {
        Transform t = Mueble(padre, "Mesa", pos, giro);
        Pieza(t, "Tablero", new Vector3(0f, alto - 0.02f, 0f), new Vector3(ancho, 0.04f, prof), tapa);
        float px = ancho / 2f - 0.05f, pz = prof / 2f - 0.05f;
        foreach (float x in new[] { -px, px })
            foreach (float z in new[] { -pz, pz })
                Pieza(t, "Pata", new Vector3(x, (alto - 0.04f) / 2f, z), new Vector3(0.04f, alto - 0.04f, 0.04f), matMetal);
    }

    // Escritorio con computadora y su silla. 'pos' es el centro del escritorio;
    // quien lo usa se sienta del lado -Z local y mira hacia 'giro'.
    void PuestoPC(Transform padre, Vector3 pos, float giro)
    {
        Transform t = Mueble(padre, "Escritorio con PC", pos, giro);
        Pieza(t, "Tablero", new Vector3(0f, 0.73f, 0f), new Vector3(1.2f, 0.04f, 0.6f), matMaderaMueble);
        Pieza(t, "Costado", new Vector3(-0.58f, 0.355f, 0f), new Vector3(0.04f, 0.71f, 0.58f), matMaderaMueble);
        Pieza(t, "Costado", new Vector3(0.58f, 0.355f, 0f), new Vector3(0.04f, 0.71f, 0.58f), matMaderaMueble);
        Pieza(t, "Monitor", new Vector3(0f, 1.0f, 0.15f), new Vector3(0.55f, 0.33f, 0.03f), matPantalla);
        Pieza(t, "Soporte monitor", new Vector3(0f, 0.83f, 0.18f), new Vector3(0.06f, 0.16f, 0.06f), matOscuro);
        Pieza(t, "Teclado", new Vector3(0f, 0.76f, -0.1f), new Vector3(0.45f, 0.02f, 0.15f), matOscuro);
        Pieza(t, "Mouse", new Vector3(0.32f, 0.76f, -0.1f), new Vector3(0.06f, 0.02f, 0.1f), matOscuro);
        Pieza(t, "CPU", new Vector3(0.4f, 0.22f, 0.05f), new Vector3(0.2f, 0.44f, 0.45f), matOscuro);
        Silla(t, new Vector3(0f, 0f, -0.6f), 0f);
    }

    // Sofá de 'largo' metros; quien se sienta mira hacia +Z local.
    void Sofa(Transform padre, Vector3 pos, float giro, float largo, Material tela)
    {
        Transform t = Mueble(padre, "Sofá", pos, giro);
        Pieza(t, "Base", new Vector3(0f, 0.21f, 0.05f), new Vector3(largo, 0.42f, 0.8f), tela);
        Pieza(t, "Respaldo", new Vector3(0f, 0.62f, -0.3f), new Vector3(largo, 0.45f, 0.2f), tela);
        foreach (float lado in new[] { -1f, 1f })
            Pieza(t, "Brazo", new Vector3(lado * (largo / 2f - 0.09f), 0.32f, 0.05f), new Vector3(0.18f, 0.64f, 0.8f), tela);
    }

    // TV sobre un mueble, pegado a la pared (detrás, -Z local). La pantalla mira hacia +Z local.
    void TV(Transform padre, Vector3 pos, float giro)
    {
        Transform t = Mueble(padre, "TV", pos, giro);
        Pieza(t, "Mueble TV", new Vector3(0f, 0.25f, 0f), new Vector3(1.6f, 0.5f, 0.4f), matMaderaMueble);
        Pieza(t, "Pantalla", new Vector3(0f, 1.35f, -0.12f), new Vector3(1.3f, 0.75f, 0.05f), matPantalla);
        Pieza(t, "Soporte pared", new Vector3(0f, 1.35f, -0.17f), new Vector3(0.3f, 0.3f, 0.05f), matOscuro);
    }

    // Pizarra blanca en la pared; 'pos' es la cara de la pared y la pizarra mira hacia +Z local.
    void Pizarra(Transform padre, Vector3 pos, float giro, float ancho)
    {
        Transform t = Mueble(padre, "Pizarra", pos, giro);
        Pieza(t, "Marco", new Vector3(0f, 1.5f, 0.11f), new Vector3(ancho + 0.08f, 1.18f, 0.02f), matMetal);
        Pieza(t, "Superficie", new Vector3(0f, 1.5f, 0.125f), new Vector3(ancho, 1.1f, 0.02f), matPizarra);
        Pieza(t, "Bandeja", new Vector3(0f, 0.93f, 0.16f), new Vector3(ancho, 0.03f, 0.08f), matMetal);
    }

    // Estante con libros. Fondo contra la pared (-Z local).
    void Estante(Transform padre, Vector3 pos, float giro, float largo, float alto = 2.0f)
    {
        const float PROF = 0.4f;
        Transform t = Mueble(padre, "Estante", pos, giro);
        Pieza(t, "Fondo", new Vector3(0f, alto / 2f, -PROF / 2f + 0.015f), new Vector3(largo, alto, 0.03f), matMaderaMueble);
        foreach (float lado in new[] { -1f, 1f })
            Pieza(t, "Lateral", new Vector3(lado * (largo / 2f - 0.02f), alto / 2f, 0f), new Vector3(0.04f, alto, PROF), matMaderaMueble);

        int niveles = Mathf.Max(3, Mathf.RoundToInt(alto / 0.4f));
        float sep = alto / niveles;
        for (int n = 0; n <= niveles; n++)
        {
            float y = Mathf.Min(n * sep, alto - 0.015f) + 0.015f;
            Pieza(t, "Repisa", new Vector3(0f, y, 0f), new Vector3(largo - 0.08f, 0.03f, PROF), matMaderaMueble);
            if (n == niveles) break;

            // Libros: bloques de colores en cada repisa.
            int bloques = Mathf.Max(2, Mathf.RoundToInt(largo / 0.9f));
            float anchoBloque = (largo - 0.12f) / bloques;
            for (int b = 0; b < bloques; b++)
            {
                float x = -largo / 2f + 0.06f + anchoBloque * (b + 0.5f);
                float altoLibro = sep * (0.6f + 0.1f * ((b + n) % 3));
                Pieza(t, "Libros", new Vector3(x, y + 0.015f + altoLibro / 2f, 0.02f),
                      new Vector3(anchoBloque - 0.06f, altoLibro, 0.26f), matLibros[(b + n) % matLibros.Length]);
            }
        }
    }

    // Banca con respaldo; quien se sienta mira hacia +Z local.
    void Banca(Transform padre, Vector3 pos, float giro, float largo)
    {
        Transform t = Mueble(padre, "Banca", pos, giro);
        Pieza(t, "Asiento", new Vector3(0f, 0.45f, 0f), new Vector3(largo, 0.06f, 0.42f), matMaderaMueble);
        Pieza(t, "Respaldo", new Vector3(0f, 0.78f, -0.2f), new Vector3(largo, 0.3f, 0.04f), matMaderaMueble);
        foreach (float lado in new[] { -1f, 1f })
            Pieza(t, "Pata", new Vector3(lado * (largo / 2f - 0.15f), 0.21f, 0f), new Vector3(0.06f, 0.42f, 0.4f), matMetal);
    }

    // Banca larga de madera de dos caras: respaldo al centro y asientos a ambos lados. Largo en X local.
    void BancaDoble(Transform padre, Vector3 pos, float giro, float largo)
    {
        Transform t = Mueble(padre, "Banca de madera", pos, giro);
        foreach (float lado in new[] { -1f, 1f })
        {
            Pieza(t, "Asiento", new Vector3(0f, 0.45f, lado * 0.26f), new Vector3(largo, 0.06f, 0.42f), matMaderaMueble);
        }
        Pieza(t, "Respaldo", new Vector3(0f, 0.8f, 0f), new Vector3(largo, 0.64f, 0.06f), matMaderaMueble);
        int patas = Mathf.Max(2, Mathf.CeilToInt(largo / 1.8f) + 1);
        for (int i = 0; i < patas; i++)
        {
            float x = -largo / 2f + 0.15f + i * (largo - 0.3f) / (patas - 1);
            Pieza(t, "Pata", new Vector3(x, 0.21f, 0f), new Vector3(0.08f, 0.42f, 0.9f), matMaderaMueble);
        }
    }

    // Mostrador de atención; el cliente está del lado +Z local.
    void Mostrador(Transform padre, Vector3 pos, float giro, float largo)
    {
        Transform t = Mueble(padre, "Mostrador", pos, giro);
        Pieza(t, "Cuerpo", new Vector3(0f, 0.52f, 0f), new Vector3(largo, 1.04f, 0.6f), matMaderaMueble);
        Pieza(t, "Cubierta", new Vector3(0f, 1.06f, 0f), new Vector3(largo + 0.04f, 0.04f, 0.64f), matMueble);
    }

    void Planta(Transform padre, Vector3 pos)
    {
        Transform t = Mueble(padre, "Planta", pos, 0f);
        Pieza(t, "Maceta", new Vector3(0f, 0.225f, 0f), new Vector3(0.4f, 0.45f, 0.4f), matMaceta);
        Pieza(t, "Follaje", new Vector3(0f, 0.85f, 0f), new Vector3(0.55f, 0.8f, 0.55f), matPlanta, Quaternion.Euler(0f, 45f, 0f));
    }

    // Fila de cubículos con inodoro, contra una pared. 'pos' = centro de la cara de la pared; miran hacia +Z local.
    void Cubiculos(Transform padre, Vector3 pos, float giro, float ancho, int cantidad, float prof)
    {
        Transform t = Mueble(padre, "Cubículos", pos, giro);
        float w = ancho / cantidad;
        float x0 = -ancho / 2f;
        for (int i = 0; i < cantidad; i++)
        {
            float cx = x0 + w * (i + 0.5f);
            if (i > 0)
                Pieza(t, "Divisor", new Vector3(x0 + w * i, 1.05f, prof / 2f), new Vector3(0.04f, 1.8f, prof), matMueble);
            // Frente con vano de entrada al centro.
            foreach (float lado in new[] { -1f, 1f })
                Pieza(t, "Frente", new Vector3(cx + lado * (w / 2f - 0.12f), 1.05f, prof), new Vector3(0.24f, 1.8f, 0.04f), matMueble);
            // Inodoro mirando hacia la entrada del cubículo.
            Pieza(t, "Inodoro", new Vector3(cx, 0.2f, 0.45f), new Vector3(0.38f, 0.4f, 0.55f), matPorcelana);
            Pieza(t, "Tanque", new Vector3(cx, 0.6f, 0.12f), new Vector3(0.42f, 0.4f, 0.18f), matPorcelana);
        }
    }

    // Mesón con lavamanos y espejo, contra la pared (-Z local).
    void Lavamanos(Transform padre, Vector3 pos, float giro, float largo, int cantidad)
    {
        Transform t = Mueble(padre, "Lavamanos", pos, giro);
        Pieza(t, "Mesón", new Vector3(0f, 0.425f, 0f), new Vector3(largo, 0.85f, 0.5f), matPorcelana);
        Pieza(t, "Espejo", new Vector3(0f, 1.6f, -0.23f), new Vector3(largo, 0.8f, 0.02f), matEspejo);
        float w = largo / cantidad;
        for (int i = 0; i < cantidad; i++)
        {
            float x = -largo / 2f + w * (i + 0.5f);
            Pieza(t, "Lavabo", new Vector3(x, 0.86f, 0.02f), new Vector3(0.42f, 0.02f, 0.32f), matOscuro);
            Pieza(t, "Grifo", new Vector3(x, 0.95f, -0.17f), new Vector3(0.04f, 0.16f, 0.04f), matMetal);
        }
    }
}
