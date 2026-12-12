# Simulacro de incendio FICCT

Simulador en primera persona de un incendio en el edificio de la **FICCT (Módulo 236, UAGRM – Santa Cruz de la Sierra)**, hecho en **Unity 6 (6000.6.12f1) con URP**. El jugador debe evacuar, salvar a las personas atrapadas, usar extintores contra los fuegos pequeños y llegar al punto de encuentro en el estacionamiento antes de que el fuego y el humo lo impidan.

Segundo parcial – Graficación – 12/12/2026.

---

## Cómo ejecutar

**Ejecutable (sin abrir Unity):** abrir `Builds/Windows/SimulacroFICCT.exe`. La carpeta `Builds/` no está en el repositorio: el ejecutable se entrega aparte, como un .zip en *Releases*.

**Desde Unity:**
1. Abrir el proyecto con Unity **6000.6.12f1**.
2. Abrir la escena `Assets/Scenes/Escenario.unity`.
3. Presionar **Play**.

Para generar el ejecutable: menú **FICCT > Compilar ejecutable Windows**, que lo deja en `Builds/Windows/`.

---

## Controles

| Tecla | Acción |
|---|---|
| **W A S D** | Caminar |
| **Ratón** | Mirar |
| **Shift** | Correr |
| **Espacio** | Saltar |
| **C** o **Ctrl** (mantener) | Agacharse: el humo hace menos daño |
| **E** | Abrir/cerrar puertas, recoger el extintor, guiar a una persona atrapada, rescatar a un gato |
| **Clic izquierdo** o **F** (mantener) | Usar el extintor |
| **Q** | Soltar o lanzar el extintor |
| **R** | Reiniciar desde la pantalla de resultados |
| **Esc** | Liberar el ratón |

---

## Cómo se juega

1. **Clases normales (40 s):** las 22 personas siguen su rutina. Caminan por el pasillo y entran y salen de las aulas.
2. **Emergencia:** suena la alarma. Se cortan las luces normales y quedan solo las de emergencia, y las señales de salida cambian de color. El fuego empieza en el Aula 24 (piso 2) y se propaga a otras zonas y pisos.
3. Las personas evacúan por la escalera principal o por la puerta de emergencia hacia la escalera exterior, y se reúnen en el **estacionamiento** (punto de encuentro).
4. A los ~30 s de emergencia hay un **derrumbe** en el pasillo del piso 2. Las personas recalculan su ruta y su señal de salida pasa a "bloqueada".
5. La partida termina:
   - **Con éxito:** todas las personas están a salvo (*¡Evacuación completa!*) o el jugador apagó todos los focos (*¡Incendio mitigado!*).
   - **Con fracaso:** el jugador se queda sin vida (*Te quemaste*) o se queman **2 personas**.
6. La **pantalla de resultados** muestra el tiempo de evacuación, las personas a salvo y quemadas, las misiones cumplidas y si el simulacro fue un éxito o un fracaso. Con **R** se reinicia.

---

## Misiones

| Misión | Cómo se cumple |
|---|---|
| **Salvar a las personas atrapadas (3)** | Están quietas pidiendo ayuda en el Aula 22 (piso 2), el Aula 36 (piso 3) y el Laboratorio 45 (piso 4). Acércate y presiona **E** para que te sigan. Al salir del edificio van solas al punto de encuentro. |
| **Apagar fuegos con el extintor** | Recoge un extintor (hay en el hall, en los pasillos de cada piso y en la caseta) y apaga al menos un fuego pequeño. |
| **Llegar al punto médico de la caseta** | La caseta del guardia, junto al estacionamiento, tiene una cruz de salud: cura la vida y recarga el extintor. |
| **Salvar al Ing. Kevin y a la Ing. Blanca** | Son los gatos de la facultad. Kevin, gris atigrado y gordito, está en el pasillo del piso 3. Blanca, siamesa, está en el pasillo del piso 4. Maúllan para que los encuentres: presiona **E** para cargarlos y sácalos del edificio. |
| **Mitigar el incendio** | Apagar todos los focos antes de que se vuelvan grandes. |

---

## Dónde está implementado cada requerimiento

Todos los scripts están en `Assets/Scripts/`.

### 1. Ambiente de la FICCT

| Requerimiento | Implementación |
|---|---|
| Edificio de 4 pisos con aulas, laboratorios, escalera | `Edificio/GeneradorEdificioFICCT*.cs` (generador por partes: planta, pisos, fachada, mobiliario, escalera interna, señales) y `Edificio/DatosFICCT.cs` (datos de cada sala). PB + 4 pisos a escala real (62,4 m × 25,4 m). |
| Patio / punto de encuentro | Estacionamiento al frente del edificio (`Edificio/GeneradorEdificioFICCT.Exteriores.cs`) con el objeto `PuntoEncuentro`. |
| Dos salidas, una de emergencia | Ingreso principal en PB y **puerta de emergencia** en cada piso hacia la **escalera exterior** (`GeneradorEdificioFICCT.Exteriores.cs`). |
| Colisiones coherentes | Colliders en paredes, puertas y mobiliario; jugador con `CharacterController` (`ControladorPrimeraPersona.cs`); límites del escenario en `LimiteEscenario.cs`. |

### 2. Más personas en movimiento

| Requerimiento | Implementación |
|---|---|
| 22 personas con NavMesh en distintas aulas y pisos | `Emergencia/RutinaPersona.cs` (`NavMeshAgent`). Se colocan con el menú **FICCT > Simulacro > 2. Colocar personas** (`Edificio/Editor/SimulacroFICCTEditor.cs`). NavMesh horneado con `NavMeshSurface` (menú 1). |
| Actividad propia antes de la alarma | `RutinaPersona.cs`, estados `Rutina` y `Esperando`: recorren su aula, el pasillo y las aulas vecinas. |
| Evacuación al sonar la alarma | `Emergencia/GestorEmergencia.cs` (evento `AlIniciar`) → `RutinaPersona.AlIniciarEmergencia()`. La ruta va por tramos piso a piso. |
| Comportamientos distintos | Tipos `Normal`, `Apurada`, `Lenta` y `Desorientada`, con velocidades y rutas distintas: escalera principal o escalera de emergencia. |
| Persona que se queda quieta hasta que la guían | Tipo `Desorientada`: estado `Quieta` → `Siguiendo` con la tecla **E**. |

### 3. Misiones extra

| Requerimiento | Implementación |
|---|---|
| 3 personas atrapadas que siguen con **E** | `RutinaPersona.cs` (tipo `Desorientada`, 3 personas: Aula 22, Aula 36, Lab. 45). |
| Misiones adicionales | Extintor (`Emergencia/UsarExtintor.cs`), punto médico (`Emergencia/PuntoMedio.cs`), rescate de los gatos (`Emergencia/Gato.cs`) y mitigar el incendio (`Emergencia/EscenarioIncendio.cs`). |
| Pantalla de resultados y reinicio | `Emergencia/GestorPartida.cs`: tiempo, personas salvadas, misiones `[OK]/[--]`, éxito o fracaso, y **R** para reiniciar. |

### 4. Nuevas implementaciones

| Requerimiento | Implementación |
|---|---|
| **4.1 Extintor** (raycast + partículas; los fuegos grandes no se apagan) | `Emergencia/Extintor.cs` (objeto con `Rigidbody`, carga) y `Emergencia/UsarExtintor.cs` (recoger con E; chorro con partículas y sonido; los fuegos se detectan delante de la cámara y un **raycast** comprueba que no haya pared en medio). `Fuego.RecibirExtintor()` devuelve `false` si el fuego es **grande** y muestra "¡Ese fuego es demasiado grande! Evacúa". |
| **4.2 Propagación del fuego y del humo** | `Emergencia/EscenarioIncendio.cs`: **corrutinas** que encienden focos por tiempo y propagan el fuego a la zona libre más cercana (95 zonas, hasta 34 focos). `Emergencia/Fuego.cs`: cada fuego crece con el tiempo y genera humo alrededor. |
| Más daño de pie que agachado | `Fuego.cs` (`danoHumoDePie = 4`, `danoHumoAgachado = 1` por segundo) + `SaludJugador.Humo()` + agacharse en `ControladorPrimeraPersona.cs`. |
| **4.3 Ruta bloqueada** (`NavMeshObstacle` con carve) | `Emergencia/Derrumbe.cs`: a los ~30 s activa escombros con un `NavMeshObstacle` con **carve** en el pasillo del piso 2 y llama a `RutinaPersona.RecalcularRuta()`. Las personas usan su ruta alternativa si la ruta queda incompleta. |
| **4.4 Señalización con Shader Graph** | `Assets/Shaders/SenalSalida.shadergraph`: propiedad `_Estado` → **0 normal** (verde fijo), **1 emergencia** (parpadeo), **2 salida bloqueada** (rojo). `EscenarioIncendio.cs` cambia el estado de cada señal. |
| Cortar luces normales, solo luces de emergencia | `EscenarioIncendio.cs`: al empezar la emergencia apaga las luminarias (las 918 de tipo "Tubo"), baja la luz ambiente y enciende las 25 luces de emergencia. |

---

## Estructura del proyecto

```
Assets/
  Scenes/Escenario.unity          Escena principal
  Scripts/
    ControladorPrimeraPersona.cs  Movimiento, correr, saltar, agacharse
    LimiteEscenario.cs            No salir del escenario
    Edificio/                     Generación del edificio FICCT, puertas y señales
      Editor/                     Menús FICCT > Simulacro (NavMesh, personas, incendio, gatos, build)
    Emergencia/                   Alarma, fuego, humo, extintor, derrumbe, personas, gatos, partida
  Shaders/SenalSalida.shadergraph Señales de salida
  Materiales/                     Materiales del edificio, fuego, señales y gatos
```

**Menús del editor** (**FICCT > Simulacro**), en orden: 1. Hornear NavMesh · 2. Colocar personas · 3. Verificar rutas · 4. Ajustar límites y alarma · 5. Preparar incendio y emergencia · 6. Colocar gatos.

---

## Autor

**Oscar Diego Arancibia Merlos** – Ingeniería Informática, FICCT – UAGRM.
