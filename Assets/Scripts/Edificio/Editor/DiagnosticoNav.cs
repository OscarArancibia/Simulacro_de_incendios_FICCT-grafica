using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

public static class DiagnosticoNav
{
    [MenuItem("FICCT/Simulacro/Diagnóstico NavMesh")]
    static void Diagnostico()
    {
        Transform ed = Object.FindAnyObjectByType<GeneradorEdificioFICCT>().transform;
        StringBuilder sb = new StringBuilder("DIAG\n");
        for (int n = 0; n <= 4; n++)
        {
            float y = n * 3.5f;
            Vector3 a = P(ed, 29f, y, 7.5f, sb, $"P{n} hall");
            sb.Append($"P{n}: ");
            for (float x = 1f; x <= 61f; x += 3f)
            {
                Vector3 b = P(ed, x, y, 11.85f, null, null);
                sb.Append(Estado(a, b));
            }
            sb.AppendLine();
            if (n > 0)
            {
                Vector3 abajo = P(ed, 29f, y - 3.5f, 7.5f, null, null);
                sb.AppendLine($"  P{n}->P{n - 1} hall: {Estado(a, abajo)}   emergencia descanso: {Estado(a, P(ed, -1.5f, y, 11.85f, null, null))}   descanso->suelo: {Estado(P(ed, -1.5f, y, 11.85f, null, null), P(ed, -2f, 0f, 8f, null, null))}");
            }
        }
        Debug.Log(sb.ToString());
    }

    static Vector3 P(Transform ed, float x, float y, float z, StringBuilder sb, string nom)
    {
        Vector3 w = ed.TransformPoint(new Vector3(x, y, z));
        bool ok = NavMesh.SamplePosition(w, out NavMeshHit h, 1.0f, NavMesh.AllAreas);
        if (sb != null) sb.AppendLine($"{nom} {(ok ? "en malla " + h.position : "SIN MALLA")}");
        return ok ? h.position : w + Vector3.down * 100f;
    }

    static string Estado(Vector3 a, Vector3 b)
    {
        NavMeshPath p = new NavMeshPath();
        if (!NavMesh.CalculatePath(a, b, NavMesh.AllAreas, p)) return "-";
        return p.status == NavMeshPathStatus.PathComplete ? "o" : "x";
    }

    [MenuItem("FICCT/Simulacro/Estado de las personas (en Play)")]
    static void EstadoPersonas()
    {
        StringBuilder sb = new StringBuilder("ESTADO PERSONAS\n");
        int llegaron = 0;
        foreach (RutinaPersona r in Object.FindObjectsByType<RutinaPersona>())
        {
            if (r.Llego) llegaron++;
            UnityEngine.AI.NavMeshAgent a = r.GetComponent<UnityEngine.AI.NavMeshAgent>();
            sb.AppendLine($"{r.name}: {r.EstadoActual} pos {r.transform.position} vel {a.velocity.magnitude:0.0} ruta {a.pathStatus}");
        }
        sb.Insert(0, $"Llegaron {llegaron}. ");
        Debug.Log(sb.ToString());
    }
}
