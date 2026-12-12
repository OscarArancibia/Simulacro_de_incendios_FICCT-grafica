using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Menú del editor: coloca a los gatos de la facultad para la misión secundaria.
// Ing. Kevin (gris atigrado, gordito) en el pasillo del piso 3 e Ing. Blanca (siamesa) en el pasillo del piso 4.
public static class GatosEditor
{
    const float PISO = 3.5f;

    [MenuItem("FICCT/Simulacro/6. Colocar gatos (Ing. Kevin e Ing. Blanca)")]
    static void Colocar()
    {
        GameObject edificio = GameObject.Find("Edificio FICCT");
        if (edificio == null) { Debug.LogError("No encontré 'Edificio FICCT'."); return; }
        Transform ed = edificio.transform;
        if (!AssetDatabase.IsValidFolder("Assets/Materiales/Gatos")) AssetDatabase.CreateFolder("Assets/Materiales", "Gatos");

        Material gris = Mat("Gato_Gris", new Color(0.47f, 0.44f, 0.4f), 0.15f);
        Material grisOscuro = Mat("Gato_GrisOscuro", new Color(0.2f, 0.19f, 0.17f), 0.1f);
        Material crema = Mat("Gato_Crema", new Color(0.93f, 0.88f, 0.8f), 0.15f);
        Material cafe = Mat("Gato_CafeOscuro", new Color(0.24f, 0.16f, 0.12f), 0.1f);
        Material rosa = Mat("Gato_Rosa", new Color(0.9f, 0.6f, 0.62f), 0.3f);
        Material ojoVerde = Mat("Gato_OjoVerde", new Color(0.75f, 0.8f, 0.25f), 0.85f);
        Material ojoAzul = Mat("Gato_OjoAzul", new Color(0.35f, 0.65f, 0.95f), 0.85f);
        Material blanco = Mat("Gato_Blanco", new Color(0.95f, 0.94f, 0.92f), 0.15f);

        GameObject viejo = GameObject.Find("Gatos");
        if (viejo != null) Undo.DestroyObjectImmediate(viejo);
        GameObject raiz = new GameObject("Gatos");
        Undo.RegisterCreatedObjectUndo(raiz, "Colocar gatos");

        Crear(raiz.transform, "Ing. Kevin", Gato.Raza.AtigradoGris, 1.45f,
              new[] { gris, grisOscuro, rosa, ojoVerde, blanco }, ed.TransformPoint(new Vector3(40.5f, 3 * PISO, 12.4f)), 200f);
        Crear(raiz.transform, "Ing. Blanca", Gato.Raza.Siames, 1f,
              new[] { crema, cafe, rosa, ojoAzul, blanco }, ed.TransformPoint(new Vector3(9.5f, 4 * PISO, 11.3f)), 120f);

        EditorSceneManager.MarkSceneDirty(raiz.scene);
        Debug.Log("Gatos colocados: Ing. Kevin (piso 3) e Ing. Blanca (piso 4).");
    }

    static void Crear(Transform padre, string nombre, Gato.Raza raza, float gordura, Material[] mats, Vector3 pos, float giro)
    {
        GameObject go = new GameObject(nombre);
        go.transform.SetParent(padre, false);
        // Apoyado sobre el piso (por si hay algún desnivel).
        if (Physics.Raycast(pos + Vector3.up * 1.5f, Vector3.down, out RaycastHit h, 3f, ~0, QueryTriggerInteraction.Ignore)) pos = h.point;
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(0f, giro, 0f);
        go.AddComponent<Gato>().Configurar(nombre, raza, gordura, mats);
    }

    static Material Mat(string nombre, Color color, float brillo)
    {
        string ruta = $"Assets/Materiales/Gatos/{nombre}.mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(m, ruta);
        }
        m.SetColor("_BaseColor", color);
        m.SetFloat("_Smoothness", brillo);
        EditorUtility.SetDirty(m);
        return m;
    }
}
