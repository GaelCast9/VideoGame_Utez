# Fase 3.1–3.2 — Blockout + Puertas

## Qué se hizo

### Archivos creados
| Archivo | Rol |
| --- | --- |
| `Assets/_Project/Scripts/World/Door.cs` | Puerta con E (libre o con llave) |
| `Art/Materials/Mat_BlockWall.mat` | Paredes grises |
| `Art/Materials/Mat_BlockFloor.mat` | Pisos |
| `Art/Materials/Mat_Door.mat` | Paneles de puerta |
| `02-tecnico/11-fase3-blockout-puertas.md` | Esta guía |

### En la escena (`LevelBlockout_Dev`)
| Objeto | Qué es |
| --- | --- |
| `Hallway` | Pasillo central (piso + paredes con huecos) |
| `Room_A_Lab` | Aula/lab a la **izquierda** (−X) |
| `Room_B_Classroom` | Aula a la **derecha** (+X) |
| `Door_Hall_to_RoomA` | Puerta **libre** → Lab |
| `Door_Hall_to_RoomB_Locked` | Puerta **bloqueada** (pide Llave de aula) |

### Otros cambios
| Cambio | Detalle |
| --- | --- |
| `Ground` (plano viejo) | Desactivado (ya no hace falta) |
| Player spawn | Pasillo inicio `(0, 0, -1.5)` |
| `Pickup_Key_Aula` | Dentro del **Lab** (Room A) |
| Batería / distractor / panel / cubo / oreja | Reubicados en el blockout |

---

## Cómo funciona

### Blockout
Cajas grises a **escala humana** (pasillo ~3 m, techos ~3 m). No es arte final: sirve para probar flujo, puertas e IA después.

### `Door` (IInteractable)
- **E** abre/cierra (rota en Y).
- Si `startsLocked` y no tienes la llave → prompt de bloqueada + ruido corto `door_locked_rattle`.
- Si tienes `Item_Key_Aula` (o id `key_aula`) → desbloquea y abre.
- Abrir/cerrar emite ruido (`door_open` / `door_close`) para la futura IA.

### Loop de prueba (sin enemigo aún)
1. Sal del spawn por el pasillo.  
2. Entra al Lab (puerta libre).  
3. Recoge la llave.  
4. Abre el Aula bloqueada.

---

## Cómo probar

1. **Play** ▶  
2. Camina por el pasillo (paredes a los lados).  
3. Puerta izquierda **Lab** → **E** abre.  
4. Dentro, recoge **llave** (cubo amarillo) → **Tab** para verla.  
5. Puerta derecha **Aula** sin llave → “Bloqueada…”.  
6. Con llave → **E** abre y puedes entrar (ahí está el cubo morado de prueba).

---

## Mapa mental (vista arriba)

```
        [ Wall far ]
Room A  |  Hallway  |  Room B
 (Lab)  |    ||     | (Aula)
  KEY   |  spawn↓   |  (locked)
        [ Wall start ]
```

---

## Siguiente (Fase 3)

- **3.3** Tarjetas / lectores (si quieres además de llave física)  
- **3.4** Escondite (locker)  
- **3.5–3.6** Fusible + objetivos  

Recomendado ahora: **3.4 HideSpot**.
