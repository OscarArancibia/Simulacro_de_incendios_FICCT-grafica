// Datos del boceto de la FICCT (Módulo 236), tomados de los planos 2D.
// Coordenadas en unidades del boceto. Origen: esquina superior izquierda del edificio.
// Cada unidad equivale a 5 cm en Unity (ver GeneradorEdificioFICCT.E).

public enum Lado { Ninguno, Norte, Sur, Este, Oeste }

public static class DatosFICCT
{
    public struct Sala
    {
        public string nombre;
        public int piso;        // 0 = Planta Baja, 1..4 = pisos
        public float x, y, w, h;
        public Lado puerta;     // lado por donde se entra a la sala

        public Sala(string nombre, int piso, float x, float y, float w, float h, Lado puerta)
        {
            this.nombre = nombre;
            this.piso = piso;
            this.x = x; this.y = y; this.w = w; this.h = h;
            this.puerta = puerta;
        }
    }

    // Abertura en la losa de un piso (escaleras y caracoles).
    public struct Hueco
    {
        public int piso;
        public float x, y, w, h;

        public Hueco(int piso, float x, float y, float w, float h)
        {
            this.piso = piso;
            this.x = x; this.y = y; this.w = w; this.h = h;
        }
    }

    public static readonly Sala[] Salas =
    {
        // ---------- Planta Baja ----------
        new Sala("Baño hombres", 0, 25, 267, 62, 112, Lado.Norte),
        new Sala("Baño mujeres", 0, 25, 28, 62, 127, Lado.Sur),
        new Sala("Kiosco", 0, 145, 303, 68, 76, Lado.Oeste),
        new Sala("Sala de descanso info", 0, 145, 28, 68, 275, Lado.Oeste),
        new Sala("C.I. de Redes", 0, 213, 207, 97, 172, Lado.Sur),
        new Sala("C.I. de Informática", 0, 213, 28, 97, 179, Lado.Oeste),
        new Sala("Biblioteca", 0, 310, 28, 144, 351, Lado.Sur),
        new Sala("Cajas de la facultad", 0, 454, 207, 79, 172, Lado.Sur),
        new Sala("C.I. de Sistemas", 0, 454, 28, 79, 179, Lado.Oeste),
        new Sala("Oficina del guardia", 0, 533, 130, 83, 65, Lado.Oeste),
        new Sala("Escalera única", 0, 616, 28, 119, 161, Lado.Sur),
        new Sala("Ascensores", 0, 630, 200, 90, 40, Lado.Ninguno),
        new Sala("Sala de profesores", 0, 735, 28, 187, 161, Lado.Oeste),
        new Sala("Oficina", 0, 922, 28, 171, 161, Lado.Oeste),
        new Sala("Ingreso principal", 0, 922, 189, 171, 158, Lado.Este),

        // ---------- Piso 1 ----------
        new Sala("Aula 17", 1, 115, 45, 105, 125, Lado.Sur),
        new Sala("Aula 15", 1, 220, 45, 105, 125, Lado.Sur),
        new Sala("Aula 13", 1, 325, 45, 105, 125, Lado.Sur),
        new Sala("Aula 11", 1, 430, 45, 105, 125, Lado.Sur),
        new Sala("Aula 16", 1, 225, 365, 110, 150, Lado.Norte),
        new Sala("Aula 14", 1, 335, 365, 115, 150, Lado.Norte),
        new Sala("Aula 12", 1, 450, 365, 125, 150, Lado.Norte),
        new Sala("Espacio común", 1, 115, 365, 105, 150, Lado.Norte),
        new Sala("Baño mujeres", 1, 45, 45, 62, 175, Lado.Este),
        new Sala("Baño hombres", 1, 45, 340, 62, 175, Lado.Este),
        new Sala("Ambiente 1", 1, 545, 45, 105, 100, Lado.Sur),
        new Sala("Ambiente 2", 1, 800, 45, 105, 100, Lado.Sur),
        new Sala("Ascensores", 1, 660, 45, 130, 120, Lado.Ninguno),
        new Sala("Escalera ancha 1", 1, 575, 365, 150, 150, Lado.Norte),
        new Sala("Escalera 2", 1, 745, 365, 165, 150, Lado.Norte),
        new Sala("CPD", 1, 915, 45, 78, 185, Lado.Oeste),
        new Sala("Oficina admin", 1, 915, 330, 78, 185, Lado.Oeste),
        new Sala("Balcón", 1, 998, 45, 77, 470, Lado.Oeste),

        // ---------- Piso 2 ----------
        new Sala("Aula 27", 2, 115, 45, 105, 125, Lado.Sur),
        new Sala("Aula 25", 2, 220, 45, 105, 125, Lado.Sur),
        new Sala("Aula 23", 2, 325, 45, 105, 125, Lado.Sur),
        new Sala("Aula 21", 2, 430, 45, 105, 125, Lado.Sur),
        new Sala("Aula 26", 2, 225, 365, 110, 150, Lado.Norte),
        new Sala("Aula 24", 2, 335, 365, 115, 150, Lado.Norte),
        new Sala("Aula 22", 2, 450, 365, 125, 150, Lado.Norte),
        new Sala("Espacio común", 2, 115, 365, 105, 150, Lado.Norte),
        new Sala("Baño mujeres", 2, 45, 45, 62, 175, Lado.Este),
        new Sala("Baño hombres", 2, 45, 340, 62, 175, Lado.Este),
        new Sala("Ambiente 1", 2, 545, 45, 105, 100, Lado.Sur),
        new Sala("Ambiente 2", 2, 800, 45, 105, 100, Lado.Sur),
        new Sala("Ascensores", 2, 660, 45, 130, 120, Lado.Ninguno),
        new Sala("Escalera ancha 1", 2, 575, 365, 150, 150, Lado.Norte),
        new Sala("Escalera ancha 2", 2, 745, 365, 165, 150, Lado.Norte),
        new Sala("Sala de reuniones", 2, 915, 45, 78, 185, Lado.Oeste),
        new Sala("Dir. Redes y Telecom.", 2, 997, 45, 78, 185, Lado.Oeste),
        new Sala("Escalera caracol", 2, 915, 235, 160, 90, Lado.Ninguno),
        new Sala("Dir. Ing. en Sistemas", 2, 915, 330, 78, 185, Lado.Oeste),
        new Sala("Dir. Ing. Informática", 2, 997, 330, 78, 185, Lado.Oeste),

        // ---------- Piso 3 ----------
        new Sala("Aula 37", 3, 115, 45, 105, 125, Lado.Sur),
        new Sala("Aula 35", 3, 220, 45, 105, 125, Lado.Sur),
        new Sala("Aula 33", 3, 325, 45, 105, 125, Lado.Sur),
        new Sala("Aula 31", 3, 430, 45, 105, 125, Lado.Sur),
        new Sala("Aula 38", 3, 115, 365, 110, 150, Lado.Norte),
        new Sala("Aula 36", 3, 225, 365, 110, 150, Lado.Norte),
        new Sala("Aula 34", 3, 335, 365, 115, 150, Lado.Norte),
        new Sala("Aula 32", 3, 450, 365, 125, 150, Lado.Norte),
        new Sala("Baño mujeres", 3, 45, 45, 62, 175, Lado.Este),
        new Sala("Baño hombres", 3, 45, 340, 62, 175, Lado.Este),
        new Sala("Ambiente 1", 3, 545, 45, 105, 100, Lado.Sur),
        new Sala("Ambiente 2", 3, 800, 45, 105, 100, Lado.Sur),
        new Sala("Ascensores", 3, 660, 45, 130, 120, Lado.Ninguno),
        new Sala("Escalera ancha 1", 3, 575, 365, 150, 150, Lado.Norte),
        new Sala("Escalera ancha 2", 3, 745, 365, 165, 150, Lado.Norte),
        new Sala("Vicedecanato", 3, 915, 45, 160, 185, Lado.Oeste),
        new Sala("Escalera caracol", 3, 915, 235, 160, 90, Lado.Ninguno),
        new Sala("Decanato", 3, 915, 330, 160, 185, Lado.Oeste),

        // ---------- Piso 4 (laboratorios) ----------
        new Sala("Lab 47", 4, 115, 45, 105, 125, Lado.Sur),
        new Sala("Lab 45", 4, 220, 45, 105, 125, Lado.Sur),
        new Sala("Lab 43", 4, 325, 45, 105, 125, Lado.Sur),
        new Sala("Lab 41", 4, 430, 45, 105, 125, Lado.Sur),
        new Sala("Lab 48", 4, 115, 365, 110, 150, Lado.Norte),
        new Sala("Lab 46", 4, 225, 365, 110, 150, Lado.Norte),
        new Sala("Lab 44", 4, 335, 365, 115, 150, Lado.Norte),
        new Sala("Lab 42", 4, 450, 365, 125, 150, Lado.Norte),
        new Sala("Baño mujeres", 4, 45, 45, 62, 175, Lado.Este),
        new Sala("Baño hombres", 4, 45, 340, 62, 175, Lado.Este),
        new Sala("Sala encargado de cómputo", 4, 545, 45, 105, 100, Lado.Sur),
        new Sala("Ascensores", 4, 660, 45, 130, 120, Lado.Ninguno),
        new Sala("Sala de auxiliares", 4, 800, 45, 105, 100, Lado.Sur),
        new Sala("Escalera 1", 4, 575, 365, 90, 150, Lado.Norte),
        new Sala("Escalera 2", 4, 685, 365, 90, 150, Lado.Norte),
        new Sala("Terraza", 4, 780, 365, 130, 150, Lado.Ninguno),
        new Sala("Auditorio", 4, 915, 45, 160, 470, Lado.Oeste),
    };

    // Huecos en la losa: por ahí pasan las escaleras y el caracol.
    public static readonly Hueco[] Huecos =
    {
        // Un solo hueco de escalera en todos los pisos, para que los tramos suban alineados.
        new Hueco(0, 533, 45, 197, 150),
        new Hueco(1, 620, 365, 110, 150),
        new Hueco(2, 620, 365, 110, 150),
        new Hueco(2, 915, 235, 160, 90),
        new Hueco(3, 620, 365, 110, 150),
        new Hueco(3, 915, 235, 160, 90),
        new Hueco(4, 620, 365, 110, 150),
    };
}
