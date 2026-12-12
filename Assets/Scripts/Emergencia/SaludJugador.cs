using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
 
// La vida del jugador. Si toca el fuego se prende: pierde vida poco a poco,
// la pantalla se pone roja y ve llamas. Si la vida llega a 0, pierde.
public class SaludJugador : MonoBehaviour
{
    [Header("Vida")]
    [SerializeField] float vidaMaxima = 100f;
    [SerializeField] float danoPorSegundo = 20f;
    [SerializeField] float segundosEnLlamas = 2f;   // sigue ardiendo un rato después de salir del fuego
 
    [Header("Referencias")]
    [SerializeField] ControladorPrimeraPersona controlador;
    [SerializeField] Slider barraVida;
    [SerializeField] Image pantallaRoja;
    [SerializeField] ParticleSystem llamasEnVista;
    [SerializeField] AudioSource sonidoQuemadura;
    [SerializeField] GameObject mensajeFinal;
 
    float vida;
    float tiempoEnLlamas;   // segundos que le quedan ardiendo
    bool derrotado;
 
    void Start()
    {
        vida = vidaMaxima;
        barraVida.maxValue = vidaMaxima;
        barraVida.value = vida;
        mensajeFinal.SetActive(false);
    }
 
    public bool Derrotado => derrotado;
    public float Vida => vida;
    public float VidaMaxima => vidaMaxima;
    float tiempoEnHumo;

    // Daño directo (humo, derrumbe). 'enHumo' hace que la pantalla se oscurezca un poco mientras dura.
    public void RecibirDano(float cantidad, bool enHumo = false)
    {
        if (derrotado) return;
        vida -= cantidad;
        barraVida.value = vida;
        if (enHumo) tiempoEnHumo = 0.3f;
        if (vida <= 0f) Perder();
    }

    // El humo de varios focos no se suma: cuenta el más fuerte de cada cuadro (vida por segundo).
    float humoEsteCuadro;
    public void Humo(float danoPorSegundo)
    {
        humoEsteCuadro = Mathf.Max(humoEsteCuadro, danoPorSegundo);
    }

    // Lo usa el punto médico (cruz de salud de la caseta).
    public void Curar(float cantidad)
    {
        if (derrotado) return;
        vida = Mathf.Min(vidaMaxima, vida + cantidad);
        barraVida.value = vida;
    }

    // La llama el fuego en cada cuadro mientras el jugador lo toca.
    public void Prender()
    {
        tiempoEnLlamas = segundosEnLlamas;
    }
 
    void Update()
    {
        if (derrotado)
        {
            // Con R se vuelve a cargar la escena desde el principio.
            if (Keyboard.current.rKey.wasPressedThisFrame)
            {
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            }
            return;
        }
 
        if (humoEsteCuadro > 0f)
        {
            RecibirDano(humoEsteCuadro * Time.deltaTime, true);
            humoEsteCuadro = 0f;
            if (derrotado) return;
        }

        bool ardiendo = tiempoEnLlamas > 0f;
        if (ardiendo)
        {
            tiempoEnLlamas -= Time.deltaTime;
            // Time.deltaTime son los segundos desde el cuadro anterior:
            // multiplicar por él hace que se pierda danoPorSegundo en cada segundo.
            vida -= danoPorSegundo * Time.deltaTime;
            barraVida.value = vida;
            if (vida <= 0f)
            {
                Perder();
                return;
            }
        }
 
        MostrarQuemadura(ardiendo);
    }
 
    void MostrarQuemadura(bool ardiendo)
    {
        // Cuanta menos vida, más roja la pantalla. Mientras arde, además titila.
        float alfa = (1f - vida / vidaMaxima) * 0.5f;
        if (tiempoEnHumo > 0f)
        {
            tiempoEnHumo -= Time.deltaTime;
            alfa += 0.1f;
        }
        if (ardiendo)
        {
            alfa += 0.15f + Mathf.PingPong(Time.time * 2f, 0.15f);
        }
        Color color = pantallaRoja.color;
        color.a = alfa;
        pantallaRoja.color = color;
 
        // Enciende o apaga las llamas y el sonido solo cuando cambia el estado.
        if (ardiendo && !llamasEnVista.isPlaying)
        {
            llamasEnVista.Play();
            sonidoQuemadura.Play();
        }
        else if (!ardiendo && llamasEnVista.isPlaying)
        {
            llamasEnVista.Stop();
            sonidoQuemadura.Stop();
        }
    }
 
    void Perder()
    {
        derrotado = true;
        vida = 0f;
        barraVida.value = 0f;
        controlador.enabled = false;   // ya no se mueve, y su OnDisable libera el ratón
        llamasEnVista.Stop();
        sonidoQuemadura.Stop();
        // La pantalla final la muestra GestorPartida (así no sale "TE QUEMASTE" dos veces).
        Debug.Log("El jugador se quemó.");
    }
}
