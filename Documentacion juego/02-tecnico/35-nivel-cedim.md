# CEDIM — La última transmisión (Lalo, 2026-11-26 al 27)

> Documentado el 2026-11-28 a partir del código (`World/CedimPrototipo.cs`, `World/CedimOperador.cs`,
> `World/CedimEstacion.cs`, `Editor/Dev_CedimPrototipo.cs`), para la defensa. Lalo puede corregirlo o
> completarlo.

Es uno de los cuatro edificios de la explanada (`34-explanada-lobby.md`): su puerta está en el andador
y se abre con Docencia 3 evacuado. Escena: `Level_Cedim_Prototipo`.

## Cómo se juega

Un centro de cómputo dividido en **6 tramos eléctricos**: 3 sectores (oeste, centro y este) con 2
mitades cada uno (`CedimPrototipo.CircuitoEn`). **El Operador solo se mueve por los tramos con
corriente.** Si cortas un tramo, se detiene donde se apaga la luz.

1. **Vigilancia (Aviso):** lees el parte de guardia. Al entrar a la sala, la galería C (el tramo este)
   se corta sola para que veas al Operador detenerse (`EnsayarCorte`).
2. **Tableros:** cada tablero corta o conecta su tramo, con un aviso previo de 0.95 s. El piloto del
   tramo avisa:
   - **verde:** con corriente;
   - **rojo:** sin corriente;
   - **ámbar parpadeando:** está por cambiar.
3. **Corte 01 (Alimentación):** rearma la línea. Desde ahí, un tramo cortado vuelve solo a los 11 s
   (respaldo A → B → C).
4. **Cómputo 05 (Consola):** transmite la orden de evacuación. Los cortes ya duran 6 s y el Operador
   acelera.
5. **Salida oeste:** al final de la galería. Sin la orden no abre; con la orden, vuelves a la
   explanada.

**El Operador:**

| | Dato | Dónde |
| --- | --- | --- |
| Velocidad | 2.55 m/s, 3.0 con la línea rearmada y 3.25 con la orden | `VelocidadOperador` |
| Ruta | Búsqueda en anchura (BFS) en una cuadrícula de 43 × 25 celdas de 1 m | `CedimOperador.Buscar` |
| Celdas | Solo cruza celdas libres (una cápsula contra los colliders reales) y con corriente | `CedimOperador.Buscar` |
| Recálculo | Cada 0.65 s, o en cuanto cambia un tramo | `CedimOperador.Buscar` |
| Atrapa | A menos de 1 m, si tú también estás en un tramo con corriente y no hay pared en medio | `CedimOperador.Update` |
| Sonido | Sus pasos se oyen en el interfono del gabinete los primeros 9 s después del rearme | `PasoEnLinea` |

**Sin escondites:** el juego es cortar la corriente para quedarte en un tramo apagado.

## Cómo está hecho

| Pieza | Qué hace |
| --- | --- |
| `CedimPrototipo` | Los circuitos, sus luces y pilotos (`MaterialPropertyBlock`), la secuencia Aviso → Alimentación → Consola → Salida, el estado guardable (`EtapaGuardada` y `RestaurarEtapa`) y la salida a la explanada |
| `CedimOperador` | El Operador: la cuadrícula, la búsqueda, su caminado procedural (busto, brazos y piernas por seno) y sus pasos |
| `CedimEstacion` | Cada punto con E (`IInteractable`); el tablero dice el estado de su tramo |
| `GuiaNivel` / `MapaNivel` | El objetivo sale de `CedimPrototipo.Instruccion(PasoActual)`; el mapa usa las etiquetas propias del nivel (`ConfigurarSalas`) |
| `SaveSystem` | Guarda la etapa del CEDIM (`tn_cp_etapa_cedim`) |

**El generador:** `Tools → TurnoNocturno → CEDIM → Generar prototipo` (`Dev_CedimPrototipo`). Construye
todo por código: muros, mobiliario de taller, 6 circuitos, el Operador y su NavMesh
(`Scenes/NavMesh_Cedim.asset`).

> **Cuidado con ese menú:** abre `Level_Docencia3.unity` y **borra sus objetos raíz** (menos Player,
> GameOverDirector, PauseMenu y GameplayHud) para armar el CEDIM encima. Hay que correrlo solo si se
> sabe a qué escena guarda. Si se guarda sobre Docencia 3, se pierde ese nivel. Antes, haz un commit o
> una copia de la escena.

## Cambios del 2026-11-28
- La salida usa `Campana.VolverALaExplanada`: el CEDIM queda evacuado (`OrdenCedim`) y apareces en su
  llegada (16.1, 28.0).
- Tiene introducción (dos páginas en `Prologo`). No salía porque la escena trae `GuiaNivel` y
  `MapaNivel` pero no `Prologo`; `LevelBootstrap` ahora agrega el que falte.
- Los materiales `Piloto` y `Serigrafía` ya no pierden su emisión al reimportar (`34-explanada-lobby.md`).
