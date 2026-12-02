# Auditoría de lógica y plan del 5.º edificio (2026-12-02)

Dos partes:

1. **Errores de lógica** encontrados leyendo los 127 scripts de `Assets/_Project/Scripts`
   (ordenados por riesgo, con archivo y línea).
2. **Plan para agregar un edificio nuevo con su propio monstruo** sin romper la campaña.

> **Contexto de fechas.** La entrega es alrededor del **2026-12-05** y el plan maestro dice que
> desde el 2026-12-03 solo van arreglos. Un edificio nuevo completo son 2 o 3 días de trabajo. La
> parte 2 está dividida en etapas: la **etapa A** (1 a 2 horas) deja el edificio “enchufado” a la
> campaña y jugable con geometría de bloques; el arte y los props vienen después. Si no alcanza el
> tiempo, se entrega la etapa A y el edificio se marca como opcional (ver §2.7).

---

## 1. Errores de lógica

### 1.1 Graves (cambian cómo se juega)

#### E1 — La dificultad dinámica nunca sube en ningún nivel de la campaña

[`Systems/LevelBootstrap.cs:58-62`](TurnoNocturnoUTEZ/Assets/_Project/Scripts/Systems/LevelBootstrap.cs:58)

```csharp
if (disableDynamicEscalation)
    diff.SetEscalationEnabled(false);

if (restoreRunItems)          // <-- condición que no tiene nada que ver
    diff.SetEscalationEnabled(false);
```

`restoreRunItems` solo debería decir si el inventario se restaura. Pero `Dev_Explanada.CampanaEnEdificio`
lo pone en `true` en **todos** los edificios, así que `escalateOnKey` y `escalateOnPower` quedan
apagados siempre: `DifficultyDirector.HandleItemAdded` y `HandlePowerRestored`
([`Systems/DifficultyDirector.cs:84-108`](TurnoNocturnoUTEZ/Assets/_Project/Scripts/Systems/DifficultyDirector.cs:84))
son código muerto. Aunque alguien ponga `disableDynamicEscalation = false` a propósito, la segunda
línea lo vuelve a apagar.

**Qué pasa en el juego:** el monstruo se queda en el nivel de dificultad inicial toda la partida.
La “alerta de dificultad aumentó” del GDD §20 no sale nunca.

**Arreglo:** borrar las dos líneas de `restoreRunItems` (las de la línea 61-62). Si se quiere
conservar el comportamiento actual, poner `disableDynamicEscalation = true` en el Inspector de cada
nivel, que es donde se decide.

#### E2 — Salir de un edificio por una puerta lo da por evacuado sin cumplir su misión

[`World/BuildingPortalDoor.cs:169-172`](TurnoNocturnoUTEZ/Assets/_Project/Scripts/World/BuildingPortalDoor.cs:169)

```csharp
if (VaALaExplanada && Campana.Actual != null)
{
    Campana.VolverALaExplanada(inventario);   // marca Terminar(id) sin preguntar nada
    return;
}
```

`LevelCompleteTrigger` sí pregunta `Campana.SalidaLista(out motivo)`
([`Systems/LevelCompleteTrigger.cs:49-58`](TurnoNocturnoUTEZ/Assets/_Project/Scripts/Systems/LevelCompleteTrigger.cs:49)),
pero `BuildingPortalDoor` no. Hoy no se ve porque:

- Docencia 3 usa puertas, y `SalidaLista` devuelve `true` para `docencia3` (su candado real es
  `controlEvacuacion.PlacaActivada`);
- el Auditorio y las Poolrooms usan `LevelCompleteTrigger`, que sí pregunta.

**Es una bomba de tiempo para el edificio nuevo:** si su salida es una `BuildingPortalDoor` (lo más
cómodo de armar), el jugador podrá entrar, dar media vuelta y salir con el edificio marcado como
evacuado.

**Arreglo (3 líneas, hazlo antes de la parte 2):**

```csharp
if (VaALaExplanada && Campana.Actual != null)
{
    if (!Campana.SalidaLista(out string motivo))
    {
        SonidosJuego.Error();
        FindAnyObjectByType<GameplayHud>()?.ShowFeedback(motivo, 3.5f);
        return;
    }
    Campana.VolverALaExplanada(inventario);
    return;
}
```

Lo mismo aplica a [`World/CedimPrototipo.cs:233`](TurnoNocturnoUTEZ/Assets/_Project/Scripts/World/CedimPrototipo.cs:233),
que llama `VolverALaExplanada` directo (ahí sí hay una condición propia: `OrdenEnviada`).

#### E3 — `PoolValve` borra el progreso de las válvulas si alguna se activa después del arranque

[`World/PoolValve.cs:45-49`](TurnoNocturnoUTEZ/Assets/_Project/Scripts/World/PoolValve.cs:45)

```csharp
void Awake()
{
    TotalValves = 0;
    ValvesActivated = 0;   // <-- todas las válvulas resetean el contador de todas
}

void Start() { TotalValves++; ... }
```

Al cargar la escena funciona por accidente: todos los `Awake` corren antes de todos los `Start`.
Pero si **una sola** `PoolValve` entra en escena más tarde (un `SetActive(true)`, una sala aditiva
de `CargadorSalas`, un prefab instanciado), su `Awake` pone `ValvesActivated = 0` y su `Start`
sube `TotalValves` a 4: la esclusa se vuelve a cerrar y `Campana.SalidaLista` bloquea la salida con
el jugador ya adentro. No hay forma de recuperarse sin reiniciar el nivel.

**Arreglo:** borrar el `Awake` completo. Ya existe el reset correcto en
`[RuntimeInitializeOnLoadMethod] ResetStatics` ([línea 32](TurnoNocturnoUTEZ/Assets/_Project/Scripts/World/PoolValve.cs:32)),
y para la recarga de escena conviene suscribirse a `SceneManager.sceneLoaded` una sola vez, o mejor,
calcular `TotalValves` con `FindObjectsByType<PoolValve>().Length` en vez de ir sumando.

#### E4 — Al continuar una partida en Docencia 3, la posición guardada se puede ignorar

[`Systems/SaveSystem.cs:247`](TurnoNocturnoUTEZ/Assets/_Project/Scripts/Systems/SaveSystem.cs:247)

```csharp
bool restaurarPosicion = vigilante == null;
```

Si la escena tiene un `VigilanteMirada` pero **no** hay `tn_cp_vigilante_persecucion` en
`PlayerPrefs` (partida guardada vieja, o la clave se borró), `restaurarPosicion` se queda en `false`
y el bloque de las líneas 263-280 nunca corre: el jugador aparece en el punto de inicio de la escena
con el inventario guardado. Además, dentro de ese bloque:

```csharp
player.GetComponent<PlayerLook>().RestaurarMirada(estado.miradaJugador);
```

no tiene comprobación de `null` (todo el resto del archivo sí la tiene). Si `PlayerLook` no está en
la raíz del Player, es un `NullReferenceException` en plena carga.

**Arreglo:** `restaurarPosicion = vigilante == null || !PlayerPrefs.HasKey(KeyPersecucion);` y
`player.GetComponent<PlayerLook>()?.RestaurarMirada(...)`.

De paso: el campo `edificioCompleto` de `EstadoPersecucion` se escribe siempre `true`
([línea 95](TurnoNocturnoUTEZ/Assets/_Project/Scripts/Systems/SaveSystem.cs:95)) y se lee como si
tuviera información. Es un campo muerto que disfraza la lógica.

#### E5 — El checkpoint no guarda el progreso *dentro* de un edificio

`SaveSystem` guarda escena, posición, inventario, batería, estamina, los edificios evacuados y el
estado del CEDIM. **No guarda** `MisionAuditorio.Recogidos` ni `PoolValve.ValvesActivated`.

**Qué pasa:** guardas con 3/3 piezas en el Auditorio, sales del juego, le das Continuar → la escena
se recarga, las piezas vuelven a estar en el piso y los contadores en 0. Hay que rehacer la misión.
No se rompe nada (es consistente), pero el jugador pierde avance que el juego le dijo que había
guardado.

**Arreglo mínimo para la entrega:** en la grabadora (`CheckpointTerminal`) y en el botón “Guardar
progreso” de la pausa, avisar en pantalla *“se guarda tu posición y lo que llevas; la misión de este
edificio se reinicia si sales del juego”*. **Arreglo real:** dos claves más en `PlayerPrefs`
(`tn_cp_mision` y `tn_cp_valvulas`) con el conteo, y restaurarlas en `TryApplyPendingLoad`.

### 1.2 Medios (molestan al jugador o esconden errores)

#### E6 — `MisionAuditorio.Total` suma de más si Unity reutiliza el handle de la escena

[`World/MisionAuditorio.cs:20-45`](TurnoNocturnoUTEZ/Assets/_Project/Scripts/World/MisionAuditorio.cs:20)

El contador es estático y se protege comparando `gameObject.scene != s_escena`. Si al recargar la
escena Unity reutiliza el mismo handle, la comparación da `false`, no se resetea, y `Total` sube a
6 y luego a 9: `Completa` pide `Recogidos >= Mathf.Max(3, Total)` y con 3 piezas en escena **nunca**
se puede completar. El comentario del propio archivo dice que esto ya pasó una vez (`2/6`).

**Arreglo robusto:** no sumar. Calcular en `Start`
`Total = FindObjectsByType<MisionAuditorio>(FindObjectsInactive.Include).Length;` y `Recogidos` como
el número de los que ya están recogidos. Así es imposible desincronizar.

#### E7 — `LevelCompleteTrigger` solo revisa al *entrar* al trigger

[`Systems/LevelCompleteTrigger.cs:38`](TurnoNocturnoUTEZ/Assets/_Project/Scripts/Systems/LevelCompleteTrigger.cs:38)

Es `OnTriggerEnter`. Si el jugador llega a la salida sin cumplir la condición, ve el aviso; si
cumple la condición **sin salirse del trigger**, no pasa nada y parece que el juego se trabó. Hay
que salir y volver a entrar.

**Arreglo:** `OnTriggerStay` (o `OnTriggerEnter` + una bandera `_jugadorDentro` revisada en
`Update`). Con el edificio nuevo esto se nota más si la salida está cerca de la última tarea.

#### E8 — El perfil de dificultad borra el ajuste individual de cada enemigo

[`Enemy/EnemyBrain.cs:85-113`](TurnoNocturnoUTEZ/Assets/_Project/Scripts/Enemy/EnemyBrain.cs:85)

`ApplyDifficultyProfile` sobreescribe visión, oído, las cuatro velocidades, `catchDistance`,
`searchRadius`, `maxSearchSpots` y `activationDelay` con los valores del `EnemyDifficultyProfile`
compartido. `DifficultyDirector.ApplyToEnemies` lo aplica a **todos** los `EnemyBrain` de la escena.

**Consecuencia directa para la parte 2:** no se puede tener dos monstruos distintos con `EnemyBrain`
en la misma escena (uno lento y ciego, otro rápido), y cualquier número que ajustes en el Inspector
del monstruo nuevo se pierde en el primer frame. Por eso el monstruo nuevo debe ser un script
propio (ver §2.4), como ya lo son el Vigilante, el Operador y la Araña.

#### E9 — Un enemigo fuera del NavMesh se queda congelado en silencio

[`Enemy/EnemyBrain.cs:167`](TurnoNocturnoUTEZ/Assets/_Project/Scripts/Enemy/EnemyBrain.cs:167)

```csharp
if (_caught || player == null || !_agent.isOnNavMesh)
    return;
```

Sin aviso en consola. Si el monstruo queda 20 cm arriba del piso o el NavMesh no se horneó en esa
zona, el nivel se juega sin enemigo y nadie se da cuenta hasta la demostración.

**Arreglo:** en `Start`, `if (!_agent.isOnNavMesh && NavMesh.SamplePosition(transform.position, out var h, 2f, NavMesh.AllAreas)) _agent.Warp(h.position);`
y un `Debug.LogWarning` si aun así no está sobre el NavMesh.

#### E10 — Se puede salir del casillero con el juego en pausa o con la introducción abierta

[`Player/PlayerHideController.cs:50-59`](TurnoNocturnoUTEZ/Assets/_Project/Scripts/Player/PlayerHideController.cs:50)

`Update` solo mira `_ignoreExitUntil` y la tecla E. No consulta `GameManager.IsPaused`,
`BlockGameplayInput` ni `Prologo.Abierto`, que es justo lo que sí hace `Interactor`
([`Interaction/Interactor.cs:70-74`](TurnoNocturnoUTEZ/Assets/_Project/Scripts/Interaction/Interactor.cs:70)).
El E que pasa página de la introducción, o el de la pausa, te saca del escondite.

**Arreglo:** copiar la guarda de `Interactor` al principio del `Update`.

#### E11 — La pantalla de derrota acepta teclas desde el primer frame

[`Systems/GameOverDirector.cs:57-74`](TurnoNocturnoUTEZ/Assets/_Project/Scripts/Systems/GameOverDirector.cs:57)

Los botones se habilitan recién a los ~1.15 s (`GUI.enabled = a > 0.9f`), pero el teclado se lee
desde el frame 0, y `E` / `Espacio` van al **menú principal**. Si el jugador venía apretando E
(recogiendo algo, abriendo una puerta) justo cuando lo atrapan, se va al menú y pierde la partida sin
haber leído nada. `Prologo` resuelve esto con 0.35 s de espera
([`UI/Prologo.cs:102`](TurnoNocturnoUTEZ/Assets/_Project/Scripts/UI/Prologo.cs:102)).

**Arreglo:** la misma espera (`if (Time.unscaledTime - _desde < 0.5f) return;`) al inicio del
`Update`, y quitar `eKey`/`spaceKey` de la rama “menú” (deja `M` y `Mando.Volver`).

#### E12 — Los casilleros sellados cambian de lugar en cada reintento

[`World/SealedLockerDirector.cs:24-27`](TurnoNocturnoUTEZ/Assets/_Project/Scripts/World/SealedLockerDirector.cs:24)

`Start()` llama `Apply()`, que baraja con `Random.Range` sin semilla. Cada vez que mueres y
reintentas, los casilleros que el monstruo no abre son otros. El jugador no puede aprender el nivel,
que es la base de un juego de esconderse.

**Arreglo:** `Random.InitState(escena.GetHashCode())` antes de barajar, o fijar los sellados en el
generador del nivel. (Si es a propósito, conviene decirlo en el documento del nivel.)

#### E13 — `FindAnyObjectByType` en `Update`

- [`Systems/ObjectiveTracker.cs:49`](TurnoNocturnoUTEZ/Assets/_Project/Scripts/Systems/ObjectiveTracker.cs:49) — busca el `Inventory` **cada frame**.
- [`Systems/VictoryDirector.cs:17`](TurnoNocturnoUTEZ/Assets/_Project/Scripts/Systems/VictoryDirector.cs:17) — busca el `ExitGate` **cada frame**, en todos los niveles.
- `GameplayHud` se busca así en una docena de sitios, pero esos son eventos, no cada frame.

En las PCs del equipo esto es parte de la caída de FPS que el plan maestro quiere medir. Son dos
líneas: cachear la referencia en `Start` y revalidarla solo si quedó `null`.

### 1.3 Deuda técnica y riesgos de repositorio

#### E14 — Seis escenas están guardadas en binario aunque el proyecto dice “Force Text”

`ProjectSettings/EditorSettings.asset` tiene `m_SerializationMode: 2` (ForceText), pero:

```
Level_01.unity        binario      Aula_101.unity        texto
Level_02.unity        binario      Vestibulo.unity       texto
Level_03.unity        binario      MainMenu.unity        texto
Level_Auditorio       binario      Level_Cedim_Prototipo texto
Level_Docencia3       binario
Level_Poolrooms       binario
```

Unity solo reserializa al guardar, y esas seis no se han vuelto a guardar desde que se cambió el
ajuste. **Son justo las escenas de los cuatro edificios y la explanada**, o sea las que más gente
toca. En binario, git no puede hacer diff ni merge: si dos personas tocan `Level_03.unity` el
conflicto solo se resuelve descartando el trabajo de una.

**Arreglo:** `Assets → Reserialize Assets` (o abrir y guardar cada una) y commitearlas. Son seis
diffs enormes de una sola vez, pero después se pueden fusionar. Hacerlo **ahora**, no durante la
semana de entrega, y con todos avisados de no tocar escenas ese rato.

#### E15 — Textos con el número de edificios escrito a mano

`Campana.Total` sale de `Edificios.Length`, así que casi todo se adapta solo. Pero hay cuatro
lugares con “cuatro” o la lista de nombres escrita a mano, y se vuelven mentira al agregar el 5.º:

| Archivo | Línea | Texto |
| --- | --- | --- |
| [`World/ElectricalPanel.cs`](TurnoNocturnoUTEZ/Assets/_Project/Scripts/World/ElectricalPanel.cs:57) | 57 | “El portón solo abre con los **cuatro** edificios evacuados” |
| [`World/TableroEvacuacion.cs`](TurnoNocturnoUTEZ/Assets/_Project/Scripts/World/TableroEvacuacion.cs:84) | 84-85 | “Los **cuatro** edificios evacuados…” (×2) |
| [`UI/Prologo.cs`](TurnoNocturnoUTEZ/Assets/_Project/Scripts/UI/Prologo.cs:272) | 272 | “…puertas de Docencia 3, el Auditorio, el CEDIM y las Poolrooms… con los **cuatro** evacuados” |
| [`UI/TemaUI.cs`](TurnoNocturnoUTEZ/Assets/_Project/Scripts/UI/TemaUI.cs:172) | 172-185 | `NombreNivel`: el nivel nuevo caería al `default` y se mostraría `Level_Biblioteca` crudo |

**Arreglo:** cambiarlos por `$"los {Campana.Total} edificios"` y, en el Prólogo, armar la lista con
un `foreach` sobre `Campana.Edificios` en vez de escribirla.

#### E16 — Detalles menores

- [`Player/PlayerMotor.cs:92`](TurnoNocturnoUTEZ/Assets/_Project/Scripts/Player/PlayerMotor.cs:92):
  `float h = instant ? height : height;` — el parámetro `instant` no hace nada; las dos ramas son
  iguales. Y al levantarse de agachado no se comprueba si hay techo: te puedes parar dentro de un
  mueble.
- [`World/HideSpot.cs:81`](TurnoNocturnoUTEZ/Assets/_Project/Scripts/World/HideSpot.cs:81):
  `ApplySealedVisual` crea un `Material` nuevo por renderer cada vez que se llama. `rend.material = mat`
  sin destruir el anterior = fuga de materiales si se llama más de una vez.
- [`Inventory/ItemPickup.cs:34`](TurnoNocturnoUTEZ/Assets/_Project/Scripts/Inventory/ItemPickup.cs:34):
  `ClaveCampana` incluye `GetSiblingIndex()`. Si alguien reordena la jerarquía de `Level_03`, las
  partidas guardadas apuntan a otros objetos (reaparece lo recogido, desaparece lo que no).
- [`World/CedimOperador.cs:105`](TurnoNocturnoUTEZ/Assets/_Project/Scripts/World/CedimOperador.cs:105):
  `pasos[pulso % pasos.Length]` divide por cero si el arreglo de clips llega vacío; `voz`, `busto` y
  las cuatro extremidades se usan sin comprobar `null`.
- [`Enemy/VigilanteMirada.cs:58`](TurnoNocturnoUTEZ/Assets/_Project/Scripts/Enemy/VigilanteMirada.cs:58):
  `FindAnyObjectByType<PlayerMotor>()` sin comprobar `null`; `ActivarPlaca()` usa `indicadorPlaca` y
  `reja` sin comprobar. Lo llama `SaveSystem` al cargar, así que un `Vigilante` mal configurado
  rompe la carga de la partida.
- `GuiaNivel` encuentra el CEDIM con `GetComponent<CedimPrototipo>()`
  ([línea 51](TurnoNocturnoUTEZ/Assets/_Project/Scripts/Systems/GuiaNivel.cs:51)): solo funciona
  porque `Dev_CedimPrototipo` pone los tres componentes en el mismo GameObject. Si `LevelBootstrap`
  tiene que crear el `GuiaNivel` (porque la escena no lo trae), la guía del CEDIM se cae al `default`
  y dice “Encuentra la salida”. Usar `FindAnyObjectByType<CedimPrototipo>()`.

### 1.4 Lo que revisé y está bien

Para que no se busque dos veces:

- **No hay bloqueos de progresión** en la campaña. El orden de apertura (`docencia3` y `auditorio`
  siempre abiertos → `cedim` con Docencia 3 → `poolrooms` con 2) no tiene ciclos, y el fusible del
  portón tiene tres fuentes (nivel 2, el repuesto de la explanada con `SoloSiFalta`, y la Cámara
  Norte de las Poolrooms).
- **El manejo de objetos recogidos en la explanada al morir** (`RecogidosPendientes` →
  `ConfirmarRecogidos` / `DescartarPendientes`) es correcto y está bien pensado: morir devuelve el
  inventario *y* los objetos al mundo, sin duplicar nada.
- `PlanoNivel` saca el mapa del NavMesh, así que **el nivel nuevo tendrá mapa (M) sin escribir una
  línea**, siempre que su NavMesh esté horneado.
- `Prologo`, `GuiaNivel` y `TemaUI.NombreNivel` caen a un `default` seguro con una escena
  desconocida: el nivel nuevo no va a crashear por no estar registrado, solo se verá sin texto.

---

## 2. Plan: 5.º edificio con su propio monstruo

### 2.0 Cómo está hecho un edificio hoy (el patrón a copiar)

Un “edificio” en este proyecto es exactamente seis cosas:

| # | Pieza | Dónde |
| --- | --- | --- |
| 1 | Una entrada en `Campana.Edificios` | [`Systems/Campana.cs:42`](TurnoNocturnoUTEZ/Assets/_Project/Scripts/Systems/Campana.cs:42) |
| 2 | Una escena en `Assets/_Project/Scenes/` **y** en Build Settings | `EditorBuildSettings.asset` |
| 3 | Una `BuildingPortalDoor` en `Level_03` apuntando a esa escena | `Dev_Explanada` / `Dev_SetupDocencia3` |
| 4 | Una salida dentro del nivel (`LevelCompleteTrigger` o `BuildingPortalDoor` → `Level_03`) | — |
| 5 | Una condición de salida en `Campana.SalidaLista` | [`Systems/Campana.cs:117`](TurnoNocturnoUTEZ/Assets/_Project/Scripts/Systems/Campana.cs:117) |
| 6 | Un script de editor `Dev_Setup<Nombre>` que arma todo y se puede volver a correr | `Scripts/Editor/` |

Todo lo demás (mapa, tablero, luz de la puerta, lista de objetivos en la pausa, tarjeta de “edificio
evacuado”, guardado del avance de campaña, aparecer frente a la puerta al volver) **se adapta solo**
leyendo `Campana.Edificios`. Eso es lo bueno de este código: el punto de registro es uno.

Los cuatro generadores siguen la misma receta: **copiar `Level_01.unity` con `File.Copy`**, borrar
los objetos de Docencia 4 que no sirven, y construir lo propio encima. Así el nivel hereda gratis el
Player configurado, `LevelBootstrap`, `GameplayHud`, `LevelObjectiveHud`, la grabadora
(`Checkpoint_PC`) y el tema de terror.

### 2.1 Qué propongo

**Edificio:** la **Biblioteca UTEZ** (`Level_Biblioteca`).
Es el espacio que falta y el que más juega a favor del género: pasillos de estanterías = líneas de
visión largas y cortadas, sala de lectura abierta, archivo al fondo. Geometría de bloques, igual que
el Auditorio.

**Monstruo:** **“El Velador”** — *le atrae la luz*.

- Con la linterna **apagada** patrulla despacio y no te puede encontrar (no te ve, no te oye).
- Con la linterna **encendida y línea de vista libre hacia ti**, se lanza directo y rápido.
- Si apagas la linterna mientras te persigue, sigue un par de segundos hacia donde vio la luz y
  luego vuelve a patrullar.
- Los casilleros y la oscuridad te salvan; la batería es el reloj.

**Por qué este monstruo y no otro:**

1. Es **mecánicamente distinto** a los cuatro que ya hay (el Espectro ve y oye; el Vigilante se
   detiene si lo mirás; el Operador solo pisa tramos con corriente; la Araña no toca el agua). Para
   la rúbrica, “aporté una mecánica nueva” vale más que “aporté otro perseguidor”.
2. Usa sistemas que **ya existen y ya funcionan**: `FlashlightController.IsOn`,
   `NavMeshAgent`, `PlayerHideController.IsHidden`, `NoiseBus`, `GameOverDirector.TriggerGameOver`,
   `AtrapadaJugador`. No toca ningún sistema compartido.
3. Le da sentido a la batería, que hoy casi no presiona.
4. La verificación de “¿la luz le llega?” ya está resuelta en el proyecto: el patrón de
   `VigilanteMirada.LineaDespejada` ([`Enemy/VigilanteMirada.cs:171`](TurnoNocturnoUTEZ/Assets/_Project/Scripts/Enemy/VigilanteMirada.cs:171))
   se copia casi tal cual.

**Misión del nivel (la condición de salida):** encender **3 lámparas de emergencia** del archivo.
Cada una, al encenderse, **queda prendida** y es un foco permanente que el Velador va a rondar: cada
tarea que completas hace el camino de vuelta más peligroso. Reusa el patrón de `PoolValve` /
`MisionAuditorio` sin tocarlos.

> Si la Biblioteca no les cuadra temáticamente, el plan funciona igual con **Talleres de
> Mecatrónica** o **Cafetería**: solo cambian los nombres y la geometría. La mecánica del monstruo y
> todos los pasos de abajo son los mismos.

### 2.2 Orden de trabajo (y qué puede salir mal en cada paso)

#### Etapa A — Enchufarlo a la campaña (1 a 2 h, y ya es jugable)

**A0. Antes de empezar: aplicar E2** (el arreglo de `BuildingPortalDoor`). Son 8 líneas y es el
único error de esta lista que el edificio nuevo *va* a disparar.

**A1. Registrar el edificio.** En [`Systems/Campana.cs`](TurnoNocturnoUTEZ/Assets/_Project/Scripts/Systems/Campana.cs:42),
una entrada más en `Edificios`:

```csharp
new Edificio { id = "biblioteca", nombre = "Biblioteca", escena = "Level_Biblioteca",
    conArticulo = "a la Biblioteca", evacuado = "Biblioteca evacuada",
    requisito = "Evacúa el Auditorio para abrir la Biblioteca",
    abierto = () => Terminado("auditorio") },
```

El `id` es la llave de todo: va en `RunProgress.Terminados`, se guarda en la clave
`tn_cp_edificios` de `PlayerPrefs` separado por comas, y es lo que leen el tablero, el mapa y la
pausa. **Elige el `id` una vez y no lo cambies**: las partidas guardadas lo tienen escrito.

> **Qué se rompe aquí si no se tiene cuidado:** `Campana.Total` pasa de 4 a 5, así que el portón
> ahora pide 5 edificios. Esa es la intención, pero hay que arreglar los textos de **E15** en la
> misma tanda o el juego va a decir “los cuatro edificios” mientras pide cinco. Son cuatro cadenas.

**A2. Condición de salida.** En `Campana.SalidaLista`
([línea 117](TurnoNocturnoUTEZ/Assets/_Project/Scripts/Systems/Campana.cs:117)), un `case` más:

```csharp
case "biblioteca":
{
    int total = LamparaEmergencia.Total;
    if (LamparaEmergencia.Encendidas >= total) return true;
    motivo = $"Falta luz en el archivo: enciende las lámparas ({LamparaEmergencia.Encendidas}/{total}).";
    return false;
}
```

**A3. La escena.** Duplicar `Level_01.unity` a mano la primera vez (`Ctrl+D` en el Project, renombrar
a `Level_Biblioteca`), abrirla y borrar los objetos de Docencia 4. La lista que borra
`Dev_SetupDocencia3` es la referencia buena:

```
Enemy_Espectro, EnemyWaypoints, LevelComplete_L01, TutorialInicial,
SealedLockerDirector, DifficultyDirector, Pickup_Key_Aula, Exit_WinTrigger,
ExitGate_Porton, ElectricalPanel_Substation, JammedLocker_Spawner_OBSOLETE
```

Y en el `LevelBootstrap` que quedó: `levelId = "Level_Biblioteca"`,
`clearRunProgressOnThisLevel = false`, `restoreRunItems = true`.

> **Qué se rompe aquí:** la escena copiada trae el **occlusion culling horneado de Docencia 4**, que
> hace desaparecer paredes al mover la cámara. El Auditorio ya tropezó con esto: ver
> `Dev_SetupAuditorioUTEZ.DesactivarOclusion()`. Hay que hacer lo mismo.
> También trae el `CargadorSalas` con las salas de Docencia 4: **hay que quitarlo o vaciar su lista**,
> si no va a intentar cargar `Aula_101` y compañía dentro de la Biblioteca.
> Y el **NavMesh horneado de Docencia 4**: borrar los `NavMeshSurface` viejos y hornear de nuevo
> (`Dev_SetupAuditorioUTEZ.HornearNavMesh` muestra el patrón, con los techos desactivados para que
> el mapa no salga flotando).

**A4. Build Settings.** Agregar `Assets/_Project/Scenes/Level_Biblioteca.unity`. Sin esto,
`SceneManager.LoadScene` falla y la puerta de la explanada te deja en negro. `ArranqueDirecto` ya
avisa en consola si la escena no está en el build.

**A5. La puerta en la explanada.** La forma segura es **extender `Dev_Explanada`**, no colocarla a
mano: ese script clona la puerta de Docencia 3 (con su letrero, su luz y su `CerrarAlActivar` del
gabinete) y le crea el punto de llegada sobre el NavMesh. Basta una entrada más en su arreglo
`Nuevas` ([`Editor/Dev_Explanada.cs:34`](TurnoNocturnoUTEZ/Assets/_Project/Scripts/Editor/Dev_Explanada.cs:34)):

```csharp
new PuertaNueva { nombreObjeto = "Portal_Biblioteca", nombre = "Biblioteca",
    escena = "Level_Biblioteca", letrero = "BIBLIOTECA",
    entrar = "E — Entrar a la Biblioteca", z = 66f },
```

y correr `Tools → TurnoNocturno → Campaña → 1`. La `z` hay que elegirla sobre la malla del este
(las dos existentes están en 46 y 56; 66 es el siguiente hueco, **verifíquenlo en la escena**).

> **Qué se rompe aquí:** si no hay NavMesh frente a la puerta, el script avisa
> (`"AVISO: sin NavMesh frente a…"`) y al volver del edificio el jugador aparece en el punto de
> inicio del nivel, no frente a su puerta. Hay que leer la consola después de correrlo.
> Y ojo: ese menú **guarda `Level_03`**. Que nadie más esté editando esa escena en ese momento
> (acordarse de E14: en binario no hay merge).

**A6. La salida del nivel.** Un `GameObject` con `BoxCollider` (`isTrigger`) y
`LevelCompleteTrigger` con `requiredItemId = ""` y `nextSceneName = ""`. Con `Campana.Actual != null`
el trigger ignora el ítem, usa `SalidaLista` y vuelve a la explanada solo. Si en vez de trigger se
usa una puerta (`BuildingPortalDoor` con `targetSceneName = "Level_03"`), **el arreglo A0 es
obligatorio**.

**A7. Punto de guardado.** La escena copiada ya trae `Checkpoint_PC`: moverlo cerca de la entrada.
Recordar E5: lo que se guarda es posición e inventario, no las 3 lámparas.

En este punto el edificio ya está en la campaña: aparece en el tablero, en el mapa, en la lista de
objetivos de la pausa, cuenta para el portón, y la tarjeta de “EDIFICIO EVACUADO · 5 DE 5” sale
sola. Se puede probar con `TurnoNocturnoUTEZ.exe -nivel Level_Biblioteca`.

#### Etapa B — El monstruo (3 a 5 h)

**B1. El script.** `Assets/_Project/Scripts/Enemy/Velador.cs`, nuevo, **sin tocar `EnemyBrain`**
(por E8). Esqueleto:

```csharp
[RequireComponent(typeof(NavMeshAgent))]
public sealed class Velador : MonoBehaviour
{
    public enum Estado { Ronda, Atraido, Perdiendo, Atrapado }

    [SerializeField] Transform[] rondas;
    [SerializeField] float velocidadRonda = 1.4f;
    [SerializeField] float velocidadAtraido = 4.1f;
    [SerializeField] float alcanceLuz = 22f;      // hasta dónde ve el haz
    [SerializeField] float memoria = 2.5f;        // s que sigue tras apagarse la luz
    [SerializeField] float distanciaAtrapar = 1.2f;
    [SerializeField] float esperaInicial = 8f;    // como activationDelay de EnemyBrain

    // Update():
    //  1. guardas: _atrapado, Prologo.Abierto, MapaNivel.Abierto, InventarioUI.IsOpen,
    //     Time.deltaTime <= 0f, !_agente.isOnNavMesh  -> detenerse (ver E9 y E10)
    //  2. escondido (PlayerHideController.IsHidden) -> no te encuentra
    //  3. ¿la luz le llega? linterna.IsOn && distancia <= alcanceLuz && LineaDespejada()
    //  4. sí -> Estado.Atraido, SetDestination(jugador), velocidadAtraido
    //     no -> si Time.time - _ultimaLuz <= memoria, Estado.Perdiendo hacia _ultimoPunto
    //           si no, Estado.Ronda por los waypoints
    //  5. distancia <= distanciaAtrapar y mismo piso -> AtrapadaJugador.Iniciar(..., GameOverDirector...)
}
```

Detalles que **no** hay que inventar, copiarlos:

- La línea de vista: `VigilanteMirada.LineaDespejada`
  ([línea 171](TurnoNocturnoUTEZ/Assets/_Project/Scripts/Enemy/VigilanteMirada.cs:171)) con
  `Physics.RaycastNonAlloc` y un buffer reutilizado.
- La atrapada: `AtrapadaJugador.Iniciar(this, () => GameOverDirector.TriggerGameOver("..."))`,
  igual que `EnemyBrain.CatchPlayer` ([línea 577](TurnoNocturnoUTEZ/Assets/_Project/Scripts/Enemy/EnemyBrain.cs:577)).
- La regla de “mismo piso”: `Mathf.Abs(a.y - b.y) < 1.75f` (`PlanoNivel.AlturaPlantaAlta`), para que
  no te atrape a través de una losa.
- Las puertas de sala: si la Biblioteca tiene `PuertaSala`, copiar `HandlePuertaSala` de `EnemyBrain`
  o el bloque equivalente de `VigilanteMirada`. Si no, no hace falta.
- Los pasos: `VozMonstruo.Fuente(gameObject, 1.5f, 24f)` + `BancoSonidos.Azar(_sonidos.monstruoPaso)`,
  como `VigilanteMirada.LateUpdate`.

**B2. El modelo.** Reusar `Assets/_Project/Art/Prefabs/Personajes/Monstruo.prefab`. Es un FBX con
`CriaturaProcedural`, que se anima sola a partir de la velocidad. Para que se vea distinto: otra
escala, otro material (un tinte pálido), y la luz del Velador apagada. **No corras
`Tools → TurnoNocturno → Monstruo → 2`**: ese paso recorre `Level_01/02/03` buscando `EnemyBrain` y
no sabe del Velador; además te sobreescribe los visuales de los otros niveles.

> **Cuidado con `CriaturaProcedural`:** mira `cerebro` (un `EnemyBrain`) para saber en qué estado
> está. Hay que revisar si acepta `null` o si conviene dejar el campo vacío y animarlo solo por
> velocidad. Es el único punto del monstruo nuevo que toca código existente; si hay que tocarlo,
> que sea agregando un `if (cerebro == null)`, nunca cambiando lo que ya hace.

**B3. Nada de `DifficultyDirector` en esta escena.** El nivel se borra en A3. Si más adelante se
quiere dificultad, que el Velador lea su propio ScriptableObject, no `EnemyDifficultyProfile`.

#### Etapa C — La misión y el nivel (4 a 8 h)

**C1. `LamparaEmergencia.cs`** (`Scripts/World/`), modelada en `PoolValve` pero **sin el bug E3**:

```csharp
public sealed class LamparaEmergencia : MonoBehaviour, IInteractable
{
    public static int Encendidas { get; private set; }
    public static int Total { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reiniciar() { Encendidas = 0; Total = 0; }

    void Start()
    {
        // contar, no sumar: así recargar la escena nunca desincroniza (ver E6)
        Total = FindObjectsByType<LamparaEmergencia>(FindObjectsInactive.Include).Length;
        Encendidas = 0;
        foreach (var l in FindObjectsByType<LamparaEmergencia>()) if (l._encendida) Encendidas++;
    }
    // Interact(): _encendida = true; recuento; NoiseBus.Emit(...); SonidosJuego.Confirmar();
    //             GameplayHud.ShowFeedback; y al completar, activar la salida.
}
```

Agregarle `BrilloObjeto` para que se vea que se puede usar (es lo que hacen `ItemPickup` y
`MisionAuditorio`).

**C2. Geometría.** Cajas, como el Auditorio: cascarón, filas de estanterías (que son los
bloqueadores de visión y de la luz), sala de lectura, archivo. Entre 5 y 7 `Locker_HideSpot` del
prefab `Assets/_Project/Prefabs/Interactables/Locker_HideSpot.prefab`, con un `BuildingHideZone` que
los agrupe para que `SealedLockerDirector` (si lo agregas) los reparta por edificio.

**C3. NavMesh.** Hornear con `NavMeshSurface` sobre el cascarón, con los techos desactivados
durante el horneado. De aquí sale también el mapa (M) gratis, vía `PlanoNivel`.

**C4. Guía y textos.** Tres registros opcionales pero esperados por el jugador:

- `GuiaNivel.Calcular()` ([línea 93](TurnoNocturnoUTEZ/Assets/_Project/Scripts/Systems/GuiaNivel.cs:93)):
  un `case "Level_Biblioteca"` con el objetivo y el destino en el mapa.
- `Prologo.Paginas()` ([línea 144](TurnoNocturnoUTEZ/Assets/_Project/Scripts/UI/Prologo.cs:144)):
  dos páginas que expliquen la mecánica de la luz. **Esto no es opcional de verdad**: si el jugador
  no sabe que la linterna lo delata, el nivel es injusto.
- `TemaUI.NombreNivel()` ([línea 172](TurnoNocturnoUTEZ/Assets/_Project/Scripts/UI/TemaUI.cs:172)):
  `case "Level_Biblioteca": return "Biblioteca — El Velador";`

**C5. `Dev_SetupBiblioteca.cs`.** Al final, empaquetar C2 y C3 en un script de editor con
`[MenuItem("Tools/TurnoNocturno/Biblioteca/...")]`, idempotente (que busque lo que ya existe y lo
acomode). Es la convención del proyecto y es lo que permite rearmar el nivel si alguien lo rompe.

### 2.3 Resumen: qué archivos se tocan

**Se modifican (poco, y en puntos de registro):**

| Archivo | Cambio |
| --- | --- |
| `Systems/Campana.cs` | 1 entrada en `Edificios` + 1 `case` en `SalidaLista` |
| `World/BuildingPortalDoor.cs` | arreglo E2 (la guarda de `SalidaLista`) |
| `World/ElectricalPanel.cs` | texto “cuatro” → `{Campana.Total}` |
| `World/TableroEvacuacion.cs` | idem, 2 cadenas |
| `UI/Prologo.cs` | texto de la explanada + páginas del nivel nuevo |
| `UI/TemaUI.cs` | 1 `case` en `NombreNivel` |
| `Systems/GuiaNivel.cs` | 1 `case` en `Calcular` |
| `Editor/Dev_Explanada.cs` | 1 entrada en `Nuevas` |
| `EditorBuildSettings.asset` | 1 escena |

**Se crean:**

```
Assets/_Project/Scenes/Level_Biblioteca.unity
Assets/_Project/Scripts/Enemy/Velador.cs
Assets/_Project/Scripts/World/LamparaEmergencia.cs
Assets/_Project/Scripts/Editor/Dev_SetupBiblioteca.cs
Documentacion juego/02-tecnico/38-nivel-biblioteca.md
```

**No se toca nada de:** `SaveSystem`, `RunProgress`, `LevelBootstrap`, `MapaNivel`, `PlanoNivel`,
`PauseMenuController`, `EnemyBrain`, `DifficultyDirector`, `Inventory`, `FlashlightController`,
`PlayerMotor`, ni ninguna escena de otro compañero. Eso es lo que hace que el riesgo sea bajo.

### 2.4 Lo que *no* hay que hacer

- **No agregar el monstruo nuevo como otro `EnemyBrain`.** Por E8 le borraría los números y, al
  revés, su perfil le cambiaría los del Espectro si alguna vez comparten escena.
- **No regenerar `Level_03` con otro script** que no sea `Dev_Explanada`: los generadores del CEDIM y
  de Docencia 3 borran objetos de escenas ajenas (ya hay un aviso de eso en el doc 35).
- **No cambiar el `id` de un edificio** después del primer `.exe`: rompe las partidas guardadas.
- **No tocar `Mathf.Max(3, ...)`** de `PoolValve` / `MisionAuditorio` “de paso”. Es el piso que
  sostiene las condiciones de salida de dos edificios ajenos.

### 2.5 Cómo probarlo (el guion que de verdad detecta los errores)

1. `-nivel Level_Biblioteca -intro`: la introducción sale, el objetivo aparece arriba a la izquierda,
   M abre el mapa con la planta dibujada, el Velador existe y patrulla (si no se mueve → E9).
2. Linterna apagada, caminar hasta pegarse al Velador: no debe reaccionar.
3. Encender la linterna apuntando a cualquier lado, a 15 m: debe venir. Apagarla: debe seguir ~2.5 s
   y luego volver a la ronda.
4. Meterse a un casillero con la linterna encendida: no debe encontrarte.
5. Ir a la salida con 0/3 lámparas: debe avisar. Encender las 3 **sin salirse del trigger** y ver si
   abre (si no → E7).
6. Morir: Reintentar y Menú principal; comprobar que no se vaya al menú con un E perdido (E11).
7. Partida completa desde el menú: nivel 1 → nivel 2 → explanada → la Biblioteca debe aparecer en el
   tablero como CERRADA con su requisito, abrirse al evacuar el Auditorio, y el portón debe pedir
   **5** edificios con el texto correcto.
8. Guardar en la Biblioteca, salir al menú, Continuar: aparece donde guardó con su inventario (las 3
   lámparas se reinician, E5).

### 2.6 Estimación honesta

| Etapa | Tiempo | Qué entrega |
| --- | --- | --- |
| A0 (arreglo E2) | 15 min | — |
| A (campaña) | 1–2 h | El edificio en la campaña, jugable con la geometría de Docencia 4 |
| B (el Velador) | 3–5 h | La mecánica nueva funcionando |
| C (misión y nivel) | 4–8 h | El nivel propio, con arte de bloques |
| Pruebas | 1–2 h | El guion de §2.5 |

**Total: 2 a 3 días de trabajo real.** Con la entrega el 2026-12-05, eso entra solo si se empieza
hoy y si nadie más está tocando `Level_03` ni `Campana.cs`.

### 2.7 Si no alcanza el tiempo: el edificio opcional

Alternativa de bajo riesgo que no alarga la campaña (que ya dura 45–75 min) ni toca los textos del
portón: agregar un campo `bool obligatorio = true` a `Campana.Edificio`, poner la Biblioteca en
`false`, y cambiar dos propiedades:

```csharp
public static int Total { get { int n = 0; foreach (var e in Edificios) if (e.obligatorio) n++; return n; } }
public static int Cuantos { get { int n = 0; foreach (var e in Edificios) if (e.obligatorio && P.Terminados.Contains(e.id)) n++; return n; } }
```

El portón sigue pidiendo 4, la Biblioteca aparece en el tablero y en el mapa como edificio extra, y
se puede enseñar en la demostración sin alargar el camino crítico. Son ~10 líneas en un solo archivo
y es reversible.

---

## Estado (2026-12-02, misma tarde)

Se hizo la parte 2: la Biblioteca está escrita y documentada en
[`38-nivel-biblioteca.md`](38-nivel-biblioteca.md). Con ella entraron **E2** (la salida de un
edificio ya pide su condición) y **E15** (los textos del portón ya salen de `Campana.Total`).

Siguen pendientes: **E14** (reserializar las seis escenas binarias), **E3**, **E1**, **E7**,
**E10**, **E11** y el resto. Ninguno bloquea la Biblioteca.

## Prioridad sugerida

1. **E14** (reserializar las seis escenas binarias) — hazlo antes de que alguien más haga un cambio
   grande, es lo único que puede costar trabajo perdido de verdad.
2. **E2** y **E3** — errores que el jugador puede disparar y que rompen la progresión.
3. **E1** — una función del GDD que no existe en el juego; se arregla borrando dos líneas.
4. **E7**, **E10**, **E11** — cada uno es un “parece que se trabó” en la demostración.
5. **E15** — obligatorio si se agrega el 5.º edificio.
6. El edificio nuevo, etapa por etapa.
7. El resto (E4, E5, E6, E8, E9, E12, E13, E16) — después de la entrega.
