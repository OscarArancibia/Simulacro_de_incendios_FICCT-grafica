using UnityEditor;
using UnityEngine;

// Atajos de cámara para revisar el edificio en la vista de escena (menú FICCT > Vistas).
public static class VistasFICCT
{
    static void Ver(Vector3 pivote, Vector3 euler, float distancia)
    {
        SceneView v = SceneView.lastActiveSceneView;
        if (v == null) return;
        v.in2DMode = false;
        v.orthographic = false;
        v.isRotationLocked = false;
        v.LookAt(pivote, Quaternion.Euler(euler), distancia);
        v.Repaint();
    }

    [MenuItem("FICCT/Vistas/Exterior frente (norte)")] static void Frente() => Ver(new Vector3(31f, 8f, 13f), new Vector3(15f, 200f, 0f), 34f);
    [MenuItem("FICCT/Vistas/Exterior fondo (sur)")] static void Fondo() => Ver(new Vector3(31f, 8f, 13f), new Vector3(15f, 20f, 0f), 34f);
    [MenuItem("FICCT/Vistas/Exterior ingreso (este)")] static void Ingreso() => Ver(new Vector3(52f, 6f, 13f), new Vector3(12f, 250f, 0f), 22f);
    [MenuItem("FICCT/Vistas/Exterior muro 236 (oeste)")] static void Oeste() => Ver(new Vector3(5f, 9f, 13f), new Vector3(10f, 110f, 0f), 24f);
    [MenuItem("FICCT/Vistas/Piso 2 interior")] static void P2() => Ver(new Vector3(20f, 8.5f, 12f), new Vector3(60f, 0f, 0f), 14f);
    [MenuItem("FICCT/Vistas/Balcón piso 1")] static void Balcon() => Ver(new Vector3(53f, 4.5f, 12f), new Vector3(35f, 270f, 0f), 10f);

    // Genera la escalera de emergencia y el estacionamiento sin tocar el resto del edificio.
    [MenuItem("FICCT/Generar exteriores (escalera de emergencia y estacionamiento)")]
    static void GenerarExteriores()
    {
        GeneradorEdificioFICCT g = Object.FindAnyObjectByType<GeneradorEdificioFICCT>();
        if (g != null) g.GenerarSoloExteriores();
    }
    [MenuItem("FICCT/Vistas/Estacionamiento")] static void Estacionamiento() => Ver(new Vector3(30f, 2f, 32f), new Vector3(30f, 160f, 0f), 30f);
    [MenuItem("FICCT/Vistas/Escalera de emergencia")] static void Emergencia() => Ver(new Vector3(-1.5f, 7f, 14f), new Vector3(15f, 70f, 0f), 14f);
}
