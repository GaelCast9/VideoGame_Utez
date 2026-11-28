# Checklist de la rúbrica — dónde se cumple cada punto (2026-11-22)

Rúbrica: `00-fuentes/rebrica-evaluacio-juego-profesor.md`. El juego es **3D**: cuentan los 70
puntos generales y los 30 específicos de 3D.

Escala de la rúbrica: 100 % funciona bien · 75 % con detalles menores · 50 % parcial ·
25 % no funciona · 0 % no está. La columna **Estimado** es nuestra lectura honesta de hoy; la
columna **Mostrar** dice qué enseñar en la demostración para que el profesor lo vea.

## Condiciones mínimas para aprobar

| # | Condición | Estado |
| --- | --- | --- |
| 1 | Build ejecutable y funcional | ✅ 2026-11-22: `Builds/Windows/TurnoNocturnoUTEZ.exe` (`02-tecnico/30-build-exe.md`); falta que el equipo lo juegue en sus PCs |
| 2 | Gameplay real | ✅ Docencia 4, el apagón, la explanada y cuatro edificios, cada uno con objetivo, amenaza y objetos |
| 3 | Iniciar y llegar a victoria, derrota o finalización | ✅ Menú → nivel 1 → 2 → la explanada → los cuatro edificios → portón → "ESCAPASTE"; derrota "TE ENCONTRÓ" |
| 4 | Mecánicas obligatorias del GDD implementadas | ✅ Las del GDD definitivo (las de la v2.0 que no se hicieron están marcadas ahí) |
| 5 | Sin error crítico en la demostración | ✅ en el editor y en el `.exe`: el menú y los tres niveles abren sin excepciones. Falta una partida completa en el `.exe` |
| 6 | Los integrantes conocen el proyecto | Estudiar `03-guia-defensa.md` |

## A. Criterios generales (70)

| Rubro | Criterio | Pts | Estimado | Evidencia | Mostrar |
| --- | --- | --- | --- | --- | --- |
| Gameplay | Objetivo claro y mecánica principal funcional | 5 | 100 % | Introducción de cada nivel con el objetivo (`Prologo`); objetivo siempre arriba a la izquierda (`GuiaNivel`); mapa con el objetivo (`MapaNivel`); salida que avisa qué falta (`LevelCompleteTrigger`) | Empezar una partida nueva; abrir el mapa con M; llegar a la salida sin el objeto |
| | Ciclo acción → consecuencia → progreso | 5 | 100 % | Ruido → la entidad investiga; te ve → te persigue; te escondes donde no te vio → te pierde; objeto → salida → siguiente nivel | Lanzar una lata y ver a la entidad ir |
| | Mecánicas del GDD implementadas | 5 | 100 % | GDD definitivo §5 (cada mecánica con su doc) | — |
| Controles | Responden al input | 3 | 100 % | Input System (`PlayerMotor`, `PlayerLook`, `Interactor`) | — |
| | Velocidad y sensibilidad cómodas | 2 | 100 % | Caminar 3.5, correr 6; **sensibilidad del mouse (0.3×–3×) e invertir Y** en Opciones (`PlayerLook`, `OpcionesMouse`) | Opciones → mover la sensibilidad |
| | Movimiento normalizado con `deltaTime` | 3 | 100 % | `PlayerMotor.cs:128` (`Move(move * Time.deltaTime)`), gravedad `:136`, estamina `:121`, batería `FlashlightController.cs:182` | Enseñar el código |
| Sistemas | Vida, recursos, tiempo u objetivos | 3 | 100 % | Batería, estamina, inventario, objetivos | HUD |
| | Los valores reaccionan a las acciones | 3 | 100 % | Correr gasta estamina, la linterna gasta batería, recoger llena | — |
| | Límites y validaciones | 2 | 100 % | `Mathf.Clamp` en estamina, batería e inventario (`Inventory.cs:135`); la batería llena no se recoge | Recoger una batería con la linterna llena |
| | Condiciones claras de victoria y derrota | 2 | 100 % | Portón (`ExitGate`), atrapada (`AtrapadaJugador`, `GameOverDirector`) | — |
| Nivel y progresión | 3 niveles jugables de inicio a fin | 3 | 100 % | Level_01, Level_02 y la explanada (Level_03), más 4 edificios: Docencia 3, Auditorio, CEDIM, Poolrooms (`34-explanada-lobby.md`) | Recorrido completo; las puertas de la explanada |
| | Progresión o incremento de dificultad | 3 | 100 % | Fácil → Media → Difícil por nivel (`LevelBootstrap` + perfiles); la explanada abre edificios según lo evacuado (CEDIM tras Docencia 3, Poolrooms con 2) y el portón pide los 4 | Comparar la persecución del nivel 1 con la del 3 |
| | Un segundo nivel que modifique la experiencia | 2 | 100 % | Nivel 2: el mismo edificio en apagón; nivel 3: exterior abierto | — |
| UI / HUD | Muestra lo necesario | 2 | 100 % | Avisos de interacción, batería, estamina, barra rápida | — |
| | Responde al estado del juego | 2 | 100 % | HUD mínimo que aparece cuando hace falta; batería que late cuando queda poca; el objetivo cambia solo ("NUEVO OBJETIVO") al recoger la llave o el fusible; los objetos recogibles brillan | Gastar la linterna; recoger la llave |
| | Legible y sin estorbar | 1 | 100 % | Sin barras fijas; texto con sombra | — |
| | Coherente con la dirección artística | 2 | 100 % | Tema propio (`TemaUI`): vino UTEZ, máquina de escribir | Menú principal |
| Menús y flujo | Menú principal | 2 | 100 % | `MainMenu` con el pasillo de fondo | — |
| | Menú de pausa | 2 | 100 % | `Esc`: continuar, guardar, reiniciar, opciones, menú | — |
| | Iniciar, pausar, continuar, reiniciar, finalizar | 2 | 100 % | Todo desde los menús; Continuar carga el guardado | — |
| | Pantalla de victoria / derrota / fin | 2 | 100 % | "ESCAPASTE", "TE ENCONTRÓ", tarjeta de capítulo | — |
| Enemigos / IA | Desafío | 2 | 100 % | La entidad | — |
| | Comportamiento automático propio | 3 | 100 % | FSM de cinco estados (`EnemyBrain`) | Que te persiga y te busque en los casilleros |
| Audio y feedback | Efectos de sonido de acciones importantes | 2 | 100 % | Puertas, casilleros, linterna, recoger, lanzar, tablero, portón | — |
| | Música o ambientación | 1 | 100 % | Ambiente de terror, música de persecución | — |
| | Feedback visual, sonoro o de animación | 2 | 100 % | Avistamiento, lámparas que enloquecen cerca de la entidad, postura por estado | — |
| Build y estabilidad | Ejecutable funcional | 3 | 100 % | `TurnoNocturnoUTEZ.exe`, Windows 64, 282 MB (`30-build-exe.md`) | Abrir el `.exe` (no el editor) |
| | Comenzar y terminar sin errores que impidan seguir | 2 | 100 % en editor | Revisado nivel por nivel (`29-balance-y-revision.md`); en el `.exe` cada nivel abre limpio | Una partida completa en el `.exe` |
| | Sin errores graves ni cierres | 2 | 100 % en editor | El cierre del editor (GPU Resident Drawer) se arregló; el `.exe` no muestra excepciones en el `Player.log` | Que el equipo lo juegue en sus PCs |
| Defensa | Conocer el código y las decisiones | 5 | Depende de cada uno | `03-guia-defensa.md` | — |

## B2. Criterios específicos 3D (30)

| Rubro | Criterio | Pts | Estimado | Evidencia | Mostrar |
| --- | --- | --- | --- | --- | --- |
| Movimiento y físicas | Movimiento en los ejes necesarios | 3 | 100 % | Caminar, agacharse, gravedad, escalera, rampas | Subir a la planta alta |
| | Colliders, CharacterController, Rigidbody bien configurados | 3 | 100 % | `CharacterController` del jugador; MeshCollider en el escenario; triggers en salidas; Rigidbody en los objetos lanzados y cinemático en el portón | — |
| Cámara | Responde al input y al género | 3 | 100 % | Primera persona con mano que se mece; cámara de la atrapada | — |
| | Sin atravesar objetos ni ángulos injugables | 2 | 100 % | Cámara dentro de la cápsula del jugador; en los escondites, dentro del casillero | — |
| Modelos y animaciones | Escala, orientación y posición coherentes | 2 | 100 % | Todo en metros desde Blender; el exterior cuadra con el interior (error 0.000 m) | — |
| | Animaciones apropiadas | 2 | 100 % | Entidad con IK y postura por estado; mano en primera persona; puertas; carretes | La entidad persiguiendo |
| | Transiciones correctas | 2 | 100 % | Pesos que entran y salen suave entre estados (`CriaturaProcedural`) | — |
| Materiales e iluminación | Materiales y texturas bien configurados | 2 | 100 % | Texturas horneadas desde Blender; tema de terror; mosaicos del exterior | — |
| | Iluminación intencional | 3 | 100 % | Lámparas que fallan, apagón con luces de emergencia, luna y farolas, niebla volumétrica | Nivel 2 |
| Escenario 3D | Aprovecha el espacio tridimensional | 3 | 100 % | Dos plantas con escalera; desnivel del jardín al estacionamiento | — |
| | Límites, obstáculos y guía al jugador | 2 | 100 % | Cerca y paredes invisibles probadas en 10 puntos; LED del gabinete que guía | — |
| IA / navegación | Desplazamiento con NavMesh | 3 | 100 % | NavMesh con salas, escalera y exterior; abre puertas | Que suba por la escalera tras el jugador |
| Optimización | Sin problemas por exceso de objetos o luces | 2 | 100 % | 5 niveles de gráficos, occlusion culling, gestor de sombras, carga de salas; nivel 3 a 146 draw calls | Opciones → Gráficos |

## Elementos sobresalientes que ya tiene

Opciones gráficas y de audio · configuración de controles · soporte de control · tutorial integrado ·
inventario · IA con
búsqueda de escondites · dificultad que sube por nivel · shader programming (niebla volumétrica,
deterioro) · animación procedural.

**Configuración de controles:** sensibilidad del mouse e invertir el eje Y ✅.

**Tutorial integrado** ✅: introducción con el contexto, el objetivo y los controles (`Prologo`);
consejos de una vez en el nivel 1, cuando hacen falta (`TutorialInicial`); objetivo siempre en
pantalla con pistas si te pierdes (`GuiaNivel`); mapa del edificio (`MapaNivel`); "Cómo jugar" en
la pausa y el menú. Detalle en `02-tecnico/31-guia-del-jugador.md`.

**Soporte de control** ✅ (`Mando`): en el juego y las pantallas finales; los botones de los menús siguen con mouse.

## Guion sugerido para la demostración (8–10 min)

1. **Menú principal** (30 s): la identidad visual; los FPS arriba a la derecha; Opciones → Gráficos
   (los 5 niveles).
2. **Nivel 1** (3 min): Nueva partida → la introducción (contexto, objetivo, controles); el
   objetivo arriba a la izquierda; abrir el mapa con M; los objetos que brillan; moverse, correr y agacharse; la linterna; recoger y lanzar una lata para
   distraer; esconderse en un casillero mientras la entidad busca; subir por la llave; salir por el EXIT →
   tarjeta de capítulo.
3. **Nivel 2** (2 min): el apagón; el fusible en la bodega; la entidad abriendo una puerta de golpe.
4. **Nivel 3** (2 min): el estacionamiento; el LED del gabinete; poner el fusible (se prende el
   estacionamiento, gira la baliza); cruzar el portón → "ESCAPASTE".
5. **Derrota** (30 s): dejarse atrapar para mostrar la atrapada y "TE ENCONTRÓ".
6. **Pausa** (20 s): objetivos, guardar, reiniciar.

Consejo: tener un guardado listo al inicio de cada nivel por si el tiempo se acaba.
