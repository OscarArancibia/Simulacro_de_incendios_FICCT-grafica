// Puertas de madera de la planta baja. Las construye GeneradorEdificioFICCT
// (menú del componente > "Generar solo puertas", o junto con "Generar edificio").
//
// Cada puerta ocupa un hueco de una pared:
//   vertical = true  -> la pared corre a lo largo de Z; 'linea' es su X; desde/hasta son Z.
//   vertical = false -> la pared corre a lo largo de X; 'linea' es su Z; desde/hasta son X.
//   abreHacia: +1 abre hacia +X / +Z, -1 hacia -X / -Z (hacia dentro del ambiente).
//   bisagraAlFinal: la bisagra va en 'hasta' en vez de 'desde'.
//   vidrio: hoja y dintel de vidrio en vez de madera.
// Coordenadas en metros, relativas al objeto "Edificio FICCT" (las mismas de DistribucionPB).
public static class PuertasPB
{
    public struct Puerta
    {
        public string nombre;
        public bool vertical;
        public float linea, desde, hasta;
        public int abreHacia;
        public bool bisagraAlFinal;
        public bool vidrio;
        public bool estiloAula;
        public bool emergencia;   // puerta metálica roja de salida de emergencia   // puerta de aula: madera oscura, ventanita en la hoja y montante de vidrio arriba

        public Puerta(string nombre, bool vertical, float linea, float desde, float hasta, int abreHacia, bool bisagraAlFinal = false, bool vidrio = false)
        {
            this.vidrio = vidrio;
            this.estiloAula = false;
            this.emergencia = false;
            this.nombre = nombre;
            this.vertical = vertical;
            this.linea = linea; this.desde = desde; this.hasta = hasta;
            this.abreHacia = abreHacia;
            this.bisagraAlFinal = bisagraAlFinal;
        }
    }

    public static readonly Puerta[] Puertas =
    {
        new Puerta("Baño mujeres",          false,  6.5f,   1.05f,   2.05f,  -1),
        new Puerta("Baño hombres",          false, 12.1f,   1.05f,   2.05f,  +1),
        new Puerta("C.I. de Redes",         false, 17.7f,  11.325f, 12.325f, -1),
        new Puerta("Biblioteca",            false, 17.7f,  17.35f,  18.35f,  -1),
        new Puerta("Cajas de la facultad",  false, 17.7f,  22.925f, 23.925f, -1),
        new Puerta("Sala de descanso info", true,   6.0f,   6.525f,  7.525f, +1),
        new Puerta("Kiosco",                true,   6.0f,  15.3f,   16.3f,   +1),
        new Puerta("C.I. de Informática",   true,   9.4f,   4.125f,  5.125f, +1),
        new Puerta("C.I. de Sistemas",      true,  25.4f,   8.14f,   9.1f,   -1),
        new Puerta("Sala de profesores",    true,  35.5f,   7.1f,    8.1f,   +1),
        new Puerta("Oficina",               true,  44.85f,  3.675f,  4.675f, +1),
    };
}
