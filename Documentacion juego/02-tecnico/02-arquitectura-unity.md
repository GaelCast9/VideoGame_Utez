# Arquitectura Unity

Base modular del proyecto. El orden de implementación lo marca  
`03-produccion/02-plan-maestro-fases.md`.

---

## Capas (mental model)

```
[ Input ] → [ Player Systems ] → [ World Interactions ]
                ↓
         [ Game State / Objectives ]
                ↓
    [ Enemy AI ] ← ruido / visión / eventos
                ↓
         [ UI / Audio / Save ]
```

Cada caja = carpeta de scripts + prefabs. Comunicación preferida por **eventos**, no por `FindObjectOfType` por todos lados.

---

## Estructura de carpetas (`Assets/_Project/`)

```
_Project/
  Art/ Models|Materials|Textures|Animations
  Audio/ Music|SFX|Mixers
  Prefabs/ Player|Enemies|Props|Interactables|UI
  Scenes/ Boot|MainMenu|Dev_Sandbox|Level_01|02|03
  Scripts/ Core|Player|Flashlight|Interaction|Inventory|World|Enemy|UI|Systems
  ScriptableObjects/ Items|Enemy|Audio
  Settings/
```

**Hecho hoy:** `Scripts/Player/` (`PlayerMotor`, `PlayerLook`, `PlayerSetup`).

---

## Módulos MVP

| Módulo | Responsabilidad | Scripts típicos | Fase |
| --- | --- | --- | --- |
| Player | Mover, agachar, sprint, cámara | `PlayerMotor`, `PlayerLook` | 1 ✅ |
| Flashlight | Luz + batería | `FlashlightController` | 2 |
| Interaction | Raycast + E | `Interactor`, `IInteractable` | 2 |
| Inventory | Llaves, fusibles, baterías | `Inventory`, `ItemDefinition` | 2 |
| Noise | Pasos, throws | `NoiseEmitter` | 2 |
| Doors/Access | Bloqueos | `Door`, `KeycardReader` | 3 |
| Hide | Lockers | `HideSpot` | 3 |
| Enemy | FSM + NavMesh | `EnemyBrain`, visión/oído | 4 |
| Objectives | Escape | `ObjectiveTracker` | 3–5 |
| Core/UI | Menús, win/lose | `GameManager`, menús | 6 |
| Audio/Save | Mixer, checkpoints | `AudioManager`, `SaveSystem` | 6–8 |

---

## ScriptableObjects

- `ItemDefinition` — llave, batería, distractor
- `EnemyDifficultyProfile` — velocidad / visión / oído por fase
- `NoiseProfile` — radios de ruido

---

## Escenas

| Escena | Uso | Fase |
| --- | --- | --- |
| `SampleScene` / `Dev_Sandbox` | Pruebas mecánicas | 1–2 (ahora) |
| `MainMenu` | Menú | 6 |
| `Level_01` `_02` `_03` | Rúbrica 3 escenarios | 5 |
| `Boot` | Managers persistentes | 6 |

---

## Control de versiones

- Git en el repo del juego + `.gitignore` oficial Unity.
- No subir `Library/`, `Temp/`, `Logs/`.
- Prefabs y escenas por nivel; evitar que todo el equipo edite la misma escena.
