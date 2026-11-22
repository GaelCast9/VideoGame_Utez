# Guía del jugador: introducción, objetivo, mapa, brillo y FPS (2026-11-22)

Pedido del usuario, después del primer `.exe`:
- que se vean los FPS desde un inicio, pero que se puedan ocultar;
- instrucciones de lo que debe hacer el personaje y el contexto, porque "si lo avientas así nada más, no sabe";
- un mapa para saber más cositas;
- que se iluminen los objetos tirados, para saber que se pueden agarrar;
- "nunca dejar al usuario solo".

Ninguna de estas cosas toca las escenas: todo se agrega en tiempo de juego. `LevelBootstrap` crea el objeto `GuiaNivel` en cada nivel, con `Prologo`, `GuiaNivel` y `MapaNivel`. `ItemPickup` agrega su `BrilloObjeto`.

## Qué ve el jugador

| Qué | Cuándo | Cómo se usa |
| --- | --- | --- |
| **Introducción** | Al empezar una partida nueva (nivel 1) y al llegar a los niveles 2 y 3 | Unas páginas sobre negro con el juego congelado. E, Espacio, Enter, clic o A pasan de página; Esc o B la saltan |
| **Objetivo en pantalla** | Siempre, mientras se juega | Arriba a la izquierda. Si está en otra planta, dice "sube" o "baja por la escalera", y abajo dice la tecla del mapa |
| **Pistas** | A los 75 s en el mismo objetivo y después cada 150 s | En la franja de avisos: "abre el mapa…" y luego "los objetos que brillan…" |
| **Mapa** | M o la cruceta arriba | Un plano de evacuación con las dos plantas, las salas, la escalera, los escondites, la salida, el objetivo (círculo rojo, con la distancia) y "usted está aquí". **El juego no se pausa** |
| **Brillo de objetos** | Todo lo que se puede recoger | Borde cálido que late. Pleno hasta 6 m y apagado desde 15 m; las paredes lo tapan |
| **FPS** | Desde el inicio (también para quien ya había jugado) | Arriba a la derecha. F3 los oculta o los muestra; también en `Opciones → Gráficos` |
| **Cómo jugar** | Pausa (tecla 5) y menú principal | Controles de teclado y de control, el objetivo del momento y consejos |

**Textos de la introducción** (están en `Prologo.Paginas`):
- **Nivel 1:**
  - quién es Elías (se quedó dormido, el edificio a oscuras, las salidas cerradas);
  - que no está solo y cómo sobrevivir;
  - el objetivo (la llave del laboratorio de arriba y la puerta lateral);
  - los controles.
- **Nivel 2:** el apagón; hace falta un fusible para el portón; el fusible está en la bodega del ala de Soporte.
- **Nivel 3:** afuera, el portón sin corriente; meter el fusible en el gabinete de la esquina noreste; el motor hace ruido.

Al continuar una partida guardada o al reiniciar el nivel, la introducción no sale. El objetivo sigue en pantalla y "Cómo jugar" está en la pausa.

## Cómo está hecho

### `Prologo` (`Scripts/UI/Prologo.cs`)
- `GameManager.NewGame` y `LevelCompleteTrigger` llaman a `Prologo.Pedir(escena)` antes de cargar. El `Prologo` del nivel la abre en su `Awake`.
- Mientras está abierta:
  - `Time.timeScale = 0` y `BlockGameplayInput`, que se repiten cada cuadro porque cargar una sala aditiva devuelve el tiempo a 1 (`GameManager.OnSceneLoaded`);
  - la pausa no se abre (`PauseMenuController.IsEndScreenActive`);
  - el HUD no se dibuja;
  - el letrero del nivel espera a que se cierre.
- **Se cierra un cuadro después de la tecla.** Así esa misma E no recoge nada ni ese Esc abre la pausa.

### `GuiaNivel` (`Scripts/Systems/GuiaNivel.cs`)
- **El paso no se guarda: se deduce cada 0.25 s del estado** (`Calcular`). Por eso funciona igual al empezar, al continuar y al abrir un nivel con `-nivel`. Lo que mira:
  - si llevas la llave o el fusible;
  - si el gabinete tiene corriente;
  - si el portón abre o ya lo cruzaste;
  - en qué planta estás.
- **El destino** es un objeto real de la escena:
  - el `ItemPickup` de la llave o del fusible;
  - el `ElectricalPanel`;
  - el `ExitGate`;
  - el `LevelCompleteTrigger` activo.
- **Cuando cambia el objetivo:** suena la confirmación, el texto se ilumina unos segundos ("NUEVO OBJETIVO") y el contador de pistas vuelve a cero.
- **Las pistas** cuentan tiempo de juego (no corren en pausa ni en la introducción) y esperan a que el mapa esté cerrado.

### `PlanoNivel` (`Scripts/Systems/PlanoNivel.cs`)
**De dónde sale el plano.** Del **NavMesh** (`NavMesh.CalculateTriangulation`), que ya es "por dónde se puede caminar". Se hornea con todas las salas y la planta alta abiertas, así que tiene el edificio entero aunque una sala no esté cargada.

**Qué entra al plano:**
- **Lo alcanzable** (`Alcanzables`): el pedazo de NavMesh conectado al jugador (triángulos que comparten vértices, a 5 cm), más los pedazos de 6 m² o más que estén a la misma altura. Queda fuera el techo del edificio en el nivel 3 (hasta 7.8 m) y la cubierta de los muebles.
- **Dos plantas** si hay más de 20 m² arriba de 2.6 m. La regla de planta es la de la IA: 1.75 m.
- **La escalera:** los triángulos entre 1.0 y 2.5 m se rayan en las dos plantas y se agrupan para poner el rótulo (`AgruparEscaleras`).
- **La planta alta se recorta píxel por píxel** a las cajas de sus salas (`CargadorSalas`) y a 3 m de la escalera (`MascaraPlantaAlta`). El vestíbulo y el ala de Soporte son de una planta, y el NavMesh también cubre su techo. Recortar por triángulo no servía: uno largo con el centro adentro pintaba una punta sobre el techo, y quitarlo entero dejaba una rendija en el pasillo.

**Cómo se pinta:**
- **Rasterizado** de cada triángulo con medio píxel de holgura, para que no queden rendijas (`Rasterizar`).
- **Colores:** papel claro donde se camina, tinta en el borde (paredes y muebles) y transparente afuera (`Pintar`). 8 px/m, como máximo 1024 px.
- **Cuándo:** se arma una vez por escena, la primera vez que se pide, y tarda unos milisegundos.

**Resultado:**

| Nivel | Plano | Lo que queda fuera |
| --- | --- | --- |
| Niveles 1 y 2 | 205 × 504 px, dos plantas, una escalera en (−7.5, 21) | 59 triángulos en el nivel 1 y 108 en el 2 |
| Nivel 3 | 545 × 513 px, una planta | El techo |

### `MapaNivel` (`Scripts/UI/MapaNivel.cs`)
- **Las dos plantas** van lado a lado o una arriba de otra: lo que las deje más grandes (`DibujarPlantas`). Norte = +Z hacia arriba. La planta donde estás va enmarcada en vino.
- **La flecha** gira con hacia donde miras (`Atan2(forward.x, forward.z)`).
- **Si el objetivo está en la otra planta,** en la escalera dice "SUBE: EL OBJETIVO ESTÁ ARRIBA" (o "BAJA…").
- **Los rótulos** van sobre un recuadro de papel:
  - en los edificios, las salas de `CargadorSalas` (con nombre legible, sin repetir el ala de Soporte);
  - en el nivel 3, las zonas comprobadas con rayos: Estacionamiento, Andador, Jardín y Vialidad;
  - el gabinete eléctrico, donde esté activo;
  - en el nivel 3, la salida se llama PORTÓN.
- **Se dibuja encima del HUD** (`GUI.depth = -40`). Mientras está abierto, los consejos del tutorial y las pistas esperan.

### `BrilloObjeto` (`Scripts/World/BrilloObjeto.cs` + `Resources/Shaders/BrilloObjeto.shader`)
- **La capa:** por cada `MeshRenderer` del objeto, un hijo "Brillo" con la misma malla y el sombreador.
- **El sombreador:** se infla 4 mm sobre la normal y suma luz (`Blend One One`): 0.18 en el centro y fresnel en el borde (potencia 1.8).
- **Por qué así y no con emisión:** no tiene keywords (una sola variante) y está en `Resources`, así que siempre entra al build. Prender `_EMISSION` en los materiales del objeto dependía de que esa combinación de variantes existiera en el build.
- **La intensidad** (1.9) va por `MaterialPropertyBlock`: late con fase al azar y baja con la distancia. `BrilloObjeto.Activo = false` lo apaga para todos.

### FPS (`ConfigGraficos`, `AplicadorGraficos`)
- `verFps` empieza en `true`.
- Los datos guardados pasaron a la versión 2. Lo guardado en la versión 1 se conserva y solo prende los FPS (antes, una versión distinta borraba todo lo elegido).
- F3 se lee en `AplicadorGraficos.LateUpdate`, que vive en todas las escenas (`DontDestroyOnLoad`).
- El contador se dibuja con `GUI.depth = -100`, encima de todo.

### Otros cambios
- **Pausa:** 1 Continuar, 2 Guardar, 3 Reiniciar, 4 Opciones, **5 Cómo jugar**, **6 Menú principal**. "Menú principal" quedó abajo de y+264: ahí termina el "Volver" de Opciones, que cambia de panel al apretar, y el botón que quedara debajo recibiría el clic al soltar.
- **Menú principal:** botón "Cómo jugar" entre Continuar y Opciones.
- **Lanzar y la linterna** ahora respetan `BlockGameplayInput`. Antes, en una pantalla que congela el juego (la introducción), el clic derecho lanzaba.
- **Control:** la cruceta arriba abre el mapa (`Mando.Mapa`).

## Probado en Play (2026-11-22)
- **Introducción del nivel 1:**
  - cuatro páginas, con el juego congelado (`timeScale` 0 y entrada bloqueada);
  - al cerrarla vuelve a 1;
  - la página de controles muestra el objetivo del momento.
- **Objetivo:**
  - en la planta baja: "Consigue la llave del laboratorio de la planta alta · Está en la planta alta: sube por la escalera";
  - arriba, sin la segunda línea;
  - en el nivel 2: "Busca el fusible…", a 53 m;
  - en el nivel 3: "Busca el fusible de repuesto…" (al abrirlo directo, sin fusible).
- **Mapa:**
  - nivel 1: las dos plantas, la llave arriba, la salida en el extremo sur y el aviso "SUBE" en la escalera;
  - nivel 2: el fusible en la bodega y la salida en el vestíbulo;
  - nivel 3: una planta, con el portón y el gabinete;
  - sin errores en la consola.
- **Brillo:** 11 objetos en el nivel 1 y 8 en el 3. Se ve el borde dorado del libro en el pasillo a oscuras.
- **FPS:** se ven en el menú, en el juego, en la introducción y en el mapa. Con una partida de antes (versión 1) se prendieron solos.
- **Cómo jugar:** en la pausa (con el objetivo) y en el menú principal.

## Dónde se cambia
- **Textos de la introducción:** `Prologo.Paginas`.
- **Objetivos de cada nivel:** `GuiaNivel.Calcular`.
- **Tiempos de las pistas:** `primeraPista` y `entrePistas` en `GuiaNivel`.
- **Brillo:** `intensidad`, `distanciaPlena` y `distanciaMax` en `BrilloObjeto`; el color y el borde, en el sombreador.
- **Nombres de las salas en el mapa:** `MapaNivel.NombreSala`.
