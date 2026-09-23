# Fase 2.7 — Distractores (cierra Fase 2)

## Qué se hizo

### Archivos creados
| Archivo | Rol |
| --- | --- |
| `Assets/_Project/Scripts/World/DistractorProjectile.cs` | Proyectil; al chocar → `NoiseBus` |
| `Assets/_Project/Scripts/World/DistractorThrower.cs` | Clic derecho lanza |
| `Assets/_Project/Prefabs/Props/DistractorProjectile.prefab` | Prefab del proyectil |
| `Assets/_Project/ScriptableObjects/Items/Item_Distractor_Chalk.asset` | Ítem “Tiza / lata” |
| `Assets/_Project/Art/Materials/Mat_Distractor.mat` | Naranja |
| `Documentacion juego/02-tecnico/10-fase2-distractores.md` | Esta guía |

### En Unity
| Cambio | Detalle |
| --- | --- |
| Player (+ prefab) | + `DistractorThrower` (5 `freeThrows`, prefab asignado) |
| `Pickup_Distractor` | Esfera naranja; **E** da x3 al inventario |

---

## Cómo funciona

1. **Clic derecho** (con mouse bloqueado) → `DistractorThrower` instancia el prefab delante de la cámara y le aplica fuerza.
2. Al **chocar** con algo (piso, pared, cubo) → `DistractorProjectile` llama `NoiseBus.Emit(...)`.
3. `NoiseEar_Debug` (y luego la IA) puede “oír” ese impacto igual que los pasos.

**Munición**
- Primero intenta gastar un ítem `Tiza / lata` del inventario.
- Si no hay, usa `freeThrows` (empiezas con 5).
- El pickup naranja añade 3 al inventario (**Tab** para verlos); esos se usan después de agotar freeThrows… en realidad el código prioriza inventario si `HasItem`. Si recoges primero, consume del inventario.

Orden en código: si tienes el ítem en inventario → consume ítem; si no → freeThrows.

---

## Controles

| Input | Acción |
| --- | --- |
| **Clic derecho** | Lanzar distractor |
| **E** en esfera naranja | Recoger x3 distractores |

---

## Cómo probar

1. **Play** ▶ → clic en Game view (bloquear mouse).  
2. Mira al piso cerca de `NoiseEar_Debug` y **clic derecho**.  
3. Console esperada:
   - `[DistractorThrower] Distractor lanzado.`
   - `[DistractorProjectile] Impacto → ruido ...`
   - `[NoiseListenerDebug] Oyó 'distractor_impact' ...` (si estás cerca de la oreja)  
4. Lanza 5 veces (freeThrows) → luego “Sin distractores”.  
5. Recoge `Pickup_Distractor` (**E**) → **Tab** → “Tiza / lata x3” → vuelve a lanzar.

---

## Inspector (tuneo)

| Campo | Dónde |
| --- | --- |
| Throw Force / Free Throws | `DistractorThrower` en Player |
| Noise Range | componente en el prefab del proyectil |

---

## Estado del plan

**Fase 2 completa** (2.1 → 2.7).  
Siguiente: **Fase 3 — Mundo jugable** (blockout, puertas, llaves reales, hide).
