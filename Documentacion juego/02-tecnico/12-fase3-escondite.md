# Fase 3.4 — Escondite (locker)

## Qué se hizo

### Archivos creados
| Archivo | Rol |
| --- | --- |
| `Assets/_Project/Scripts/Player/PlayerHideController.cs` | Entrar/salir; bloquea movimiento/ruido |
| `Assets/_Project/Scripts/World/HideSpot.cs` | Casillero interactuable (E) |
| `Art/Materials/Mat_Locker.mat` | Azul grisáceo |
| `02-tecnico/12-fase3-escondite.md` | Esta guía |

### En Unity
| Objeto | Dónde |
| --- | --- |
| Player (+ prefab) | + `PlayerHideController` |
| `Locker_Lab_01` | Dentro del Lab (Room A) |
| `Locker_Aula_01` | Dentro del Aula (Room B) |

Cada locker tiene `HidePoint` (dentro) y `ExitPoint` (afuera).

---

## Cómo funciona

1. Miras el casillero → prompt `E — Esconderse en casillero`.
2. **E** → el Player se teletransporta al `HidePoint`, se desactivan:
   - movimiento, mirada, ruido de pasos, distractores, interactor
3. Mientras estás dentro, **E** otra vez → sales al `ExitPoint`.
4. `IsHidden` quedará para la IA (Fase 4): si estás oculto, no te “ve” igual.

No es animación de puerta de locker todavía (Fase 7); es la **lógica** de hide.

---

## Cómo probar

1. **Play** ▶  
2. Entra al Lab (puerta izquierda).  
3. Busca el armario azul **`Locker_Lab_01`**.  
4. **E** → Console: `Entró a 'Locker_Lab_01'`. No deberías poder caminar.  
5. **E** otra vez → `Salió del escondite` y vuelves delante del locker.  
6. (Opcional) Misma prueba en `Locker_Aula_01` del aula derecha (con llave).

---

## Siguiente

- **3.5** Fusible + subestación (puzzle de salida)  
- **3.6** Objectives tracker  
- Luego **Fase 4** enemigo IA  
