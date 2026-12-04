# Build `.exe` de Windows (2026-11-22, recta final)

La rúbrica pide un `.exe` que funcione para aprobar. Este documento dice cómo se hace, qué
carpeta se comparte, cómo se prueba sin jugar todo y cómo se reporta un bug.

## El build de hoy

| Dato | Valor |
| --- | --- |
| Plataforma | Windows 64 bits, Direct3D 12 |
| Backend | Mono |
| Compresión | LZ4 |
| Tamaño | 282 MB |
| Versión | 0.1.0 (`Project Settings → Player → Version`) |
| Salida | `TurnoNocturnoUTEZ/Builds/Windows/TurnoNocturnoUTEZ.exe` (la carpeta `Builds/` no va al repo) |
| Escenas | `MainMenu`, `Level_01`, `Level_02` y `Level_03`, más las 12 salas que se cargan por partes (`Aula_101`… `Bano_Mujeres_P2`) |
| Código | `master` del 2026-11-22 por la tarde: la IA nueva (busca donde te vio por última vez) y la guía del jugador (introducción, objetivo en pantalla, mapa, brillo de objetos, FPS; `31-guia-del-jugador.md`) |

**Probado (`.exe`, ventana de 1280 × 720, Ultra en una RX 9070 XT):**
- el menú y los tres niveles abren y se cierran sin excepciones ni `NullReference`;
- con `-intro`, cada nivel abre su introducción (4 páginas en el nivel 1 y 2 en los otros) y arma
  su plano (dos plantas en los niveles 1 y 2, una en el 3); el sombreador del brillo está en el build;
- cada nivel arranca con su dificultad (`Easy`, `Medium`, `Hard`);
- el monstruo patrulla.

## Cómo compilarlo

1. Abrir el proyecto en Unity 6.6 (6000.6.0f1) y esperar a que termine de importar.
2. `File → Build Profiles` → **Windows** (si no es la activa: *Switch Platform*).
3. Revisar que la lista de escenas sea la de arriba, con `MainMenu` primero.
4. **Build** → elegir `TurnoNocturnoUTEZ/Builds/Windows/` → nombre `TurnoNocturnoUTEZ.exe`.
5. Compilar los sombreadores tarda varios minutos la primera vez.

**Después del build, no subir lo que Unity reescribe.** Unity reescribe estos archivos al
compilar, aunque no cambie nada que importe:
- `Assets/Settings/PC_RPAsset*.asset`;
- `DefaultVolumeProfile.asset`;
- `UniversalRenderPipelineGlobalSettings.asset`;
- `ProjectSettings/GraphicsSettings.asset`;
- `ProjectSettings/ProjectSettings.asset`.

Se regresan con:

```
git checkout -- TurnoNocturnoUTEZ/Assets/Settings TurnoNocturnoUTEZ/ProjectSettings/GraphicsSettings.asset TurnoNocturnoUTEZ/ProjectSettings/ProjectSettings.asset
```

Antes de correrlo, revisar que en esos archivos no haya un cambio propio.

## Qué se comparte

**Desde el 2026-12-03 el `.exe` se publica como Release de GitHub**: https://github.com/GaelCast9/VideoGame_Utez/releases/latest. Se llama siempre `TurnoNocturnoUTEZ_Windows.zip`, así el botón de la página (https://gaelcast9.github.io/VideoGame_Utez/) y el enlace `releases/latest/download/TurnoNocturnoUTEZ_Windows.zip` no cambian. La primera Release es `v2026.12.03` (314 MB descomprimido, 207 MB el zip), con los cinco edificios.

Toda la carpeta `Builds/Windows/` comprimida en un `.zip`, **menos**
`TurnoNocturnoUTEZ_BackUpThisFolder_ButDontShipItWithYourGame` (son símbolos de depuración y
Unity pide no distribuirlos). Para jugar se necesitan:
- `TurnoNocturnoUTEZ.exe`;
- `UnityPlayer.dll` y `UnityCrashHandler64.exe`;
- `dstorage.dll` y `dstoragecore.dll`;
- las carpetas `TurnoNocturnoUTEZ_Data`, `MonoBleedingEdge` y `D3D12`.

El de hoy ya está hecho: `TurnoNocturnoUTEZ/Builds/TurnoNocturnoUTEZ_Windows_2026-11-28.zip` (207 MB, con la explanada y los cuatro edificios).
Se probó descomprimiéndolo en otra carpeta: el nivel 3 abrió sin excepciones.

Se descomprime en cualquier carpeta y se abre el `.exe`. La primera vez el juego elige la
calidad según la tarjeta de video (`[Graficos]` en el log); se cambia en `Opciones → Gráficos`.

## Probar sin jugar todo

`ArranqueDirecto.cs` lee dos opciones de la línea de comandos:

| Opción | Qué hace |
| --- | --- |
| `-nivel Level_02` | Abre ese nivel directo, sin pasar por el menú |
| `-salir-en 30` | Cierra el juego solo a los 30 s |
| `-intro` | Junto con `-nivel`, abre el nivel con su introducción, como al empezar una partida o al llegar desde el anterior |

Se pueden juntar con las de Unity, por ejemplo para ventana:

```
TurnoNocturnoUTEZ.exe -screen-fullscreen 0 -screen-width 1280 -screen-height 720 -nivel Level_03
```

**El log** queda en `%USERPROFILE%\AppData\LocalLow\DefaultCompany\TurnoNocturnoUTEZ\Player.log`.
Se reescribe cada vez que se abre el juego: copiarlo antes de volver a abrirlo.
- Lo que importa: `Exception`, `NullReference` y `[LevelBootstrap]`, que dice el nivel y la
  dificultad.
- **Avisos que no son error:** "Shader 'Hidden/Universal Render Pipeline/GaussianDepthOfField'
  (y BokehDepthOfField, PaniniProjection) is not supported or has been stripped". El juego no
  usa esos efectos, así que el build no los incluye.

**La partida guardada** y las opciones viven en el registro de Windows, en
`HKEY_CURRENT_USER\Software\DefaultCompany\TurnoNocturnoUTEZ`. Para empezar de cero sin tocar el
registro: `Opciones → Borrar la partida guardada`.

## Reportar un bug

Copiar esto en la sección "Para el equipo" de `29-balance-y-revision.md` (o mandarlo al grupo):

```
- PC: procesador / tarjeta de video / RAM / calidad que eligió el juego
- Nivel y lugar: (ej. nivel 2, escalera del ala de Soporte)
- Qué pasó: (se cayó / se atoró el jugador / el monstruo se quedó quieto / se ve negro…)
- Cómo repetirlo: pasos
- Player.log: adjunto (copiado antes de volver a abrir el juego)
```

## Pendiente antes de entregar

- Que el equipo lo juegue completo en sus PCs (nivel 1 → 2 → 3 → victoria) y reporte.
- Decidir el nombre de la compañía y del producto. Hoy son `DefaultCompany` y
  `TurnoNocturnoUTEZ`: así se llaman la ventana, la carpeta del log y la llave del registro.
  Cambiarlos borra la partida guardada de quien ya jugó.
- Subir la versión a `1.0.0` para la entrega.
