using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Mensajes cortos en pantalla (los usan el extintor, el derrumbe, el punto médico...).
public static class Mensajes
{
    public static string Texto { get; private set; }
    public static float Hasta { get; private set; }
    public static void Mostrar(string texto, float segundos = 3f)
    {
        Texto = texto;
        Hasta = Time.time + segundos;
    }
}

// Lleva la partida: HUD con el estado (personas a salvo, fuegos, extintor) y la pantalla de resultados.
// La partida termina:
// - con ÉXITO cuando todas las personas llegaron al punto de encuentro, o cuando el jugador apagó todos los focos
//   y el incendio quedó mitigado;
// - con FRACASO si el jugador se quema / se asfixia.
// En la pantalla de resultados: tiempo de evacuación, personas salvadas, misiones cumplidas y éxito o fracaso.
// Con R se reinicia.
public class GestorPartida : MonoBehaviour
{
    TextMeshProUGUI hud, mensaje, extintor, titulo, detalle;
    GameObject panel;
    SaludJugador salud;
    UsarExtintor usar;
    ControladorPrimeraPersona controlador;
    RutinaPersona[] personas;
    float inicioEmergencia = -1f;
    bool terminado;

    void OnEnable() => GestorEmergencia.AlIniciar += AlIniciar;
    void OnDisable() => GestorEmergencia.AlIniciar -= AlIniciar;
    void AlIniciar() => inicioEmergencia = Time.time;

    void Start()
    {
        RutinaPersona.ReiniciarQuemadas();
        salud = FindAnyObjectByType<SaludJugador>();
        usar = FindAnyObjectByType<UsarExtintor>();
        controlador = FindAnyObjectByType<ControladorPrimeraPersona>();
        personas = FindObjectsByType<RutinaPersona>();
        CrearInterfaz();
        PuntoMedio.Visitado = false;
    }

    void CrearInterfaz()
    {
        GameObject c = new GameObject("HUD Partida", typeof(Canvas), typeof(CanvasScaler));
        Canvas canvas = c.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;
        CanvasScaler cs = c.GetComponent<CanvasScaler>();
        cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        cs.referenceResolution = new Vector2(1920, 1080);

        hud = Texto(c.transform, new Vector2(0f, 1f), new Vector2(30f, -60f), new Vector2(760f, 220f), 28, TextAlignmentOptions.TopLeft);
        extintor = Texto(c.transform, new Vector2(1f, 0f), new Vector2(-30f, 40f), new Vector2(700f, 120f), 30, TextAlignmentOptions.BottomRight);
        mensaje = Texto(c.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, -180f), new Vector2(1400f, 120f), 38, TextAlignmentOptions.Center);
        mensaje.color = new Color(1f, 0.85f, 0.3f);

        panel = new GameObject("Resultados", typeof(Image));
        panel.transform.SetParent(c.transform, false);
        RectTransform pr = panel.GetComponent<RectTransform>();
        pr.anchorMin = Vector2.zero; pr.anchorMax = Vector2.one; pr.offsetMin = pr.offsetMax = Vector2.zero;
        panel.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.82f);
        titulo = Texto(panel.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, 250f), new Vector2(1600f, 160f), 90, TextAlignmentOptions.Center);
        detalle = Texto(panel.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, -90f), new Vector2(1300f, 520f), 38, TextAlignmentOptions.Top);
        panel.SetActive(false);
    }

    static TextMeshProUGUI Texto(Transform padre, Vector2 ancla, Vector2 pos, Vector2 tam, float size, TextAlignmentOptions al)
    {
        GameObject go = new GameObject("Texto", typeof(RectTransform));
        go.transform.SetParent(padre, false);
        RectTransform r = go.GetComponent<RectTransform>();
        r.anchorMin = r.anchorMax = r.pivot = ancla;
        r.anchoredPosition = pos;
        r.sizeDelta = tam;
        TextMeshProUGUI t = go.AddComponent<TextMeshProUGUI>();
        t.fontSize = size;
        t.alignment = al;
        t.color = Color.white;
        t.outlineWidth = 0.2f;
        t.outlineColor = Color.black;
        return t;
    }

    int Llegaron(out int guiadas, out int desorientadas)
    {
        int n = 0; guiadas = 0; desorientadas = 0;
        foreach (RutinaPersona p in personas)
        {
            if (p == null) continue;
            if (p.Desorientada) desorientadas++;
            if (p.Llego) { n++; if (p.Desorientada) guiadas++; }
        }
        return n;
    }

    void Update()
    {
        if (terminado)
        {
            if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            return;
        }

        int llegaron = Llegaron(out int guiadas, out int desorientadas);
        EscenarioIncendio esc = EscenarioIncendio.Instancia;
        bool emergencia = inicioEmergencia >= 0f;
        string t = emergencia
            ? $"<b>EMERGENCIA</b>  {Tiempo(Time.time - inicioEmergencia)}\n" +
              $"Personas a salvo: {llegaron}/{personas.Length}\n" +
              (RutinaPersona.Quemadas > 0 ? $"<color=#FF5050>Personas quemadas: {RutinaPersona.Quemadas}/2</color>\n" : "") +
              $"Personas atrapadas salvadas: {guiadas}/{desorientadas}\n" +
              $"Fuegos activos: {Fuego.Activos.Count}   Apagados: {Fuego.Apagados}\n" +
              (Gato.Todos.Count > 0 ? $"Gatos rescatados: {Gato.Rescatados}/{Gato.Todos.Count}\n" : "") +
              "<size=70%>Shift: correr · Espacio: saltar · C/Ctrl: agacharse (menos humo) · E: recoger/guiar/puertas</size>"
            : "Clases normales en la FICCT...\n<size=70%>Shift: correr · Espacio: saltar · C/Ctrl: agacharse · E: recoger/guiar/puertas</size>";
        hud.text = t;
        mensaje.text = Time.time < Mensajes.Hasta ? Mensajes.Texto : "";

        if (usar != null && usar.EnMano != null)
            extintor.text = $"Extintor {Mathf.CeilToInt(usar.EnMano.Carga / usar.EnMano.CargaMaxima * 100f)}%\n<size=70%>Clic izq./F: usar · Q: soltar</size>";
        else extintor.text = "";

        if (salud != null && salud.Derrotado) Terminar(false, "TE QUEMASTE", llegaron, guiadas, desorientadas);
        else if (RutinaPersona.Quemadas >= 2) Terminar(false, "SE QUEMARON 2 PERSONAS", llegaron, guiadas, desorientadas);
        else if (emergencia && personas.Length > 0 && llegaron + RutinaPersona.Quemadas == personas.Length) Terminar(true, "¡EVACUACIÓN COMPLETA!", llegaron, guiadas, desorientadas);
        else if (emergencia && esc != null && esc.Mitigado) Terminar(true, "¡INCENDIO MITIGADO!", llegaron, guiadas, desorientadas);
    }

    void Terminar(bool exito, string encabezado, int llegaron, int guiadas, int desorientadas)
    {
        terminado = true;
        float tiempo = inicioEmergencia >= 0f ? Time.time - inicioEmergencia : 0f;
        panel.SetActive(true);
        titulo.text = encabezado + "\n<size=55%>" + (exito ? "<color=#5CFF7A>SIMULACRO EXITOSO</color>" : "<color=#FF5050>SIMULACRO FALLIDO</color>") + "</size>";
        string Mark(bool ok) => ok ? "<color=#5CFF7A>[OK]</color>" : "<color=#FF5050>[--]</color>";
        detalle.text =
            $"Tiempo de evacuación: {Tiempo(tiempo)}\n" +
            $"Personas a salvo: {llegaron}/{personas.Length}" +
            (RutinaPersona.Quemadas > 0 ? $"   ·   <color=#FF5050>Quemadas: {RutinaPersona.Quemadas}</color>" : "") + "\n\n" +
            "<b>Misiones</b>\n" +
            $"{Mark(guiadas == desorientadas && desorientadas > 0)} Salvar a las personas atrapadas ({guiadas}/{desorientadas})\n" +
            $"{Mark(Fuego.Apagados > 0)} Apagar fuegos con el extintor ({Fuego.Apagados})\n" +
            $"{Mark(PuntoMedio.Visitado)} Llegar al punto médico de la caseta\n" +
            $"{Mark(Gato.Todos.Count > 0 && Gato.Rescatados == Gato.Todos.Count)} Salvar al Ing. Kevin y a la Ing. Blanca ({Gato.Rescatados}/{Gato.Todos.Count})\n" +
            $"{Mark(EscenarioIncendio.Instancia != null && EscenarioIncendio.Instancia.Mitigado)} Mitigar el incendio\n\n" +
            "<size=80%>Presiona <b>R</b> para reiniciar</size>";
        if (controlador != null) controlador.enabled = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    static string Tiempo(float s) => $"{(int)(s / 60f):00}:{(int)(s % 60f):00}";
}
