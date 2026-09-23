# Fase 5 — Tres escenarios + progresión (COMPLETA)

## Estado
**5.1–5.5 HECHAS.**  
La run completa es: **Level_01 → Level_02 → Level_03 → victoria**.

---

## Cómo abrir Level_02 (lo importante)

**No hace falta abrirlo a mano** para jugar la campaña.

1. En Project: `Assets/_Project/Scenes/Level_01`
2. Doble clic (o File → Open Scene)
3. **Play**
4. Coge la llave → ve al final del pasillo → **NIVEL 1 COMPLETO**
5. Pulsa **E** o **Espacio** (o espera ~2.5 s) → **carga sola Level_02**

Solo abre `Level_02` o `Level_03` a mano si quieres **probar ese nivel solo**.

---

## Flujo de la run (5.4)

| Desde | Objetivo | Al completar |
| --- | --- | --- |
| **Level_01** | Llave en lab → final pasillo | → `Level_02` |
| **Level_02** | Fusible en aula → final pasillo | → `Level_03` |
| **Level_03** | Fusible → panel → cruzar portón | **¡VICTORIA!** (5.5) |

Ítems se recuerdan entre niveles con `RunProgress` (DontDestroyOnLoad).  
Level_01 limpia la run al empezar.

En victoria:
- **E / Espacio** → vuelve a Level_01 (nueva run)
- **R** → reinicia Level_03

---

## Qué ver en cada nivel

### Level_01
| | |
| --- | --- |
| HUD | Nivel 1 — Laboratorio |
| Mundo | Lab + pasillo; aula apagada |
| Diff | Fácil |
| Completo | Llave + final pasillo |

### Level_02
| | |
| --- | --- |
| HUD | Nivel 2 — Ala de aulas |
| Mundo | Aula activa; fusible |
| Diff | Media |
| Completo | Fusible + final pasillo |

### Level_03
| | |
| --- | --- |
| HUD | Nivel 3 — Escape |
| Mundo | Panel + portón |
| Diff | Alta |
| Victoria | Cruzar portón → pantalla VictoryDirector |

### SampleScene
Sandbox completo (sin cadena de niveles).

---

## Archivos

| Archivo | Rol |
| --- | --- |
| `Scenes/Level_01.unity` … `Level_03.unity` | Niveles |
| `Systems/LevelCompleteTrigger.cs` | Completo + carga siguiente escena |
| `Systems/LevelBootstrap.cs` | Diff + restaurar ítems |
| `Systems/LevelObjectiveHud.cs` | Objetivos del nivel |
| `Systems/RunProgress.cs` | Inventario entre escenas |
| `Systems/VictoryDirector.cs` | Pantalla victoria L03 |
| `World/ExitGate.cs` | Llama a VictoryDirector al escapar |
| `Editor/Dev_SetupPhase5Full.cs` | Setup cadena completa |
| `Editor/Dev_SetupPhase5_1to3.cs` | Setup standalone 5.1–5.3 |
| Build Settings | L01, L02, L03, SampleScene |

---

## Cómo probar

### Run completa (recomendado)
1. Open **Level_01** → Play  
2. L01 → completo → E/Espacio → L02  
3. L02 → completo → E/Espacio → L03  
4. Fusible → panel → portón → **¡VICTORIA!**

### Un nivel solo
File → Open la escena → Play (sin pasar al siguiente si no hay `nextSceneName`, o sí si está cableado).

### Regenerar
`Tools → TurnoNocturno → Setup Phase 5 Full (chain levels)`

---

## Criterio de aceptación Fase 5

- [x] ≥3 escenarios distintos  
- [x] Progresión L01→L02→L03  
- [x] Victoria formal al escapar en L03  
