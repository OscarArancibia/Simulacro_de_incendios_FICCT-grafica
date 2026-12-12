using System.Collections.Generic;
using UnityEngine;

// Mobiliario de los pisos 1 a 4. Se construye con cada piso ("Generar pisos 1 a 4") en Pisos/Piso N/Mobiliario.
// Dentro del piso todo va con y = 0 (el grupo del piso ya está a su altura).
// Aulas: pupitres, docente con PC, pizarra, pantalla, proyector y aire acondicionado; los alumnos miran al pasillo
//        (la pizarra va en esa pared) y las ventanas quedan a su espalda.
// Laboratorios (piso 4): puestos con computadora. Robótica: mesas de trabajo, taburetes, robots y estantes.
// Sala de descanso Redes (piso 3): sofás, TV, rack de red. Espacio común (pisos 1 y 2): mesas contra las paredes y bancas.
// Ambientes: escritorios con PC, mesa de reunión y archivero. Baños: cubículos y lavamanos.
// Balcón del piso 1: bancas largas de listones, mesas altas con bancas y murales.
// Giro de cada mueble: hacia dónde mira quien lo usa (0 = +Z, 90 = +X, 180 = -Z, 270 = -X).
public partial class GeneradorEdificioFICCT
{
    Material[] matBasureros;

    void MobiliarioPiso(Transform m, List<SalaPiso> salas, int n)
    {
        if (matMaderaMueble == null) CrearMaterialesMobiliario();
        if (matBasureros == null || matBasureros.Length < 3)
        {
            matBasureros = new[]
            {
                CrearMaterial(new Color(0.15f, 0.55f, 0.25f)),   // verde
                CrearMaterial(new Color(0.15f, 0.35f, 0.70f)),   // azul
                CrearMaterial(new Color(0.90f, 0.75f, 0.15f)),   // amarillo
            };
        }

        foreach (SalaPiso s in salas)
        {
            Transform a = Grupo(m, s.nombre);
            switch (s.tipo)
            {
                case TipoSala.Aula: AulaPiso(a, s, false); break;
                case TipoSala.Laboratorio: AulaPiso(a, s, true); break;
                case TipoSala.EspacioComun: EspacioComunP1(a, 0f); break;
                case TipoSala.DescansoRedes: SalaDescansoRedes(a); break;
                case TipoSala.Robotica: LaboratorioRobotica(a); break;
                case TipoSala.Oficina: AmbienteOficina(a, s); break;
                case TipoSala.Reuniones: SalaReuniones(a, s); break;
                case TipoSala.Auditorio: Auditorio(a, s); break;
                case TipoSala.Bano: BanoPiso(a, s); break;
            }
        }
        BasurerosPiso(Grupo(m, "Basureros pasillo"), n);
        LucesPiso(Grupo(m, "Luminarias"), salas, n);
        if (n == 2 || n == 3) VestibuloBloque(Grupo(m, n == 2 ? "Espera direcciones" : "Recepción decanato"), n);
        if (n == 1) MobiliarioBalcon(Grupo(m, "Balcón"));
    }

    // ------------------------------------------------------------------ Aulas y laboratorios

    void AulaPiso(Transform a, SalaPiso s, bool lab)
    {
        float xa = s.x0 + 0.1f, xb = s.x1 - 0.1f, w = xb - xa, mid = (xa + xb) / 2f;
        float dir = s.norte ? 1f : -1f;                         // del pasillo hacia el fondo del aula
        float zh = s.zPasillo + dir * 0.1f;                     // cara interior de la pared del pasillo
        float zf = (s.norte ? P1_ZF : 0f) - dir * 0.1f;         // cara interior de la fachada
        float giroAlumno = s.norte ? 180f : 0f;                 // miran hacia el pasillo (pizarra)
        float giroPizarra = s.norte ? 0f : 180f;                // la pizarra mira hacia dentro

        // Pizarra y pantalla en la pared del pasillo, corridas para dejar libre la puerta doble (cerca de la punta este).
        float libre1 = s.puertas.Length > 0 ? s.puertas[0] - PUERTA_AULA / 2f - 0.25f : xb - 0.2f;
        float xPiz = (xa + 0.2f + libre1) / 2f;
        float anchoPiz = Mathf.Min(3.0f, libre1 - xa - 0.6f);
        Pizarra(a, new Vector3(xPiz, 0f, zh), giroPizarra, anchoPiz);
        PantallaProyeccion(a, new Vector3(xPiz, 0f, zh), giroPizarra, Mathf.Max(1.2f, anchoPiz - 0.6f));
        float profundidad = Mathf.Abs(zf - zh);
        Proyector(a, new Vector3(xPiz, ALTURA_PARED, zh + dir * profundidad * 0.45f), s.norte ? 180f : 0f);
        AireAcondicionado(a, new Vector3(xa, 2.6f, (zh + zf) / 2f), 90f);

        // Docente frente a la pizarra, fuera de la zona donde abren las puertas.
        float xd = LibreDePuertas(xPiz, 1.3f, s.puertas, xa + 0.8f, xb - 0.8f);
        PuestoPC(a, new Vector3(xd, 0f, zh + dir * 1.5f), giroPizarra);

        // Filas de alumnos desde 2.7 m de la pizarra hasta 0.7 m de la fachada, con pasillo al medio.
        float paso = lab ? 1.5f : 1.0f;
        float col = lab ? 1.0f : 0.75f;
        float mitad = (w - 1.0f - 0.9f) / 2f;                   // ancho útil de cada mitad
        int porLado = Mathf.Max(1, Mathf.FloorToInt(mitad / col));
        float z0 = zh + dir * 2.7f;
        for (float z = z0; dir > 0 ? z <= zf - 0.75f : z >= zf + 0.75f; z += dir * paso)
        {
            for (int i = 0; i < porLado; i++)
            {
                float xi = xa + 0.5f + col * (i + 0.5f);
                float xd2 = xb - 0.5f - col * (i + 0.5f);
                if (lab)
                {
                    PuestoLab(a, new Vector3(xi, 0f, z), giroAlumno);
                    PuestoLab(a, new Vector3(xd2, 0f, z), giroAlumno);
                }
                else
                {
                    Pupitre(a, new Vector3(xi, 0f, z), giroAlumno);
                    Pupitre(a, new Vector3(xd2, 0f, z), giroAlumno);
                }
            }
        }
    }

    // Corre un mueble de 'ancho' metros a lo largo de X para que no tape la zona de apertura de ninguna puerta.
    static float LibreDePuertas(float x, float ancho, float[] puertas, float min, float max)
    {
        float[] candidatos = { x, x - 1.8f, x + 1.8f, x - 2.6f, x + 2.6f };
        foreach (float c in candidatos)
        {
            if (c - ancho / 2f < min || c + ancho / 2f > max) continue;
            bool libre = true;
            foreach (float p in puertas)
                if (Mathf.Abs(c - p) < ancho / 2f + PUERTA_AULA / 2f + 0.1f) libre = false;
            if (libre) return c;
        }
        return x;
    }

    // Puesto de laboratorio: mesa angosta con computadora y silla; el usuario mira hacia +Z local.
    void PuestoLab(Transform padre, Vector3 pos, float giro)
    {
        Transform t = Mueble(padre, "Puesto de laboratorio", pos, giro);
        Pieza(t, "Tablero", new Vector3(0f, 0.73f, 0.1f), new Vector3(0.9f, 0.04f, 0.6f), matMueble);
        foreach (float lado in new[] { -1f, 1f })
            Pieza(t, "Lateral", new Vector3(lado * 0.43f, 0.355f, 0.1f), new Vector3(0.04f, 0.71f, 0.56f), matMetal);
        Pieza(t, "Monitor", new Vector3(0f, 1.0f, 0.28f), new Vector3(0.52f, 0.32f, 0.03f), matPantalla);
        Pieza(t, "Soporte monitor", new Vector3(0f, 0.83f, 0.3f), new Vector3(0.06f, 0.16f, 0.06f), matOscuro);
        Pieza(t, "Teclado", new Vector3(0f, 0.76f, 0.0f), new Vector3(0.42f, 0.02f, 0.14f), matOscuro);
        Pieza(t, "CPU", new Vector3(0.3f, 0.22f, 0.15f), new Vector3(0.18f, 0.42f, 0.42f), matOscuro);
        Silla(t, new Vector3(0f, 0f, -0.5f), 0f);
    }

    // ------------------------------------------------------------------ Salas especiales

    // Sala de descanso de Redes (x 3.5..8.8, z 0.1..8.1; puerta en z 8.2 por x 7.3..8.3).
    void SalaDescansoRedes(Transform a)
    {
        TV(a, new Vector3(3.7f, 0f, 3.6f), 90f);
        Sofa(a, new Vector3(6.4f, 0f, 3.6f), 270f, 2.2f, matTela);
        Sofa(a, new Vector3(5.2f, 0f, 0.55f), 0f, 1.8f, matTela);
        Mesa(a, new Vector3(5.0f, 0f, 3.6f), 0f, 0.55f, 1.0f, 0.42f, matMaderaMueble);
        PuestoPC(a, new Vector3(8.4f, 0f, 5.6f), 90f);
        // Rack de red con switches.
        Transform r = Mueble(a, "Rack de red", new Vector3(8.4f, 0f, 1.0f), 270f);
        Pieza(r, "Gabinete", new Vector3(0f, 1.0f, 0f), new Vector3(0.6f, 2.0f, 0.6f), matPantalla);
        for (int i = 0; i < 6; i++)
            Pieza(r, "Switch", new Vector3(0f, 0.9f + i * 0.18f, 0.305f), new Vector3(0.48f, 0.08f, 0.01f), i % 2 == 0 ? matSilla : matBasureros[0]);
        Planta(a, new Vector3(3.9f, 0f, 7.6f));
    }

    // Laboratorio de robótica (x 3.5..8.8, z 0.1..8.1; puerta en z 8.2 por x 7.3..8.3).
    void LaboratorioRobotica(Transform a)
    {
        foreach (float z in new[] { 2.4f, 5.2f })
        {
            Mesa(a, new Vector3(5.4f, 0f, z), 0f, 1.8f, 0.9f, 0.9f, matMaderaMueble);
            foreach (float dx in new[] { -0.5f, 0.5f })
            {
                Taburete(a, new Vector3(5.4f + dx, 0f, z - 0.75f));
                Taburete(a, new Vector3(5.4f + dx, 0f, z + 0.75f));
            }
            Robot(a, new Vector3(5.0f, 0.9f, z));
            Pieza(a, "Kit electrónico", new Vector3(5.9f, 0.95f, z), new Vector3(0.4f, 0.1f, 0.3f), matBasureros[1]);
        }
        Estante(a, new Vector3(3.7f, 0f, 4.0f), 90f, 3.0f, 1.8f);
        PuestoPC(a, new Vector3(8.4f, 0f, 2.0f), 90f);
        PuestoPC(a, new Vector3(8.4f, 0f, 4.0f), 90f);
        Pizarra(a, new Vector3(5.0f, 0f, 8.1f), 180f, 2.2f);   // en la pared del pasillo, junto a la puerta
    }

    void Taburete(Transform padre, Vector3 pos)
    {
        Transform t = Mueble(padre, "Taburete", pos, 0f);
        Pieza(t, "Asiento", new Vector3(0f, 0.66f, 0f), new Vector3(0.34f, 0.05f, 0.34f), matSilla);
        Pieza(t, "Pata", new Vector3(0f, 0.32f, 0f), new Vector3(0.06f, 0.64f, 0.06f), matMetal);
        Pieza(t, "Base", new Vector3(0f, 0.02f, 0f), new Vector3(0.36f, 0.04f, 0.36f), matMetal);
    }

    // Robot de práctica: chasis, ruedas y sensor, sobre la mesa ('pos' = superficie de la mesa).
    void Robot(Transform padre, Vector3 pos)
    {
        Transform t = Mueble(padre, "Robot", pos, 30f);
        Pieza(t, "Chasis", new Vector3(0f, 0.08f, 0f), new Vector3(0.3f, 0.1f, 0.22f), matNaranja);
        foreach (float lado in new[] { -1f, 1f })
            Pieza(t, "Rueda", new Vector3(lado * 0.17f, 0.06f, 0f), new Vector3(0.04f, 0.12f, 0.12f), matPantalla);
        Pieza(t, "Sensor", new Vector3(0f, 0.16f, 0.1f), new Vector3(0.12f, 0.05f, 0.04f), matMetal);
    }

    // Ambiente / oficina: escritorios con PC contra la fachada, mesa de reunión al centro y archivero.
    void AmbienteOficina(Transform a, SalaPiso s)
    {
        float xa = s.x0 + 0.1f, xb = s.x1 - 0.1f;
        float dir = s.norte ? 1f : -1f;
        float zh = s.zPasillo + dir * 0.1f;
        float zf = (s.norte ? P1_ZF : 0f) - dir * 0.1f;
        float giroFachada = s.norte ? 0f : 180f;                 // mira hacia la ventana

        for (float x = xa + 1.0f; x <= xb - 1.0f; x += 2.2f)
            PuestoPC(a, new Vector3(x, 0f, zf - dir * 0.4f), giroFachada);

        float zc = (zh + zf) / 2f, xc = (xa + xb) / 2f;
        Mesa(a, new Vector3(xc, 0f, zc), 0f, 1.6f, 0.9f, 0.75f, matMaderaMueble);
        foreach (float dx in new[] { -0.4f, 0.4f })
        {
            Silla(a, new Vector3(xc + dx, 0f, zc - 0.7f), 0f);
            Silla(a, new Vector3(xc + dx, 0f, zc + 0.7f), 180f);
        }
        Transform ar = Mueble(a, "Archivero", new Vector3(xa + 0.35f, 0f, zh + dir * 1.6f), 90f);
        Pieza(ar, "Cuerpo", new Vector3(0f, 0.65f, 0f), new Vector3(0.6f, 1.3f, 0.5f), matMetal);
        Planta(a, new Vector3(xb - 0.35f, 0f, zc));
    }

    // Baños: tres cubículos contra la fachada y lavamanos contra la pared este (x 3.3).
    // Baños (como los del módulo): cubículos de paneles blancos contra el muro del 236, mesón de granito con
    // lavamanos y espejos contra la pared de enfrente, urinarios en el de hombres y paredes con azulejo blanco.
    void BanoPiso(Transform a, SalaPiso s)
    {
        float zIn = s.norte ? s.z0 + 0.1f : s.z1 - 0.1f;               // cara interior hacia el pasillo
        float zFa = s.norte ? P1_ZF - 0.1f : 0.1f;                       // cara interior de la fachada
        float dir = s.norte ? 1f : -1f;                                  // del pasillo hacia la fachada
        float zMid = (zIn + zFa) / 2f;

        // Cubículos contra el muro oeste (x = 0), mirando hacia el mesón.
        float zCub = zMid + dir * 0.9f;
        Cubiculos(a, new Vector3(0.1f, 0f, zCub), 90f, 5.2f, 4, 1.4f);
        foreach (float sgn in new[] { -1f, 1f })   // paneles de los extremos de la fila
            Pieza(a, "Panel cubículo", new Vector3(0.8f, 1.05f, zCub + sgn * 2.6f), new Vector3(1.4f, 1.8f, 0.04f), matMueble);
        // Mesón de granito con cuatro lavamanos y espejos (pared este, x = 3.3).
        MesonGranito(a, new Vector3(3.3f, 0f, zMid - dir * 0.6f), 270f, 3.6f, 4);
        // Urinarios (solo hombres), entre el mesón y la fachada.
        if (!s.norte)
            foreach (float z in new[] { zFa + 0.55f, zFa + 1.35f })
                Urinario(a, new Vector3(3.3f, 0f, z), 270f);
        Basurero(a, new Vector3(3.0f, 0f, zIn + dir * 0.5f), matBasureros[1]);

        // Azulejo blanco en las paredes (hasta 2.4 m; bajo la ventana alta en la fachada).
        Material az = MatAzulejo();
        float zA = Mathf.Min(zIn, zFa), zB = Mathf.Max(zIn, zFa);
        Pieza(a, "Azulejo", new Vector3(0.105f, 1.2f, (zA + zB) / 2f), new Vector3(0.01f, 2.4f, zB - zA), az);
        Pieza(a, "Azulejo", new Vector3(3.295f, 1.2f, (zA + zB) / 2f), new Vector3(0.01f, 2.4f, zB - zA), az);
        Pieza(a, "Azulejo", new Vector3(1.7f, 0.875f, zFa + dir * -0.005f), new Vector3(3.2f, 1.75f, 0.01f), az);
        foreach (float lado in new[] { -1f, 1f })   // a ambos lados de la puerta (x 1.2..2.2)
        {
            float xa = lado < 0 ? 0.1f : 2.25f, xb = lado < 0 ? 1.15f : 3.3f;
            Pieza(a, "Azulejo", new Vector3((xa + xb) / 2f, 1.2f, zIn - dir * -0.005f), new Vector3(xb - xa, 2.4f, 0.01f), az);
        }
    }

    // Mesón de granito flotante con lavamanos ovalados, grifos y un espejo sobre cada uno. Contra la pared (-Z local).
    void MesonGranito(Transform padre, Vector3 pos, float giro, float largo, int cantidad)
    {
        Transform t = Mueble(padre, "Mesón de granito", pos, giro);
        Pieza(t, "Mesón", new Vector3(0f, 0.84f, 0.28f), new Vector3(largo, 0.06f, 0.56f), MatGranito());
        Pieza(t, "Faldón", new Vector3(0f, 0.76f, 0.55f), new Vector3(largo, 0.12f, 0.03f), MatGranito());
        float w = largo / cantidad;
        for (int i = 0; i < cantidad; i++)
        {
            float x = -largo / 2f + w * (i + 0.5f);
            Pieza(t, "Lavabo", new Vector3(x, 0.875f, 0.3f), new Vector3(0.44f, 0.015f, 0.32f), matPorcelana);
            Pieza(t, "Grifo", new Vector3(x, 0.95f, 0.1f), new Vector3(0.04f, 0.14f, 0.04f), matMetal);
            Pieza(t, "Pico", new Vector3(x, 1.01f, 0.15f), new Vector3(0.03f, 0.03f, 0.1f), matMetal);
            Pieza(t, "Espejo", new Vector3(x, 1.6f, 0.012f), new Vector3(0.6f, 0.85f, 0.015f), matEspejo);
            Pieza(t, "Marco espejo", new Vector3(x, 1.6f, 0.006f), new Vector3(0.64f, 0.89f, 0.01f), matMetal);
            Pieza(t, "Desagüe", new Vector3(x, 0.55f, 0.2f), new Vector3(0.06f, 0.5f, 0.06f), matPorcelana);
        }
        foreach (float sgn in new[] { -1f, 1f })
            Pieza(t, "Ménsula", new Vector3(sgn * (largo / 2f - 0.2f), 0.65f, 0.2f), new Vector3(0.04f, 0.32f, 0.36f), matPorcelana);
    }

    // Urinario de pared con su pulsador. 'pos' = cara de la pared; mira hacia +Z local.
    void Urinario(Transform padre, Vector3 pos, float giro)
    {
        Transform t = Mueble(padre, "Urinario", pos, giro);
        Pieza(t, "Cuerpo", new Vector3(0f, 0.85f, 0.17f), new Vector3(0.38f, 0.62f, 0.34f), matPorcelana);
        Pieza(t, "Hueco", new Vector3(0f, 0.85f, 0.25f), new Vector3(0.26f, 0.46f, 0.2f), MatBlanco());
        Pieza(t, "Pulsador", new Vector3(0f, 1.32f, 0.01f), new Vector3(0.08f, 0.08f, 0.02f), matMetal);
    }

    // ------------------------------------------------------------------ Auditorio (piso 4)

    // Auditorio en el bloque de ingreso: filas de mesas blancas con canto azul mirando a la pantalla (pared este),
    // proyector colgado, cortinas azules en todas las ventanas, aires acondicionados y parlantes.
    void Auditorio(Transform a, SalaPiso s)
    {
        // Pantalla y pizarra en la pared del fondo (este).
        PantallaProyeccion(a, new Vector3(LARGO - 0.1f, 0f, 12.7f), 270f, 3.6f);
        Pizarra(a, new Vector3(LARGO - 0.1f, 0f, 12.7f), 270f, 3.0f);
        Proyector(a, new Vector3(53.5f, ALTURA_PARED, 12.7f), 90f);
        // Mesas en tres bloques con dos pasillos.
        foreach (float z in new[] { 2.2f, 3.7f, 5.2f, 6.7f, 10.7f, 12.2f, 13.7f, 15.2f, 19.0f, 20.5f, 22.0f, 23.5f })
            for (float x = 48.2f; x <= 59.6f; x += 1.45f)
                MesaAuditorio(a, new Vector3(x, 0f, z), 90f);
        // Cortinas azules en las tres fachadas.
        Cortina(a, false, 0.25f, X_BLOQUE + 0.4f, LARGO - 0.3f);
        Cortina(a, false, P1_ZF - 0.25f, X_BLOQUE + 0.4f, LARGO - 0.3f);
        Cortina(a, true, LARGO - 0.25f, 0.4f, 10.2f);
        Cortina(a, true, LARGO - 0.25f, 15.2f, 25.0f);
        // Aires acondicionados en la pared de entrada (oeste) y parlantes junto a la pantalla.
        foreach (float z in new[] { 4.0f, 21.0f })
            AireAcondicionado(a, new Vector3(X_BLOQUE + 0.1f, 2.6f, z), 90f);
        foreach (float z in new[] { 9.8f, 15.6f })
            Pieza(a, "Parlante", new Vector3(LARGO - 0.45f, 2.5f, z), new Vector3(0.3f, 0.5f, 0.3f), matPantalla);
        Basurero(a, new Vector3(X_BLOQUE + 0.4f, 0f, 9.4f), matBasureros[1]);
    }

    // Mesa de auditorio: tablero blanco con canto azul, patas grises y faldón al frente. Quien la usa mira hacia +Z local.
    void MesaAuditorio(Transform padre, Vector3 pos, float giro)
    {
        Transform t = Mueble(padre, "Mesa auditorio", pos, giro);
        const float ANCHO = 1.3f, PROF = 0.5f;
        Pieza(t, "Tablero", new Vector3(0f, 0.74f, 0f), new Vector3(ANCHO, 0.035f, PROF), MatBlanco());
        Pieza(t, "Canto", new Vector3(0f, 0.74f, 0f), new Vector3(ANCHO + 0.02f, 0.02f, PROF + 0.02f), MatAzulPlaca());
        Pieza(t, "Faldón", new Vector3(0f, 0.55f, PROF / 2f - 0.03f), new Vector3(ANCHO - 0.12f, 0.3f, 0.02f), matMetal);
        foreach (float x in new[] { -ANCHO / 2f + 0.06f, ANCHO / 2f - 0.06f })
        {
            Pieza(t, "Pata", new Vector3(x, 0.36f, 0f), new Vector3(0.05f, 0.72f, 0.05f), matMetal);
            Pieza(t, "Pie", new Vector3(x, 0.02f, 0f), new Vector3(0.06f, 0.04f, PROF - 0.04f), matMetal);
        }
    }

    // Cortina azul plisada a lo largo de una pared (paños alternados), con su riel arriba.
    void Cortina(Transform padre, bool vertical, float linea, float a, float b)
    {
        Transform t = Grupo(padre, "Cortina");
        Material azul = MatCortina();
        int paños = Mathf.Max(1, Mathf.RoundToInt((b - a) / 0.22f));
        float w = (b - a) / paños;
        for (int i = 0; i < paños; i++)
        {
            float u = a + w * (i + 0.5f);
            float off = (i % 2 == 0 ? 0.03f : -0.03f) * (linea < 1f ? 1f : -1f);
            Vector3 p = vertical ? new Vector3(linea + off, 1.7f, u) : new Vector3(u, 1.7f, linea + off);
            Vector3 tam = vertical ? new Vector3(0.02f, 2.9f, w + 0.01f) : new Vector3(w + 0.01f, 2.9f, 0.02f);
            Pieza(t, "Paño", p, tam, azul);
        }
        Vector3 rp = vertical ? new Vector3(linea, 3.18f, (a + b) / 2f) : new Vector3((a + b) / 2f, 3.18f, linea);
        Vector3 rt = vertical ? new Vector3(0.04f, 0.04f, b - a) : new Vector3(b - a, 0.04f, 0.04f);
        Pieza(t, "Riel", rp, rt, matMetal);
    }

    // Espacio común (interior x 3.5..8.8, z 0.1..8.2, abierto al pasillo):
    // mesas pegadas a la pared del baño (oeste) y a la del aula (este), una banca frente a cada mesa
    // y un banco largo al medio. La pared del fondo tiene ventanas.
    void EspacioComunP1(Transform a, float y)
    {
        Mesa(a, new Vector3(3.775f, y, 3.9f), 0f, 0.55f, 6.6f, 0.75f, matMaderaMueble);
        Mesa(a, new Vector3(8.525f, y, 3.9f), 0f, 0.55f, 6.6f, 0.75f, matMaderaMueble);
        BancaSimple(a, new Vector3(4.45f, y, 3.9f), 90f, 6.2f, 0.35f);
        BancaSimple(a, new Vector3(7.85f, y, 3.9f), 90f, 6.2f, 0.35f);
        BancaSimple(a, new Vector3(6.15f, y, 3.9f), 90f, 4.0f, 0.45f);        // banco del medio
    }

    // Basureros de reciclaje contra las paredes del pasillo, entre puertas.
    void BasurerosPiso(Transform a, int n)
    {
        List<Vector3> pos = new List<Vector3>
        {
            new Vector3(10.35f, 0f, AULA_ZN - 0.3f), new Vector3(20.9f, 0f, AULA_ZN - 0.3f), new Vector3(40.4f, 0f, 15.2f),
            new Vector3(29.6f, 0f, 16.6f),                                            // junto al ascensor
            new Vector3(16.4f, 0f, AULA_ZS + 0.3f), new Vector3(36.2f, 0f, 8.5f), new Vector3(43.8f, 0f, 8.5f),
            new Vector3(0.35f, 0f, AULA_ZN - 0.3f),                                   // fondo del pasillo oeste, junto a la salida de emergencia
        };
        if (n == 2 || n == 3) pos.Add(new Vector3(LARGO - 0.45f, 0f, 9.0f));          // fin del pasillo este
        for (int i = 0; i < pos.Count; i++)
            Basurero(a, pos[i], matBasureros[(i + n) % matBasureros.Length]);
    }

    // ------------------------------------------------------------------ Balcón del piso 1

    // Bloque de ingreso del piso 1 (x 44.85..62.4): bancas largas de listones mirando hacia afuera,
    // mesas altas con bancas, murales de circuitos en las paredes. Libre el eje de la puerta de vidrio (z 9.5..14.2).
    void MobiliarioBalcon(Transform a)
    {
        foreach (float zc in new[] { 4.6f, 20.6f })
        {
            BancaListones(a, new Vector3(60.4f, 0f, zc), 90f, 4.6f, 0.45f);
            BancaListones(a, new Vector3(58.2f, 0f, zc), 90f, 4.6f, 0.45f);
            // Mesa alta con bancas altas a ambos lados.
            Mesa(a, new Vector3(50.8f, 0f, zc), 0f, 0.8f, 3.2f, 0.9f, matMaderaMueble);
            BancaListones(a, new Vector3(50.0f, 0f, zc), 90f, 3.2f, 0.6f);
            BancaListones(a, new Vector3(51.6f, 0f, zc), 90f, 3.2f, 0.6f);
        }
        Mural(a, new Vector3(X_BLOQUE + 0.1f, 0f, 4.1f), 90f, 3.4f, matBasureros[0]);
        Mural(a, new Vector3(X_BLOQUE + 0.1f, 0f, 20.6f), 90f, 3.4f, matBasureros[1]);
        Basurero(a, new Vector3(46.0f, 0f, 9.2f), matBasureros[2]);
        Planta(a, new Vector3(45.5f, 0f, 14.9f));
    }

    // Banca de listones de madera sobre marcos de acero en U (como las del balcón). Largo en X local.
    void BancaListones(Transform padre, Vector3 pos, float giro, float largo, float alto)
    {
        Transform t = Mueble(padre, "Banca de listones", pos, giro);
        const int LISTONES = 4;
        for (int i = 0; i < LISTONES; i++)
            Pieza(t, "Listón", new Vector3(0f, alto, -0.18f + i * 0.12f), new Vector3(largo, 0.04f, 0.09f), matMaderaMueble);
        int marcos = Mathf.Max(2, Mathf.CeilToInt(largo / 1.6f) + 1);
        for (int i = 0; i < marcos; i++)
        {
            float x = -largo / 2f + 0.15f + i * (largo - 0.3f) / (marcos - 1);
            foreach (float z in new[] { -0.2f, 0.2f })
                Pieza(t, "Marco", new Vector3(x, (alto - 0.02f) / 2f, z), new Vector3(0.04f, alto - 0.02f, 0.04f), matMetal);
            Pieza(t, "Marco", new Vector3(x, alto - 0.03f, 0f), new Vector3(0.04f, 0.03f, 0.44f), matMetal);
            Pieza(t, "Marco", new Vector3(x, 0.02f, 0f), new Vector3(0.04f, 0.03f, 0.44f), matMetal);
        }
    }

    // Mural de circuitos: tablero oscuro con pistas de color. 'pos' = cara de la pared.
    void Mural(Transform padre, Vector3 pos, float giro, float ancho, Material color)
    {
        Transform t = Mueble(padre, "Mural", pos, giro);
        Pieza(t, "Tablero", new Vector3(0f, 1.9f, 0.02f), new Vector3(ancho, 1.6f, 0.03f), matPantalla);
        for (int i = 0; i < 9; i++)
        {
            float x = -ancho / 2f + 0.25f + (ancho - 0.5f) * ((i * 37) % 100) / 100f;
            float y = 1.3f + 1.2f * ((i * 53) % 100) / 100f;
            float largo = 0.3f + 0.12f * (i % 4);
            if (i % 2 == 0) Pieza(t, "Pista", new Vector3(x, y, 0.04f), new Vector3(largo, 0.03f, 0.01f), color);
            else Pieza(t, "Pista", new Vector3(x, y, 0.04f), new Vector3(0.03f, largo * 0.8f, 0.01f), color);
            Pieza(t, "Nodo", new Vector3(x, y, 0.045f), new Vector3(0.07f, 0.07f, 0.01f), color);
        }
    }

    // Vestíbulo tras las puertas de vidrio (direcciones de carrera / decanato): recepción, bancas de espera y plantas.
    void VestibuloBloque(Transform a, int n)
    {
        float zc = (P1_ZS + P1_ZN) / 2f;
        if (n == 2)
        {
            // Asientos de espera frente a la dirección de Sistemas (a la derecha al entrar).
            Banca(a, new Vector3(48.6f, 0f, P1_ZS + 0.35f), 0f, 2.2f);
            Banca(a, new Vector3(51.4f, 0f, P1_ZS + 0.35f), 0f, 2.2f);
        }
        else
        {
            // Decanato: recepción al fondo y bancas de espera.
            Mostrador(a, new Vector3(60.6f, 0f, zc), 270f, 2.6f);
            Silla(a, new Vector3(61.5f, 0f, zc - 0.5f), 270f);
            Silla(a, new Vector3(61.5f, 0f, zc + 0.6f), 270f);
            Pieza(a, "Monitor recepción", new Vector3(60.75f, 1.3f, zc - 0.5f), new Vector3(0.04f, 0.33f, 0.52f), matPantalla);
            Banca(a, new Vector3(57.6f, 0f, P1_ZN - 0.35f), 180f, 2.4f);
            Banca(a, new Vector3(57.6f, 0f, P1_ZS + 0.35f), 0f, 2.4f);
        }
        Planta(a, new Vector3(X_BLOQUE + 0.5f, 0f, P1_ZN - 0.45f));
        Planta(a, new Vector3(X_BLOQUE + 0.5f, 0f, P1_ZS + 0.45f));
        Planta(a, new Vector3(LARGO - 0.5f, 0f, P1_ZN - 0.45f));
    }

    // Sala de reuniones: mesa larga con sillas alrededor, TV en la pared y una pizarra.
    void SalaReuniones(Transform a, SalaPiso s)
    {
        float xc = (s.x0 + s.x1) / 2f, zc = (s.z0 + s.z1) / 2f;
        const float LARGO_MESA = 4.2f;
        Mesa(a, new Vector3(xc, 0f, zc), 0f, LARGO_MESA, 1.3f, 0.75f, matMaderaMueble);
        for (int i = 0; i < 5; i++)
        {
            float x = xc - LARGO_MESA / 2f + 0.45f + i * (LARGO_MESA - 0.9f) / 4f;
            Silla(a, new Vector3(x, 0f, zc - 0.95f), 0f);
            Silla(a, new Vector3(x, 0f, zc + 0.95f), 180f);
        }
        Silla(a, new Vector3(xc - LARGO_MESA / 2f - 0.5f, 0f, zc), 90f);
        Silla(a, new Vector3(xc + LARGO_MESA / 2f + 0.5f, 0f, zc), 270f);
        TV(a, new Vector3(s.x1 - 0.1f, 0f, zc), 270f);
        Pizarra(a, new Vector3(s.x0 + 0.1f, 0f, zc), 90f, 2.4f);
        Planta(a, new Vector3(s.x1 - 0.45f, 0f, s.norte ? P1_ZF - 0.45f : 0.45f));
    }

    // ------------------------------------------------------------------ Luminarias

    Material matLuz;

    // Paneles fluorescentes en el techo de cada sala (cada ~2.5 m) y a lo largo del pasillo.
    void LucesPiso(Transform g, List<SalaPiso> salas, int n)
    {
        if (matLuz == null)
        {
            matLuz = CrearMaterial(new Color(0.95f, 0.97f, 1f));
            matLuz.EnableKeyword("_EMISSION");
            matLuz.SetColor("_EmissionColor", new Color(1f, 1f, 0.96f) * 1.6f);
            matLuz.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }
        float y = ALTURA_PARED - 0.03f;
        foreach (SalaPiso s in salas)
        {
            if (s.tipo == TipoSala.EspacioComun) continue;
            float x0 = s.x0 + 0.6f, x1 = s.x1 - 0.6f, z0 = Mathf.Min(s.z0, s.z1) + 0.8f, z1 = Mathf.Max(s.z0, s.z1) - 0.8f;
            int nx = Mathf.Max(1, Mathf.RoundToInt((x1 - x0) / 2.5f) + 1);
            int nz = Mathf.Max(1, Mathf.RoundToInt((z1 - z0) / 2.5f) + 1);
            for (int i = 0; i < nx; i++)
                for (int k = 0; k < nz; k++)
                {
                    float x = nx == 1 ? (x0 + x1) / 2f : x0 + i * (x1 - x0) / (nx - 1);
                    float z = nz == 1 ? (z0 + z1) / 2f : z0 + k * (z1 - z0) / (nz - 1);
                    Luminaria(g, new Vector3(x, y, z));
                }
        }
        for (float x = 2f; x < (n == 2 || n == 3 ? LARGO - 1f : X_BLOQUE); x += 3.5f)
        {
            if (n == 2 && x > HuecoEscaleraInterna.xMin - 0.8f && x < HuecoEscaleraInterna.xMax + 0.8f) continue;   // escalera interna
            Luminaria(g, new Vector3(x, y, (VZ0 + VZ1) / 2f));
        }
    }

    void Luminaria(Transform g, Vector3 pos)
    {
        Pieza(g, "Luminaria", pos + Vector3.down * 0.02f, new Vector3(1.2f, 0.04f, 0.3f), matMetal);
        Pieza(g, "Tubo", pos + Vector3.down * 0.05f, new Vector3(1.1f, 0.02f, 0.22f), matLuz);
    }

    // ------------------------------------------------------------------ Piezas

    // Pupitre con silla; el alumno se sienta del lado -Z local y mira hacia +Z local.
    void Pupitre(Transform padre, Vector3 pos, float giro)
    {
        Transform t = Mueble(padre, "Pupitre", pos, giro);
        Pieza(t, "Tablero", new Vector3(0f, 0.72f, 0.15f), new Vector3(0.6f, 0.03f, 0.42f), matMueble);
        foreach (float lado in new[] { -1f, 1f })
            Pieza(t, "Lateral", new Vector3(lado * 0.28f, 0.35f, 0.15f), new Vector3(0.03f, 0.7f, 0.38f), matMetal);
        Silla(t, new Vector3(0f, 0f, -0.35f), 0f);
    }

    // Banca sin respaldo; 'prof' = ancho del asiento. Largo en X local.
    void BancaSimple(Transform padre, Vector3 pos, float giro, float largo, float prof)
    {
        Transform t = Mueble(padre, "Banca", pos, giro);
        Pieza(t, "Asiento", new Vector3(0f, 0.44f, 0f), new Vector3(largo, 0.06f, prof), matMaderaMueble);
        int patas = Mathf.Max(2, Mathf.CeilToInt(largo / 1.8f) + 1);
        for (int i = 0; i < patas; i++)
        {
            float x = -largo / 2f + 0.12f + i * (largo - 0.24f) / (patas - 1);
            Pieza(t, "Pata", new Vector3(x, 0.205f, 0f), new Vector3(0.06f, 0.41f, prof - 0.05f), matMetal);
        }
    }

    // Pantalla de proyección enrollable sobre la pizarra; 'pos' = cara de la pared (y = piso).
    void PantallaProyeccion(Transform padre, Vector3 pos, float giro, float ancho)
    {
        Transform t = Mueble(padre, "Pantalla de proyección", pos, giro);
        Pieza(t, "Caja", new Vector3(0f, 3.15f, 0.08f), new Vector3(ancho + 0.1f, 0.08f, 0.08f), matOscuro);
        Pieza(t, "Tela", new Vector3(0f, 2.62f, 0.06f), new Vector3(ancho, 1.0f, 0.01f), matPizarra);
    }

    // Proyector colgado del techo. 'pos' = punto del techo; el lente mira hacia +Z local.
    void Proyector(Transform padre, Vector3 pos, float giro)
    {
        Transform t = Mueble(padre, "Proyector", pos, giro);
        Pieza(t, "Soporte", new Vector3(0f, -0.3f, 0f), new Vector3(0.05f, 0.6f, 0.05f), matMetal);
        Pieza(t, "Cuerpo", new Vector3(0f, -0.66f, 0f), new Vector3(0.35f, 0.12f, 0.3f), matMueble);
        Pieza(t, "Lente", new Vector3(0.08f, -0.66f, 0.16f), new Vector3(0.08f, 0.08f, 0.03f), matPantalla);
    }

    // Aire acondicionado tipo split en la pared; 'pos' = cara de la pared a la altura del equipo.
    void AireAcondicionado(Transform padre, Vector3 pos, float giro)
    {
        Transform t = Mueble(padre, "Aire acondicionado", pos, giro);
        Pieza(t, "Cuerpo", new Vector3(0f, 0f, 0.11f), new Vector3(0.9f, 0.28f, 0.22f), matPorcelana);
        Pieza(t, "Rejilla", new Vector3(0f, -0.1f, 0.225f), new Vector3(0.8f, 0.03f, 0.02f), matOscuro);
    }

    void Basurero(Transform padre, Vector3 pos, Material color)
    {
        Transform t = Mueble(padre, "Basurero", pos, 0f);
        Pieza(t, "Cuerpo", new Vector3(0f, 0.3f, 0f), new Vector3(0.36f, 0.6f, 0.36f), color);
        Pieza(t, "Tapa", new Vector3(0f, 0.625f, 0f), new Vector3(0.4f, 0.05f, 0.4f), matOscuro);
    }
}
