using System.Collections.Generic;
using UnityEngine;

// Letreros y detalles de los pisos 1 a 4 (según las fotos del módulo):
// - Puertas de aula: doble hoja de madera oscura con ventanita, montante de vidrio de dos paños y marco.
// - Placa azul "236-N#" junto a cada aula y tablero azul de avisos con afiches.
// - Letreros verdes de SALIDA colgados del techo del pasillo, apuntando a la escalera.
// - Letrero azul "PISO #N" junto a la escalera, gabinete contra incendios con su cañería roja,
//   cámaras de seguridad, cajas eléctricas, corcho de avisos, banner y letrero "CUIDEMOS EL ASCENSOR".
// - Zócalo gris en las paredes y piso de baldosas claras de 60 cm.
public partial class GeneradorEdificioFICCT
{
    Material matPuertaAula, matPanelPuerta, matZocalo, matCrema, matAzulPlaca, matVerdeSalida, matRojo, matCorcho, matBlanco;
    Texture2D texBaldosa;

    Material MatPuertaAula() { if (matPuertaAula == null) matPuertaAula = CrearMaterial(new Color(0.30f, 0.15f, 0.09f)); return matPuertaAula; }
    Material MatPanelPuerta() { if (matPanelPuerta == null) matPanelPuerta = CrearMaterial(new Color(0.24f, 0.12f, 0.07f)); return matPanelPuerta; }
    Material MatZocalo() { if (matZocalo == null) matZocalo = CrearMaterial(new Color(0.45f, 0.46f, 0.48f)); return matZocalo; }
    Material MatCrema() { if (matCrema == null) matCrema = CrearMaterial(new Color(0.86f, 0.83f, 0.72f)); return matCrema; }
    Material MatAzulPlaca() { if (matAzulPlaca == null) matAzulPlaca = CrearMaterial(new Color(0.13f, 0.38f, 0.72f)); return matAzulPlaca; }
    Material MatVerdeSalida()
    {
        if (matVerdeSalida == null)
        {
            matVerdeSalida = CrearMaterial(new Color(0.05f, 0.62f, 0.28f));
            matVerdeSalida.EnableKeyword("_EMISSION");
            matVerdeSalida.SetColor("_EmissionColor", new Color(0.05f, 0.75f, 0.3f) * 1.2f);
        }
        return matVerdeSalida;
    }
    Material MatRojo() { if (matRojo == null) matRojo = CrearMaterial(new Color(0.75f, 0.08f, 0.07f)); return matRojo; }
    Material MatCorcho() { if (matCorcho == null) matCorcho = CrearMaterial(new Color(0.66f, 0.48f, 0.30f)); return matCorcho; }
    Material matCortina, matAzulejo;
    Material MatCortina() { if (matCortina == null) matCortina = CrearMaterial(new Color(0.12f, 0.2f, 0.45f)); return matCortina; }

    // Azulejo blanco de 30 cm con junta gris clara (para los baños).
    Material MatAzulejo()
    {
        if (matAzulejo == null)
        {
            const int N = 32;
            Texture2D tex = new Texture2D(N, N, TextureFormat.RGBA32, true) { name = "Azulejo 30cm" };
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                    tex.SetPixel(x, y, (x == 0 || y == 0) ? new Color(0.78f, 0.78f, 0.78f) : new Color(0.97f, 0.97f, 0.96f));
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.Apply();
            matAzulejo = CrearMaterial(Color.white);
            matAzulejo.mainTexture = tex;
            matAzulejo.mainTextureScale = new Vector2(10f, 8f);
            matAzulejo.SetFloat("_Smoothness", 0.7f);
        }
        return matAzulejo;
    }

    Material MatBlanco() { if (matBlanco == null) matBlanco = CrearMaterial(new Color(0.96f, 0.96f, 0.96f)); return matBlanco; }

    // Baldosas claras de 60 cm con junta gris: un material por losa, con la repetición según su tamaño.
    Material MatBaldosa(float ancho, float largo)
    {
        if (texBaldosa == null)
        {
            const int N = 64;
            texBaldosa = new Texture2D(N, N, TextureFormat.RGBA32, true) { name = "Baldosa 60cm" };
            Color baldosa = new Color(0.80f, 0.80f, 0.79f), junta = new Color(0.62f, 0.62f, 0.62f);
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    bool j = x == 0 || y == 0;
                    float ruido = ((x * 73 + y * 151) % 17) / 17f * 0.025f;
                    texBaldosa.SetPixel(x, y, j ? junta : baldosa - new Color(ruido, ruido, ruido, 0f));
                }
            texBaldosa.wrapMode = TextureWrapMode.Repeat;
            texBaldosa.Apply();
        }
        Material m = CrearMaterial(Color.white);
        m.mainTexture = texBaldosa;
        m.mainTextureScale = new Vector2(ancho / 0.6f, largo / 0.6f);
        m.SetFloat("_Smoothness", 0.55f);
        return m;
    }

    // ------------------------------------------------------------------ Puertas de aula

    // Agrega a una hoja de puerta de aula sus tableros, la ventanita y, en el vano, el montante de vidrio y el marco.
    void DetallesPuertaAula(Transform grupo, Transform hoja, PuertasPB.Puerta p, Vector3 centro, float anchoHoja, float ancho)
    {
        float cx = 0.02f + anchoHoja / 2f;
        // Tableros en relieve (giran con la hoja).
        Pieza(hoja, "Tablero inferior", new Vector3(cx, 0.5f, 0f), new Vector3(anchoHoja - 0.2f, 0.7f, 0.065f), MatPanelPuerta());
        Pieza(hoja, "Tablero superior", new Vector3(cx, 1.5f, 0f), new Vector3(anchoHoja - 0.2f, 0.95f, 0.065f), MatPanelPuerta());
        Pieza(hoja, "Ventanita", new Vector3(cx, 1.5f, 0f), new Vector3(0.16f, 0.5f, 0.075f), matVentana);

        // Montante de vidrio sobre la hoja y marco de madera (fijos en la pared).
        Vector3 eje = p.vertical ? Vector3.forward : Vector3.right;
        Vector3 normal = p.vertical ? Vector3.right : Vector3.forward;
        float y0 = ALTO_PUERTA + 0.06f, y1 = ALTO_PUERTA + 0.78f;
        foreach (float cara in new[] { -1f, 1f })
        {
            Vector3 c = centro + normal * cara * (GROSOR / 2f + 0.006f);
            Vector3 tam = p.vertical ? new Vector3(0.01f, y1 - y0, ancho - 0.06f) : new Vector3(ancho - 0.06f, y1 - y0, 0.01f);
            Pieza(grupo, "Montante vidrio", c + Vector3.up * ((y0 + y1) / 2f), tam, matVentana);
            Vector3 travesano = p.vertical ? new Vector3(0.04f, 0.06f, ancho) : new Vector3(ancho, 0.06f, 0.04f);
            Pieza(grupo, "Marco montante", c + Vector3.up * (ALTO_PUERTA + 0.03f), travesano, MatPuertaAula());
            Pieza(grupo, "Marco montante", c + Vector3.up * (y1 + 0.03f), travesano, MatPuertaAula());
        }
        // Jamba en el lado de la bisagra (la otra la pone la hoja vecina) y otra en la junta del montante.
        float lado = p.bisagraAlFinal ? 1f : -1f;
        Vector3 jamba = centro + eje * (lado * ancho / 2f);
        Vector3 tamJ = p.vertical ? new Vector3(GROSOR + 0.04f, y1 + 0.06f, 0.07f) : new Vector3(0.07f, y1 + 0.06f, GROSOR + 0.04f);
        Pieza(grupo, "Jamba", jamba + Vector3.up * ((y1 + 0.06f) / 2f), tamJ, MatPuertaAula());
        Vector3 junta = centro + eje * (-lado * ancho / 2f);
        Vector3 tamM = p.vertical ? new Vector3(GROSOR + 0.03f, y1 - ALTO_PUERTA, 0.04f) : new Vector3(0.04f, y1 - ALTO_PUERTA, GROSOR + 0.03f);
        Pieza(grupo, "Montante central", junta + Vector3.up * ((ALTO_PUERTA + y1) / 2f), tamM, MatPuertaAula());
    }

    // ------------------------------------------------------------------ Letreros

    void LetrerosPiso(Transform g, List<SalaPiso> salas, int n)
    {
        foreach (SalaPiso s in salas)
        {
            if (string.IsNullOrEmpty(s.numero) || s.puertas.Length == 0) continue;
            float dir = s.norte ? 1f : -1f;                               // del pasillo hacia el aula
            float zCara = s.zPasillo - dir * (GROSOR / 2f);                // cara de la pared hacia el pasillo
            float giroTexto = s.norte ? 0f : 180f;                         // el texto mira hacia el pasillo
            float c = s.puertas[0];

            // Placa azul con el número (arriba, a la derecha de la puerta).
            Transform placa = Grupo(g, "Placa " + s.numero);
            float xp = c + PUERTA_AULA / 2f + 0.24f;
            Pieza(placa, "Placa", new Vector3(xp, 2.72f, zCara - dir * 0.01f), new Vector3(0.36f, 0.26f, 0.02f), MatAzulPlaca());
            Texto(placa, "<b>236</b>\n<size=70%>-" + s.numero.Substring(4) + "</size>", new Vector3(xp - 0.03f, 2.72f, zCara - dir * 0.022f), giroTexto, new Vector2(0.26f, 0.24f), Color.white);
            Pieza(placa, "Escudo", new Vector3(xp + 0.12f, 2.72f, zCara - dir * 0.022f), new Vector3(0.07f, 0.2f, 0.005f), MatBlanco());

            // Tablero azul de avisos con tres afiches (a la izquierda de la puerta).
            Transform tab = Grupo(g, "Tablero de avisos " + s.numero);
            float xt = c - PUERTA_AULA / 2f - 0.5f;
            Pieza(tab, "Marco", new Vector3(xt, 1.55f, zCara - dir * 0.015f), new Vector3(0.5f, 1.3f, 0.03f), MatAzulPlaca());
            Pieza(tab, "Fondo", new Vector3(xt, 1.5f, zCara - dir * 0.032f), new Vector3(0.42f, 1.05f, 0.005f), MatBlanco());
            Material[] colores = { matPantalla, MatAzulPlaca(), matOscuro };
            for (int i = 0; i < 3; i++)
                Pieza(tab, "Afiche", new Vector3(xt, 1.88f - i * 0.34f, zCara - dir * 0.037f), new Vector3(0.3f, 0.26f, 0.004f), colores[(i + n) % 3]);
            Texto(tab, "AVISOS", new Vector3(xt, 2.12f, zCara - dir * 0.04f), giroTexto, new Vector2(0.4f, 0.08f), Color.white);
        }

        // Letreros de SALIDA colgados en el pasillo: hacia la escalera.
        foreach (float x in new[] { 4.5f, 12.5f, 20.5f })
            LetreroSalida(g, new Vector3(x, ALTURA_PARED - 0.35f, (P1_ZS + P1_ZN) / 2f), true);
        foreach (float x in new[] { 38.5f, 43.5f })
            LetreroSalida(g, new Vector3(x, ALTURA_PARED - 0.35f, (P1_ZS + P1_ZN) / 2f), false);
        if (n >= 2)
        {
            // En el bloque de ingreso: a los lados de la escalera interna, hacia las puertas de vidrio.
            LetreroSalida(g, new Vector3(47.5f, ALTURA_PARED - 0.35f, (P1_ZS + P1_ZN) / 2f), false);
            foreach (float z in new[] { 9.4f, 14.3f })
                LetreroSalida(g, new Vector3(58.0f, ALTURA_PARED - 0.35f, z), false);
        }

        // Letrero "PISO #N" en la pared que da a la escalera (cara este de la última aula del fondo).
        Transform piso = Grupo(g, "Letrero piso");
        Pieza(piso, "Placa", new Vector3(25.4f + GROSOR / 2f + 0.01f, 1.95f, 7.1f), new Vector3(0.02f, 0.3f, 0.5f), MatAzulPlaca());
        Texto(piso, "<b>PISO #" + n + "</b>", new Vector3(25.4f + GROSOR / 2f + 0.022f, 1.95f, 7.1f), 270f, new Vector2(0.45f, 0.22f), Color.white);

        // Gabinete contra incendios y cañería roja, frente a la escalera (pared del ambiente C).
        Transform inc = Grupo(g, "Gabinete contra incendios");
        float xi = 35.5f - GROSOR / 2f;
        Pieza(inc, "Gabinete", new Vector3(xi - 0.08f, 1.45f, 6.6f), new Vector3(0.16f, 0.75f, 0.6f), MatRojo());
        Pieza(inc, "Vidrio", new Vector3(xi - 0.165f, 1.45f, 6.6f), new Vector3(0.01f, 0.6f, 0.46f), matVentana);
        Pieza(inc, "Extintor", new Vector3(xi - 0.1f, 0.35f, 7.3f), new Vector3(0.16f, 0.55f, 0.16f), MatRojo());
        Pieza(inc, "Cañería", new Vector3(xi - 0.08f, ALTURA_PARED / 2f, 7.65f), new Vector3(0.08f, ALTURA_PARED, 0.08f), MatRojo());

        // Ascensor: letrero "CUIDEMOS EL ASCENSOR" entre las puertas.
        Transform asc = Grupo(g, "Letrero ascensor");
        float za = ASC_Z0 - GROSOR / 2f;
        Pieza(asc, "Placa", new Vector3(32.6f, 1.85f, za - 0.015f), new Vector3(0.42f, 0.2f, 0.01f), MatBlanco());
        Texto(asc, "<b>CUIDEMOS EL\nASCENSOR</b>", new Vector3(32.6f, 1.86f, za - 0.022f), 0f, new Vector2(0.38f, 0.16f), new Color(0.1f, 0.2f, 0.5f));
        // TV sobre la pared oscura del ascensor.
        Pieza(asc, "TV", new Vector3(32.6f, 2.75f, za - 0.05f), new Vector3(1.0f, 0.58f, 0.05f), matPantalla);

        // Cajas eléctricas y corcho de avisos en el hall (frente de los ambientes del bloque largo).
        Transform hall = Grupo(g, "Hall");
        // Cajas eléctricas en la pared lateral del pasillo corto (lado este del ascensor).
        float xh = 39.82f - GROSOR / 2f;
        foreach (float z in new[] { 16.3f, 17.0f })
        {
            Pieza(hall, "Caja eléctrica", new Vector3(xh - 0.04f, 1.75f, z), new Vector3(0.08f, 0.5f, 0.35f), MatCrema());
            Pieza(hall, "Cerradura", new Vector3(xh - 0.085f, 1.75f, z + 0.12f), new Vector3(0.01f, 0.06f, 0.03f), matMetal);
        }
        float zb = P1_ZN - GROSOR / 2f;
        Pieza(hall, "Corcho de avisos", new Vector3(40.9f, 1.6f, zb - 0.02f), new Vector3(1.0f, 0.9f, 0.04f), MatCorcho());
        Material[] notas = { MatBlanco(), matNaranja, MatAzulPlaca(), MatBlanco(), matPantalla, MatBlanco() };
        for (int i = 0; i < notas.Length; i++)
            Pieza(hall, "Aviso", new Vector3(40.55f + (i % 3) * 0.33f, 1.8f - (i / 3) * 0.38f, zb - 0.045f), new Vector3(0.22f, 0.28f, 0.005f), notas[i]);

        // Banners enrollables de la facultad a ambos lados del ascensor.
        BannerFICCT(g, 24.95f, matBasureros[0], "<b>FICCT</b>\n<size=50%>Extensión e Interacción</size>");
        BannerFICCT(g, 39.25f, MatAzulPlaca(), "<b>FICCT</b>\n<size=50%>Investigación</size>");

        // Letreros azules sobre las puertas de las oficinas con nombre (direcciones de carrera, decanato).
        foreach (SalaPiso s in salas)
        {
            if (string.IsNullOrEmpty(s.letrero) || s.puertas.Length == 0) continue;
            float dir = s.norte ? 1f : -1f;
            float zCara = s.zPasillo - dir * (GROSOR / 2f);
            Transform l = Grupo(g, "Letrero " + s.letrero);
            Pieza(l, "Placa", new Vector3(s.puertas[0], 2.45f, zCara - dir * 0.01f), new Vector3(1.1f, 0.26f, 0.02f), MatAzulPlaca());
            Texto(l, "<b>" + s.letrero.ToUpper() + "</b>", new Vector3(s.puertas[0], 2.45f, zCara - dir * 0.022f), s.norte ? 0f : 180f, new Vector2(1.0f, 0.2f), Color.white);
        }

        // Letrero sobre las puertas de vidrio del bloque de ingreso.
        if (n >= 2)
        {
            Transform l = Grupo(g, "Letrero bloque de ingreso");
            float zc = (VZ0 + VZ1) / 2f;
            Pieza(l, "Placa", new Vector3(X_BLOQUE - GROSOR / 2f - 0.02f, 2.75f, zc), new Vector3(0.02f, 0.3f, 1.9f), MatAzulPlaca());
            Texto(l, n == 2 ? "<b>DIRECCIONES DE CARRERA</b>" : (n == 3 ? "<b>DECANATO</b>" : "<b>AUDITORIO</b>"), new Vector3(X_BLOQUE - GROSOR / 2f - 0.035f, 2.75f, zc), 90f, new Vector2(1.8f, 0.24f), Color.white);
        }

        // Cámaras de seguridad en el techo del pasillo.
        foreach (float x in new[] { 1.2f, 24.0f, 36.0f })
        {
            float zCam = x < 25f ? AULA_ZN - 0.4f : P1_ZN - 0.4f;
            Pieza(g, "Cámara de seguridad", new Vector3(x, ALTURA_PARED - 0.06f, zCam), new Vector3(0.16f, 0.1f, 0.16f), MatBlanco());
            Pieza(g, "Lente cámara", new Vector3(x, ALTURA_PARED - 0.13f, zCam), new Vector3(0.08f, 0.05f, 0.08f), matPantalla);
        }
    }

    void BannerFICCT(Transform g, float x, Material franja, string texto)
    {
        Transform ban = Grupo(g, "Banner FICCT");
        Pieza(ban, "Base", new Vector3(x, 0.04f, 14.9f), new Vector3(0.85f, 0.08f, 0.25f), matMetal);
        Pieza(ban, "Lona", new Vector3(x, 1.05f, 14.95f), new Vector3(0.8f, 1.95f, 0.01f), MatBlanco());
        Pieza(ban, "Franja", new Vector3(x, 0.5f, 14.94f), new Vector3(0.8f, 0.5f, 0.012f), franja);
        Texto(ban, texto, new Vector3(x, 1.55f, 14.94f), 0f, new Vector2(0.7f, 0.4f), new Color(0.1f, 0.2f, 0.35f));
    }

    // Letrero verde de SALIDA colgado del techo, atravesado al pasillo. haciaEste: la salida queda hacia +X.
    void LetreroSalida(Transform g, Vector3 pos, bool haciaEste)
    {
        Transform t = Grupo(g, "Letrero SALIDA");
        Pieza(t, "Colgante", pos + Vector3.up * 0.2f, new Vector3(0.02f, 0.25f, 0.02f), matMetal);
        Pieza(t, "Caja", pos, new Vector3(0.06f, 0.2f, 0.5f), MatVerdeSalida());
        // Texto en la cara que ve quien camina hacia la salida.
        float cara = haciaEste ? -1f : 1f;
        float giro = haciaEste ? 90f : 270f;
        Texto(t, "<b>SALIDA</b>", pos + new Vector3(cara * 0.035f, 0f, haciaEste ? 0.06f : -0.06f), giro, new Vector2(0.32f, 0.15f), Color.white);
        // Flecha hacia adelante (seguir de frente) junto al texto.
        float zf = pos.z + (haciaEste ? -0.17f : 0.17f);
        Pieza(t, "Flecha", new Vector3(pos.x + cara * 0.035f, pos.y - 0.02f, zf), new Vector3(0.005f, 0.1f, 0.025f), MatBlanco());
        Pieza(t, "Flecha", new Vector3(pos.x + cara * 0.035f, pos.y + 0.04f, zf), new Vector3(0.005f, 0.025f, 0.07f), MatBlanco());
    }

    // Texto 3D (TextMeshPro) que se ajusta a la caja dada. Mira hacia -Z local girado 'giroY'.
    void Texto(Transform padre, string texto, Vector3 pos, float giroY, Vector2 caja, Color color)
    {
        GameObject go = new GameObject("Texto");
        go.transform.SetParent(padre, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.Euler(0f, giroY, 0f);
        TMPro.TextMeshPro tmp = go.AddComponent<TMPro.TextMeshPro>();
        tmp.rectTransform.sizeDelta = caja;
        tmp.text = texto;
        tmp.enableAutoSizing = true;
        tmp.fontSizeMin = 0.05f;
        tmp.fontSizeMax = 6f;
        tmp.alignment = TMPro.TextAlignmentOptions.Center;
        tmp.color = color;
        tmp.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
    }
}
