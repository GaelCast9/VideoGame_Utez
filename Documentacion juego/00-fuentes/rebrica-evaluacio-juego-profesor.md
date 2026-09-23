# I. Rúbrica de Evaluación Integradora

!ChatGPT Image 3 sept 2026, 03_56_07 p.m..png

**Puntaje total: 100 puntos**

El estudiante podrá desarrollar un videojuego **2D o 3D**.

- **70 puntos corresponden a criterios generales**, aplicables a ambos tipos de videojuego.
- **30 puntos corresponden a criterios específicos**, dependiendo de si el proyecto es 2D o 3D.

Para asignar puntuación parcial a un criterio:

| Cumplimiento | Porcentaje del valor |
| --- | --- |
| Funciona correctamente y está bien implementado | 100% |
| Funciona, pero presenta detalles o errores menores | 75% |
| Funciona parcialmente | 50% |
| Está implementado, pero no funciona correctamente | 25% |
| No está implementado | 0% |

---

# A. Criterios generales — 70 puntos

Estos criterios aplican tanto para videojuegos 2D como 3D.

| Rubro | Criterio | Puntos |
| --- | --- | --- |
| **Gameplay principal** | El juego cuenta con un objetivo claro y una mecánica principal completamente funcional. | 5 |
|  | Existe un ciclo de gameplay identificable: acción → consecuencia → progreso/recompensa. | 5 |
|  | Las principales mecánicas descritas en el GDD fueron implementadas. | 5 |
| **Controles** | Los controles responden correctamente al input del jugador. | 3 |
|  | La velocidad y sensibilidad del movimiento permiten jugar cómodamente. | 2 |
|  | El movimiento se encuentra correctamente normalizado respecto al tiempo (`deltaTime` o equivalente). | 3 |
| **Sistemas de juego** | Se cuenta con algún sistema de vida, puntuación, recursos, tiempo, objetivos o equivalente. | 3 |
|  | Los valores reaccionan correctamente a las acciones realizadas durante el juego. | 3 |
|  | Los valores cuentan con límites y validaciones adecuadas. | 2 |
|  | Existen condiciones claras de victoria y derrota. | 2 |
| **Nivel y progresión** | Existe por lo menos 3 niveleles/escenario s completamente jugables de inicio a fin. | 3 |
|  | El juego presenta progresión, incremento de dificultad o evolución durante la partida. | 3 |
|  | Existe un segundo nivel, escenario, fase, ronda o equivalente que modifique la experiencia de juego. | 2 |
| **UI / HUD** | Se muestra correctamente la información necesaria para jugar. | 2 |
|  | El HUD responde dinámicamente al estado del juego. | 2 |
|  | Los elementos son legibles, están correctamente distribuidos y no interfieren con el gameplay. | 1 |
|  | La interfaz mantiene coherencia con la dirección artística del juego. | 2 |
| **Menús y flujo** | El juego cuenta con menú principal funcional. | 2 |
|  | El juego cuenta con menú de pausa funcional. | 2 |
|  | Es posible iniciar, pausar, continuar, reiniciar y finalizar correctamente una partida según corresponda. | 2 |
|  | Existe una pantalla o estado de victoria / derrota / finalización. | 2 |
| **Enemigos / obstáculos / IA** | El juego presenta algún desafío mediante enemigos, obstáculos, puzzles, tiempo u otro sistema equivalente. | 2 |
|  | Existe comportamiento automático o lógica propia en enemigos/objetos cuando el género lo requiere. | 3 |
| **Audio y feedback** | El juego cuenta con efectos de sonido relacionados con acciones importantes. | 2 |
|  | Cuenta con música o ambientación sonora acorde al juego. | 1 |
|  | Existen elementos de feedback visual, sonoro o de animación que permiten identificar acciones importantes. | 2 |
| **Build y estabilidad** | El videojuego se entrega como ejecutable/build funcional. | 3 |
|  | Es posible comenzar y terminar una partida sin errores que impidan continuar. | 2 |
|  | No se presentan errores graves, cierres inesperados o comportamientos que rompan el juego. | 2 |
| **Defensa individual** | El integrante demuestra conocer el código y las decisiones técnicas del proyecto al responder preguntas. | 5 |
| **TOTAL GENERAL** |  | **70** |

---

# B1. Criterios específicos — Videojuego 2D — 30 puntos

Al existir menor complejidad espacial y de renderizado que normalmente en un proyecto 3D académico, se espera **mayor nivel de acabado, animación, diseño y aprovechamiento de las herramientas 2D**.

| Rubro | Criterio | Puntos |
| --- | --- | --- |
| **Movimiento y físicas 2D** | Los colliders, triggers y físicas 2D están correctamente configurados. | 3 |
|  | El personaje interactúa correctamente con plataformas, paredes, enemigos y objetos. | 3 |
| **Animación** | El personaje cuenta con diferentes animaciones según sus acciones. | 3 |
|  | Las transiciones entre estados de animación son correctas y coherentes. | 2 |
| **Diseño visual 2D** | Existe coherencia visual entre personajes, escenarios, objetos y UI. | 3 |
|  | Sprites, tiles y elementos gráficos presentan una escala y resolución adecuada. | 2 |
| **Diseño de escenario** | El escenario aprovecha correctamente herramientas como Tilemaps, grids o sistemas equivalentes cuando sean aplicables. | 3 |
|  | Existe una composición visual y jugable intencional del nivel; no se limita a colocar elementos de manera arbitraria. | 3 |
| **Capas y profundidad** | Los elementos se dibujan correctamente mediante layers, sorting layers, Z-index o equivalente. | 2 |
|  | Se utilizan técnicas de profundidad visual cuando son pertinentes: parallax, foreground/background, partículas, iluminación 2D, etc. | 2 |
| **Cámara 2D** | La cámara sigue correctamente al jugador o presenta el comportamiento adecuado para el género. | 2 |
|  | Los límites, encuadre y movimiento de cámara permiten visualizar correctamente el área jugable. | 2 |
| **Buena experiencia** | Se incorporan partículas, animaciones, transiciones, efectos visuales u otros detalles que mejoran la sensación del juego. | 2 |
| **TOTAL ESPECÍFICO 2D** |  | **30** |

### Total videojuego 2D: **100 puntos**

---

# B2. Criterios específicos — Videojuego 3D — 30 puntos

En un proyecto 3D se considera la dificultad adicional de trabajar con **tres ejes, cámara, iluminación, materiales, navegación, colliders y elementos tridimensionales**.

| Rubro | Criterio | Puntos |
| --- | --- | --- |
| **Movimiento y físicas 3D** | El movimiento funciona correctamente en los tres ejes necesarios para el género. | 3 |
|  | Colliders, Character Controller, Rigidbody o sistema equivalente están correctamente configurados. | 3 |
| **Cámara 3D** | La cámara responde correctamente al movimiento/input y al género del juego. | 3 |
|  | Se evitan problemas graves de cámara como atravesar objetos, perder al jugador o generar ángulos injugables. | 2 |
| **Modelos y animaciones** | Los modelos presentan escala, orientación y posición coherentes dentro del escenario. | 2 |
|  | Los personajes/objetos cuentan con animaciones apropiadas cuando corresponde. | 2 |
|  | Las transiciones entre animaciones son correctas. | 2 |
| **Materiales e iluminación** | Los objetos cuentan con materiales/texturas correctamente configurados. | 2 |
|  | Existe iluminación intencional y acorde con la ambientación del nivel. | 3 |
| **Diseño del escenario 3D** | El escenario aprovecha correctamente el espacio tridimensional. | 3 |
|  | El escenario cuenta con límites, obstáculos y elementos que guían al jugador correctamente. | 2 |
| **IA / Navegación** | Los enemigos u objetos autónomos pueden desplazarse correctamente por el espacio mediante NavMesh, navegación propia o sistema equivalente cuando aplique. | 3 |
| **Optimización y estabilidad** | No existen problemas evidentes causados por exceso de objetos, luces, físicas, partículas o elementos 3D. | 2 |
| **TOTAL ESPECÍFICO 3D** |  | **30** |

### Total videojuego 3D: **100 puntos**

---

# Condiciones mínimas para aprobar el proyecto

Independientemente del puntaje acumulado, el videojuego deberá cumplir las siguientes condiciones:

1. **Debe entregarse un build ejecutable y funcional.**
2. **Debe existir gameplay real:** no será suficiente presentar únicamente escenarios, personajes o menús.
3. **Debe poder iniciarse una partida y llegar a una condición de victoria, derrota o finalización.**
4. **Las mecánicas principales declaradas como obligatorias en el GDD deben estar implementadas.**
5. **No deberá presentarse un error crítico que impida continuar la demostración.**
6. **Los integrantes deberán demostrar conocimiento sobre el desarrollo del proyecto.**

El incumplimiento de alguno de estos puntos podrá impedir que el proyecto alcance la calificación mínima aprobatoria, independientemente de los elementos estéticos o adicionales implementados.

---

<aside>
📌

# Consideración Importante

Del **60%** que equivale el saber en la tercera unidad el **30%** será por la integradora, el restante **30%** será en base a las 3 preguntas individuales de modo que cada una de ellas valdrá un **10%** individual.

</aside>

---

# Elementos adicionales / sobresalientes

Una vez cubiertos correctamente los requisitos anteriores, podrán considerarse como elementos que distingan un proyecto sobresaliente:

- Configuración de controles.
- Soporte para gamepad.
- Opciones gráficas o de audio.
- Sistema avanzado de diálogos.
- Inventario.
- Árbol de habilidades.
- Procedural generation.
- IA avanzada.
- Boss fights con diferentes fases.
- Cinemáticas.
- Shader programming.
- Sistema avanzado de partículas.
- Multiplayer.
- Localización / múltiples idiomas.
- Accesibilidad.
- Tutorial integrado.
- Sistema de logros.
- Diseño adaptativo de dificultad.

Estos elementos **no compensan la ausencia de las mecánicas fundamentales** del videojuego.