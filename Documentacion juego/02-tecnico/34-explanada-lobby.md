# La explanada como lobby de la campaña (2026-11-28)

El usuario pidió un lobby "como el de Mario 64": puertas que llevan a las distintas escenas, y al
acabar una vuelves al lobby para ir a la siguiente.

**Decisión: el lobby es el estacionamiento (`Level_03`), no una escena nueva.**
- **Lalo ya había dejado puertas ahí** (`BuildingPortalDoor`) a Docencia 3 y al CEDIM.
- **Encaja con la historia:** escapar del campus. Cada edificio es una "pintura" y el portón es la
  salida final.
- **Cuesta mucho menos:** una escena nueva con arte y luz habría costado días, a una semana de la
  entrega.
- **Docencia 4 sigue siendo la entrada y el tutorial:** los niveles 1 y 2.

**El lobby es zona segura: no lleva monstruo (2026-12-03).**
- Reutilizar la escena trajo también al enemigo del Nivel 3 original (`Enemy_Espectro` y su ronda
  `EnemyWaypoints`, de `26-nivel3-exterior.md`, fase 7.7), cuando el estacionamiento era un nivel
  completo con persecución. Al volverse lobby el 28-nov se quedaron ahí por olvido: te perseguían
  mientras escogías edificio.
- Se quitaron de la escena, y `Dev_Explanada.QuitarMonstruo` los vuelve a quitar cada vez que se
  rearma la campaña, para que regenerar `Level_03` no los traiga de vuelta.
- La tensión del nivel sigue siendo la del Nivel 3: las farolas apagadas hasta el fusible, la
  niebla y el portón. Los escondites (el contenedor) se quedan como props.

## Cómo se juega

```
Menú → Nivel 1 (Docencia 4) → Nivel 2 (Apagón) → la explanada (Level_03)
                                                     ├─ Docencia 3  ─┐
                                                     ├─ Auditorio   ─┤ al terminar: de vuelta,
                                                     ├─ CEDIM       ─┤ frente a su puerta
                                                     └─ Poolrooms   ─┘
                                 4/4 evacuados + fusible → gabinete → portón → ESCAPASTE
```

| Edificio | Autor | Escena | Se abre | Se termina |
| --- | --- | --- | --- | --- |
| Docencia 3 | Lalo | `Level_Docencia3` | Desde el inicio | El registro del aula 101 y la placa del laboratorio, y salir por una de las dos puertas |
| Auditorio | Josué | `Level_Auditorio` | Desde el inicio | Las 3 piezas y salir por el ventanal del corredor |
| CEDIM | Lalo | `Level_Cedim_Prototipo` | Con Docencia 3 evacuado | Transmitir la orden desde Cómputo 05 y salir por la galería oeste |
| Poolrooms | PanAdir | `Level_Poolrooms` | Con 2 edificios evacuados | Las 3 válvulas y salir por la esclusa norte |

**En la explanada:**
- **Las 4 puertas, en el lado este:** Docencia 3 y el CEDIM en la fachada del edificio gemelo, y el
  Auditorio y las Poolrooms en la malla del estacionamiento.
- **El estado de cada puerta** se ve en una franja y un foco sobre el dintel, y en la luz propia de
  la puerta teñida:
  - **verde:** abierta;
  - **roja:** cerrada; el aviso dice por qué ("Evacúa Docencia 3 para abrir el CEDIM");
  - **blanca:** ya evacuada; no se vuelve a entrar.
- **El tablero de evacuación,** en el andador y de frente al inicio, dice el estado de cada edificio
  y del portón. Con E lo resume en pantalla.
- **La introducción:** la primera vez explica la campaña. Al volver de un edificio sale una tarjeta:
  "2 DE 4 EDIFICIOS EVACUADOS · CEDIM evacuado · Puertas abiertas: …".
- **El objetivo** (arriba a la izquierda) sugiere el siguiente edificio abierto y te lleva a su
  puerta.
- **La pausa** lista los 4 edificios, el gabinete y el portón.
- **El mapa** marca cada puerta con su estado y el tablero.
- **El gabinete** pide los 4 evacuados ("Faltan: CEDIM, Poolrooms") y después el fusible. Con
  corriente, el portón abre.

## Cómo está hecho

| Pieza | Qué hace |
| --- | --- |
| `Systems/Campana.cs` | La tabla de edificios (id, nombre, escena, cuándo se abre), qué está evacuado, el siguiente sugerido, `VolverALaExplanada` y las condiciones de salida de cada edificio |
| `Systems/RunProgress.cs` | Guarda el estado entre escenas: `Terminados`, `LlegadaDesde`, `UltimoTerminado` y lo recogido en la explanada. `Docencia3Evacuada`, `OrdenCedim` y `RegresoDesdeCedim` (de Lalo) leen y escriben en el mismo conjunto |
| `World/BuildingPortalDoor.cs` | La puerta: su estado, el motivo si está cerrada, el punto de llegada al volver, el indicador de color y la vuelta a la explanada desde dentro de un edificio |
| `Systems/LevelBootstrap.cs` | Al entrar a la explanada, pone al jugador frente a la puerta del edificio del que viene, de espaldas a ella |
| `Systems/LevelCompleteTrigger.cs` | **En un edificio** pide la condición de ese nivel (válvulas o piezas), no un ítem. Muestra "EDIFICIO EVACUADO · n DE 4" y regresa a la explanada |
| `World/CedimPrototipo.cs` | La salida del CEDIM usa `Campana.VolverALaExplanada` |
| `World/ElectricalPanel.cs` | En la explanada pide los 4 evacuados |
| `World/TableroEvacuacion.cs` | El tablero (TextMesh) |
| `Inventory/ItemPickup.cs` | En la explanada, lo recogido no reaparece al volver |
| `Systems/SaveSystem.cs` | Guarda y restaura los edificios evacuados y lo recogido en la explanada |
| `Editor/Dev_Explanada.cs` | `Tools → TurnoNocturno → Campaña → 1`: arma o vuelve a armar todo |

**Lo recogido en la explanada.**
- **El problema:** la escena se recarga en cada vuelta, y sin esto las baterías y los objetos
  reaparecerían.
- **La clave:** cada `ItemPickup` tiene una clave estable (`ClaveCampana`: la escena más la ruta en
  la jerarquía con el índice de cada hijo).
- **Cuándo queda anotado:** al recogerlo queda **pendiente**, y se confirma al cruzar una puerta o
  al guardar.
- **Si mueres antes de confirmarlo,** el nivel se reinicia con el inventario con el que entraste y
  esos objetos vuelven. Así nunca se pierde un objeto: o lo tienes, o está en el piso.

**El inventario de la campaña.**
- Todos los edificios tienen `restoreRunItems`: entras con lo que traes y sales con lo que tengas.
- **Por eso la salida de las Poolrooms dejó de pedir el fusible:** ya traes el del nivel 2, así que
  saldrías sin hacer nada. Ahora pide las 3 válvulas.
- El fusible de su cámara norte queda como repuesto.

**Al continuar una partida:**
- el checkpoint guarda los edificios evacuados (`tn_cp_edificios`) y lo recogido en la explanada
  (`tn_cp_recogidos_l3`);
- las partidas de antes usan los indicadores de Lalo.

## Otros arreglos de esta vuelta
- **Vigilante (Docencia 3):** escondido no te encuentra. Antes te atrapaba a 0.9 m aunque estuvieras
  dentro del casillero.
- **Auditorio:**
  - las piezas brillan;
  - el contador de piezas se reinicia con la escena: al reintentar seguía sumando (2/6) y el nivel ya
    no se podía terminar;
  - la pausa marca las piezas.
- **Letreros 3D** (`World/TextoMundo.cs` + `Resources/Shaders/TextoMundo`): el material de fuente de
  Unity no prueba la profundidad en URP, y los letreros se veían a través de paredes y coches. Al
  cargar cada escena, a cada TextMesh se le pone un material con `ZTest` que usa la textura de su
  fuente.
- **Materiales del CEDIM y del Auditorio:** URP los reescribía al reimportar y dejaba el repo con
  cambios cada vez. Los arreglos:
  - en la sangre y el cristal, `SrcBlend` One, como lo deja URP;
  - en las luces piloto, la serigrafía y las piezas, sin la marca de "emisión negra", porque si no
    URP apaga su `_EMISSION`.

  Sus generadores ya los crean así.
- **Poolrooms:** tiene NavMesh, solo para su plano (`NavMesh_Poolrooms.asset`); antes el mapa salía
  vacío. La Araña no lo usa.
- **Introducciones nuevas:** el CEDIM y el Auditorio no tenían.

## Probado en Play (2026-11-28)

Se recorrió la campaña completa con las mismas llamadas que hace el jugador. Todo sin errores en la
consola.

**La primera llegada a la explanada:**
- la introducción y "Entra a Docencia 3", con 0/4;
- Docencia 3 y el Auditorio abiertos; el CEDIM ("Evacúa Docencia 3…") y las Poolrooms ("Evacúa 2
  edificios…") cerrados;
- el gabinete dice "Faltan edificios por evacuar (0/4)".

**Cada edificio:**
- **Docencia 3:** sus salidas siguen cerradas hasta la placa. Al salir apareces frente a su puerta
  (18.2, 21.6) con la tarjeta "1 DE 4 · Docencia 3 evacuado", y el CEDIM se abre.
- **CEDIM:** sin la orden no se sale. Con la orden apareces en la llegada de Lalo (16.1, 28.0), con
  2/4, y las Poolrooms se abren.
- **Auditorio:** el ventanal se activa con las 3 piezas. Vuelves frente a su puerta (20.6, 46.0),
  con 3/4.
- **Poolrooms:** sin las válvulas no se sale. Con ellas vuelves frente a su puerta (20.6, 56.0),
  con 4/4 y la tarjeta "4 DE 4".

**El final:** con el fusible, el gabinete da corriente, el portón abre y al cruzarlo sale
"ESCAPASTE".

**Lo recogido, morir y continuar:**
- la batería que recogiste antes de entrar a un edificio ya no está al volver;
- al morir en la explanada se reinicia en el inicio con los edificios evacuados;
- al continuar la partida guardada vuelves a donde guardaste, con todo.

**A la vista:**
- las puertas se ven verdes, rojas o blancas en la niebla;
- el tablero se lee desde el inicio;
- los letreros ya no atraviesan las paredes;
- el mapa marca "POOLROOMS · CERRADO", "AUDITORIO · ABIERTO" y lo demás.

**Regresión:** el menú y los 7 niveles abren y corren sin errores ni avisos en la consola.

## Para cambiar
- **Orden y requisitos de los edificios:** `Campana.Edificios` (el campo `abierto` de cada uno).
- **Condición de salida de un edificio nuevo:** `Campana.SalidaLista`.
- **Un edificio nuevo:**
  1. agrégalo a `Campana.Edificios`;
  2. pon su puerta en `Dev_Explanada.Nuevas`;
  3. dale páginas en `Prologo.Paginas` y su objetivo en `GuiaNivel.Calcular`.

  Su salida puede ser un `LevelCompleteTrigger` o una `BuildingPortalDoor` hacia `Level_03`.
- **Volver a armar la explanada** (si alguien regenera `Level_03`): `Tools → TurnoNocturno →
  Campaña → 1`. Esto también deja el lobby sin monstruo.
- **Si alguna vez se quiere monstruo en la explanada:** habría que quitar la llamada a
  `QuitarMonstruo` en `Dev_Explanada.ArmarLevel03` y volver a poner el enemigo con
  `Tools → TurnoNocturno → Nivel 3 → 1`, que lo acomoda y le arma la ronda de 12 puntos pero ya no
  lo crea.
