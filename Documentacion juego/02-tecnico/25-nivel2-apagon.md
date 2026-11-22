# Nivel 2 — Apagón y el monstruo en las salas (2026-11-21)

Decisiones del usuario del 2026-11-21:

1. El nivel 2 deja de ser el bloque gris: es **el mismo edificio, sin luz**.
2. **El monstruo puede entrar a las salas.**

---

## El monstruo entra a las salas

```
Tools → TurnoNocturno → Planta alta → 2 - El monstruo entra a las salas (radio y NavMesh)
```

| Qué cambió | Por qué |
| --- | --- |
| Radio del agente "Humanoid" de 0.50 a **0.30** (voxel 0.10), en `NavMeshAreas` y en el `NavMeshAgent` del monstruo | Con 0.50 el NavMesh se comía 0.50 de cada lado de la puerta de 1.00 m y el hueco desaparecía |
| El NavMesh se hornea con **todas las salas** de los dos pisos abiertas y con las hojas de las puertas quitadas | Cerradas, las hojas tapaban el hueco |
| `EnemyBrain.HandlePuertaSala`: si tiene una puerta de sala cerrada delante, la abre (`PuertaSala.AbrirPorMonstruo`), espera a que gire y pasa | El agente no choca con los colliders: sin esto atravesaría la hoja |
| `AbrirPorMonstruo` no pide la sala al cargador | Si el jugador está lejos, cargarla solo para descargarla al rato es trabajo de más. El monstruo camina sobre el NavMesh |

Hay camino completo del pasillo al fondo del Aula 101, del Aula 201 y del baño.

**Probado en Play:** con el jugador dentro del Aula 101 y la puerta cerrada, el monstruo, que
investigaba el ruido de la puerta, se detuvo frente a ella y la abrió. Luego entró y atrapó al
jugador. **Las salas ya no son refugio**: los casilleros sí lo siguen siendo.

---

## Nivel 2 — Apagón

```
Tools → TurnoNocturno → Nivel 2 → 1 - Crear Nivel 2 Apagón (desde Level_01)
```

Level_02 se regenera **copiando Level_01** y conserva su GUID, así que la lista del build y el
paso desde el nivel 1 siguen bien. Lo que se mejore en Level_01 llega al nivel 2 volviendo a correr
el menú.

| | Nivel 1 | **Nivel 2 — Apagón** |
| --- | --- | --- |
| Empiezas | En el pasillo, junto al vestíbulo | En la salida lateral (EXIT), donde acabó el nivel 1 |
| Objetivo | La llave, en el laboratorio de arriba | **El fusible**, tirado en la **bodega del ala de Soporte** (-1.8, 0.04, 38.5) |
| Salida | El EXIT lateral | El **acceso principal del vestíbulo** (8.9, 1.2, 21.8) → nivel 3 |
| Luz | Lámparas de terror | **Apagón** (`Apagon.cs`): las lámparas pasan a "muriendo" (sigue parpadeando el 15 %) y hay 14 luces de emergencia rojas que laten |
| Monstruo | Fácil | **Media** |
| Llave | En el mundo | La traes del nivel 1 |

- **Textos del nivel 2:** "Nivel 2 — Apagón". Pasos: busca el fusible en la bodega del ala de
  Soporte / cuida la batería / sal por el acceso principal.
- **El nivel 1 ya no trae el fusible tirado en el pasillo.** Si se recogía ahí, el nivel 2 quedaba
  resuelto antes de empezar.
- **Llegar a la salida sin lo que pide ahora se avisa en pantalla.** Antes el mensaje solo iba a la
  consola, en los dos niveles.

**Probado en Play:**
- 57 lámparas muriendo, 6 parpadeando y 14 de emergencia.
- El fusible está sobre el piso de la bodega (y = 0.04) y se recoge.
- La salida sin fusible avisa "Te falta el fusible…".
- **Falta comprobar** que, con el fusible, la salida cargue el nivel 3: Unity se cerró en esa
  prueba. Ver la nota de abajo.

> **Ojo al probar con unityMCP:** dos cierres del editor (null en `Unity.dll+0x3356e9d`) ocurrieron
> con `ShaderUtil.allowAsyncCompilation = false` puesto para las capturas. No usarlo. Si una captura
> sale en cian, esperar unos segundos y repetirla.
