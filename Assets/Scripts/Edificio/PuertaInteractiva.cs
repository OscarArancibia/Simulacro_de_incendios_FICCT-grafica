using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;

// Puerta de madera con bisagra. Este objeto ES la bisagra: gira en Y para abrir.
// - El jugador abre o cierra con la tecla E la puerta más cercana (a menos de 'distancia' metros).
// - Se abre sola mientras una persona que evacúa (NavMeshAgent) está cerca, para no bloquearle el paso.
public class PuertaInteractiva : MonoBehaviour
{
    [SerializeField] float anguloAbierta = 90f;
    [SerializeField] float velocidad = 180f;          // grados por segundo
    [SerializeField] float distancia = 2.2f;          // alcance de la tecla E, en metros
    [SerializeField] bool abrirParaPersonas = true;
    [SerializeField] Vector3 centroLocal = new Vector3(0.5f, 1f, 0f);
    [SerializeField] bool abierta;

    static readonly List<PuertaInteractiva> todas = new List<PuertaInteractiva>();
    static Transform jugador;
    static int ultimoFrame = -1;

    Quaternion rotCerrada;
    float angulo;
    NavMeshAgent[] personas;

    public bool Abierta => abierta;

    // Lo llama el generador al crear la puerta.
    public void Configurar(float anguloAbierta, Vector3 centroLocal)
    {
        this.anguloAbierta = anguloAbierta;
        this.centroLocal = centroLocal;
    }

    public void Abrir() => abierta = true;
    public void Cerrar() => abierta = false;
    public void Alternar() => abierta = !abierta;

    void OnEnable() => todas.Add(this);
    void OnDisable() => todas.Remove(this);

    void Start()
    {
        rotCerrada = transform.localRotation;
        if (jugador == null)
        {
            ControladorPrimeraPersona c = FindAnyObjectByType<ControladorPrimeraPersona>();
            if (c != null) jugador = c.transform;
        }
        if (abrirParaPersonas) personas = FindObjectsByType<NavMeshAgent>();
        if (abierta) angulo = anguloAbierta;
    }

    Vector3 Centro => transform.TransformPoint(centroLocal);

    void Update()
    {
        // La tecla se revisa una sola vez por frame, para todas las puertas.
        if (ultimoFrame != Time.frameCount)
        {
            ultimoFrame = Time.frameCount;
            RevisarTecla();
        }

        bool abrir = abierta || (abrirParaPersonas && HayPersonaCerca());
        angulo = Mathf.MoveTowards(angulo, abrir ? anguloAbierta : 0f, velocidad * Time.deltaTime);
        transform.localRotation = rotCerrada * Quaternion.Euler(0f, angulo, 0f);
    }

    static void RevisarTecla()
    {
        if (jugador == null || Keyboard.current == null || !Keyboard.current.eKey.wasPressedThisFrame) return;

        PuertaInteractiva cercana = null;
        float mejor = float.MaxValue;
        foreach (PuertaInteractiva p in todas)
        {
            float d = Vector3.Distance(jugador.position + Vector3.up, p.Centro);
            if (d <= p.distancia && d < mejor)
            {
                mejor = d;
                cercana = p;
            }
        }
        if (cercana != null) cercana.Alternar();
    }

    bool HayPersonaCerca()
    {
        if (personas == null) return false;
        Vector3 c = Centro;
        foreach (NavMeshAgent a in personas)
        {
            if (a != null && (a.transform.position - c).sqrMagnitude < 2.25f) return true;
        }
        return false;
    }
}
