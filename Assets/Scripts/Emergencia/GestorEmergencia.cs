using System;
using UnityEngine;
using UnityEngine.Events;

public class GestorEmergencia : MonoBehaviour
{

    [SerializeField] float segundosAntesDeEmpezar = 5f;
    [SerializeField] UnityEvent alIniciarEmergencia;

    // Para scripts que se crean por código (las personas): se enteran sin tener que enlazarlas en el Inspector.
    public static event Action AlIniciar;
    public static bool Activa { get; private set; }

    void Awake()
    {
        Activa = false;
    }

    void Start()
    {
        Invoke(nameof(IniciarEmergencia), segundosAntesDeEmpezar);        
    }

    public void IniciarEmergencia()
    {
        Debug.Log("!Empezo la emergencia!");
        Activa = true;
        alIniciarEmergencia.Invoke();
        AlIniciar?.Invoke();
    }
}
