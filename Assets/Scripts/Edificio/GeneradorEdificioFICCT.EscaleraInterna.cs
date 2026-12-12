using UnityEngine;

// Escalera interna de las direcciones de carrera (piso 2) que sube al decanato (piso 3).
// Está al medio del bloque de ingreso, en U y angosta (tramos de 1.2 m) con un descanso pequeño:
//   - Arranca al fondo, entre las direcciones de Redes e Informática, y sube hacia las puertas de vidrio.
//   - El descanso queda del lado de la entrada; en su frente cuelga el tablero de anuncios que se ve al entrar.
//   - El segundo tramo vuelve hacia el fondo y llega al pasillo del decanato.
// Coordenadas dentro de "Pisos/Piso 2" (y = 0 es el piso 2).
public partial class GeneradorEdificioFICCT
{
    const float EI_X_DESCANSO = 50.0f;            // cara del descanso hacia la entrada
    const float EI_DESCANSO = 1.0f;
    const float EI_CARRIL = 1.2f;
    const float EI_Z0 = 10.6f;                    // carril de subida (sur): z 10.6..11.8; carril de llegada (norte): 11.9..13.1
    const float EI_SEP = 0.1f;
    static readonly Rect HuecoEscaleraInterna = Rect.MinMaxRect(EI_X_DESCANSO, EI_Z0, EI_X_DESCANSO + EI_DESCANSO + 2.8f, EI_Z0 + 2f * EI_CARRIL + EI_SEP);

    void EscaleraInterna(Transform g)
    {
        float mitad = ALTURA_PISO / 2f;
        int n = Mathf.RoundToInt(mitad / CONTRAHUELLA);
        float contra = mitad / n, paso = PASO;
        float xD1 = EI_X_DESCANSO + EI_DESCANSO;          // fin del descanso / pie de los tramos
        float xPie = xD1 + n * paso;                      // arranque del primer tramo (al fondo)
        float zT1 = EI_Z0 + EI_CARRIL / 2f;
        float zT2 = EI_Z0 + EI_CARRIL + EI_SEP + EI_CARRIL / 2f;
        float zMed = EI_Z0 + EI_CARRIL + EI_SEP / 2f;
        float ancho = 2f * EI_CARRIL + EI_SEP;

        // Tramos macizos (de granito, como en la foto): el primero sube hacia la entrada, el segundo vuelve al fondo.
        for (int i = 0; i < n; i++)
        {
            float alto1 = (i + 1) * contra;
            Pieza(g, "Escalon T1", new Vector3(xPie - (i + 0.5f) * paso, alto1 / 2f, zT1), new Vector3(paso, alto1, EI_CARRIL), MatGranito());
            float alto2 = mitad + (i + 1) * contra;
            Pieza(g, "Escalon T2", new Vector3(xD1 + (i + 0.5f) * paso, alto2 / 2f, zT2), new Vector3(paso, alto2, EI_CARRIL), MatGranito());
        }
        // Junta entre carriles y descanso macizo (su frente da a la entrada).
        Pieza(g, "Muro central", new Vector3((xD1 + xPie) / 2f, ALTURA_PISO / 2f, zMed), new Vector3(xPie - xD1, ALTURA_PISO, EI_SEP), materialPared);
        Pieza(g, "Descanso", new Vector3(EI_X_DESCANSO + EI_DESCANSO / 2f, mitad / 2f, EI_Z0 + ancho / 2f), new Vector3(EI_DESCANSO, mitad, ancho), MatGranito());

        // Pasamanos de madera en los lados abiertos y baranda sobre el descanso.
        float largo = Mathf.Sqrt((n * paso) * (n * paso) + mitad * mitad);
        float ang = Mathf.Atan2(mitad, n * paso) * Mathf.Rad2Deg;
        float xm = (xD1 + xPie) / 2f;
        BarandaTramoX(g, EI_Z0 - 0.04f, xm, mitad / 2f, largo, -ang);            // tramo 1 sube hacia -X
        BarandaTramoX(g, EI_Z0 + ancho + 0.04f, xm, mitad * 1.5f, largo, ang);   // tramo 2 sube hacia +X
        Baranda(Grupo(g, "Baranda descanso"), true, EI_X_DESCANSO + 0.04f, EI_Z0, EI_Z0 + ancho, mitad);

        // Tablero de anuncios colgado en el frente del descanso, mirando a la entrada.
        Transform t = Grupo(g, "Tablero de anuncios");
        float xc = EI_X_DESCANSO - 0.02f, zc = EI_Z0 + ancho / 2f;
        Pieza(t, "Marco", new Vector3(xc, 1.05f, zc), new Vector3(0.04f, 1.15f, 2.1f), MatPuertaAula());
        Pieza(t, "Corcho", new Vector3(xc - 0.012f, 1.05f, zc), new Vector3(0.02f, 1.0f, 1.95f), MatCorcho());
        Material[] notas = { MatBlanco(), matNaranja, MatAzulPlaca(), MatBlanco(), matBasureros[0], MatBlanco(), matPantalla, MatBlanco() };
        for (int i = 0; i < notas.Length; i++)
            Pieza(t, "Anuncio", new Vector3(xc - 0.025f, 1.25f - (i / 4) * 0.42f, zc - 0.72f + (i % 4) * 0.48f), new Vector3(0.005f, 0.32f, 0.26f), notas[i]);
        Texto(t, "<b>ANUNCIOS</b>", new Vector3(xc - 0.03f, 1.53f, zc), 90f, new Vector2(1.2f, 0.12f), new Color(0.15f, 0.1f, 0.05f));
    }

    // En el piso 3: baranda alrededor del hueco de la escalera interna, abierta solo donde llega el segundo tramo.
    void BarandaHuecoInterno(Transform g)
    {
        Rect e = HuecoEscaleraInterna;
        Baranda(Grupo(g, "Baranda"), false, e.yMin - 0.04f, e.xMin, e.xMax, 0f);
        Baranda(Grupo(g, "Baranda"), false, e.yMax + 0.04f, e.xMin, e.xMax, 0f);
        Baranda(Grupo(g, "Baranda"), true, e.xMin - 0.04f, e.yMin, e.yMax, 0f);
        Baranda(Grupo(g, "Baranda"), true, e.xMax + 0.04f, e.yMin, EI_Z0 + EI_CARRIL + EI_SEP, 0f);
    }

    // Pasamanos inclinado a lo largo de X (sobre un tramo), con barras metálicas debajo.
    void BarandaTramoX(Transform g, float z, float xMedio, float yMedio, float largo, float angulo)
    {
        Transform t = Grupo(g, "Baranda tramo");
        Quaternion r = Quaternion.Euler(0f, 0f, angulo);
        Pieza(t, "Pasamanos", new Vector3(xMedio, yMedio + 0.95f, z), new Vector3(largo, 0.06f, 0.06f), matMaderaMueble, r);
        foreach (float d in new[] { 0.3f, 0.6f })
            Pieza(t, "Barra", new Vector3(xMedio, yMedio + d, z), new Vector3(largo, 0.03f, 0.03f), matMetal, r);
        float dx = Mathf.Cos(angulo * Mathf.Deg2Rad) * largo / 2f, dy = Mathf.Sin(angulo * Mathf.Deg2Rad) * largo / 2f;
        foreach (float sgn in new[] { -1f, 1f })
            Pieza(t, "Poste", new Vector3(xMedio + sgn * dx, yMedio + sgn * dy + 0.475f, z), new Vector3(0.04f, 0.95f, 0.04f), matMetal);
    }

    Material matGranito;
    Material MatGranito() { if (matGranito == null) matGranito = CrearMaterial(new Color(0.42f, 0.41f, 0.38f)); return matGranito; }
}
