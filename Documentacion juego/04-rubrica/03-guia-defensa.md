# Guía de defensa individual — Turno Nocturno: UTEZ

> **Para qué sirve.** La rúbrica da 5 puntos a "el integrante demuestra conocer el código y las
> decisiones técnicas" y, aparte, el **30 % de la unidad** sale de **3 preguntas individuales**
> (10 % cada una). Ver `00-fuentes/rebrica-evaluacio-juego-profesor.md`.
> Esta guía explica cada sistema tal como está en el código hoy (2026-11-22) y prepara las
> preguntas más probables.

## Cómo usar esta guía

- **Cada integrante domina a fondo 2 o 3 sistemas** (secciones 1 a 15) y además **todas** las
  preguntas generales (sección 16) y la lista de "qué NO decir" (sección 17). Las generales le
  pueden tocar a cualquiera.
- Cada sistema trae: **qué hace**, **cómo está hecho** (con `archivo:línea` para abrirlo frente al
  profesor), **por qué se decidió así** y **preguntas probables con respuesta modelo**.
- Las respuestas modelo son para decirlas **con sus palabras**. Una estructura que funciona:
  *qué hace → con qué clase o método → por qué así*.
- Si no saben algo, digan "eso no lo implementamos" o "no lo medimos". **No inventen**: el
  profesor puede pedir que abran el script.
- **Rutas:** relativas a la carpeta del proyecto Unity (`TurnoNocturnoUTEZ/`). Las líneas son del
  2026-11-22; si alguien mueve el código, busquen el nombre del método.
- Practiquen **abrir el script y señalar la línea**. Es lo que más convence.

**Reparto sugerido** (si son menos, junten bloques):

| Bloque | Sistemas |
| --- | --- |
| A | 1 Jugador · 2 Linterna · 3 Interacción · 4 Inventario |
| B | 5 Ruido · 6 Escondites · 7 IA del monstruo |
| C | 9 Niveles y progresión · 10 Guardado · 11 Menús y HUD · 15 Audio |
| D | 8 Animación · 12 Streaming de salas · 13 Gráficos y rendimiento · 14 Terror |

### Mapa rápido

Scripts en `Assets/_Project/Scripts/`. Docs técnicos en `Documentacion juego/02-tecnico/`.

| # | Sistema | Scripts | Doc técnico |
| --- | --- | --- | --- |
| 1 | Jugador | `Player/PlayerMotor.cs`, `Player/PlayerLook.cs`, `Player/PlayerSetup.cs`, `Player/CuerpoJugador.cs`, `Player/ManosPrimeraPersona.cs`, `Systems/Mando.cs` (control) | 05, 28 |
| 2 | Linterna | `Flashlight/FlashlightController.cs` | 06, 29 |
| 3 | Interacción | `Interaction/Interactor.cs`, `Interaction/IInteractable.cs` | 07 |
| 4 | Inventario y objetos | `Inventory/Inventory.cs`, `Inventory/ItemPickup.cs`, `Inventory/ItemDefinition.cs`, `Inventory/QuickBar.cs`, `UI/InventarioUI.cs` | 08 |
| 5 | Ruido y distractores | `World/NoiseBus.cs`, `World/PlayerNoiseEmitter.cs`, `World/DistractorThrower.cs`, `World/DistractorProjectile.cs` | 09, 10 |
| 6 | Escondites | `World/HideSpot.cs`, `Player/PlayerHideController.cs`, `World/SealedLockerDirector.cs`, `World/BuildingHideZone.cs` | 12, 15 |
| 7 | IA del monstruo | `Enemy/EnemyBrain.cs`, `Enemy/EnemyDifficultyProfile.cs`, `Systems/DifficultyDirector.cs`, `ScriptableObjects/Enemy/EnemyDifficulty_*.asset` | 14, 15, 16, 25, 29 |
| 8 | Animación procedural | `Enemy/CriaturaProcedural.cs`, `Player/AtrapadaJugador.cs`, `Player/CuerpoJugador.cs`, `Player/ManosPrimeraPersona.cs` | 28 |
| 9 | Niveles y progresión | `Systems/LevelBootstrap.cs`, `Systems/RunProgress.cs`, `Systems/LevelCompleteTrigger.cs`, `World/ElectricalPanel.cs`, `World/ExitGate.cs`, `World/ExitWinTrigger.cs`, `World/EnergiaExterior.cs`, `World/SoloSiFalta.cs`, `Systems/VictoryDirector.cs`, `Systems/GameOverDirector.cs`, `Systems/ObjectiveTracker.cs`, `Systems/TutorialInicial.cs` | 17, 25, 26 |
| 10 | Guardado | `Systems/SaveSystem.cs`, `World/CheckpointTerminal.cs` | 18 |
| 11 | Menús y HUD | `Systems/GameManager.cs`, `UI/MainMenuController.cs`, `UI/PauseMenuController.cs`, `UI/GameplayHud.cs`, `UI/HudMinimo.cs`, `UI/TemaUI.cs`, `UI/PanelGraficos.cs`, `UI/OpcionesMouse.cs`, `UI/CamaraMenu.cs`; guía del jugador: `UI/Prologo.cs`, `Systems/GuiaNivel.cs`, `UI/MapaNivel.cs`, `Systems/PlanoNivel.cs`, `UI/ComoJugar.cs`, `World/BrilloObjeto.cs` | 18, 27, 31 |
| 12 | Streaming de salas y puertas | `Systems/CargadorSalas.cs`, `World/PuertaSala.cs` | 20 (ronda 10), 25 |
| 13 | Gráficos y rendimiento | `Systems/Graficos/NivelesGraficos.cs`, `ConfigGraficos.cs`, `AplicadorGraficos.cs`, `Systems/GestorSombras.cs` | 20, 23, 25 |
| 14 | Tema de terror e iluminación | `Terror/TemaTerror.cs`, `CapaTerror.cs`, `LamparaTerror.cs`, `NieblaVolumetrica.cs`, `NieblaTerror.cs`, `Apagon.cs`, `Avistamiento.cs` | 22, 25 |
| 15 | Audio | `Audio/SonidosJuego.cs`, `Audio/BancoSonidos.cs`, `Audio/VozMonstruo.cs`, `Audio/Sonido.cs` | 20 (ronda 7), `05-arte/audio/CREDITOS.md` |

---

## 1. Jugador

**Qué hace.** Movimiento en primera persona: caminar (3.5 m/s), correr (6 m/s, gasta estamina),
agacharse (1.75 m/s, casi sin ruido) y mirar con el mouse.

**Cómo está hecho.**

- `PlayerMotor` exige un `CharacterController` (`[RequireComponent]`,
  `Assets/_Project/Scripts/Player/PlayerMotor.cs:9`). Su `Update` corre en orden: leer agacharse,
  ajustar la altura, mover con estamina y aplicar gravedad (`PlayerMotor.cs:60`).
- **Input:** el *New Input System*, leyendo el teclado directo con `Keyboard.current`
  (`PlayerMotor.cs:70`). El proyecto tiene activado solo el Input System nuevo.
- **Control (gamepad):** cada sistema lee el teclado y el mouse y además pregunta a la clase
  estática `Mando` con un "o" (`Assets/_Project/Scripts/Systems/Mando.cs:19`). El stick izquierdo
  se suma a la dirección (`PlayerMotor.cs:111`) y da valores intermedios: con el stick a medias
  se camina despacio. Tiene zona muerta radial de 0.18.
- **Dirección:** WASD arma un `Vector2`. Si mide más de 1 (diagonal) se normaliza
  (`PlayerMotor.cs:113`), así en diagonal no se va más rápido.
- **Velocidad:** agachado 1.75, corriendo 6, caminando 3.5 (`PlayerMotor.cs:127`). El movimiento
  es relativo a hacia dónde mira el cuerpo, y se multiplica por `Time.deltaTime` al mover:
  `_controller.Move(move * Time.deltaTime)` (`PlayerMotor.cs:129`).
- **Correr** pide Shift (o L3/LT), no estar agachado, estar moviéndose y estamina mayor a 5
  (`PlayerMotor.cs:116`).
- **Estamina:** 100 de máximo, gasta 22/s y recupera 14/s, acotada con `Mathf.Max(0, …)` y
  `Mathf.Min(max, …)` (`PlayerMotor.cs:121`). `SetStamina` usa `Mathf.Clamp` (`PlayerMotor.cs:35`).
- **Gravedad manual:** −18 m/s². En el piso la velocidad vertical se deja en −2 para que el
  controller se pegue al suelo en rampas y escalones (`PlayerMotor.cs:132`).
- **Agacharse:** la cápsula pasa de 1.8 a 1.0 m con `Mathf.Lerp(…, heightLerpSpeed *
  Time.deltaTime)` y el centro se recalcula. La cámara también baja (`PlayerMotor.cs:75`).
- Con el inventario abierto el jugador no se mueve, aunque el tiempo sigue (`PlayerMotor.cs:100`).
- **`PlayerLook`** (`Assets/_Project/Scripts/Player/PlayerLook.cs:48`): el giro horizontal rota el
  cuerpo y el vertical solo la cámara, con límite de ±80° (`PlayerLook.cs:69`).
  - La sensibilidad es la base del prefab (0.12) por un multiplicador que elige el jugador en
    Opciones (0.3× a 3×). También se puede invertir el eje Y. Las dos cosas se guardan en
    PlayerPrefs (`PlayerLook.cs:19`, `PlayerLook.cs:63`).
  - **El stick derecho** gira a 160 grados por segundo (por la sensibilidad), y ese sí se
    multiplica por `Time.deltaTime` (`PlayerLook.cs:65`).
  - No mira si hay pausa, menú o `timeScale` en 0 (`IsUiBlocking`, `PlayerLook.cs:73`).
- **`PlayerSetup`** tiene `[DefaultExecutionOrder(-100)]`: en `Awake`, antes que los demás, le pasa
  la cámara a `PlayerMotor` y `PlayerLook` (`Assets/_Project/Scripts/Player/PlayerSetup.cs:7`).
- **Prefab** `Assets/_Project/Prefabs/Player/Player.prefab`: CharacterController de 1.8 m de alto,
  radio 0.35, pendiente máxima 45° y escalón de 0.3 m.
- El cuerpo visible (`CuerpoJugador`) y la mano en primera persona (`ManosPrimeraPersona`) se
  explican en la sección 8.

**Decisiones y por qué.**

- **CharacterController en vez de Rigidbody.** Da control exacto, sin derrapes ni rebotes de
  física. Trae `slopeLimit` y `stepOffset` para subir la escalera a la planta alta, y choca con
  los muros dentro de `Move()` sin manejar fuerzas.
- **El mouse no se multiplica por `deltaTime`, el stick sí.** El delta del mouse ya es "lo que
  se movió este cuadro" (comentario en `PlayerLook.cs:62`). Si se multiplicara, la vista giraría
  más lento a más FPS. El stick es una velocidad (grados por segundo), así que se convierte en
  grados por cuadro con `deltaTime` (comentario en `PlayerLook.cs:64`).
- **Teclado y control leídos directo** (sin un asset de *Input Actions*): es lo más simple para
  este tamaño de proyecto, y agregar el control no cambió nada del teclado. La contra es que no
  hay remapeo de teclas.

**Preguntas probables.**

- **P: ¿Dónde está normalizado el movimiento respecto al tiempo?**
  R: En `PlayerMotor`. La velocidad está en m/s y se multiplica por `Time.deltaTime` al llamar a
  `Move` (línea 129). La gravedad (137-138), la estamina (122-124) y el cambio de altura al
  agacharse (78 y 85) también. Así avanza lo mismo a 30 que a 144 FPS.
- **P: ¿Por qué CharacterController y no Rigidbody?**
  R: En primera persona queremos que el personaje responda exacto a las teclas, sin inercia ni
  que se deslice. El CharacterController resuelve colisiones, pendientes y escalones. La
  gravedad la ponemos nosotros. El Rigidbody lo usamos donde sí queremos física real: los
  objetos que se lanzan.
- **P: ¿Por qué en diagonal no corres más rápido?**
  R: Porque si el vector de entrada mide más de 1 se normaliza (línea 113). Sin eso, W+D daría
  1.41 de largo, un 41 % más rápido.
- **P: ¿Qué límites tiene la estamina?**
  R: Va de 0 a 100, acotada con `Max`/`Min` y `Clamp`. Para empezar a correr hace falta más de 5.
  Al correr gasta 22/s (unos 4.5 s de carrera) y se recupera a 14/s.
- **P: ¿Por qué el mouse no usa `deltaTime` y el stick sí?**
  R: Porque el delta del mouse ya es una distancia por cuadro: multiplicarlo haría que la
  sensibilidad dependiera de los FPS. El stick dice qué tan rápido girar (grados por segundo), y
  para pasarlo a grados de este cuadro hay que multiplicarlo por `deltaTime`.
- **P: ¿Qué cambia al agacharse?**
  R: La cápsula baja de 1.8 a 1.0 m, la cámara baja, la velocidad pasa a 1.75 y los pasos se oyen
  a 1.5 m en vez de 6 (sección 5). No te hace menos visible para el monstruo: la vista no lo
  revisa.

---

## 2. Linterna

**Qué hace.** La F (Y en el control) prende y apaga la linterna. La batería solo se gasta
encendida y al llegar a 0 se apaga sola. Las baterías del mundo la recargan.

**Cómo está hecho** (`Assets/_Project/Scripts/Flashlight/FlashlightController.cs`):

- **Valores:** en el código, los valores por defecto son máximo 100, gasto 4/s y arranque 100
  (`FlashlightController.cs:15`). **El prefab los cambia** a máximo 100, **gasto 1.5/s** y
  **arranque 40** (doc 29). Ninguna escena los pisa.
- **Gasto:** `CurrentBattery = Mathf.Max(0f, CurrentBattery - drainPerSecond * Time.deltaTime)` y
  si llega a 0, `SetLightActive(false)` (`FlashlightController.cs:182`).
- **Prender:** `Toggle` no prende con batería en 0 (`FlashlightController.cs:161`).
  `SetLightActive` exige batería mayor a 0 y que la linterna esté en la mano (`FlashlightController.cs:201`).
- **Con la barra rápida:** si la linterna no está en la mano, F la saca y la prende de una vez
  (`FlashlightController.cs:147`).
- **Recargar:** `AddBattery` y `SetBattery` usan `Mathf.Clamp(…, 0, maxBattery)` (`FlashlightController.cs:187`).
- **La luz** es un *Spot* de alcance 18 m, ángulo 55° e intensidad 2.2 (`ApplyLightSettings`,
  `FlashlightController.cs:222`).
- **La mica** se ilumina cambiando su emisión con un `MaterialPropertyBlock` (`FlashlightController.cs:211`).
- **Escondido en un casillero**, el modelo se oculta y la luz se mete al casillero al 10 % de
  intensidad, apuntando al piso. Así solo se cuela por las rendijas (`FollowHideState`,
  `FlashlightController.cs:120`).
- **`Titubeo`** (`FlashlightController.cs:60`) lo mueve `Terror/Avistamiento.cs`: la luz falla con
  el monstruo cerca, al verlo y con poca batería. Solo baja la intensidad: no apaga la linterna ni
  gasta batería.
- **La sombra de la linterna** la fija la calidad gráfica con el estático `SombraGlobal`
  (`FlashlightController.cs:236`).

**Baterías** (`Item_Battery_Small`: recarga 40, máximo 5 en el inventario):

- Al recogerla, `ItemPickup.RechargeFlashlight` recarga en el momento. Si recargar desperdiciaría
  más de la mitad (la linterna casi llena), la guarda en el inventario
  (`Assets/_Project/Scripts/Inventory/ItemPickup.cs:112`).
- La guardada se usa con clic izquierdo si está en la mano, o con clic derecho en el inventario.
  `QuickBar.UseBattery` se niega si la linterna ya está llena
  (`Assets/_Project/Scripts/Inventory/QuickBar.cs:314`).

**Decisiones y por qué** (doc 29):

- **1.5/s y 40 al empezar.** Con los valores viejos (4/s y 20) había unos 25 s de luz en todo el
  nivel, y los niveles crecieron: dos plantas y un estacionamiento a oscuras. Ahora una carga
  llena dura 67 s y sigue siendo escasa.
- **La batería no pasa de un nivel a otro:** cada nivel empieza en 40. Solo un checkpoint guarda
  la batería exacta.

**Preguntas probables.**

- **P: ¿Cómo se gasta la batería y qué la limita?**
  R: Solo encendida, `drainPerSecond * Time.deltaTime` por cuadro, con `Mathf.Max` para que no baje
  de 0. Al llegar a 0 se apaga y ya no prende. Recargar usa `Clamp` para no pasar de 100.
- **P: ¿Qué pasa si recojo una batería con la linterna llena?**
  R: Se guarda en el inventario en vez de desperdiciarse (línea 103 de `ItemPickup`). Si intento
  usarla con la linterna llena, me avisa "La linterna ya está cargada".
- **P: ¿Por qué un `MaterialPropertyBlock` para la mica?**
  R: Para cambiar la emisión de ese renderer sin crear una copia del material. `renderer.material`
  la crearía, y `sharedMaterial` cambiaría el material de todas las piezas que lo usan.
- **P: ¿La linterna atrae al monstruo?**
  R: No. La IA solo usa la vista y el oído, y la linterna no hace ruido. La linterna sí reacciona
  al monstruo: titubea cuando está cerca.

---

## 3. Interacción

**Qué hace.** Al mirar algo usable a menos de 2.5 m aparece el aviso ("E Esconderse",
"E Recoger…"), y la E lo activa.

**Cómo está hecho.**

- **`IInteractable`** (`Assets/_Project/Scripts/Interaction/IInteractable.cs:7`) es un contrato
  de 3 métodos: `GetPrompt()`, `CanInteract(GameObject)` e `Interact(GameObject)`.
- **Quién lo implementa:** `ItemPickup`, `HideSpot`, `PuertaSala`, `Door`, `AulaDoor`,
  `ElectricalPanel`, `ExitGate`, `CheckpointTerminal` y `SimpleInteractable`.
- **`Interactor.UpdateFocus`** (`Assets/_Project/Scripts/Interaction/Interactor.cs:47`) lanza cada
  cuadro un `Physics.Raycast` desde la cámara hacia el frente, de 2.5 m, con
  `QueryTriggerInteraction.Collide` (`Interactor.cs:56`).
  - Con lo que golpea busca `GetComponentInParent<IInteractable>()` (`Interactor.cs:59`).
  - Si `CanInteract` dice que sí, guarda el objeto y su aviso.
- **`HandleInteractInput`** (`Interactor.cs:67`): con la E (o A en el control), vuelve a revisar
  `CanInteract`, llama a `Interact` y dispara el evento estático `Interactuo`. Ese evento lo usa la
  mano en primera persona para estirarse.
  - Con la pausa abierta, un menú o el tiempo congelado no hace nada (`Interactor.cs:73`). Antes,
    la E en pausa usaba lo que estuviera detrás del menú.
- **El aviso** lo dibuja `GameplayHud`, que apaga el del Interactor en su `Start`
  (`Assets/_Project/Scripts/UI/GameplayHud.cs:32`). `TemaUI.PartirAviso` separa "E — texto" para
  dibujar la tecla como tecla.

**Decisiones y por qué.**

- **Una interfaz.** El Interactor no sabe qué es cada cosa: cualquier clase que implemente
  `IInteractable` funciona sin tocarlo. Es polimorfismo: agregar un objeto usable no cambia
  código existente.
- **`QueryTriggerInteraction.Collide`.** Los objetos que se recogen tienen colliders *trigger*:
  no estorban al caminar, pero el rayo sí tiene que pegarles.
- **`GetComponentInParent`.** El collider suele estar en un hijo (la malla), y el script en la
  raíz.

**Preguntas probables.**

- **P: ¿Cómo sabe el juego con qué puedo interactuar?**
  R: Con un raycast desde el centro de la cámara, de 2.5 m, cada cuadro. Si lo que toca tiene un
  componente que implementa `IInteractable` y `CanInteract` da verdadero, se muestra su aviso.
- **P: ¿Por qué una interfaz y no una clase base?**
  R: Porque las cosas usables ya heredan de `MonoBehaviour` y son muy distintas: una puerta, un
  casillero, un objeto. La interfaz solo pide los tres métodos, y cada una los resuelve a su
  manera.
- **P: ¿Por qué el raycast acepta triggers?**
  R: Porque los pickups son triggers: el jugador pasa a través de ellos, pero el rayo los tiene que
  detectar.

---

## 4. Inventario y objetos

**Qué hace.** 16 lugares (pantalla de 8×2, con Tab o I) y una **barra rápida** de 4 lugares (1 =
mano vacía, 2-4 = objetos), con teclas 1-4 o la rueda del mouse. Lo elegido se ve en la mano. En
el control, Select abre el inventario y LB/RB cambian de objeto.

**Cómo está hecho.**

- **`ItemDefinition`** es un `ScriptableObject`, la "ficha" de cada objeto: id, nombre, tipo,
  cuánto recarga, si se apila, ícono, modelo en la mano y proyectil
  (`Assets/_Project/Scripts/Inventory/ItemDefinition.cs:18`).
  - Tipos: `Key`, `Keycard`, `Battery`, `Fuse`, `Distractor`, `Flashlight`
    (`ItemDefinition.cs:3`).
  - Los assets están en `ScriptableObjects/Items/`. Ids clave: `key_aula`, `fuse_industrial`,
    `battery_small`.
- **`Inventory`** (`Assets/_Project/Scripts/Inventory/Inventory.cs:9`) es una lista de `Entry`
  (objeto + cantidad).
  - `SpaceFor` calcula cuánto cabe, según la pila máxima y la capacidad (`Inventory.cs:62`).
  - `AddItem` devuelve `false` si no cabe nada (`Inventory.cs:48`).
  - `ConsumeItem` resta y quita la entrada en 0 (`Inventory.cs:114`).
  - `SetCount` (para cargar partida o pasar de nivel) usa `Mathf.Clamp` (`Inventory.cs:128`).
  - **Eventos:** `Changed` (cualquier cambio) y el estático `OnItemAdded` (`Inventory.cs:11`).
- **El jugador empieza** con linterna, 3 piedras y 2 latas (`startingItems` del prefab).
- **`ItemPickup.Interact`** (`Assets/_Project/Scripts/Inventory/ItemPickup.cs:51`):
  - las baterías recargan directo (sección 2), lo demás entra al inventario;
  - si no cabe, avisa "No cabe en el inventario" y el objeto se queda en el piso;
  - si cabe, apaga sus colliders, avisa a la mano (`Recogido`) y se destruye 0.2 s después, lo
    que tarda la mano en llegar (`ItemPickup.cs:98`).
- **`QuickBar.OnInventoryChanged`** (`Assets/_Project/Scripts/Inventory/QuickBar.cs:242`) quita de
  la barra lo que se acabó y mete lo nuevo en el primer lugar libre (las baterías no entran
  solas).
- **El modelo en la mano** se instancia una vez y se guarda en un diccionario para reutilizarlo
  (`ShowView`, `QuickBar.cs:352`). No proyecta sombra y se le quitan los colliders.
- **`InventarioUI`** (`Assets/_Project/Scripts/UI/InventarioUI.cs:21`):
  - al abrir pone `BlockGameplayInput` y suelta el cursor (`Open`, `InventarioUI.cs:161`);
  - se arrastra un objeto a la barra, o clic derecho para usarlo;
  - `BlocksPause` evita que el mismo ESC que cierra el inventario abra la pausa
    (`InventarioUI.cs:27`).

**Decisiones y por qué.**

- **ScriptableObject para los datos.** La ficha se reutiliza en todos los pickups y niveles, y se
  ajusta en el Inspector sin recompilar. Las cantidades viven en el inventario, no en la ficha.
- **Eventos en vez de revisar cada cuadro.** La barra y la UI se actualizan solo cuando el
  inventario cambia.

**Preguntas probables.**

- **P: ¿Qué es un ScriptableObject y por qué lo usaron para los objetos?**
  R: Es un asset de datos que no vive en la escena. Cada objeto (llave, fusible, lata) es un
  asset con sus datos, y todos los pickups apuntan al mismo. Cambiar un valor en el asset lo
  cambia en todo el juego, sin tocar código.
- **P: ¿Qué validaciones tiene el inventario?**
  R: Capacidad de 16 lugares y pila máxima por objeto (5 lanzables, 5 baterías). `AddItem` regresa
  `false` si no cabe; `ConsumeItem` no deja bajar de 0; `SetCount` usa `Clamp`. Si no cabe, el
  objeto se queda en el piso y se avisa.
- **P: ¿Cómo se entera la barra rápida de que recogí algo?**
  R: Se suscribe al evento `Changed` del inventario en `OnEnable` y se desuscribe en `OnDisable`.
- **P: ¿Se pausa el juego al abrir el inventario?**
  R: No. El tiempo sigue corriendo, pero el jugador no se mueve. Es a propósito: revisar el
  inventario con el monstruo cerca es un riesgo.

---

## 5. Ruido y distractores

**Qué hace.** Todo lo que suena "para la IA" pasa por un bus de eventos de ruido: pasos, puertas,
el panel, el portón y los objetos lanzados. Con clic derecho (RT en el control) se lanza un
objeto que hace ruido al caer y atrae al monstruo.

**Cómo está hecho.**

- **`NoiseBus`** (`Assets/_Project/Scripts/World/NoiseBus.cs:27`) es una clase estática con un
  evento `OnNoise` y un método `Emit(posición, rango, etiqueta, fuente)`.
  - Cada ruido viaja como `NoiseEvent`, un `readonly struct` (`NoiseBus.cs:7`).
  - Un rango de 0 o menos no se emite.
- **Quién escucha:** `EnemyBrain.HandleNoise` (la IA) y `SonidosJuego.AlRuido`, que pone el sonido
  según la etiqueta (`Assets/_Project/Scripts/Audio/SonidosJuego.cs:417`).
- **Pasos** (`Assets/_Project/Scripts/World/PlayerNoiseEmitter.cs:28`): cada cierto tiempo, según
  cómo se mueve el jugador (quieto no emite).

  | Movimiento | Rango | Cada |
  | --- | --- | --- |
  | Agachado | 1.5 m | 0.7 s |
  | Caminando | 6 m | 0.45 s |
  | Corriendo | 12 m | 0.28 s |

- **Otros ruidos:**
  - Puerta de sala: 6 m al abrir, 3 m si está con llave.
  - Panel eléctrico: 3 m sin fusible, 8 m al encender.
  - Portón: 10 m al desbloquearse, y 14 m cada 1.5 s mientras abre (nivel 3).
  - Objetos lanzados: 13 a 16 m según el objeto (`noiseRange` de cada `Prefabs/Props/Proj_*.prefab`).
- **Lanzar** (`Assets/_Project/Scripts/World/DistractorThrower.cs:103`):
  - elige el lanzable de la mano, si no el primero de la barra, si no el del inventario
    (`ChooseItem`, `DistractorThrower.cs:79`);
  - gasta uno (`TryConsumeAmmo`) e instancia su proyectil a 40 cm de la cámara;
  - ignora la colisión con el jugador (`DistractorThrower.cs:130`);
  - lo impulsa con `AddForce(dir * 14, ForceMode.VelocityChange)`, un poco hacia arriba y con giro
    al azar (`DistractorThrower.cs:138`).
- **Al chocar** (`Assets/_Project/Scripts/World/DistractorProjectile.cs:38`):
  - `OnCollisionEnter` emite el ruido en el punto de contacto, solo la primera vez;
  - el volumen del golpe depende de la velocidad relativa del choque;
  - los rompibles (matraz, taza) se cambian por sus pedazos, puestos en el piso con un raycast.

**Decisiones y por qué.**

- **Un bus estático de eventos.** El comentario lo dice: "Desacopla Player/World del Enemy sin
  FindObjectOfType" (`NoiseBus.cs:24`). Quien hace ruido no sabe quién lo oye, y el mismo
  evento sirve para la IA y para el audio.
- **El proyectil sí usa Rigidbody** porque ahí queremos física real: arco, rebote y el aviso de
  choque (`OnCollisionEnter`).
- **`IgnoreCollision` con el jugador:** sale a 40 cm de la cámara y la cápsula mide 35 cm de
  radio. Un objeto grande nacería tocándolo y "chocaría" en su mano (comentario en
  `DistractorThrower.cs:128`).

**Preguntas probables.**

- **P: ¿Cómo oye el monstruo?**
  R: Se suscribe a `NoiseBus.OnNoise`. Por cada ruido compara la distancia contra el rango del
  ruido por su multiplicador de oído (0.8, 1 o 1.25 según la dificultad). Si entra, va a
  investigar ese punto.
- **P: ¿Por qué un bus de eventos y no llamar directo al enemigo?**
  R: Para no acoplar. La puerta, el jugador y el proyectil solo dicen "hubo un ruido aquí". No
  buscan al enemigo ni dependen de que exista. El audio escucha el mismo evento.
- **P: ¿El ruido atraviesa paredes?**
  R: Las paredes sí: es una esfera por distancia, sin oclusión de sonido (una simplificación). Los
  pisos no del todo: un ruido de otro piso cuenta con el 35 % de su rango.
- **P: ¿Por qué el objeto lanzado usa Rigidbody si el jugador no?**
  R: Porque el objeto necesita física: caer en arco, rebotar y avisar cuando choca. El jugador
  necesita control exacto.
- **P: ¿Para qué sirve agacharse?**
  R: Los pasos agachado se oyen a 1.5 m en vez de 6, así te le puedes acercar sin que te oiga.

---

## 6. Escondites

**Qué hace.** Casilleros (en el nivel 3, contenedores de basura) donde el jugador se mete con E.
Escondido, el monstruo no lo ve. Si lo pierde, revisa los escondites cercanos. Algunos están
**sellados**: el jugador entra, pero el monstruo no los abre.

**Cómo está hecho.**

- **`HideSpot`** (`Assets/_Project/Scripts/World/HideSpot.cs:7`) implementa `IInteractable`.
  - Tiene un `HidePoint` (dónde queda la cámara), un `ExitPoint` (dónde sale) y la marca
    `sealedFromEnemy`.
  - El sellado tiene **otro modelo**, verde olivo con candado (`ApplySealedVisual`, `HideSpot.cs:81`).
    Solo si no existe ese modelo se tiñe de rojo.
- **`PlayerHideController.EnterHide`** (`Assets/_Project/Scripts/Player/PlayerHideController.cs:61`):
  - guarda la posición y rotación;
  - **apaga el CharacterController** y pone al jugador en el `HidePoint`;
  - apaga movimiento, mirada, pasos, lanzar e interactuar (`SetGameplayEnabled`,
    `PlayerHideController.cs:146`);
  - oculta la pared de atrás del casillero para que se vea por la rejilla.
- **Salir:** con E, con una espera de 0.35 s para no salir en el mismo cuadro en que entraste
  (`PlayerHideController.cs:53`). Sale por el `ExitPoint`.
- **`SealedLockerDirector.Apply`** (`Assets/_Project/Scripts/World/SealedLockerDirector.cs:26`):
  - por cada `BuildingHideZone` (cada zona o piso), sella 1 de cada 5 casilleros;
  - si hay menos de 5, sella uno con probabilidad cantidad/5 (`ComputeSealedCount`,
    `SealedLockerDirector.cs:93`);
  - cuáles se sellan se elige con un barajado Fisher–Yates (`SealedLockerDirector.cs:66`), así
    cambia en cada partida.
- **El nivel 3 no tiene director de sellados** (el menú del nivel 3 lo quita,
  `Assets/_Project/Scripts/Editor/Dev_Nivel3Exterior.cs:176`). Sus dos contenedores se revisan como
  casilleros normales.
- **Lo que hace la IA con los escondites** está en `EnemyBrain` (sección 7):
  - escondido no te ve (`CanSeePlayer`);
  - al perderte arma la búsqueda **saltando los sellados** (`EnemyBrain.cs:359`) y los del
    **otro piso** (`EnemyBrain.cs:364`).

**Decisiones y por qué** (doc 15):

- **La cuota es por edificio (zona), no global:** cada zona tiene su refugio seguro, y cuál es
  cambia en cada partida.
- **Sellado = otro modelo.** El jugador distingue el casillero seguro sin un letrero en pantalla.

**Preguntas probables.**

- **P: ¿El monstruo sabe en qué casillero estás?**
  R: Solo si te vio meterte (en los 0.6 s anteriores): entonces va directo a ese. Si rompiste la
  línea de vista antes de esconderte, revisa los 2 a 4 casilleros no sellados más cercanos al
  **último lugar donde te vio**, y el tuyo puede no estar entre ellos. Los sellados son seguros
  siempre. Si te escondes **antes** de que te vea, no busca: la búsqueda solo empieza desde una
  persecución.
- **P: ¿Cómo eligen cuáles casilleros se sellan?**
  R: `SealedLockerDirector` toma cada zona, calcula cuántos sellar (1 por cada 5), baraja la lista
  con Fisher–Yates y sella los primeros.
- **P: ¿Por qué apagan el CharacterController al meterte al casillero?**
  R: Porque con el controller activo, cambiar `transform.position` a mano choca con su propia
  colisión y la posición no queda bien. Se apaga, se mueve y al salir se vuelve a prender. Lo
  mismo hace el guardado al ponerte donde guardaste.
- **P: ¿Qué deja de funcionar estando escondido?**
  R: Moverse, mirar, hacer ruido de pasos, lanzar e interactuar. La E solo sirve para salir (con
  0.35 s de espera, para que la E que te metió no te saque), y la maneja el propio
  `PlayerHideController`.

---

## 7. IA del monstruo

**Qué hace.** Una máquina de estados finitos (FSM) sobre un `NavMeshAgent`:

- **Wander:** ronda entre puntos de patrulla.
- **Investigate:** va a donde oyó un ruido.
- **Chase:** te persigue si te ve.
- **Search:** revisa escondites si te pierde.
- **Catch:** te atrapa.

Usa vista y oído, abre puertas, entra a las salas, sube la escalera y su dificultad cambia por
nivel.

### Cómo está hecho (`Assets/_Project/Scripts/Enemy/EnemyBrain.cs`)

- **Los estados** son un `enum State { Wander, Investigate, Chase, Search, Catch }`
  (`EnemyBrain.cs:12`).
- **`Update`** (`EnemyBrain.cs:165`) hace un `switch` por estado y llama a `TickWander`,
  `TickInvestigate`, `TickChase` o `TickSearch`.
- **Todo cambio de estado pasa por `SetState`** (`EnemyBrain.cs:595`), que dispara el evento
  `CambioEstado`. Ese evento lo usan el audio (grito, música de persecución, rugido) y, leyendo
  `CurrentState`, la animación.
- **Al empezar está congelado** `activationDelay` segundos: 12 en Fácil, 8 en Media y 4 en
  Difícil. En ese tiempo no se mueve, no oye y no ve (`IsWaitingToActivate`, `EnemyBrain.cs:160`).

**Transiciones**

| Desde | Condición | Hacia | Dónde |
| --- | --- | --- | --- |
| Wander, Investigate, Search | `CanSeePlayer()` | Chase | `EnemyBrain.cs:189`, `:184`, `:194` |
| Wander, Investigate, Search | Oye un ruido (distancia ≤ rango × `hearMultiplier`) | Investigate | `HandleNoise`, `EnemyBrain.cs:515` |
| Investigate | Llegó al punto y esperó `investigateWait` | Wander | `TickInvestigate`, `EnemyBrain.cs:218` |
| Chase | Te escondiste | Search desde donde te vio por última vez (o desde tu escondite si te vio entrar) | `EnemyBrain.cs:240` |
| Chase | No te ve desde hace más de `memoriaPersecucion` (2 s), o estás a más de 1.25 × `viewDistance` | Search desde donde te vio por última vez | `EnemyBrain.cs:261` |
| Chase | A ≤ `catchDistance` en planta **y en el mismo piso** | Catch | `EnemyBrain.cs:260` |
| Search | Llega a un escondite con el jugador dentro | Catch | `TryCatchHiddenIn`, `EnemyBrain.cs:381` |
| Search | Revisó todos | Wander | `AdvanceSearchTarget`, `EnemyBrain.cs:305` |

**Vista** (`CanSeePlayer`, `EnemyBrain.cs:538`). Tres pruebas, de la más barata a la más cara:

1. Distancia menor a `viewDistance` (10 / 12.5 / 15 m).
2. Ángulo dentro del cono: `Vector3.Angle(forward, haciaJugador) <= viewAngle / 2` (60° / 70° /
   80° de cono).
3. `Physics.Raycast` del ojo a un punto 1 m arriba de los pies del jugador, ignorando triggers. Si choca
   con algo que no es el jugador, la vista está tapada (`EnemyBrain.cs:556`).

Si el jugador está escondido, regresa `false` de entrada.

**Oído** (`HandleNoise`, `EnemyBrain.cs:515`):

- Ignora ruidos durante Chase y Catch y mientras está congelado.
- Si `distancia <= rango del ruido × hearMultiplier`, va a investigar ese punto. Un ruido nuevo
  interrumpe Search o Investigate.
- Un ruido de **otro piso** cuenta con el 35 % de su rango (`oidoOtroPiso`, `EnemyBrain.cs:523`): la
  losa lo apaga. Antes era pura distancia 3D y un ruido fuerte arriba lo bajaba de piso.

**Persecución** (`TickChase`, `EnemyBrain.cs:232`):

- Cada cuadro en que te ve guarda **dónde te vio por última vez** (`_ultimaVista`).
- Si te ve, o te dejó de ver hace menos de `memoriaPersecucion` (2 s: te oye correr), va a tu
  posición; si no, va a donde te vio por última vez (`EnemyBrain.cs:254`).
- Si pasan esos 2 s sin verte, o te alejas más de 1.25 veces su vista, se pone a buscar desde donde
  te vio por última vez (`EnemyBrain.cs:261`).
- **Cambió el 2026-11-22.** Antes seguía tu posición real aunque no te viera, y al esconderte
  buscaba desde tu posición exacta: tu casillero siempre era el más cercano y te sacaba casi
  siempre.

**Búsqueda** (`BeginSearch` y `BuildSearchTargets`, `EnemyBrain.cs:322` y `:346`):

- Toma los `HideSpot` activos, no sellados, del mismo piso y dentro de `searchRadius` (11 / 14 /
  16 m) alrededor del **último lugar donde te vio**. Si te vio meterte al escondite hace menos de
  0.6 s (`vioEsconderse`), alrededor de tu escondite: va directo a ese (`EnemyBrain.cs:240`).
- Los ordena por distancia y se queda con `maxSearchSpots` (2 / 3 / 4).
- Va a cada uno y espera `searchDwellTime`. Si estás dentro y él llegó de verdad (mismo piso y a
  ≤ 2.5 m), te atrapa (`EnemyBrain.cs:387`).

**Mismo piso** (`MismoPiso`, `EnemyBrain.cs:395`): menos de 1.75 m de diferencia de altura. Los
pisos están a 3.50 m, y la mitad cubre la escalera hasta el descanso. Se usa en tres lugares:

- para atrapar (no te atrapa a través del techo);
- para elegir qué casilleros revisar;
- para las puertas de sala.

**Puertas** (`HandleDoorBlocking`, `EnemyBrain.cs:397`). Busca puertas con un `OverlapSphere`
delante de él.

- **Puertas de sala (`PuertaSala`):** si hay una cerrada enfrente, la abre con `AbrirPorMonstruo`
  (sale de golpe, sección 8) y se detiene hasta que termina de girar, máximo 2 s. Si tiene llave,
  se queda afuera (`HandlePuertaSala`, `EnemyBrain.cs:445`).
- **Puertas viejas (`Door`):** pide `TryOpenForEnemy` y espera a que abran del todo
  (`EnemyBrain.cs:419`).

**Patrulla** (`GoToNextWaypoint`, `EnemyBrain.cs:615`): recorre los waypoints en ciclo. Si no hay,
elige un punto al azar del NavMesh con `NavMesh.SamplePosition`.

**Atrapar** (`CatchPlayer`, `EnemyBrain.cs:577`): marca Catch, se detiene e inicia
`AtrapadaJugador`. Al terminar esa secuencia (1.05 s) llama a
`GameOverDirector.TriggerGameOver` (`EnemyBrain.cs:588`).

### Dificultad

- **`EnemyDifficultyProfile`** (`Assets/_Project/Scripts/Enemy/EnemyDifficultyProfile.cs:8`) es un
  ScriptableObject con los números de cada dificultad.
- **`EnemyBrain.ApplyDifficultyProfile`** los copia al enemigo (`EnemyBrain.cs:85`).
- **`DifficultyDirector.SetTier`** elige el perfil y lo aplica a todos los enemigos
  (`Assets/_Project/Scripts/Systems/DifficultyDirector.cs:92`).
- **Cada nivel fija su dificultad:** `LevelBootstrap` llama a `SetTier` con la del nivel (Fácil,
  Media o Difícil) y **apaga la escalada dentro del nivel**
  (`Assets/_Project/Scripts/Systems/LevelBootstrap.cs:58`). En las tres escenas está marcado
  `disableDynamicEscalation`.
- **La escalada vieja de `DifficultyDirector`** (subir a Media con la llave y a Difícil con la
  energía, `DifficultyDirector.cs:71` y `:83`) es de la fase 4. Solo corre en escenas sin
  `LevelBootstrap`.

| Perfil (`ScriptableObjects/Enemy/`) | Fácil (nivel 1) | Media (nivel 2) | Difícil (nivel 3) |
| --- | --- | --- | --- |
| Ronda / investiga / busca (m/s) | 1.35 / 1.85 / 1.7 | 1.7 / 2.25 / 2.05 | 2.1 / 2.7 / 2.5 |
| **Persecución (m/s)** | **3.0** | **3.6** | **4.2** |
| Vista: distancia / cono | 10 m / 60° | 12.5 m / 70° | 15 m / 80° |
| Oído (multiplicador) | 0.8 | 1.0 | 1.25 |
| Búsqueda: radio / escondites / espera | 11 m / 2 / 1.5 s | 14 m / 3 / 1.7 s | 16 m / 4 / 1.4 s |
| Atrapa a | 1.15 m | 1.15 m | 1.2 m |
| Congelado al inicio | 12 s | 8 s | 4 s |

### NavMesh

- Se hornea desde los **colliders físicos** (`NavMeshCollectGeometry.PhysicsColliders`), no desde
  las mallas: el piso del pasillo son 2 cajas en vez de 1 278 losetas. El techo se excluye con un
  `NavMeshModifier` (`Assets/_Project/Scripts/Editor/Dev_SetupPasilloLevel01.cs:645`).
- Se hornea **con la planta alta y las salas abiertas, y sin las hojas de las puertas**, para que
  haya camino por los huecos.
- **Radio del agente: 0.30 m, celda de 0.10** (`ProjectSettings/NavMeshAreas.asset`,
  `Assets/_Project/Scripts/Editor/Dev_PlantaAltaJuego.cs:291`). Con 0.50 el NavMesh se comía
  50 cm de cada lado de la puerta de 1.00 m y el hueco desaparecía (doc 25).
- En el nivel 3 se hornea solo el volumen jugable, con celda de 0.15
  (`Assets/_Project/Scripts/Editor/Dev_Nivel3Exterior.cs:754`).

### Decisiones y por qué

- **FSM con `enum` + `switch`.** Cinco estados con reglas claras. Es fácil de leer, depurar (cada
  cambio deja un `Debug.Log`) y extender.
- **Balance de la persecución** (doc 29): el jugador camina a 3.5 y corre a 6.
  - En Fácil (3.0) todavía te le escapas caminando, apenas: el nivel 1 es para aprender.
  - En Media (3.6) hay que correr o esconderse.
  - En Difícil (4.2), corriendo le ganas unos 8 m antes de cansarte. Luego hay que cortar la vista
    con los coches o esconderse.
- **Mismo piso** (planta alta, 2026-11-21): con dos pisos, el monstruo justo debajo te atrapaba a
  través del techo, y los casilleros del otro piso se colaban como "los más cercanos".
- **El monstruo entra a las salas** (doc 25): fue decisión del usuario. Las salas ya no son
  refugio; los casilleros sí.

### Preguntas probables

- **P: ¿Qué tipo de IA usaron?**
  R: Una máquina de estados finitos con cinco estados. Cada estado tiene su `Tick` y las
  transiciones dependen de la vista, el oído, si te escondiste o la distancia. El movimiento lo
  hace un `NavMeshAgent` con `SetDestination`.
- **P: ¿Cómo te ve?**
  R: Con tres pruebas en orden: distancia, ángulo del cono y un raycast del ojo a tu cuerpo. Si el
  rayo choca con un muro antes de llegar a ti, no te ve. Si estás escondido, no te ve.
- **P: ¿Cómo navega por el edificio, con escaleras y salas?**
  R: Con NavMesh (AI Navigation). Se hornea desde los colliders, con la planta alta y las salas
  abiertas. El agente mide 0.30 de radio para caber por las puertas de 1 m. Para subir solo
  necesita que el NavMesh conecte la escalera.
- **P: Si no te ve, ¿cómo te sigue?**
  R: Recuerda dónde te vio por última vez. Los primeros 2 s sin verte te sigue igual, como si te
  oyera correr, para que una esquina no corte la persecución en seco. Después va a ese último punto
  y busca ahí. Si te escondes sin que te vea entrar, revisa los escondites cercanos a donde te vio,
  no a donde estás.
- **P: ¿Cómo hacen que la dificultad cambie?**
  R: Con tres ScriptableObjects de perfil. Cada nivel le aplica el suyo al empezar: Fácil, Media,
  Difícil. Cambian la velocidad, la vista, el oído, la búsqueda y el tiempo congelado. Se ajusta
  sin tocar código.
- **P: ¿Cómo abre las puertas si el NavMesh pasa por el hueco?**
  R: El agente no choca con colliders, así que atravesaría la hoja cerrada. Antes de pasar
  revisa con un `OverlapSphere` si hay una puerta cerrada enfrente. Si la hay, la abre, se
  detiene hasta que gira (máximo 2 s) y sigue. Si tiene llave, no pasa.
- **P: ¿Por qué no te atrapa a través del techo?**
  R: Porque atrapar pide distancia horizontal menor a 1.15 m **y** estar en el mismo piso: menos
  de 1.75 m de diferencia de altura.

---

## 8. Animación procedural

**Qué hace.** Nada en el juego usa clips de animación ni `Animator`. El monstruo, el cuerpo del
jugador, la mano en primera persona, las puertas y la atrapada se mueven por código, cada cuadro.

**Cómo está hecho.**

- **`CriaturaProcedural`** (`Assets/_Project/Scripts/Enemy/CriaturaProcedural.cs`), el monstruo:
  - **Armadura:** 73 huesos que vienen de Blender. En `LateUpdate` (`CriaturaProcedural.cs:196`)
    todo parte de la pose de reposo y encima se suman los movimientos. No se acumulan.
  - **No sabe de IA:** lee cuánto se movió el transform que mueve el `NavMeshAgent` y saca su
    velocidad.
  - **Cuatro extremidades con IK de dos huesos** (ley de cosenos con vector polo, `IK`,
    `CriaturaProcedural.cs:451`):
    - la mano o pie se queda plantada mientras el cuerpo avanza;
    - si se aleja más de la distancia de paso, salta en arco a su nueva posición;
    - el piso se encuentra con un raycast hacia abajo (`Piso`, `CriaturaProcedural.cs:182`);
    - camina en diagonal: una pata no se mueve si se mueve una del otro grupo
      (`CriaturaProcedural.cs:317`).
  - **Postura por estado de la IA** (`CriaturaProcedural.cs:210`). Cada estado tiene un peso que
    entra y sale suave, con `1 - exp(-dt·4)` (unos 0.25 s):
    - investiga: se yergue y ladea la cabeza;
    - persigue: se agacha 20 cm con el pecho al frente;
    - busca: nariz al piso;
    - atrapa (con su propio reloj): se yergue en 0.3 s y se lanza con los brazos hacia el jugador.
  - **La cabeza solo te sigue al perseguir o atrapar.** Buscando o investigando "no sabe" dónde
    estás, y antes te delataba (doc 28).
  - Además: cola, tentáculos, alas, respiración, espasmos al azar y ojos que brillan.
- **`AtrapadaJugador`** (`Assets/_Project/Scripts/Player/AtrapadaJugador.cs:24`): una corrutina de
  1.05 s.
  - Saca al jugador del escondite y le quita el control.
  - Gira la cámara hacia la cabeza del monstruo en unos 0.28 s.
  - La imagen tiembla cada vez más (ruido Perlin) y el campo de visión baja 14°.
  - Al final llama a la pantalla de derrota.
  - Usa `Time.unscaledDeltaTime` (`AtrapadaJugador.cs:59`) y mientras dura no se puede pausar
    (`Assets/_Project/Scripts/UI/PauseMenuController.cs:219`).
- **`CuerpoJugador`** (`Assets/_Project/Scripts/Player/CuerpoJugador.cs:22`): el cuerpo existe para
  la sombra y el reflejo en el espejo. La cámara no dibuja la capa "Jugador".
  - Paso, respiración, cambio de peso estando quieto, cabeza que sigue la mirada y brazo con la
    linterna.
  - La fase del paso avanza con lo recorrido, no con el tiempo: al frenar, el paso frena
    (`CuerpoJugador.cs:155`).
  - Al agacharse, las rodillas se doblan con ley de cosenos para que los pies no se hundan
    (`Paso`, `CuerpoJugador.cs:223`).
- **`ManosPrimeraPersona`** (`Assets/_Project/Scripts/Player/ManosPrimeraPersona.cs:26`): la mano
  derecha con 17 huesos.
  - Empuña la linterna o el objeto, se retrasa al girar la vista (`SmoothDamp`) y se mece al paso.
  - Tiembla más con el monstruo cerca (`Miedo`, `ManosPrimeraPersona.cs:367`).
  - Reacciona a eventos: `DistractorThrower.Lanzado`, `Interactor.Interactuo` e
    `ItemPickup.Recogido` (`ManosPrimeraPersona.cs:119`).
- **Puertas:** `PuertaSala.Girar` es una corrutina.
  - Abre suave en 0.55 s con `SmoothStep` si la abre el jugador.
  - **De golpe** si la abre el monstruo: un tercio del tiempo, luego rebota contra el tope
    (`Assets/_Project/Scripts/World/PuertaSala.cs:116`).

**Decisiones y por qué.**

- **Los modelos de Blender traen huesos pero no animaciones.** Hacer clips para cada estado
  habría tomado mucho. Por código, el movimiento se adapta a la velocidad real y al piso.
- **"Para una criatura así se ve más inquietante que una animación en bucle"** (comentario en
  `CriaturaProcedural.cs:8`). Nunca se mueve exactamente igual dos veces.
- **Los giros se hacen en ejes del mundo**, tomados del cuerpo. No depende de cómo vengan
  orientados los huesos en el FBX.

**Preguntas probables.**

- **P: ¿Tienen animaciones? ¿Usaron Animator?**
  R: No usamos Animator ni clips: todo es procedural. El monstruo usa IK de dos huesos para
  plantar las patas, más una postura distinta por estado de la IA. El jugador tiene cuerpo y mano
  animados por código.
- **P: ¿Cómo son las transiciones entre animaciones?** (criterio de la rúbrica 3D)
  R: Cada postura tiene un peso de 0 a 1 que se interpola con `1 - exp(-dt·4)`, unos 0.25 s. Así,
  al pasar de rondar a perseguir el cuerpo se agacha poco a poco, sin saltos. La atrapada tiene
  su propia línea de tiempo.
- **P: ¿Qué es el IK de dos huesos?**
  R: Dado dónde quiero la mano (la meta) y lo que mide cada hueso, la ley de cosenos da el ángulo
  del codo. El vector polo decide hacia dónde dobla. Así la mano queda pegada al piso aunque el
  cuerpo se mueva.
- **P: ¿Por qué las animaciones van en `LateUpdate`?**
  R: Para correr después de que la IA y el `NavMeshAgent` movieron al personaje en el cuadro.
  Cada cuadro parte de la pose de reposo y se suman los giros, sin acumular error.
- **P: ¿Qué pasa cuando te atrapa?**
  R: `EnemyBrain.CatchPlayer` no muestra la derrota de inmediato: arranca `AtrapadaJugador`, que
  durante 1.05 s gira la cámara hacia el monstruo, la hace temblar y cierra el campo de visión.
  Luego sale "TE ENCONTRÓ".

---

## 9. Niveles y progresión

**Qué hace.** Tres niveles en cadena, con objetivos distintos:

| Nivel | Escena | Lugar | Objetivo | Salida | Monstruo |
| --- | --- | --- | --- | --- | --- |
| 1 — Docencia 4 | `Level_01` | El edificio, dos plantas | La **llave**, en el laboratorio de arriba | EXIT lateral | Fácil |
| 2 — Apagón | `Level_02` | El mismo edificio sin luz | El **fusible**, en la bodega del ala de Soporte | Acceso principal | Media |
| 3 — El estacionamiento | `Level_03` | El exterior de noche | Poner el fusible en el gabinete eléctrico; el portón abre despacio | Cruzar el portón | Difícil |

Perder en cualquier nivel: te atrapa → "TE ENCONTRÓ". Ganar: cruzar el portón del nivel 3 →
"ESCAPASTE".

**Cómo está hecho.**

- **`LevelBootstrap.Start`** (`Assets/_Project/Scripts/Systems/LevelBootstrap.cs:32`), en cada
  nivel:
  - asegura `GameManager` y `RunProgress`;
  - aplica un checkpoint pendiente, si lo hay;
  - fija la dificultad;
  - devuelve los objetos de la run, si está activado `restoreRunItems`;
  - crea la pausa y el HUD si faltan;
  - muestra el letrero del nivel.
- **`RunProgress`** (`Assets/_Project/Scripts/Systems/RunProgress.cs:7`) es un singleton con
  `DontDestroyOnLoad` que guarda "id → cantidad".
  - Al completar un nivel, `RememberFromInventory`.
  - Al empezar el siguiente, si su `LevelBootstrap` tiene `restoreRunItems`, `ApplyToInventory`.
    En la escena, `Level_03` lo tiene (así le llega el fusible del nivel 2) y `Level_02` no: el
    nivel 2 no necesita nada del 1 y empieza con el equipo del prefab.
- **`LevelCompleteTrigger`** (`Assets/_Project/Scripts/Systems/LevelCompleteTrigger.cs:9`), la salida
  de los niveles 1 y 2:
  - su collider se vuelve trigger en `Awake`;
  - en `OnTriggerEnter` revisa que sea el jugador y que traiga el objeto (`HasItemId`). Si no,
    avisa en pantalla qué falta (`LevelCompleteTrigger.cs:55`);
  - si sí: guarda el inventario en `RunProgress`, congela el tiempo (`timeScale = 0`) y muestra la
    tarjeta de capítulo;
  - con E o Espacio (o A), o solo a los 2.5 s, carga el siguiente nivel
    (`LevelCompleteTrigger.cs:108`). R repite el nivel.
- **Nivel 3, cadena de eventos.** `ElectricalPanel.Interact` gasta el fusible y dispara el evento
  estático `OnPowerRestored` (`Assets/_Project/Scripts/World/ElectricalPanel.cs:64`). Lo escuchan:
  - **`ExitGate`**: desbloquea y abre con `Vector3.MoveTowards(…, openSpeed * Time.deltaTime)`
    (`Assets/_Project/Scripts/World/ExitGate.cs:61`). Con velocidad 0.7 tarda unos 13 s. Mientras
    abre, emite ruido de motor de 14 m cada 1.5 s (`ExitGate.cs:64`).
  - **`EnergiaExterior`**: prende las 4 farolas una por una con destellos (corrutina), gira la
    baliza y pone verde el LED (`Assets/_Project/Scripts/World/EnergiaExterior.cs:49`).
  - **`ObjectiveTracker`**: marca el objetivo y muestra el aviso.
- **Ganar.** `ExitWinTrigger`, un trigger detrás del portón, llama a `ExitGate.NotifyPlayerCrossed`
  (`Assets/_Project/Scripts/World/ExitWinTrigger.cs:37`). `CompleteEscape` muestra
  `VictoryDirector`. Tocar la hoja mientras abre no gana: dice "Cruza el portón para salir"
  (`ExitGate.cs:105`).
- **`SoloSiFalta`** (`Assets/_Project/Scripts/World/SoloSiFalta.cs:10`): el fusible de repuesto del
  nivel 3. Espera dos cuadros, porque `LevelBootstrap` devuelve el inventario en su `Start`, y se
  quita si ya traes `fuse_industrial`. Sirve para probar el nivel 3 suelto.
- **`GameOverDirector.TriggerGameOver`** (`Assets/_Project/Scripts/Systems/GameOverDirector.cs:16`):
  - crea el director si no existe, congela el tiempo, suelta el cursor y bloquea el input;
  - R (o A) reintenta, recargando la escena; M, E o Espacio (o B) van al menú.
- **`VictoryDirector.Show`** (`Assets/_Project/Scripts/Systems/VictoryDirector.cs:43`): congela el
  tiempo y muestra "ESCAPASTE". M, E o Espacio (o A o B) van al menú y limpian la run; R repite el
  nivel 3.
- **`TutorialInicial`** (`Assets/_Project/Scripts/Systems/TutorialInicial.cs:17`), solo en el
  nivel 1: cada consejo sale una vez, en la franja de avisos, la primera vez que hace falta.
  - Al empezar: moverse y la linterna.
  - Al recoger algo: el inventario. Al tener un lanzable en la mano: lanzarlo.
  - Cuando el monstruo te oye o te persigue (escucha `CambioEstado`): quedarse quieto o
    esconderse.
  - Al quedarte sin aire: caminar o agacharse.
  - Los consejos van en fila y esperan si hay pausa o el inventario abierto.
- **`ObjectiveTracker`** (`Assets/_Project/Scripts/Systems/ObjectiveTracker.cs:6`): sabe si tienes la
  llave o el fusible, si hay energía y si escapaste. Muestra un aviso al cumplir cada uno. La
  lista de objetivos del nivel se ve en la pausa (`LevelObjectiveHud`).

**Decisiones y por qué** (docs 25 y 26):

- **El nivel 2 es el mismo edificio en apagón.** Cambia la experiencia (luz roja de emergencia,
  otra ruta, otro objetivo, monstruo más rápido) sin modelar otro edificio. `Level_02` se genera
  copiando `Level_01` con un menú (`Dev_Nivel2Apagon`).
- **El nivel 1 ya no trae el fusible tirado:** si se recogía ahí, el nivel 2 quedaba resuelto
  antes de empezar.
- **En el nivel 3 se gana cruzando, no tocando.** El portón tarda en abrir y hace ruido: te
  obliga a aguantar al monstruo mientras abre.
- **Eventos estáticos para "hay corriente":** el panel no sabe quién reacciona. Agregar las
  farolas no tocó el panel.

**Preguntas probables.**

- **P: ¿Cuáles son las condiciones de victoria y derrota?**
  R: Derrota: que el monstruo te atrape, en cualquier nivel. Victoria: en el nivel 3, poner el
  fusible en el gabinete y cruzar el portón cuando abre. Los niveles 1 y 2 se completan llegando
  a la salida con la llave o el fusible.
- **P: ¿Cómo pasan los objetos de un nivel a otro?**
  R: Con `RunProgress`, un objeto que no se destruye al cambiar de escena (`DontDestroyOnLoad`).
  Al completar el nivel guarda el inventario como "id → cantidad", y el `LevelBootstrap` del
  siguiente lo aplica si tiene `restoreRunItems`. Solo el nivel 3 lo tiene: así recibe el
  fusible. El nivel 2 empieza sin objetos (la llave ya cumplió en el 1). La batería no pasa: cada
  nivel empieza en 40.
- **P: ¿Cómo detectan que llegaste a la salida?**
  R: Con un collider trigger y `OnTriggerEnter`. Se revisa que lo que entró sea el jugador
  (`GetComponentInParent<PlayerMotor>`) y que traiga el objeto. Si no, avisa qué falta.
- **P: ¿Cómo aumenta la dificultad?**
  R: Por nivel: Fácil, Media, Difícil, con perfiles de ScriptableObject. Además cambia el nivel en
  sí: en el 2 se va la luz y en el 3 es un exterior abierto, con menos escondites.
- **P: ¿Cómo congelan el juego al ganar o perder?**
  R: `Time.timeScale = 0`. Las pantallas usan `Time.unscaledTime` para animarse. Al cargar
  cualquier escena, `GameManager.OnSceneLoaded` regresa `timeScale` a 1 y acomoda el cursor.
- **P: ¿Qué pasa al reintentar?**
  R: Se recarga la escena con `SceneManager.LoadScene(buildIndex)` y todo vuelve a su inicio. En
  el nivel 3, `LevelBootstrap` te vuelve a dar lo que traías del nivel 2, y si no traes fusible,
  aparece el de repuesto.

---

### La explanada como lobby (2026-11-28)

**Qué hace.** El estacionamiento (`Level_03`) es el lobby de la campaña:
- **Las puertas:** cuatro, a Docencia 3, el Auditorio, el CEDIM y las Poolrooms (las hicieron Lalo,
  Josué y PanAdir).
- **El estado de cada puerta:** verde abierta, roja cerrada (con el motivo) o blanca evacuada.
- **Al terminar un edificio:** vuelves frente a su puerta.
- **El portón:** abre con los cuatro evacuados y el fusible.

Detalle en `02-tecnico/34-explanada-lobby.md`.

**Cómo está hecho.**
- **`Campana`** (`Assets/_Project/Scripts/Systems/Campana.cs`): la tabla de edificios. Para cada
  uno guarda su escena y cuándo se abre: el CEDIM con Docencia 3, las Poolrooms con 2 evacuados.
  También tiene `VolverALaExplanada`.
- **El estado vive en `RunProgress`** (`DontDestroyOnLoad`) y lo guarda `SaveSystem`.
- **`BuildingPortalDoor`:** la puerta calcula su estado, pinta el indicador y da el punto de llegada.
  `LevelBootstrap` pone ahí al jugador al volver.
- **La salida de cada edificio** pide su propia condición (`Campana.SalidaLista`): las válvulas o las
  piezas.
- **Lo recogido en la explanada** se anota con una clave estable por objeto y se confirma al cruzar
  una puerta o al guardar. Si mueres antes, vuelve.

**Preguntas probables.**

- **P: ¿Por qué el lobby es el estacionamiento y no una escena nueva?**
  R: Encaja con la historia (escapar del campus), ya tenía puertas y nos ahorró días de arte. La
  progresión es como la del castillo de Mario 64, pero dentro de nuestro campus.
- **P: ¿Cómo sabe el juego frente a qué puerta ponerte?**
  R: La salida de cada edificio deja anotada la escena de la que vienes (`LlegadaDesde`). Al cargar la
  explanada, `LevelBootstrap` busca la puerta que lleva a esa escena y te pone en su punto de
  llegada, de espaldas a ella.
- **P: ¿Por qué no reaparecen las baterías?**
  R: Cada objeto de la explanada tiene una clave (escena + ruta en la jerarquía). Al recogerlo queda
  pendiente y se confirma al cruzar una puerta o al guardar. Si mueres antes, el inventario regresa
  y el objeto vuelve.
- **P: ¿Qué pasa si agregamos otro edificio?**
  R: Una entrada en `Campana.Edificios`, su puerta en el menú `Tools → TurnoNocturno → Campaña → 1` y
  su texto en la introducción y la guía.

## 10. Guardado

**Qué hace.** Una sola ranura de checkpoint en PlayerPrefs. Se guarda:

- con E en la **grabadora de carrete** (punto de guardado);
- con **ESC → Guardar progreso**;
- solo, al ir al **menú principal desde la pausa**.

En el menú, **Continuar** te pone en ese nivel y lugar.

**Cómo está hecho** (`Assets/_Project/Scripts/Systems/SaveSystem.cs`):

- **Las claves** van en constantes `tn_cp_*` (`SaveSystem.cs:14`).
- **`SaveCheckpoint`** (`SaveSystem.cs:46`) guarda:
  - el nombre de la escena;
  - la posición (`x|y|z` con `CultureInfo.InvariantCulture`);
  - el inventario como `id:cantidad,id:cantidad`;
  - la batería y la estamina.

  También actualiza `RunProgress`.
- **`LoadCheckpoint`** (`SaveSystem.cs:104`) marca `tn_cp_pending = 1` y carga la escena guardada.
- **`TryApplyPendingLoad`** (`SaveSystem.cs:152`) lo llama `LevelBootstrap` al empezar:
  - si hay carga pendiente para esta escena, apaga el CharacterController, pone al jugador en su
    lugar y lo vuelve a prender;
  - pide al `CargadorSalas` las salas de alrededor de inmediato (`SaveSystem.cs:188`), si no
    podías caer por el piso de una sala aún no cargada;
  - aplica los objetos (`ApplyCounts`), la batería y la estamina.
- **`CheckpointTerminal.Interact`** llama a `SaveCheckpoint` y gira los carretes
  (`Assets/_Project/Scripts/World/CheckpointTerminal.cs:92`).
- **Otras claves de PlayerPrefs:** `tn_master_volume`, `tn_hud_minimo`, `tn_graficos` (JSON),
  `tn_sensibilidad` y `tn_invertir_y`.

**Decisiones y por qué.**

- **PlayerPrefs** alcanza para datos chicos (un nivel, una posición, unos contadores) y no
  requiere archivos ni permisos. En Windows vive en el registro del usuario.
- **`InvariantCulture`:** en una PC en español, `1.5` se escribiría `1,5` y rompería el formato.
- **Inventario por id, no por referencia:** un id de texto sobrevive al cambio de escena. Al
  cargar se busca en el catálogo de `ItemDefinition`.

**Preguntas probables.**

- **P: ¿Cómo guardan la partida?**
  R: Con PlayerPrefs, una sola ranura. Guardamos la escena, la posición, el inventario como texto
  "id:cantidad", la batería y la estamina. Al continuar se carga la escena y `LevelBootstrap`
  aplica lo guardado.
- **P: ¿Qué NO se guarda?**
  R: El estado del mundo: lo que recogiste vuelve a aparecer al continuar (doc 20). Tampoco el
  estado del monstruo, ni la rotación de la cámara, ni las puertas.
- **P: ¿Por qué `InvariantCulture`?**
  R: Para que el punto decimal sea siempre punto, sin importar el idioma de Windows.
- **P: ¿Por qué hay una bandera de "carga pendiente"?**
  R: Porque `LoadScene` no es inmediato: los objetos de la escena nueva aún no existen. La bandera
  queda en PlayerPrefs y el `LevelBootstrap` de la escena nueva la aplica en su `Start`.

---

## 11. Menús y HUD

**Qué hace.**

- **Menú principal:** Nueva partida, Continuar (dice el nivel guardado), Opciones (volumen,
  gráficos, sensibilidad del mouse, invertir Y, borrar partida) y Salir. De fondo, el pasillo de
  Docencia 4 con el monstruo quieto al fondo.
- **Pausa (ESC):** Continuar, Guardar, Reiniciar, Opciones, Cómo jugar y Menú, con atajos 1-6.
  Muestra los objetivos del nivel actual.
- **Introducción** de cada nivel, **objetivo** siempre arriba a la izquierda, **mapa** (M) y
  **brillo** de los objetos recogibles (ver "Guía del jugador" abajo y el doc 31).
- **HUD:** el aviso de interacción, las barras de estamina y batería, la barra rápida y los avisos
  cortos.
- **Pantallas de fin:** "TE ENCONTRÓ", "ESCAPASTE" y la tarjeta de capítulo entre niveles.

**Cómo está hecho.**

- **Todo es IMGUI** (`OnGUI`).
- **`TemaUI`** es una sola piel para todo (`Assets/_Project/Scripts/UI/TemaUI.cs:21`): la primera
  línea de cada `OnGUI` es `TemaUI.Usar()`.
  - Las fuentes Special Elite y Barlow Condensed se cargan de `Resources/Fuentes`
    (`TemaUI.cs:63`).
  - Las texturas de paneles y botones se **generan en código** (`TemaUI.cs:308`).
  - `Escalar` pone `GUI.matrix` para diseñar sobre 1080 px de alto y que escale a cualquier
    pantalla (`TemaUI.cs:187`).
- **`GameManager`** (`Assets/_Project/Scripts/Systems/GameManager.cs:7`) es un singleton con
  `DontDestroyOnLoad`:
  - `NewGame`, `ContinueFromCheckpoint`, `LoadMainMenu`, `RestartCurrentScene` y `QuitGame`;
  - `SetPaused` pone `timeScale` en 0 o 1, suelta el cursor y apaga `PlayerLook` y `PlayerMotor`
    (`GameManager.cs:107`);
  - `BlockGameplayInput` lo usan el inventario y las pantallas de fin.
- **`PauseMenuController.Update`** (`Assets/_Project/Scripts/UI/PauseMenuController.cs:60`):
  - ESC (o Start en el control) alterna la pausa, salvo en el menú, con una pantalla final
    activa, durante la atrapada o con el inventario abierto. En la pausa, A o B continúan
    (`PauseMenuController.cs:86`);
  - los clics se leen con el Input System y se comparan con los rectángulos de los botones.
- **Con control:** los menús con botones (principal, opciones, gráficos) se manejan con el mouse,
  porque IMGUI no navega con control. Las pantallas finales sí aceptan A y B, y en el menú
  principal A empieza o continúa.
- **`GameplayHud`** (`Assets/_Project/Scripts/UI/GameplayHud.cs:6`):
  - **HUD mínimo** (`HudMinimo`, por defecto encendido): las barras solo aparecen cuando dicen
    algo. Estamina mientras cambia; batería al prender, apagar o recargar, y siempre si queda
    menos del 20 %.
  - Con poca batería la barra late.
  - El letrero del nivel cuenta su tiempo **desde que el juego corre fluido** (5 cuadros seguidos
    de menos de 0.1 s), porque los primeros cuadros compilan shaders (`GameplayHud.cs:43`).
- **`PanelGraficos`** es la ventana de Opciones → Gráficos (sección 13). **`OpcionesMouse`** tiene
  el deslizador de sensibilidad y la casilla de invertir Y.
- **`CamaraMenu`** (`Assets/_Project/Scripts/UI/CamaraMenu.cs:8`): la cámara del menú avanza y
  retrocede despacio con tiempo sin escala.

**Decisiones y por qué.**

- **IMGUI.** Empezó como UI rápida de prototipo: el aviso del Interactor dice "hasta que exista UI
  formal" (`Interactor.cs:6`). Se quedó porque todo se arma desde código, sin Canvas ni prefabs
  de UI que conectar a mano en cada escena. En la recta final se le dio identidad con una piel
  propia en vez de rehacerla (doc 27).
  - **La contra, para decirla si preguntan:** `OnGUI` se llama varias veces por cuadro y crea
    basura de memoria. Para un juego con poca UI no se notó.
- **HUD mínimo** (por defecto): el jugador "siente" su estado (respiración agitada, linterna que
  titubea) en vez de leer barras. Se puede cambiar a "siempre visible" en Opciones.
- **Colores y fuentes de la identidad UTEZ:** el vino de los pilares, el beige de los muros y el
  amarillo de la luz que falla (doc 27). Es lo que pide "coherencia con la dirección artística".

**Preguntas probables.**

- **P: ¿Cómo funciona la pausa?**
  R: ESC llama a `GameManager.SetPaused(true)`: `timeScale` en 0, cursor libre, y apaga la mirada
  y el movimiento. Los menús usan tiempo sin escala para seguir funcionando. Continuar lo
  revierte; Reiniciar recarga la escena; Menú guarda y carga el menú principal.
- **P: ¿Por qué usaron OnGUI y no Canvas?**
  R: Empezó como prototipo y todo el proyecto se arma por código, así no hay que conectar Canvas
  a mano en cada escena. Le hicimos una piel propia (`TemaUI`) con fuentes y colores del juego.
  Sabemos que Unity recomienda uGUI o UI Toolkit para UI grande; la nuestra es poca.
- **P: ¿Cómo responde el HUD al estado del juego?**
  R: Lee cada cuadro la estamina y la batería. Con el HUD mínimo, las barras aparecen cuando
  cambian y la de batería late con menos del 20 %. Los avisos de objetivo salen al cumplirlos.
- **P: ¿Cómo se adapta a distintas resoluciones?**
  R: `TemaUI.Escalar` escala con `GUI.matrix` a partir de un diseño de 1080 px de alto, acotado
  entre 0.55× y 3×.

### Guía del jugador: introducción, objetivo, mapa y brillo (2026-11-22)

**Qué hace.** El jugador nunca se queda sin saber qué hacer:
- **introducción** de cada nivel con el contexto y el objetivo;
- **el objetivo del momento** siempre arriba a la izquierda;
- **un plano** del edificio con M;
- **los objetos recogibles** brillan.

Nada de esto toca las escenas: `LevelBootstrap.EnsureUiSystems` crea el objeto `GuiaNivel` en
cada nivel e `ItemPickup.Start` agrega el brillo. Detalle en `02-tecnico/31-guia-del-jugador.md`.

**Cómo está hecho.**
- **`Prologo`** (`Assets/_Project/Scripts/UI/Prologo.cs:21`):
  - `GameManager.NewGame` y `LevelCompleteTrigger` piden la introducción antes de cargar la escena
    (`Prologo.Pedir`), y se abre en el `Awake` (`Prologo.cs:53`);
  - congela el tiempo y bloquea la entrada **cada cuadro**, porque cargar una sala aditiva devuelve
    `timeScale` a 1;
  - se cierra un cuadro después de la tecla (`Prologo.cs:86`), para que esa E o ese Esc no
    actúen también en el juego.
- **`GuiaNivel.Calcular`** (`Assets/_Project/Scripts/Systems/GuiaNivel.cs:87`):
  - el paso **no se guarda, se deduce** cada 0.25 s de lo que llevas en el inventario, si el gabinete
    tiene corriente, si el portón abre y en qué planta estás;
  - el destino es el objeto real (la llave, el fusible, el gabinete, el portón o la salida activa).
- **`PlanoNivel`** (`Assets/_Project/Scripts/Systems/PlanoNivel.cs:19`):
  - el plano sale del **NavMesh** (`NavMesh.CalculateTriangulation`), rasterizado en una textura por
    planta;
  - deja fuera lo que no está conectado al jugador (`Alcanzables`, `PlanoNivel.cs:172`): el
    techo del nivel 3, las cubiertas de los muebles;
  - recorta la planta alta píxel por píxel a sus salas (`MascaraPlantaAlta`, `PlanoNivel.cs:265`),
    porque el NavMesh también cubre el techo del vestíbulo.
- **`MapaNivel`** (`Assets/_Project/Scripts/UI/MapaNivel.cs:18`): dibuja las dos plantas, las
  salas de `CargadorSalas`, la escalera, los escondites, la salida, el objetivo y la flecha del
  jugador (`Atan2(forward.x, forward.z)`). **No pausa el juego.**
- **`BrilloObjeto`** (`Assets/_Project/Scripts/World/BrilloObjeto.cs:19`) y
  `Resources/Shaders/BrilloObjeto.shader`:
  - por cada malla del objeto, una capa inflada 4 mm que suma luz en el borde (fresnel,
    `Blend One One`);
  - late y se apaga con la distancia (6 a 15 m).

**Decisiones y por qué.**
- **El mapa del NavMesh y no a mano:** se actualiza solo si cambia el edificio y coincide con por
  dónde se puede caminar (y por dónde camina la entidad).
- **El objetivo deducido del estado:** funciona igual al empezar, al continuar una partida y al
  abrir un nivel directo, sin guardar nada más.
- **Brillo con un sombreador propio y no con la emisión del material:** no tiene keywords, así que
  siempre entra al build. Prender `_EMISSION` dependía de que existiera esa variante.
- **El mapa no pausa:** mirar el plano tiene un costo; la entidad sigue moviéndose.

**Preguntas probables.**

- **P: ¿De dónde sale el mapa?**
  R: Del NavMesh. Lo pedimos con `CalculateTriangulation`, separamos los triángulos por altura
  (planta baja, escalera, planta alta) y los pintamos en una textura: papel donde se camina y una
  línea de tinta en el borde. Las salas salen de `CargadorSalas`.
- **P: ¿Cómo sabe el juego qué objetivo mostrar?**
  R: `GuiaNivel` mira el estado cada 0.25 s: si tienes la llave te manda a la salida; si no, a la
  llave. Si el destino está en otra planta, dice "sube por la escalera".
- **P: ¿Cómo brillan los objetos sin cambiar sus materiales?**
  R: Cada objeto recogible crea una copia de su malla con un sombreador aditivo que ilumina el
  borde (fresnel). La intensidad va por `MaterialPropertyBlock`.
- **P: ¿Por qué el mapa no tiene a la entidad?**
  R: Sería trampa: el miedo viene de no saber dónde está.

---

## 12. Streaming de salas y puertas

**Qué hace.** Las salas del edificio (aulas, laboratorios, baños, vestíbulo, planta alta, ala de
Soporte) son **escenas aparte**. Se cargan en segundo plano al acercarte y se descargan al
alejarte. Las puertas giran de verdad y se cruzan caminando.

**Cómo está hecho.**

- **`CargadorSalas`** (`Assets/_Project/Scripts/Systems/CargadorSalas.cs:22`) tiene una lista de
  `Sala`: escena, punto de la puerta, caja de la sala, radios de carga y descarga, rango de altura
  y una barrera opcional.
  - **Cada 0.3 s** (no cada cuadro) revisa la distancia del jugador a la **puerta** de cada sala
    (`Revisar`, `CargadorSalas.cs:140`).
  - **Carga** si estás a menos de `radioCarga` (11 m) o dentro de la caja, con
    `LoadSceneAsync(…, LoadSceneMode.Additive)`. Una corrutina procesa la cola de una en una
    (`Bombear`, `CargadorSalas.cs:114`).
  - **Descarga** si estás a más de `radioDescarga` (20 m) y fuera de la caja, con
    `UnloadSceneAsync`. `Level_0X` (el pasillo) es la escena base y nunca se descarga.
  - **Prioridad baja de carga en segundo plano** (`Application.backgroundLoadingPriority =
    ThreadPriority.Low`, `CargadorSalas.cs:73`), para no comerse el cuadro.
  - **Planta alta:** la distancia a la puerta solo cuenta si tus pies están en el rango de altura
    de esa sala (`CargadorSalas.cs:157`). Las puertas de arriba están 3.50 m sobre las de abajo y
    se cargaban las dos.
  - **Barreras:** colliders invisibles que tapan un paso mientras su sala no está cargada
    (`Barreras`, `CargadorSalas.cs:184`).
- **`PuertaSala`** (`Assets/_Project/Scripts/World/PuertaSala.cs:12`):
  - la hoja gira sobre su bisagra, y el collider va en la hoja;
  - al abrirla el jugador, **pide la sala y espera hasta 3 s** a que cargue, para no abrir a un
    hueco negro (`PuertaSala.cs:100`);
  - emite ruido al abrir o cerrar;
  - el monstruo la abre con `AbrirPorMonstruo` **sin pedir la sala**: camina sobre el NavMesh, que
    ya incluye las salas (`PuertaSala.cs:85`).

**Decisiones y por qué.**

- **Antes** cada sala se cargaba al presionar E y teletransportaba al jugador. Desde el pasillo se
  veía negro por las bocas sin cargar (comentario en `CargadorSalas.cs:9`).
- **Dos radios distintos (11 y 20 m):** histéresis, para que una sala no se cargue y descargue
  sin parar si estás justo en el borde.
- **Se mide a la puerta, no a la sala:** el pasillo va pegado a las aulas, y medir a la caja
  cargaba 8 escenas a la vez (comentario en `CargadorSalas.cs:154`).
- **Lo de juego vive en la escena base, no en las salas.** Una sala se descarga y se vuelve a
  cargar, y lo que viviera en ella reaparecería (llave, casilleros, baterías). Así lo dice
  `Assets/_Project/Scripts/Editor/Dev_PlantaAltaJuego.cs:17`.
- **El occlusion culling se hornea con las 13 escenas del edificio abiertas.** Comparten
  coordenadas, y así los muros de una tapan lo de otra
  (`Assets/_Project/Scripts/Editor/Dev_Optimizacion.cs:204`).

**Preguntas probables.**

- **P: ¿Qué es la carga aditiva y por qué la usaron?**
  R: Cargar una escena encima de la que ya está, sin quitarla. El pasillo siempre está y las salas
  entran y salen según dónde estés. Así no está todo el edificio en memoria y en dibujo a la vez.
- **P: ¿Cómo deciden cuándo cargar y descargar?**
  R: Cada 0.3 s miden la distancia del jugador a la puerta de cada sala: carga a menos de 11 m y
  descarga a más de 20. La diferencia evita que parpadee en el borde.
- **P: ¿No se traba el juego al cargar?**
  R: Es asíncrona, una a la vez y con prioridad baja. Al arrancar el nivel, lo que ya está pegado
  se carga de golpe, para no ver huecos.
- **P: ¿Qué pasa si el monstruo entra a una sala que no está cargada?**
  R: Camina sobre el NavMesh, que se horneó con todas las salas. No necesita la geometría
  cargada, solo el camino. Si tú estás cerca, la sala ya está cargada.
- **P: ¿Por qué los objetos importantes no están dentro de las salas?**
  R: Porque al descargar y recargar una sala, sus objetos volverían a su estado inicial. La llave
  reaparecería. Por eso todo lo de juego está en la escena del nivel.

---

## 13. Gráficos y rendimiento

**Qué hace.** Cinco niveles de calidad (Muy bajo, Bajo, Medio, Alto y Ultra) y una ventana
Opciones → Gráficos para cambiar cada cosa suelta:

- resolución interna, texturas, sombras, niebla, SSAO, antialiasing, efectos, espejo, distancia de
  lámparas, modo de pantalla, VSync y FPS máximos.

La primera vez elige un nivel solo, según la tarjeta de video.

**Cómo está hecho.**

- **`NivelesGraficos`** (`Assets/_Project/Scripts/Systems/Graficos/NivelesGraficos.cs:23`) es el
  único lugar con los valores.
  - `Bases`: lo de cada URP asset (`NivelesGraficos.cs:54`).
  - `Opciones`: lo que trae cada nivel (`NivelesGraficos.cs:77`).
- **`ConfigGraficos`** (`Assets/_Project/Scripts/Systems/Graficos/ConfigGraficos.cs:28`) arranca
  con `[RuntimeInitializeOnLoadMethod(BeforeSceneLoad)]`.
  - **Carga o detecta:** lee lo guardado (`tn_graficos`, JSON) o detecta la PC (`Detectar`,
    `ConfigGraficos.cs:354`) por nombre de GPU, VRAM, RAM y núcleos.
  - **Aplica** (`Aplicar`, `ConfigGraficos.cs:220`):
    - `QualitySettings.SetQualityLevel`, que trae su URP asset;
    - `renderScale` y el filtro de reescalado (FSR abajo del 100 %);
    - `globalTextureMipmapLimit`, VSync y `targetFrameRate`;
    - **estáticos** que leen los sistemas: niebla, sombras de linterna y lámparas, espejo.
- **`GestorSombras`** (`Assets/_Project/Scripts/Systems/GestorSombras.cs:22`):
  - cada 0.25 s, solo las **2 lámparas más cercanas** a la cámara (a menos de 16 m, valor por defecto del componente) proyectan
    sombra; las demás alumbran sin sombra;
  - las lámparas de terror a más de 28 m se **desactivan enteras** (`GestorSombras.cs:149`);
  - la lista de luces se rehace solo al cargar o descargar una escena (`GestorSombras.cs:55`).
- **Optimizaciones del menú `Tools → TurnoNocturno → Rendimiento`** (`Dev_Optimizacion`, doc 20):
  - la distancia de sombra bajó de 50 m y 4 cascadas a 22 m y 2 cascadas, en un edificio donde
    no se ve a más de 20 m;
  - el SSAO pasó a media resolución;
  - se apagó `RequireOpaqueTexture`, que nadie usaba (una copia de pantalla menos por cuadro);
  - **streaming de mipmaps** con presupuesto de memoria (384 MB en Ultra);
  - **occlusion culling** horneado.
- **Del lado del arte:**
  - cada pieza del kit lleva **un solo material horneado** (1 draw call por pieza);
  - colisiones simples: piso y techo del pasillo son dos cajas;
  - todo lo fijo va marcado **estático** para *static batching* (docs 19 y 26).
- **GPU Resident Drawer apagado** en los URP assets (`m_GPUResidentDrawerMode: 0`). El
  *SRP Batcher* sigue prendido. Ver la sección 16.

**Decisiones y por qué** (doc 23):

- **Un URP asset propio por nivel de calidad.** URP quita del build las variantes de shader que
  ningún asset o renderer usa.
  - Si todos tuvieran sombras suaves y SSAO, la variante "sin SSAO" o "sombra dura" no estaría en
    el `.exe`, y al bajar la calidad los shaders saldrían mal.
  - Por eso hay 5 assets y un `PC_Renderer_Ligero` sin SSAO.
- **Estáticos en vez de escribir assets en Play.** La niebla es un *renderer feature*, y el
  renderer es un asset: cambiarlo en Play lo dejaría cambiado en el proyecto. Los estáticos no
  tocan archivos.
- **Ultra = lo que había.** Los demás niveles quitan, en orden de costo: la niebla volumétrica, la
  resolución, las sombras, SSAO y bloom, y las texturas.
- **Una luz de punto con sombra cuesta 6 mapas por cuadro.** Con 7 lámparas el atlas de sombras
  ya no alcanzaba, de ahí el gestor (comentario en `GestorSombras.cs:6`).

**Números medidos** (docs 20, 23 y 26):

| Medición | Antes | Después |
| --- | --- | --- |
| Pasillo, objetos que proyectan sombra (ronda de rendimiento, doc 20) | 1 043 | 213 |
| Pasillo, draw calls de una escena (misma ronda) | 893 | 687 |
| Level_01, draw calls Ultra / Muy bajo | — | 2 894 / 1 298 |
| Nivel 3 en Ultra | — | 334 FPS, 146 draw calls |

**Preguntas probables.**

- **P: ¿Qué optimizaciones hicieron?**
  R: Las principales:
  - un gestor que deja solo 2 lámparas con sombra y apaga las lejanas;
  - streaming de salas por cercanía y occlusion culling;
  - un material por pieza y objetos estáticos para el batching;
  - streaming de mipmaps y sombras ajustadas al tamaño del edificio;
  - cinco niveles de calidad.
- **P: ¿Por qué no apagan el SSAO con una casilla y ya?**
  R: Porque URP quita del build las variantes de shader que nadie usa. Si todos los renderers
  tienen SSAO, la versión sin SSAO no existe en el `.exe`. Por eso hay un renderer ligero y un
  URP asset por nivel.
- **P: ¿Cómo eligen la calidad automáticamente?**
  R: Con `SystemInfo`: nombre de la GPU, memoria de video, RAM y núcleos. Una Intel HD va a Muy
  bajo; una dedicada según su VRAM. Es solo un punto de partida, y se guarda lo que elija el
  jugador.
- **P: ¿Por qué el gestor desactiva el GameObject de la lámpara y no la luz?**
  R: Porque `LamparaTerror` escribe `luz.enabled` cada cuadro para el parpadeo. Si solo se apagara
  la luz, se volvería a prender sola (comentario en `GestorSombras.cs:16`).
- **P: ¿Qué es el occlusion culling?**
  R: Un horneado que precalcula qué se ve desde cada zona. En tiempo real, Unity no dibuja lo
  que está detrás de los muros. Lo horneamos con todas las escenas del edificio abiertas.

---

## 14. Tema de terror e iluminación

**Qué hace.** El edificio existe en dos versiones de arte: la **normal** (como las fotos de la
UTEZ) y la de **terror** (pintura caída, plafón roto, basura, lámparas fundidas o parpadeando,
niebla volumétrica). El juego usa la de terror. En el nivel 2, `Apagon` la apaga casi toda y pone
luces rojas de emergencia.

**Cómo está hecho.**

- **`TemaTerror`** (`Assets/_Project/Scripts/Terror/TemaTerror.cs:18`) es un ScriptableObject con
  los pares de material normal ↔ terror. El cambio lo hace el menú `Tools → TurnoNocturno → Tema`.
- **`CapaTerror`** (`Assets/_Project/Scripts/Terror/CapaTerror.cs:21`, con `[ExecuteAlways]`): el
  objeto "Terror" de cada escena.
  - Prenderlo apaga las luces normales, oculta las losetas que faltan y pone el ambiente oscuro.
  - Usa `forceRenderingOff` y `MaterialPropertyBlock`, que no se guardan en la escena: lo normal
    queda intacto.
- **El shader `TurnoNocturno/Deterioro`** (`Art/Terror/Shaders/Deterioro.shader`) usa las mismas
  cuentas de luz que URP/Lit sobre el horneado. Encima pone el deterioro en coordenadas de mundo
  (triplanar), así cada tramo del pasillo se ve distinto aunque las piezas sean iguales (doc 22).
- **`NieblaVolumetrica`** (`Assets/_Project/Scripts/Terror/NieblaVolumetrica.cs:22`) es un
  `ScriptableRendererFeature` propio (URP no trae niebla volumétrica). Hace dos pasadas:
  1. **Rayos a media resolución:** en cada paso suma la luz del ambiente y la de cada luz, con su
     sombra.
  2. **Mezcla a resolución completa:** sube de media a completa pesando por profundidad, para que
     la silueta del monstruo quede limpia.

  Los ajustes vienen de **`NieblaTerror`**, un `VolumeComponent` del perfil de posproceso
  (`Assets/_Project/Scripts/Terror/NieblaTerror.cs:18`).
- **`LamparaTerror`** (`Assets/_Project/Scripts/Terror/LamparaTerror.cs:16`) tiene tres modos:
  Tenue, Parpadea y Muriendo.
  - La luz y el tubo emisivo parpadean juntos (por `MaterialPropertyBlock`).
  - Con el monstruo a menos de 7 m, **cualquier lámpara se vuelve loca**: avisa que viene.
- **`Apagon`** (`Assets/_Project/Scripts/Terror/Apagon.cs:16`), en el nivel 2:
  - pasa las lámparas a "Muriendo" y deja parpadeando el 15 %;
  - crea 14 luces de emergencia rojas que laten;
  - como las salas llegan después, se engancha a `SceneManager.sceneLoaded` y apaga cada escena
    que entra (`Apagon.cs:29`).
- **`Avistamiento`** (`Assets/_Project/Scripts/Terror/Avistamiento.cs:21`): el susto de VER al
  monstruo. Cuenta como verlo si está en pantalla, sin nada que lo tape y además iluminado o
  cerca. Entonces:
  - suena un golpe grave;
  - el edificio se calla un momento;
  - la linterna titubea.
- **La luz, en resumen:** la linterna (spot), las lámparas que fallan, la luna en las ventanas,
  las emergencias rojas en el nivel 2 y, en el nivel 3, farolas que prenden con la corriente.
  Todo es intencional para la ambientación.

**Decisiones y por qué** (doc 22):

- **Lo normal no se movió de carpeta:** once herramientas y los scripts de Blender escriben ahí.
  Moverlo habría roto la regeneración del kit.
- **La niebla agarra la luz con sus sombras:** el haz de la linterna se ve y las lámparas tienen
  halo. Al fondo, el monstruo queda en silueta.

**Preguntas probables.**

- **P: ¿Escribieron shaders?**
  R: Sí: `Deterioro` (el desgaste triplanar sobre el material horneado), la niebla volumétrica
  como renderer feature de URP, y otros dos para el espejo y la piel en primera persona.
- **P: ¿Cómo funciona la niebla volumétrica?**
  R: Es *raymarching*. Por cada píxel avanza en pasos desde la cámara y en cada paso suma cuánta
  luz dispersa la niebla y cuánto tapa. Se hace a media resolución por costo y luego se mezcla
  con la imagen.
- **P: ¿Por qué parpadean las lámparas cuando se acerca?**
  R: `LamparaTerror` mide la distancia al monstruo. A menos de 7 m entra en parpadeo, sea cual
  sea su modo. Es una pista para el jugador.
- **P: ¿Cómo hacen el apagón del nivel 2 si las salas se cargan después?**
  R: `Apagon` se suscribe a `sceneLoaded` y apaga cada escena que llega, además de las que ya
  estaban.

---

## 15. Audio

**Qué hace.** Pasos, puertas, casilleros, linterna, lanzar y recoger, interfaz, latido que se
acelera con el miedo, respiración sin estamina, ambiente del edificio, sustos sueltos, música de
persecución y la voz del monstruo (respira, gruñe, grita al perseguir, ruge al atrapar).

**Cómo está hecho.**

- **`SonidosJuego`** (`Assets/_Project/Scripts/Audio/SonidosJuego.cs`) **se crea solo** con
  `[RuntimeInitializeOnLoadMethod(AfterSceneLoad)]` y vive toda la partida con
  `DontDestroyOnLoad` (`SonidosJuego.cs:69`).
- **Oye lo que ya pasa en el juego, casi sin tocar los scripts:**
  - el `NoiseBus` (la misma señal que la IA, `AlRuido`, `SonidosJuego.cs:417`);
  - `PlayerHideController.Escondite`, `ItemPickup.Recogido`, `DistractorThrower.Lanzado`;
  - el evento `CambioEstado` de cada `EnemyBrain`.
- **Fuentes 2D** (dentro de la cabeza: latido, respiración, interfaz, ambiente) y **3D** (lámparas,
  goteo, golpes en el mundo), con `spatialBlend` 0 o 1.
- **En pausa** pone `AudioListener.pause` (`SonidosJuego.cs:300`). Los clics del menú siguen
  sonando.
- **`BancoSonidos`** (`Assets/_Project/Scripts/Audio/BancoSonidos.cs:12`) es un ScriptableObject en
  `Resources/Audio` con todos los clips. Si falta un clip, ese sonido no suena, pero no hay error.
- **`VozMonstruo`** (`Assets/_Project/Scripts/Audio/VozMonstruo.cs:14`): respiración 3D continua,
  gruñidos y gritos según el estado, y un paso por cada pisada de `CriaturaProcedural` (evento
  `Pisada`).
- **`Sonido.Reproducir`** es un ayudante para golpes 3D: caída de 1.5 a 25 m, sin efecto Doppler y
  con el tono un poco al azar.
- **Volumen general:** `AudioListener.volume`, guardado en `tn_master_volume`.
- **Origen de los sonidos:** Kenney y Mixkit (`Documentacion juego/05-arte/audio/CREDITOS.md`).

**Decisiones y por qué.**

- **Un solo gestor que escucha eventos.** No hay que poner `AudioSource` a mano en cada objeto ni
  llamar al audio desde la lógica. Si se agrega un ruido al `NoiseBus`, ya puede sonar.
- **El latido y la respiración** son el HUD diegético: con el HUD mínimo, así sabes que el
  monstruo está cerca o que te cansaste.

**Preguntas probables.**

- **P: ¿Qué sonidos tienen las acciones importantes?**
  R: Pasos según caminar, correr o agacharse; puertas; entrar y salir del casillero; la linterna;
  lanzar y el golpe del objeto (más fuerte si choca más fuerte); recoger; guardar; el panel; el
  portón; y el susto, la música y el rugido de la persecución.
- **P: ¿Cómo sabe qué sonido poner si la lógica no llama al audio?**
  R: `SonidosJuego` se suscribe a los eventos que ya existen: el bus de ruido, el de esconderse,
  el de recoger, el de lanzar y el cambio de estado del monstruo. Según la etiqueta elige el clip.
- **P: ¿Música y ambiente?**
  R: Una cama de ambiente y viento que no para, sustos lejanos al azar, goteo, zumbido de
  lámparas, y música de persecución que entra con el susto y sale 4 s después de que te pierde.
  El volumen general es `AudioListener.volume`, desde Opciones; no usamos AudioMixer.

---

## 16. Preguntas generales (le pueden tocar a cualquiera)

- **P: ¿Dónde está normalizado el movimiento con `deltaTime`?** (criterio de 3 puntos)
  R: Todo lo que cambia con el tiempo se multiplica por `Time.deltaTime`:
  - el jugador: `Assets/_Project/Scripts/Player/PlayerMotor.cs:129` (mover), `:137` (gravedad),
    `:122`/`:124` (estamina) y `:78`/`:85` (agacharse);
  - la vista con el stick del control: `Assets/_Project/Scripts/Player/PlayerLook.cs:65`;
  - la batería: `Assets/_Project/Scripts/Flashlight/FlashlightController.cs:182`;
  - el portón: `Assets/_Project/Scripts/World/ExitGate.cs:61`;
  - los temporizadores de pasos y de la IA: `Assets/_Project/Scripts/World/PlayerNoiseEmitter.cs:53`,
    `Assets/_Project/Scripts/Enemy/EnemyBrain.cs:227`;
  - las puertas: `Assets/_Project/Scripts/World/PuertaSala.cs:119`.

  El `NavMeshAgent` ya mueve en m/s. Lo que debe correr con el juego congelado usa
  `Time.unscaledDeltaTime`: menús, atrapada, cargador de salas. El mouse **no** se multiplica,
  porque su delta ya es por cuadro; el stick sí, porque es una velocidad.
- **P: ¿CharacterController o Rigidbody?**
  R: Los dos, cada uno donde conviene:
  - **CharacterController** para el jugador: control exacto, escalones y pendientes, sin física
    que lo empuje. La gravedad es nuestra.
  - **Rigidbody** para los objetos lanzados: necesitan arco, rebote y `OnCollisionEnter` para
    hacer ruido.

  El monstruo no usa ninguno: lo mueve el `NavMeshAgent`.
- **P: ¿Cómo usaron colliders y triggers?**
  R:
  - **Triggers** para zonas: la salida (`LevelCompleteTrigger`) y la meta del portón
    (`ExitWinTrigger`) se vuelven trigger en `Awake`. Los pickups también son triggers.
  - **Raycasts:** el de interacción acepta triggers (`QueryTriggerInteraction.Collide`); el de la
    vista del monstruo los ignora, para que una zona invisible no le tape la vista.
  - **Colisiones simples:** piso y techo del pasillo son dos cajas; en el exterior, `MeshCollider`.
  - **Puertas:** la hoja lleva el collider, así cerrada estorba y abierta no.
- **P: ¿Cómo hornearon el NavMesh y por qué ese radio del agente?**
  R: Con `NavMeshSurface` (AI Navigation) desde los colliders físicos. Es más rápido que las
  mallas y da lo mismo. El techo se excluye y se hornea con las salas y la planta alta abiertas.
  El radio es 0.30 porque con 0.50 el hueco de la puerta de 1 m desaparecía del NavMesh.
- **P: ¿Cómo diseñaron la FSM?**
  R: Un `enum` con 5 estados, un `switch` en `Update` con un método `Tick` por estado y un solo
  `SetState` que avisa con un evento. Las transiciones salen de la vista, el oído, esconderse y
  la distancia. Ver la tabla de la sección 7.
- **P: ¿Cómo funcionan la progresión, la victoria y la derrota en los 3 niveles?**
  R: Cada nivel tiene un objeto que hay que conseguir y una salida que lo pide: llave → EXIT,
  fusible → acceso principal, fusible → gabinete → portón. Los objetos pasan de nivel con
  `RunProgress`. La dificultad sube por nivel. Derrota en cualquiera si te atrapa; victoria al
  cruzar el portón del nivel 3.
- **P: ¿Por qué IMGUI (`OnGUI`) para la interfaz?**
  R: Empezó como prototipo y el proyecto se arma por código, sin Canvas que conectar en cada
  escena. Con `TemaUI` le dimos identidad propia. Su contra es que no es lo recomendado para UI
  grande (se llama varias veces por cuadro y genera basura); la nuestra es poca.
- **P: ¿Cómo guardan?**
  R: PlayerPrefs, una ranura: escena, posición, inventario como "id:cantidad", batería y estamina.
  Con `InvariantCulture` para los decimales y una bandera de carga pendiente. No guarda el estado
  del mundo.
- **P: ¿Qué es la carga aditiva de escenas y por qué la usaron?**
  R: Sumar escenas a la actual. El pasillo es la base y las salas entran y salen por cercanía,
  con histéresis (11 m carga, 20 m descarga) y en segundo plano.
- **P: ¿Por qué cinco URP assets y no uno?**
  R: Porque URP solo mete al build las variantes de shader que algún asset usa. Con un asset por
  calidad (sombras duras y suaves, con y sin SSAO) están todas, y bajar la calidad en el `.exe`
  no rompe los shaders.
- **P: ¿Animación procedural o clips?**
  R: Procedural. Los modelos traen huesos pero no clips. Por código se adaptan a la velocidad real
  y al piso (IK), cambian de postura según la IA con transiciones suaves y nunca se repiten
  igual.
- **P: ¿Cómo hicieron el arte?**
  R: En Blender, **por scripts de Python** (`bpy`), en `Documentacion juego/05-arte/blender/`:
  - **Modelado:** se corren sin interfaz, con `blender -b archivo.blend --python script.py`, y
    usan bibliotecas propias (`tnlib`, `bakelib`, `proplib`).
  - **Horneado:** los materiales procedurales de Blender no viajan a Unity, así que se hornean a
    texturas PBR (color, normal, metal y suavidad, oclusión, emisión), un material por pieza.
  - **Exportación:** se exporta FBX más un JSON con la posición de cada pieza.
  - **En Unity**, los menús `Tools → TurnoNocturno` (scripts `Editor/Dev_*`) leen ese JSON y arman
    las escenas.

  Así todo se puede rehacer y es repetible: si cambia una medida, se vuelve a correr.
- **P: ¿Qué hicieron para el rendimiento?**
  R:
  - occlusion culling horneado con todas las salas;
  - un material por pieza y objetos estáticos (static batching), con el SRP Batcher prendido;
  - el gestor de sombras (2 lámparas con sombra y las lejanas apagadas);
  - streaming de salas y de mipmaps;
  - sombras a 22 m;
  - cinco niveles de calidad con autodetección.
- **P: ¿Por qué apagaron el GPU Resident Drawer?**
  R: Unity se cerraba en Play. Con los símbolos públicos de Unity, los dos volcados de memoria
  daban la misma pila: un null dentro del GPU Resident Drawer de URP en Unity 6.6.0f1
  (`ObjectDispatcher`).
  - Esa optimización rastrea mallas y renderers para dibujarlos por instancias, y falla con
    escenas que se cargan y descargan (nuestras salas) y objetos que se crean y destruyen.
  - Lo apagamos en los URP assets (`m_GPUResidentDrawerMode: 0`) y dejamos el SRP Batcher.
  - Medido en Ultra en el mismo punto: 154 FPS antes y después. El recorrido del nivel 2 que
    antes cerraba el editor pasó entero (doc 25).
- **P: ¿Qué patrones de diseño usaron?**
  R:
  - **Observer (eventos C#):** `NoiseBus`, `OnPowerRestored`, `Inventory.Changed`, `CambioEstado`.
  - **Singleton con `DontDestroyOnLoad`:** `GameManager`, `RunProgress`, `SonidosJuego`.
  - **FSM:** la IA.
  - **Interfaz:** `IInteractable`.
  - **Datos en ScriptableObjects:** objetos, perfiles de dificultad, banco de sonidos, tema.
- **P: ¿Qué valida que los valores no se salgan de rango?** (criterio de 2 puntos)
  R:
  - `Mathf.Clamp`, `Max` y `Min` en estamina, batería y el giro vertical (±80°);
  - capacidad y pilas del inventario;
  - no prender sin batería y no recargar una linterna llena;
  - la sensibilidad del mouse entre 0.3× y 3×.
- **P: ¿Por qué varios scripts tienen `[RuntimeInitializeOnLoadMethod(SubsystemRegistration)]`?**
  R: El proyecto tiene apagada la recarga de dominio al dar Play (entra más rápido), así que los
  estáticos sobreviven de una prueba a otra. Esos métodos los regresan a su valor inicial, por
  ejemplo en `Assets/_Project/Scripts/Player/AtrapadaJugador.cs:37`.
- **P: ¿Qué hace la cámara para no atravesar objetos?** (rúbrica 3D)
  R: La cámara va dentro de la cápsula del jugador (radio 0.35 m), así que no se pega a los muros
  más que eso. Dentro del casillero, donde queda a centímetros de la puerta, se ocultan el modelo
  de la linterna y la mano, y la luz se mete adentro.

---

## 17. Preguntas trampa / qué NO decir

Cosas que **no** están implementadas o que funcionan distinto de lo que uno supondría. Verificado
en el código el 2026-11-22.

- **"Recoger la llave sube la dificultad."** No en el juego actual. `LevelBootstrap` apaga la
  escalada en los tres niveles: la dificultad es **por nivel** (Fácil, Media, Difícil). La
  escalada por llave o energía de `DifficultyDirector` quedó de la fase 4.
- **"La linterna o la luz te delatan."** No. El monstruo solo ve (cono + raycast) y oye (ruidos del
  `NoiseBus`). La linterna no hace ruido.
- **"Agacharse te hace menos visible."** No. Solo baja el ruido de los pasos (1.5 m) y la
  velocidad. La vista apunta a tu posición + 1 m, estés de pie o agachado.
- **"El monstruo sabe en qué casillero te metiste."** Solo si te vio entrar (en los 0.6 s
  anteriores). Si no, busca alrededor del último lugar donde te vio (desde el 2026-11-22).
- **"El ruido no atraviesa paredes."** Sí las atraviesa: es una esfera por distancia, sin
  oclusión. Entre pisos sí se apaga: de otro piso cuenta el 35 % del rango.
- **"Las salas son un refugio."** Ya no (doc 25). El monstruo abre las puertas y entra. El doc 20
  todavía dice lo contrario: es de antes.
- **"Los casilleros sellados son rojos."** El sellado es **otro modelo**, verde olivo con candado.
  El rojo es solo el respaldo si falta ese modelo.
- **"En el nivel 3 hay escondites sellados."** No: ahí no hay director de sellados, y los dos
  contenedores se revisan.
- **"El guardado guarda el mundo."** Solo guarda escena, posición, inventario, batería y estamina.
  Lo recogido reaparece al continuar, y el monstruo vuelve a su inicio.
- **"Hay varias ranuras de guardado."** Una sola: el último guardado pisa el anterior. Ir al menú
  desde la pausa también guarda.
- **"Se pueden reasignar teclas."** No. Lo que sí hay: sensibilidad del mouse, invertir Y y
  soporte de control (`Mando`).
- **"Todo el juego se maneja con control."** Casi: el juego, la pausa y las pantallas finales sí.
  Los menús con botones (principal, opciones, gráficos) piden mouse, porque IMGUI no navega con
  control.
- **"Usamos Animator, Cinemachine, ProBuilder, TextMeshPro o AudioMixer."** No. Algunos
  aparecen en los docs de planeación (`02-tecnico/01` y `02`) como planes iniciales, pero no están
  en el código. El volumen es `AudioListener.volume`.
- **"Hay idiomas."** No: todo está en español.
- **"El motor del portón se oye en bucle."** El ruido de motor cada 1.5 s es **para la IA**
  (`gate_motor`). El jugador oye el clip del portón una vez, al desbloquearse (`gate_unlock`).
  `SonidosJuego` no tiene un sonido para `gate_motor`.
- **"La batería se conserva entre niveles."** No: cada nivel empieza en 40. Solo un checkpoint
  guarda la batería exacta.
- **Números viejos de los docs.** El doc 16 dice persecución 2.35 / 2.9 / 3.5 y el doc 14 dice
  2.85. Lo actual es **3.0 / 3.6 / 4.2** (doc 29 y los `.asset`). El doc 17 describe los niveles
  2 y 3 de bloque gris de la fase 5; hoy son el apagón y el estacionamiento.
- **El comentario de arriba de `CriaturaProcedural`** dice que la cabeza sigue al jugador
  "cuando lo persigue o lo busca". El código actual solo lo hace al perseguir o atrapar (doc 28).
- **"El monstruo te atrapa a través del piso."** No: atrapar exige mismo piso.
- **Si preguntan por algo que no saben,** digan qué sí está y dónde: "eso no lo implementamos;
  lo que sí hay es…". Es mejor que inventar.

---

## Apéndice: números que conviene saber

| Qué | Valor | Dónde |
| --- | --- | --- |
| Caminar / correr / agachado | 3.5 / 6 / 1.75 m/s | `Player.prefab` → `PlayerMotor` |
| Estamina | 100; −22/s corriendo, +14/s; mínimo 5 para correr | `PlayerMotor` |
| Cápsula del jugador | 1.8 m (1.0 agachado), radio 0.35, escalón 0.3, pendiente 45° | `Player.prefab` |
| Linterna | máx. 100, empieza en 40, −1.5/s; spot de 18 m y 55° | `Player.prefab` → `FlashlightController` |
| Batería | +40 cada una, hasta 5 en el inventario | `Item_Battery_Small.asset` |
| Interacción | raycast de 2.5 m | `Interactor` |
| Inventario | 16 lugares; barra de 4 (mano + 3) | `Inventory`, `QuickBar` |
| Ruido de pasos | 1.5 / 6 / 12 m (agachado / caminar / correr) | `PlayerNoiseEmitter` |
| Ruido de lanzables | 13 a 16 m | `Prefabs/Props/Proj_*.prefab` |
| Monstruo, persecución | 3.0 / 3.6 / 4.2 m/s | `EnemyDifficulty_*.asset` |
| Monstruo, vista | 10 / 12.5 / 15 m; cono de 60 / 70 / 80° | `EnemyDifficulty_*.asset` |
| Monstruo, congelado al inicio | 12 / 8 / 4 s | `EnemyDifficulty_*.asset` |
| Mismo piso | < 1.75 m de diferencia (pisos a 3.50 m) | `EnemyBrain.MismoPiso` |
| Agente NavMesh | radio 0.30, celda 0.10 | `NavMeshAreas.asset` |
| Casilleros sellados | 1 de cada 5 por zona | `SealedLockerDirector` |
| Salas | carga a < 11 m de su puerta, descarga a > 20 m | `CargadorSalas` |
| Sombras de lámparas | 2 más cercanas a < 16 m; lámparas de terror apagadas a > 28 m | `GestorSombras` |
| Portón del nivel 3 | ~13 s en abrir; ruido de 14 m cada 1.5 s | `ExitGate` (lo pone `Dev_Nivel3Exterior`) |
| Atrapada | 1.05 s antes de "TE ENCONTRÓ" | `AtrapadaJugador` |
| Fin de nivel | sigue solo a los 2.5 s (o con E / Espacio) | `LevelCompleteTrigger` |
