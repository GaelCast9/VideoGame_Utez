# Fase 6 — Menús, UI, guardado (COMPLETA)

## Estado
**6.1–6.6 HECHAS.**

**Criterio:** Menú → jugar → pausar → morir/ganar → volver al menú.

---

## Cómo probar (empieza aquí)

1. Sal de Play Mode si estás dentro.
2. Abre la escena **`MainMenu`**  
   `Assets/_Project/Scenes/MainMenu.unity` (ya debería estar abierta tras el setup).
3. **Play**.
4. **Nueva partida** → carga `Level_01`.
5. En juego: **ESC** = pausa.
6. Cubo **Checkpoint_PC** → **E** = guardar.
7. Victoria / Game Over → **E** o **M** = menú principal.

---

## Subfases

### 6.1 Main Menu
| Botón | Acción |
| --- | --- |
| Nueva partida | Limpia run → `Level_01` |
| Continuar (checkpoint) | Carga el último PC guardado (si hay) |
| Opciones | Volumen master + borrar checkpoint |
| Salir | Cierra Play / sale del build |

### 6.2 Pausa (ESC)
Continuar · Reiniciar nivel · Opciones · Menú principal.

### 6.3 Game Over / Victoria
| Pantalla | Teclas |
| --- | --- |
| Game Over | **R** reintentar · **E/M** menú |
| Victoria | **R** reiniciar L03 · **E/Espacio/M** menú |

### 6.4 HUD
- Prompt **E — …** centrado (sustituye el OnGUI viejo del Interactor).
- Barras **Estamina** y **Batería** abajo a la izquierda.

### 6.5 Checkpoints (GDD §26)
- **ESC → Guardar progreso**: guarda nivel actual, posición, ítems, batería, estamina.
- **Menú principal** desde pausa: también guarda automático.
- En Main Menu: **Continuar (Level_XX)** restaura ese punto.
- 1 sola ranura (el último guardado pisa el anterior).
- El PC `Checkpoint_PC` sigue sirviendo igual (opcional).
- Datos en PlayerPrefs.

### 6.6 Boot + GameManager
- Build Settings: **MainMenu → L01 → L02 → L03 → SampleScene**
- `GameManager` (DontDestroyOnLoad) gestiona el flujo.

---

## Archivos nuevos / clave

| Archivo | Rol |
| --- | --- |
| `Scenes/MainMenu.unity` | Boot / menú |
| `Systems/GameManager.cs` | Flujo de escenas |
| `Systems/SaveSystem.cs` | Checkpoint PlayerPrefs |
| `UI/MainMenuController.cs` | Menú |
| `UI/PauseMenuController.cs` | ESC |
| `UI/GameplayHud.cs` | Prompt + barras |
| `World/CheckpointTerminal.cs` | PC interactuable |
| `Editor/Dev_SetupPhase6.cs` | Setup automático |

También: `VictoryDirector`, `GameOverDirector`, `LevelBootstrap`, `Interactor`, `PlayerMotor`, `FlashlightController`.

Regenerar: `Tools → TurnoNocturno → Setup Phase 6 (menus UI save)`

---

## HUD limpio (ajuste post-6)

- **Quitado:** avisos de lockers rojos en pantalla (`SealedLockerDirector`).
- **Nivel + Objetivos:** solo en **pausa (ESC)** — izquierda Nivel, derecha Objetivos.
- **Alertas cortas:** al completar un objetivo; al entrar a un nivel (“Nivel X — …”).

## Checklist rápido

- [ ] MainMenu → Nueva partida entra a L01  
- [ ] ESC pausa y Continuar vuelve  
- [ ] Checkpoint_PC guarda; Continuar desde menú restaura  
- [ ] Barras estamina/batería visibles  
- [ ] Victoria/Game Over vuelven al menú  
- [ ] Sin avisos de lockers; nivel/objetivos solo en ESC  
