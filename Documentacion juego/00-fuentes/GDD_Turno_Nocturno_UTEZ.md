# GAME DESIGN DOCUMENT (GDD)

# TURNO NOCTURNO: UTEZ

**Versión:** 2.0  
**Proyecto:** Integrador (10mo Cuatrimestre)  
**Institución:** Universidad Tecnológica del Estado de Morelos (UTEZ)  
**Plataforma:** Windows (PC)  
**Motor:** Unity  
**Modelado 3D:** Blender  
**Equipo:** Mesino Escobar Diego Adir, Brito Vega Victor Javier, Rosales García Josue Manuel, Casarrubias Alemán José Eduardo, Castañeda Beltrán Gael, Garduño Cruz Sergio Jhoel
**Duración objetivo del MVP:** 30 - 45 minutos

---

# 1. Información general

| Elemento                 | Descripción                                                                                                                                                                                                                                                          |
| :----------------------- | :------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| **Nombre del juego**     | **Turno Nocturno: UTEZ** (Título provisional)                                                                                                                                                                                                                        |
| **Concepto / Pitch**     | Un videojuego de terror psicológico y supervivencia en primera persona donde un estudiante atrapado en el campus de la UTEZ de noche debe usar el sigilo y la exploración para escapar de una entidad con IA adaptativa que aprende de sus movimientos y escondites. |
| **Género**               | Terror, Supervivencia, Sigilo, Puzzle.                                                                                                                                                                                                                               |
| **Subgénero**            | Horror de supervivencia / Escape Room interactivo.                                                                                                                                                                                                                   |
| **Plataformas objetivo** | Windows (PC).                                                                                                                                                                                                                                                        |
| **Audiencia objetivo**   | Mayores de 15 años. Estudiantes universitarios y jugadores interesados en terror de persecución (_Alien: Isolation_, _Amnesia_). No requiere experiencia hardcore.                                                                                                   |
| **Clasificación ESRB**   | T (Teen) - Tensión, sustos y violencia implícita (Game Over).                                                                                                                                                                                                        |
| **Tipo de arte**         | 3D Estilizado (Low-poly / PSX Style) con iluminación realista (Unity y Blender) para optimizar tiempos de desarrollo y otorgar una atmósfera retro-oscura.                                                                                                           |

---

# 2. Visión del juego

### Concepto principal

El jugador interpreta a un estudiante que se quedó dormido en los laboratorios de la universidad. Al despertar, el campus está cerrado y a oscuras. Principalmente, el jugador explorará los edificios buscando llaves, tarjetas de acceso y herramientas para desbloquear la salida, todo mientras se esconde de un enemigo letal.

Lo que hace diferente al juego es la **IA adaptativa**: el enemigo no tiene una ruta fija, sino que escucha ruidos, investiga luces y recuerda en qué tipo de lugares suele esconderse el jugador.

### Pilares de diseño

1. **Vulnerabilidad absoluta:** El jugador no puede atacar, solo esconderse o huir.
2. **Progresión por descubrimiento:** Exploración tipo laberinto donde los objetos abren nuevas rutas.
3. **El gato y el ratón:** La IA escala en inteligencia según el progreso del jugador.
4. **Alcance controlado:** Priorizar mecánicas pulidas sobre un mapa gigante (MVP realista de 4 meses).

---

# 3. Experiencia de juego

### Emociones que busca transmitir

- **Tensión constante:** Miedo a ser descubierto en cualquier pasillo.
- **Aislamiento y paranoia:** Sentimiento de vulnerabilidad al estar solo de noche en un lugar familiar (el campus UTEZ) distorsionado por la oscuridad.
- **Alivio y triunfo:** Satisfacción al encontrar un objeto clave o resolver un puzzle justo antes de ser atrapado.

---

# 4. Gameplay

### Bucle de juego principal (Core Loop)

```mermaid
flowchart TD
    A[Explorar Edificios / Pasillos] --> B{¿Detectado por la IA?}
    B -- Sí --> C[Huir / Esconderse en Lockers o Aulas]
    C --> B
    B -- No --> D[Encontrar Clave / Tarjeta / fusible]
    D --> E[Desbloquear Nueva Área / Restaurar Energía]
    E --> F{¿Es la Puerta de Salida?}
    F -- No --> A
    F -- Sí --> G[¡Escapar! - Victoria]
```

---

# 5. Mecánicas

- **Movimiento en 1ª Persona:** Caminar, correr (consume estamina) y agacharse (reduce ruido y visibilidad).
- **Gestión de Iluminación:** Linterna con batería limitada. Apagarla evita ser detectado a distancia, pero dificulta la navegación en la oscuridad.
- **Sistema de Sigilo y Escondite:** Entrar en casilleros (lockers), ocultarse bajo escritorios o cerrar puertas tras de sí.
- **Interacción e Inventario:** Recoger llaves, tarjetas de acceso y fusibles. Interactuar con paneles eléctricos y cerraduras electrónicas.
- **Distracción:** Lanzar objetos (como latas o tizas) para crear un punto de ruido y desviar a la IA de patrullaje.

---

# 6. Condiciones de victoria y derrota

| Condición               | Descripción                                                                                                                            |
| :---------------------- | :------------------------------------------------------------------------------------------------------------------------------------- |
| **Victoria**            | Encontrar la tarjeta máster o reparar la energía del Portón Principal de la UTEZ y cruzar la salida.                                   |
| **Derrota (Game Over)** | Ser alcanzado/atrapado por la entidad enemiga. Activa una animación de susto (jumpscare) y regresa al menú o último punto de guardado. |

---

# 7. Progresión

La progresión no se basa en subir de nivel ni en estadísticas, sino en la **apertura del mapa** mediante niveles de seguridad:

1. **Acceso Nivel 1 (Físico):** Llaves tradicionales de metal que abren aulas básicas y talleres.
2. **Acceso Nivel 2 (Electrónico):** Tarjetas de profesores que desbloquean laboratorios y oficinas administrativas.
3. **Acceso Nivel 3 (Infraestructura):** Fusibles y códigos de seguridad para reactivar la subestación eléctrica y abrir la salida principal.

---

# 8. Historia y narrativa

### Sinopsis

Es final de cuatrimestre en la UTEZ. Elías se queda desvelado en el laboratorio trabajando en su proyecto integrador. Al despertar cerca de la medianoche, se encuentra envuelto en una oscuridad total. Todas las salidas están cerradas con candado y tarjetas electrónicas sin energía. Mientras busca una forma de salir, descubre que una extraña entidad distorsionada ronda los pasillos del edificio.

### Lore / Elementos ambientales

- Notas dejadas por guardias de seguridad sobre fallos eléctricos sospechosos.
- Mensajes en pizarrones de aulas sobre proyectos escolares abandonados a toda prisa.
- Audio ambiental distorsionado y anuncios institucionales antiguos por el sistema de altavoces.

---

# 9. Mundo del juego

### Ambientación y atmósfera

El juego transcurre en una versión nocturna y desierta del campus universitario UTEZ:

- Pasillos largos con ecos.
- Aulas con bancos ordenados e iluminación parpadeante.
- Edificios de laboratorios de cómputo y electrónica.
- Áreas exteriores oscuras conectadas por techos de lámina y jardines centrales.

---

# 10. Diseño de niveles

### Estructura del mapa (1er Piso / Edificio MVP)

- **Zona de Inicio:** Laboratorio de Cómputo (Zona segura inicial).
- **Zona Central:** Pasillo principal y recepción (Área de patrulla del enemigo).
- **Zonas Secundarias:** Aulas A1-A4 (Contienen objetos clave y casilleros para esconderse).
- **Zona de Rompecabezas:** Cuarto de máquinas / Subestación (Requiere fusible).
- **Zona de Meta:** Portón de Salida Principal.

---

# 11. Personajes

### Protagonista

- **Nombre:** Elías (Estudiante de Ingeniería UTEZ).
- **Atributos:** Humano común, sin habilidades de combate. Puede cansarse al correr.

---

# 12. Enemigos

### La Entidad ("El Espectro del Campus")

- **Apariencia:** Silueta humanoide alta, desproporcionada y distorsionada estilo sombra o fallo digital.
- **Comportamiento:**
  - Patrulla pasillos en búsqueda del jugador.
  - Reacciona a ruidos (pasos rápidos, puertas al cerrarse, objetos lanzados).
  - Investigará la luz de la linterna si se apunta en su línea de visión.

---

# 13. Jefes

**No aplica.** No hay combates con jefes directos. La entidad enemiga es invencible y el desafío consiste en evadirla mientras se resuelven los puzzles del mapa.

---

# 14. Controles

| Acción                           | Teclado + Mouse (PC)          |
| :------------------------------- | :---------------------------- |
| **Movimiento**                   | `W`, `A`, `S`, `D`            |
| **Mirar / Cámara**               | Mover Mouse                   |
| **Correr**                       | `Shift Izquierdo` (mantenido) |
| **Agacharse**                    | `Ctrl Izquierdo` / `C`        |
| **Interactuar / Recoger**        | `E`                           |
| **Linterna (Encender / Apagar)** | `F`                           |
| **Lanzar Distractor**            | `Clic Derecho`                |
| **Pausa / Menú**                 | `ESC`                         |

---

# 15. Cámara

- **Perspectiva:** Primera persona (FPS).
- **Campo de visión (FOV):** 75° - 85° para mantener una sensación inmersiva y claustrofóbica.
- **Efectos de cámara:** Balanceo ligero al caminar/correr (Head Bobbing) y vibración/desenfoque al estar cerca del enemigo o con baja estamina.

---

# 16. UI, HUD y GUI

- **HUD Minimalista (In-game):** Sin barras permanentes en pantalla.
  - Pequeña retícula / punto central para interactuar.
  - Parpadeo o viñeta en los bordes de la pantalla para indicar cansancio/estamina baja.
  - Indicador de batería en el modelo 3D de la linterna.
- **Menús (GUI):**
  - Menú Principal (Jugar, Opciones, Salir).
  - Pantalla de Pause (Continuar, Opciones, Menú Principal).
  - Pantallas de Game Over y Victoria.

---

# 17. Flujo de pantallas

```mermaid
flowchart LR
    A[Menú Principal] --> B[Introducción / Cinemática Corta]
    B --> C[Gameplay - Inicia en Laboratorio]
    C --> D{¿Capturado?}
    D -- Sí --> E[Pantalla Game Over]
    E --> A
    C --> F{¿Escapó?}
    F -- Sí --> G[Pantalla de Victoria / Créditos]
    G --> A
```

---

# 18. Sistema de objetos

| Nombre del Objeto                        | Categoría           | Función / Uso                                              |
| :--------------------------------------- | :------------------ | :--------------------------------------------------------- |
| **Tarjetas de Acceso (Niveles 1, 2, 3)** | Llaves / Progresión | Desbloquean puertas electrónicas correspondientes.         |
| **Llave de Metal de Aulas**              | Llaves / Progresión | Abre aulas específicas para buscar suministros.            |
| **Fusible Industrial**                   | Objeto de Puzzle    | Reactiva la caja de luz para dar energía al portón.        |
| **Baterías**                             | Consumibles         | Recargan la batería de la linterna.                        |
| **Latas / Tizas**                        | Distractores        | Se lanzan para generar ruido y mover a la IA a otro punto. |

---

# 19. Economía del juego

**No aplica.** Para mantener un alcance realista en el MVP de 4 meses, no hay monedas, tiendas, sistemas de comercio ni puntos de experiencia.

---

# 20. Sistema de dificultad

La dificultad es dinámica y escala orgánicamente con el progreso del jugador:

- **Fase Inicial (Fácil):** Enemigo patrulla lento y tarda más en notar ruidos lejanos.
- **Fase Intermedia (Media):** Tras conseguir la 1ra tarjeta de acceso, el enemigo acelera sus patrullas e investiga las puertas abiertas.
- **Fase Final (Alta):** Al colocar el fusible en la subestación, las luces parpadean y la IA patrulla agresivamente la zona del portón de salida.

---

# 21. Inteligencia Artificial

Comportamiento regido por una **Máquina de Estados Finita (FSM)** integrada con el `NavMeshAgent` de Unity:

1. **IDLE / WANDER (Patrulla):** La IA recorre puntos de patrulla (`Waypoints`) predefinidos en el nivel.
2. **INVESTIGATE (Investigación):** Si escucha un ruido (pasos/lanzamiento de objeto) o ve la luz de la linterna, calcula la ruta a esa coordenada y busca en el área por unos segundos.
3. **CHASE (Persecución):** Si su cono de visión (`Raycast`) detecta al jugador, aumenta su velocidad y persigue en línea recta.
4. **SEARCH (Búsqueda adaptativa):** Si pierde de vista al jugador, investigará los casilleros o zonas de escondite más cercanas en lugar de volver inmediatamente a patrullar.

---

# 22. Arte

- **Dirección Visual:** Estilo Low-poly o PSX (texturas pixeladas, geometría limpia) para agilizar el modelado en Blender y garantizar 60 FPS en PC.
- **Iluminación:** Predominio de sombras oscuras, luces de emergencia rojas, brillo de pantallas de computadoras y el haz de luz de la linterna.
- **Escenarios:** Elementos modulares (paredes, marcos de puertas, bancos, pizarras y escritorios).

---

# 23. Audio

- **Música:** Minimalista/Dron ambiental en momentos de exploración. Pasa a ritmos acelerados e intensos únicamente durante las persecuciones (`CHASE`).
- **Efectos de sonido (Cruce de Gameplay):** Sonido de pasos del enemigo para indicar distancia; rechinado de puertas, chispas eléctricas y jadeo del jugador al correr.
- **Voces:** Sin actuaciones de voz. Textos en pantalla e interacciones visuales.

---

# 24. Referencias

| Videojuego                  | Elemento de Referencia Extraído                                                               |
| :-------------------------- | :-------------------------------------------------------------------------------------------- |
| _Alien: Isolation_          | IA adaptativa que investiga ruidos y aprende. Sistema de ocultarse en casilleros.             |
| _Amnesia: The Dark Descent_ | Vulnerabilidad total (sin armas); gestión de luz y tensión en la oscuridad.                   |
| _Resident Evil 2 (Remake)_  | Diseño de mapa interconectado con llaves de colores/tipos e invulnerabilidad del perseguidor. |

---

# 25. Alcance del proyecto (MVP 4 meses)

- **Obligatorio (MVP):**
  - 1 Nivel (1 piso representativo de un edificio de la UTEZ).
  - Movimiento completo del jugador, linterna e inventario.
  - IA enemiga con FSM (Patrulla, Investigar, Perseguir, Atrapar).
  - Sistema de llaves/tarjetas y puertas bloqueadas.
- **Deseable:**
  - Memoria de escondites en la IA.
  - Efectos de sonido ambientales avanzados.
- **Extra / Post-Entrega:**
  - Múltiples pisos o edificios.
  - Apagones de luz provocados por el enemigo.

---

# 26. Sistema de guardado

- **Frecuencia:** Guardado en computadoras designadas como "Terminales de Checkpoint" en aulas seguras.
- **Datos guardados:** Posición del jugador, inventario actual (llaves/tarjetas) y estado de las puertas desbloqueadas.
- **Ranuras:** 1 sola ranura de guardado por sesión (Sobrescribir).

---

# 27. Planeación y cronograma (16 Semanas)

| Semanas         | Actividad Principal                                                         | Responsable Principal  |
| :-------------- | :-------------------------------------------------------------------------- | :--------------------- |
| **Sem 1 - 2**   | Cierre de GDD y Prototipo de Movimiento en Unity (Cubo interactivo).        | Equipo de Programación |
| **Sem 3 - 4**   | IA Básica (NavMesh, Patrol, Chase).                                         | Programador de IA      |
| **Sem 5 - 6**   | Blockout del nivel en Unity (Cajas grises) y Sistema de Puertas.            | Diseñador de Niveles   |
| **Sem 7 - 8**   | Modelado 3D en Blender (Aulas, pasillos, props) y texturizado PSX.          | Equipo de Arte 3D      |
| **Sem 9 - 10**  | Implementación de IA Avanzada (Investigar ruidos y escondites).             | Programador de IA      |
| **Sem 11 - 12** | Integración de Arte, Iluminación, Menús y UI.                               | Equipo General         |
| **Sem 13 - 14** | Diseño de Sonido e Integración de Audio / Testing interno.                  | Equipo General         |
| **Sem 15 - 16** | Corrección de Bugs, Pulido Final y Build ejecutable de presentación (.exe). | Equipo General         |

---

# 28. Riesgos del proyecto y mitigación

| Riesgo Detectado                               | Posible Impacto           | Plan de Mitigación                                                                                   |
| :--------------------------------------------- | :------------------------ | :--------------------------------------------------------------------------------------------------- |
| **IA demasiado compleja se atasca en paredes** | Alto                      | Mantener la FSM simple y diseñar pasillos amplios libres de colisionadores complejos en el NavMesh.  |
| **Querer modelar todo el campus UTEZ**         | Crítico (Falta de tiempo) | Acotar el MVP a una sola sección de un edificio usando piezas modulares reutilizables.               |
| **Iluminación dinámica baja los FPS en PC**    | Medio                     | Hornear (_Bake_) las luces ambientales y dejar únicamente la linterna del jugador como luz dinámica. |

---

# 29. Testing y control de calidad

- **Frecuencia:** Pruebas iterativas cada 2 semanas.
- **Criterios de Evaluación:**
  - **Bugs:** Asegurar que el enemigo no atraviese paredes ni puertas cerradas.
  - **Balance:** Ajustar el cono de visión y el rango auditivo de la IA para garantizar justicia pero tensión.
  - **Usabilidad:** Verificar que el jugador entienda intuitivamente qué tarjeta requiere cada puerta sin necesidad de tutoriales extensos.

---

# 30. Criterios para considerar el juego terminado

El proyecto integrador se considerará **100% Entregable** cuando:

1. El juego inicie desde el Menú Principal, sea jugable de principio a fin y muestre las pantallas de Victoria y Derrota.
2. La IA del enemigo funcione correctamente: patrulle, detecte al jugador, lo persiga y lo atrape (activando el Game Over).
3. El mapa cuente con desarrollo completo de puzzles (búsqueda de llaves/fusibles y apertura de puertas) hasta llegar a la salida.
4. El ejecutable compilado (`.exe`) corra sin cierres inesperados (_crashes_) en Windows.
