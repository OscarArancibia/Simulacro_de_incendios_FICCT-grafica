using UnityEngine;
using UnityEngine.InputSystem;

// Mueve al jugador en primera persona con CharacterController e Input Actions.
[RequireComponent(typeof(CharacterController))]
public class ControladorPrimeraPersona : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] Transform camara;
    [SerializeField] InputActionReference accionMover;
    [SerializeField] InputActionReference accionMirar;
    [SerializeField] InputActionReference accionCorrer;

    [Header("Velocidades (m/s)")]
    [SerializeField] float velocidadCaminar = 3.2f;
    [SerializeField] float velocidadCorrer = 5.4f;
    [SerializeField] float gravedad = -20f;

    [Header("Correr (Shift) y saltar (Espacio)")]
    [SerializeField] float alturaSalto = 1.1f;          // metros
    [SerializeField] float campoVisionCorriendo = 8f;   // grados extra de FOV al correr (sensación de velocidad)

    [Header("Mirada")]
    [SerializeField] float sensibilidad = 0.12f;
    [SerializeField] float limiteVertical = 85f;

    [Header("Agacharse (tecla C o Ctrl)")]
    [SerializeField] float alturaAgachado = 1.0f;
    [SerializeField] float velocidadAgachado = 1.6f;

    CharacterController controlador;
    float velocidadVertical;
    float giroVertical;
    float alturaDePie, camaraDePie;
    Vector3 centroDePie;
    float ultimoEnSuelo = -1f, saltoPedido = -1f, fovBase;
    Camera cam;

    public bool Corriendo { get; private set; }

    public bool Agachado { get; private set; }

    void Awake()
    {
        controlador = GetComponent<CharacterController>();
        alturaDePie = controlador.height;
        centroDePie = controlador.center;
        camaraDePie = camara.localPosition.y;
        cam = camara.GetComponent<Camera>();
        if (cam != null) fovBase = cam.fieldOfView;
    }

    void OnEnable()
    {
        accionMover.action.Enable();
        accionMirar.action.Enable();
        accionCorrer.action.Enable();
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void OnDisable()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void Update()
    {
        Agacharse();
        Mirar();
        Mover();
    }

    // Mientras se mantenga C o Ctrl, el jugador va agachado: más bajo y más lento (el humo le hace menos daño).
    void Agacharse()
    {
        Keyboard k = Keyboard.current;
        bool quiere = k != null && (k.cKey.isPressed || k.leftCtrlKey.isPressed);
        if (!quiere && Agachado)
        {
            // Solo se levanta si no hay techo encima.
            Vector3 p = transform.position + Vector3.up * (alturaAgachado + 0.05f);
            if (Physics.SphereCast(p, controlador.radius * 0.9f, Vector3.up, out _, alturaDePie - alturaAgachado, ~0, QueryTriggerInteraction.Ignore))
                quiere = true;
        }
        Agachado = quiere;
        float h = Agachado ? alturaAgachado : alturaDePie;
        controlador.height = Mathf.MoveTowards(controlador.height, h, Time.deltaTime * 4f);
        controlador.center = new Vector3(centroDePie.x, centroDePie.y - (alturaDePie - controlador.height) / 2f, centroDePie.z);
        Vector3 c = camara.localPosition;
        c.y = Mathf.MoveTowards(c.y, camaraDePie - (alturaDePie - h), Time.deltaTime * 4f);
        camara.localPosition = c;
    }

    void Mirar()
    {
        Vector2 raton = accionMirar.action.ReadValue<Vector2>() * sensibilidad;

        // El cuerpo gira a los lados y solo la cámara mira arriba y abajo.
        transform.Rotate(0f, raton.x, 0f);
        giroVertical = Mathf.Clamp(giroVertical - raton.y, -limiteVertical, limiteVertical);
        camara.localRotation = Quaternion.Euler(giroVertical, 0f, 0f);
    }

    void Mover()
    {
        Vector2 entrada = accionMover.action.ReadValue<Vector2>();
        Keyboard k = Keyboard.current;
        bool shift = accionCorrer.action.IsPressed() || (k != null && (k.leftShiftKey.isPressed || k.rightShiftKey.isPressed));
        Corriendo = shift && !Agachado && entrada.y > 0.1f;
        float velocidad = Agachado ? velocidadAgachado : (Corriendo ? Mathf.Max(velocidadCorrer, 6.5f) : velocidadCaminar);

        // Convierte la tecla pulsada en una dirección según hacia dónde mira el jugador.
        Vector3 direccion = transform.right * entrada.x + transform.forward * entrada.y;
        Vector3 movimiento = Vector3.ClampMagnitude(direccion, 1f) * velocidad;

        // La gravedad acumula velocidad hacia abajo mientras el jugador no toca el suelo.
        if (controlador.isGrounded)
        {
            ultimoEnSuelo = Time.time;
            if (velocidadVertical < 0f) velocidadVertical = -2f;
        }

        // Salto con Espacio: se recuerda la tecla un instante y se permite saltar justo después de dejar el borde.
        if (k != null && k.spaceKey.wasPressedThisFrame) saltoPedido = Time.time;
        if (!Agachado && Time.time - saltoPedido < 0.15f && Time.time - ultimoEnSuelo < 0.15f)
        {
            velocidadVertical = Mathf.Sqrt(2f * alturaSalto * -gravedad);
            saltoPedido = -1f;
            ultimoEnSuelo = -1f;
        }
        // Si choca la cabeza contra el techo, empieza a caer.
        if ((controlador.collisionFlags & CollisionFlags.Above) != 0 && velocidadVertical > 0f) velocidadVertical = 0f;

        velocidadVertical += gravedad * Time.deltaTime;
        movimiento.y = velocidadVertical;
        controlador.Move(movimiento * Time.deltaTime);

        if (cam != null)
            cam.fieldOfView = Mathf.MoveTowards(cam.fieldOfView, fovBase + (Corriendo ? campoVisionCorriendo : 0f), Time.deltaTime * 40f);
    }

    // CharacterController impide mover al jugador directamente: se apaga, se mueve y se enciende.
    public void Teletransportar(Vector3 posicion)
    {
        controlador.enabled = false;
        transform.position = posicion;
        controlador.enabled = true;
        velocidadVertical = 0f;
    }
}