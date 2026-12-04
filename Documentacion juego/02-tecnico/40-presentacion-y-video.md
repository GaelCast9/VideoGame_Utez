# Modo presentación y el video del juego (2026-12-03)

Para la exposición hace falta un video que presente el juego: el nombre, de qué va, quién lo hizo
y cómo se juega cada nivel. En vez de grabar partidas a mano, el juego se presenta solo.
`Presentacion.cs` pasa por todos los niveles con tarjetas y rótulos, y camina por el jugador
usando los mismos sistemas del juego. Unity Recorder lo graba a un MP4.

## Qué sale en el video (unos 5 minutos)

| Tramo | Qué se ve |
| --- | --- |
| Intro | El pasillo de Docencia 4, "Viernes · fin de cuatrimestre · 23:47", el título, el equipo, de qué va y los controles |
| Nivel 1, Docencia 4 | El Espectro viene por el pasillo; Elías se esconde en un casillero, sube a la planta alta, toma la llave y abre el mapa |
| Nivel 2, Apagón | Luces de emergencia; recoge una lata y la lanza (la cámara sigue la lata y luego al Espectro que va al ruido); corre al fusible |
| Nivel 3, la explanada | El tablero de evacuación y las puertas: blanca (Docencia 3 evacuado), verde (CEDIM, Auditorio) y roja (Biblioteca); el mapa |
| Docencia 3 | El Vigilante: quieto mientras lo miras, más cerca cada vez que le das la espalda |
| Auditorio | Agachado hasta una pieza (1/3), el Espectro en la cancha, la segunda pieza |
| CEDIM | El parte de vigilancia y el Operador, que se detiene donde no hay corriente |
| Biblioteca | El Velador a oscuras (no te ve); se prende la linterna y va por ti; una lámpara de emergencia |
| Poolrooms | La Araña baja del techo por Elías; una válvula |
| Final | Los 5 edificios evacuados, el fusible, el gabinete y el portón: *ESCAPASTE* |
| Créditos | El equipo y la página para descargarlo |

Cada nivel tiene una tarjeta con su objetivo y quién lo hizo. Cada monstruo sale en cuadro con
su **ficha** (abajo a la izquierda: "ENEMIGO", su nombre y cómo caza): el Espectro, el Vigilante,
el Operador, el Velador y la Araña. Los créditos son los de la página
(`index.html`); el equipo va por apellido.

## Cómo se graba

1. Abrir el proyecto en Unity. La primera vez, Unity baja el paquete **Recorder**
   (`com.unity.recorder`, en `Packages/manifest.json`).
2. `Tools → TurnoNocturno → Presentación → Grabar el video (1080p, MP4)`.
3. Esperar a que termine: el Play se detiene solo. Tarda lo que dura el video.
4. El archivo queda en `TurnoNocturnoUTEZ/Builds/Video/TurnoNocturnoUTEZ_Presentacion.mp4`
   (1920 × 1080, 30 cuadros, H.264 con el audio del juego). `Builds/` no va al repo.

`Presentación → Verla sin grabar` corre lo mismo sin grabar. Recorder fija el paso del tiempo,
así que el video sale parejo aunque el editor vaya lento.

En el `.exe` también corre: `TurnoNocturnoUTEZ.exe -presentacion`. Para empezar en un tramo:
`-presentacion-desde explanada` (`intro`, `nivel1`, `nivel2`, `explanada`, `docencia3`,
`auditorio`, `cedim`, `biblioteca`, `poolrooms`, `final`, `creditos`). Al terminar vuelve al menú.

## Qué cambia en el juego mientras corre

- **Nadie pierde.** `GameOverDirector.TriggerGameOver` no hace nada y el Espectro (`EnemyBrain`)
  no atrapa: vuelve a su ronda.
- **No se guarda.** `SaveSystem.SaveCheckpoint` no toca la partida de nadie.
- **El jugador lo mueve el guion.** `PlayerMotor.Guion` le da la velocidad. Los pasos, las manos,
  la estamina y el ruido que oyen los monstruos funcionan igual que al jugar. `PlayerLook` se apaga
  y el guion gira la cámara.
- Se ocultan los FPS, el letrero del nivel y los consejos del tutorial (los rótulos ya explican).
- **El audio se oye completo**: ambiente, pasos, latido, la voz de cada monstruo y la música de
  persecución. No hay música encima. El volumen general va al 100 % y `VolumenPresentacion` (en el
  AudioListener) le sube 10 dB a la mezcla con un limitador. El juego está mezclado para
  audífonos (unos −28 LUFS). En el video queda cerca de −18 LUFS, que se oye bien en una bocina de
  salón, y los rugidos no saturan. Al jugar normalmente no cambia nada.
- Dos ganchos públicos nuevos: `MapaNivel.Alternar()` (como la tecla M) y
  `DistractorThrower.Lanzar()` (como el clic derecho).

## Si alguien cambia un nivel

El guion usa los objetos por tipo (`ItemPickup`, `HideSpot`, `MisionAuditorio`,
`LamparaEmergencia`, `PoolValve`, `CedimEstacion`, `BuildingPortalDoor`…) y toma el más cercano a
la posición que tenían el 2026-12-03. Si se mueve un objetivo, se ajusta su tramo en
`Presentacion.cs` (un método por nivel: `Nivel1()`, `Explanada()`, `Biblioteca()`…). Caminar va
por la NavMesh. Si algo que no está en la NavMesh tapa el camino, el jugador se despega de lado y,
si sigue atorado, brinca a la siguiente esquina. En la consola sale
`[Presentacion] Atorado cerca de …`.

Para probar un solo tramo desde código:
`Dev_GrabarPresentacion.Empezar(false, "biblioteca")`.
