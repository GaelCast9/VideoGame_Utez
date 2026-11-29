# Auditorio UTEZ (Josué, 2026-11-27)

> Documentado el 2026-11-28 a partir del PR #5 y del código (`Editor/Dev_SetupAuditorioUTEZ.cs`,
> `World/MisionAuditorio.cs`), para la defensa. Josué puede corregirlo o completarlo.

Es uno de los cuatro edificios de la explanada (`34-explanada-lobby.md`): su puerta está en la malla
del este y se abre desde el inicio. Escena: `Level_Auditorio`.

## El lugar

| Zona | Medidas y contenido |
| --- | --- |
| **Salón** | 35 × 28 × 9 m |
| **Cancha** | FIBA de 15 × 28 m, con líneas, tableros y aros |
| **Gradas** | 10 filas en 3 tramos, con 2 salidas de 2.4 m y puertas de cristal |
| **Corredor techado** | 4 × 28 × 4.5 m: baño, oficina, mesas y el **ventanal** (la salida) |
| **Mini auditorio** | 22 × 10 m: escenario, pantalla, atril, 2 cuartos-oficina y 2 puertas de cristal |

**El tema de terror:**
- el sombreador de deterioro del juego en paredes, pisos, techo y gradas;
- 9 manchas de sangre y 18 objetos tirados;
- más oscuridad y niebla.

## Cómo se juega
- **El Espectro** (la misma IA de Docencia 4, `EnemyBrain`) patrulla el salón con sus propios puntos
  de ruta. Te oye y te ve igual que en Docencia 4.
- **Recoges 3 piezas** (`MisionAuditorio`); una está en el cuarto sur del mini auditorio.
  - Recogerlas hace ruido (9 m).
  - Con las tres, se abre el ventanal del corredor, al oeste, y la salida se activa.
- **5 escondites** (casilleros): 2 en el salón, 1 en el corredor y 2 en los cuartos del auditorio.
- **La guía** dice "Recoge las piezas del auditorio (n/3)" y te lleva a la más cercana; después, al
  ventanal. La pausa marca las piezas.

## Cómo está hecho
- **Todo sale de un generador:** `Tools → TurnoNocturno → Auditorio UTEZ → Reconstruir auditorio
  (todo)`. Tiene submenús por pieza (cancha, gradas, corredor, auditorio pequeño, texturas, suciedad y
  sangre, escondites). Usa los materiales, prefabs y el tema de terror del juego.
- **`MisionAuditorio`:** cada pieza es un `IInteractable`. Los contadores (`Recogidos`, `Total`) son de
  la escena. Al completar, desactiva lo que bloquea la salida y activa lo que la abre.

## Cambios del 2026-11-28
- **El contador de piezas se reinicia con la escena.** Antes, al morir y reintentar seguía sumando
  (2/6) y el nivel no se podía terminar.
- **La pausa marca las piezas** (n/3).
- **Las piezas brillan** como todo lo que se puede recoger.
- **La salida vuelve a la explanada** (antes decía "Fin") y el Auditorio cuenta como evacuado.
- **El inventario de la campaña** entra y sale del nivel.
- **Tiene introducción** (dos páginas).
- **Sus materiales `Mat_Aud_Sangre`, `Mat_Aud_Cristal` y `Mat_Aud_Mision`** ya no se reescriben al
  reimportar. El generador los crea como los deja URP.
- **Su cambio global de luces** (8 luces por objeto y sombras más largas): las 8 luces no cambian nada
  con Forward+. Las sombras más largas se quedaron en Medio, Alto y Ultra; Muy bajo y Bajo volvieron a
  12 y 14 m. **Falta medir los FPS** en Medio, Alto y Ultra.
