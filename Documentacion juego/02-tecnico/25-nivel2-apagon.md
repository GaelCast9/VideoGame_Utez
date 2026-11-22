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
| Llave | En el mundo | No hace falta (el nivel 2 empieza sin objetos: `restoreRunItems` apagado) |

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
- Con el fusible, la salida dice "NIVEL 2 COMPLETO" y carga **Level_03** con el fusible en el
  inventario.

---

## Los cierres de Unity (2026-11-21) y su arreglo

Unity se cerró dos veces en Play. Los dos minidumps tienen la misma pila. Con los símbolos
públicos de Unity (`symbolserver.unity3d.com`, `Unity_x64.pdb`) el fallo queda así:

```
GPUResidentDrawer (C#) → ObjectDispatcher.DispatchTypeChangesAndClear
  → ObjectDispatcher::EnsureSystemTypeDispatchData → EnsureTypeDispatchData   ← null (lee 0x10)
```

Es un error del **GPU Resident Drawer** de URP en Unity 6.6.0f1. Es una optimización que rastrea
mallas, materiales, renderers y cámaras para dibujarlos por instancias. Salta cuando hay escenas
que se cargan y descargan (las salas) y objetos que se crean y destruyen. No viene de nuestro
código ni del driver.

**Arreglo:** el GPU Resident Drawer queda **apagado** en los 5 URP assets
(`m_GPUResidentDrawerMode: 0`). `Dev_Graficos` también lo fuerza al regenerar los niveles. El
SRP Batcher sigue encendido. Medido en Ultra, en el mismo sitio de Level_01: 154 FPS antes y
después (3 074 draw calls contra 2 894). El recorrido completo del nivel 2, que antes tumbó el
editor, pasó entero después del cambio.
