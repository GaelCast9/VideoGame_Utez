# Fase 4 — Enemigo / IA (4.1–4.5)

## Qué se hizo

### Archivos creados
| Archivo | Rol |
| --- | --- |
| `Scripts/Enemy/EnemyBrain.cs` | FSM: Wander / Investigate / Chase / Catch |
| `Scripts/Systems/GameOverDirector.cs` | Game Over + R reinicia |
| `Art/Materials/Mat_Enemy.mat` | Cápsula oscura |

### En la escena
| Objeto | Detalle |
| --- | --- |
| `LevelBlockout_Dev` | + `NavMeshSurface` (bake) |
| `Enemy_Espectro` | Capsule + `NavMeshAgent` + `EnemyBrain` |
| `EnemyWaypoints` | WP_0…WP_3 por el pasillo |
| `GameOverDirector` | Maneja derrota |
| Player | Tag `Player` |

## Ajuste de spawn (testing)

- Enemigo otra vez en el **pasillo** (cerca del fondo, ~z=8).
- Patrulla **pasillo + labs** (waypoints + OffMeshLinks en las puertas).
- `activationDelay` ≈ **12 s**: al inicio está quieto (no patrulla, no oye, no ve).
- Después de esos 12 s empieza a patrullar y ya puedes distraerlo con las bolas.

---

## Cómo funciona

```
Wander (patrulla waypoints)
   │ oye NoiseBus → Investigate
   │ ve al jugador (cono + raycast) → Chase
Investigate → llega al ruido, espera, vuelve a Wander
Chase → persigue; si te atrapa (distancia) → Catch → Game Over
Si estás en locker (IsHidden) → no te “ve”
```

| Estado | Velocidad aprox. |
| --- | --- |
| Wander | 1.55 |
| Investigate | 2.15 |
| Chase | 2.85 |
| Search | 2.0 |

**R** tras Game Over reinicia la escena (`timeScale` vuelve a 1).

Puertas: la IA ya no las atraviesa; usa `Door.TryOpenForEnemy` y espera. Ver `15-fase4-search-escondites.md`.

---

## Cómo probar

1. **Play** ▶  
2. Quédate quieto lejos: la cápsula negra patrulla el pasillo.  
3. Corre cerca o lanza distractor: debe ir a investigar (`Oyó '…' → Investigate`).  
4. Entra en su cono de visión (enfréntate a él sin locker): persigue.  
5. Si te alcanza → GAME OVER → **R** reintenta.  
6. Métete en un locker: no debería “verte” mientras `IsHidden`.

Si el enemigo no se mueve: el NavMesh no cubre esa zona (avísame y re-bakeamos).

---

## Inspector (tuneo)

En `Enemy_Espectro` → `EnemyBrain`: `View Distance`, `View Angle`, `Chase Speed`, `Catch Distance`.

---

## Siguiente

- **4.6 hecha** → `15-fase4-search-escondites.md`  
- **Siguiente: 4.7** perfiles de dificultad + alerta  
- Luego **Fase 5** — 3 escenarios / progresión (rúbrica)  
