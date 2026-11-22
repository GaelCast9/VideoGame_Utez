# Build `.exe` y pruebas (2026-11-21)

La rúbrica exige **un build ejecutable y funcional** para aprobar, además de los 7 puntos de
"Build y estabilidad". Esta guía explica cómo hacerlo, cómo probarlo y qué reportar.

---

## Hacer el `.exe`

1. `File → Build Profiles` (o `Build Settings`). La plataforma es **Windows, x86_64**.
2. La lista de escenas ya está armada: MainMenu, Level_01-03 y todas las salas del edificio
   (planta baja y alta). **No se toca a mano**: la mantienen los menús `Aulas UTEZ → 2/5` y
   `Aulas UTEZ → 4`, que solo agregan.
3. Build en **`TurnoNocturnoUTEZ/Builds/Windows/`**. Esa carpeta está en `.gitignore`, así que el
   `.exe` no se sube al repo: se comparte aparte, en zip.

El primer build tarda, porque compila todas las variantes de shader de los 5 niveles de calidad.
Los siguientes son más rápidos.

> 2026-11-21: se borraron 6 scripts de las fases 5 y 6 (`Dev_SetupPhase5Full`, `…Phase6`,
> `…Phase5_1to3`, `…Phase51`, `Dev_SetupBuildingLockers`, `Dev_ApplyLockerAndExitFixes`).
> Reescribían la lista del build desde cero y la dejaban sin las salas ni la planta alta,
> devolvían la llave a la posición del bloque gris y horneaban el NavMesh solo con la planta
> baja. Siguen en el historial de git.

---

## Probar el `.exe`

| Cómo | Para qué |
| --- | --- |
| Doble clic en `TurnoNocturnoUTEZ.exe` | La partida normal: menú → nivel 1 → 2 → 3 |
| `TurnoNocturnoUTEZ.exe -nivel Level_02` | Abrir un nivel directo, sin jugar los anteriores |
| `TurnoNocturnoUTEZ.exe -nivel Level_01 -salir-en 60` | Que se cierre solo a los 60 s (pruebas automáticas) |
| `TurnoNocturnoUTEZ.exe -screen-fullscreen 0 -screen-width 1280 -screen-height 720` | En ventana (opción estándar de Unity) |

Las opciones `-nivel` y `-salir-en` vienen de `Scripts/Systems/ArranqueDirecto.cs`. En el editor
no hacen nada.

**El log del juego** (errores, el nivel de gráficos que se detectó, etc.) está en
`%USERPROFILE%\AppData\LocalLow\DefaultCompany\TurnoNocturnoUTEZ\Player.log`. El anterior queda
como `Player-prev.log`.

---

## Qué reportar (cada quien en su PC)

1. **Tarjeta de video y RAM.** Opciones → Gráficos las muestra arriba, con el nivel sugerido.
2. **Con qué nivel de gráficos va fluido**, con "Mostrar FPS" en Sí. Interesan los FPS en el
   pasillo con niebla y en la escalera.
3. **Si algo se ve mal:** materiales rosas o cian, parpadeos, huecos negros, o caerse por el piso.
4. **El `Player.log`** si hubo un error o el juego se cerró.
5. Dónde estabas: el piso, la sala y qué estabas haciendo.

Con eso se afina `ConfigGraficos.Detectar` (qué nivel se elige solo) y se arreglan los bugs de
la fase 9.1.
