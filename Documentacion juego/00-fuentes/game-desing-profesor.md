# I. Game Design Document (GDD)

!ChatGPT Image 3 sept 2026, 03_12_18 p.m..png

El **Game Design Document (GDD)** describe cómo funcionará un videojuego antes y durante su desarrollo. El documento debe permitir que cualquier integrante del equipo pueda entender qué se está construyendo, cómo debe funcionar y cuál es el alcance del proyecto. **En equipos de 5-6 personas.**

---

# 1. Información general

| Elemento | Descripción |
| --- | --- |
| **Nombre del juego** | Nombre provisional o definitivo del videojuego. |
| **Concepto / Pitch** | Describir el videojuego en 1 o 2 oraciones. Ejemplo: *Un roguelike de programación donde el jugador utiliza estructuras de programación como habilidades para superar enemigos y desafíos.* |
| **Género** | FPS, RPG, JRPG, Roguelike, Plataformas, Fighting, Puzzle, Estrategia, etc. |
| **Subgénero** | Metroidvania, Soulslike, Tactical RPG, Hero Shooter, etc. |
| **Plataformas objetivo** | Windows, Web, Android, iOS, Nintendo Switch, etc. |
| **Audiencia objetivo** | Edad aproximada, tipo de jugador y experiencia previa esperada. |
| **Clasificación ESRB** | E, E10+, T, M, etc. |
| **Tipo de arte** | 2D / 3D; realista, estilizado, pixel art, low-poly, vectorial, etc. |

---

# 2. Visión del juego

## Concepto principal

Explicar brevemente:

- ¿De qué trata el juego?
- ¿Qué hará principalmente el jugador?
- ¿Qué hace diferente al juego?
- ¿Por qué alguien querría jugarlo?

## Pilares de diseño

Definir de **3 a 5 características esenciales** que representen al juego.

Ejemplo:

1. Combate rápido.
2. Exploración.
3. Decisiones con consecuencias.
4. Progresión constante.
5. Partidas diferentes entre sí.

Todas las decisiones posteriores deberían respetar estos pilares.

---

# 3. Experiencia de juego

Describir qué quieren que sienta el jugador.

Por ejemplo:

- Tensión.
- Curiosidad.
- Poder.
- Competencia.
- Relajación.
- Miedo.
- Satisfacción.
- Progreso.
- Descubrimiento.

También indicar cómo las mecánicas, música, arte y dificultad ayudarán a provocar dichas emociones.

---

# 4. Gameplay

## Core Gameplay Loop

Describir el ciclo principal de acciones que realizará constantemente el jugador.

Ejemplo:

**Explorar → Encontrar enemigos → Combatir → Obtener recursos → Mejorar personaje → Explorar zonas más difíciles**

Puede representarse mediante un diagrama.

## Acciones del jugador

Lista detallada de las acciones disponibles.

Ejemplo:

- Caminar.
- Correr.
- Saltar.
- Atacar.
- Esquivar.
- Bloquear.
- Interactuar.
- Recoger objetos.
- Utilizar habilidades.
- Hablar con NPC.
- Comprar objetos.

---

# 5. Mecánicas

Describir individualmente las mecánicas principales.

Por cada mecánica indicar:

- Nombre.
- Descripción.
- Cómo se activa.
- Qué efecto produce.
- Restricciones.
- **Cooldown (tiempo de espera para volver a activar la mecánica)**, costo o duración si aplica.
- Interacción con otras mecánicas.

Ejemplo:

### Esquivar

El jugador puede realizar un movimiento rápido en cualquier dirección.

- Activación: Shift.
- Duración: 0.5 segundos.
- Invulnerabilidad: primeros 0.2 segundos.
- Cooldown: 1 segundo.

---

# 6. Condiciones de victoria y derrota

Explicar claramente:

### ¿Cómo gana el jugador?

Ejemplos:

- Derrotando al jefe final.
- Alcanzando cierta puntuación.
- Sobreviviendo determinado tiempo.
- Completando una misión.

### ¿Cómo pierde?

Ejemplos:

- Vida = 0.
- Se termina el tiempo.
- Todos los miembros del equipo son derrotados.
- Un objetivo importante es destruido.

También indicar qué ocurre después de perder.

---

# 7. Progresión

Explicar cómo avanza el jugador durante el juego.

Puede incluir:

- Niveles.
- Experiencia.
- Habilidades.
- Árbol de talentos.
- Nuevas armas.
- Nuevos personajes.
- Nuevos niveles.
- Dificultad creciente.
- Desbloqueables.

Ejemplo:

**Nivel 1 → habilidad básica → nivel 3 → doble salto → nivel 5 → habilidad especial**

---

# 8. Historia y narrativa

## Sinopsis

Resumen general de la historia.

## Contexto

Explicar:

- ¿Dónde ocurre?
- ¿Cuándo ocurre?
- ¿Qué está pasando en el mundo?

## Desarrollo de la historia

Describir cronológicamente los principales acontecimientos.

Ejemplo:

**Inicio → conflicto → desarrollo → clímax → final**

Si existen decisiones del jugador, indicar cómo afectan la historia.

---

# 9. Mundo del juego

Describir el lugar donde ocurre el juego.

Puede incluir:

- Mundo.
- Regiones.
- Ciudades.
- Mazmorras.
- Planetas.
- Biomas.
- Arenas.
- Niveles.

Para cada área puede indicarse:

- Nombre.
- Apariencia.
- Mecánicas especiales.
- Enemigos.
- Objetivos.
- Recursos disponibles.

---

# 10. Diseño de niveles

Explicar cómo estarán estructurados los niveles.

Por ejemplo:

- Cantidad de niveles.
- Duración aproximada.
- Objetivo.
- Obstáculos.
- Enemigos.
- Checkpoints.
- Secretos.
- Jefes.

Es recomendable agregar mapas, bocetos o diagramas.

---

# 11. Personajes

Indicar:

- Número de personajes.
- Personajes jugables.
- NPC.
- Enemigos.
- Jefes.

Para los personajes importantes incluir:

### Nombre

### Rol

Protagonista, antagonista, aliado, comerciante, enemigo, etc.

### Descripción

Personalidad y apariencia.

### Habilidades

Qué puede hacer.

### Motivaciones

Qué busca conseguir.

### Relación con otros personajes

---

# 12. Enemigos

Crear un pequeño catálogo.

Por cada enemigo indicar:

| Elemento | Descripción |
| --- | --- |
| Nombre | Nombre del enemigo |
| Tipo | Básico, élite, mini-jefe, jefe |
| Vida | Cantidad aproximada |
| Ataques | Ataques disponibles |
| Comportamiento | Cómo actúa |
| Debilidad | Cómo puede vencerlo el jugador |
| Recompensa | Qué obtiene el jugador |

---

# 13. Jefes

Además de la información anterior, describir:

- Fases.
- Patrones de ataque.
- Ataques especiales.
- Cambios de comportamiento.
- Condiciones para derrotarlo.

Ejemplo:

**Fase 1 → ataques básicos → 50% de vida → Fase 2 → nuevos ataques → 20% → Fase final**

---

# 14. Controles

Especificar los controles.

Ejemplo:

| Acción | Teclado | Gamepad |
| --- | --- | --- |
| Movimiento | WASD | Stick izquierdo |
| Cámara | Mouse | Stick derecho |
| Saltar | Espacio | A |
| Ataque | Click izquierdo | X |
| Esquivar | Shift | B |
| Interactuar | E | Y |
| Pausa | ESC | Start |

---

# 15. Cámara

Definir cómo funciona la cámara.

Ejemplos:

- Primera persona.
- Tercera persona.
- Cámara lateral.
- Cámara isométrica.
- Cámara fija.
- Cámara libre.

También especificar comportamiento especial:

- Zoom.
- Seguimiento.
- Shake.
- Límites de movimiento.

---

# 16. UI, HUD y GUI

Definir los elementos que aparecerán en pantalla.

Ejemplos:

- Barra de vida.
- Energía.
- Munición.
- Minimapa.
- Inventario.
- Objetivos.
- Habilidades.
- Puntuación.

Agregar bocetos o mockups.

---

# 17. Flujo de pantallas

Realizar un diagrama que muestre cómo navega el jugador por el juego.

Ejemplo:

**Splash Screen**

↓

**Menú principal**

├── Nueva partida

├── Continuar

├── Opciones

└── Salir

↓

**Gameplay**

↓

**Pausa**

↓

**Game Over / Victoria**

---

# 18. Sistema de objetos

Si existen objetos, indicar sus categorías.

Ejemplo:

- Armas.
- Armaduras.
- Consumibles.
- Objetos especiales.
- Llaves.
- Coleccionables.

Para cada objeto importante indicar:

- Nombre.
- Función.
- Rareza.
- Efecto.
- Forma de obtenerlo.

---

# 19. Economía del juego

Si existen monedas o recursos:

- ¿Cómo se consiguen?
- ¿En qué se gastan?
- ¿Existe tienda?
- ¿Cuánto cuestan las cosas?
- ¿Se pueden perder?
- ¿Existe límite?

Ejemplo:

**Derrotar enemigo → monedas → tienda → comprar mejoras → enfrentar enemigos más difíciles.**

---

# 20. Sistema de dificultad

Explicar cómo aumenta la dificultad.

Puede modificarse mediante:

- Más enemigos.
- Enemigos más resistentes.
- Nuevos ataques.
- Menos recursos.
- Menos tiempo.
- Niveles más complejos.

Si existen modos:

- Fácil.
- Normal.
- Difícil.
- Hardcore.

Explicar qué cambia entre ellos.

---

# 21. Inteligencia Artificial

Si existen NPC o enemigos, describir su comportamiento.

Ejemplo:

**Idle → Detecta jugador → Persigue → Ataca → Pierde de vista → Busca → Regresa**

Se recomienda representarlo mediante una máquina de estados.

---

# 22. Arte

Definir la dirección visual.

Incluir referencias de:

- Personajes.
- Escenarios.
- Enemigos.
- UI.
- Iluminación.
- Colores.
- Animaciones.

Puede agregarse un **Moodboard**.

<aside>
📌

Un **moodboard** (o tablero de inspiración) es un **collage visual que reúne imágenes, colores, tipografías, texturas y frases para expresar la idea o el estilo de un proyecto**

</aside>

---

# 23. Audio

Definir:

### Música

- Menú.
- Gameplay.
- Batallas.
- Jefes.
- Victoria.
- Derrota.

### Efectos de sonido

- Ataques.
- Pasos.
- Golpes.
- Menús.
- Objetos.
- Ambiente.

### Voces

Indicar si existirán diálogos hablados o únicamente texto.

---

# 24. Referencias

Indicar juegos que sirvan como inspiración.

Ejemplo:

| Juego | Elemento de referencia |
| --- | --- |
| Hades | Sistema roguelike |
| Hollow Knight | Exploración |
| Celeste | Movimiento |
| Dark Souls | Sistema de combate |

No se trata únicamente de escribir nombres; deben indicar **qué aspecto específico están tomando como referencia**.

---

# 25. Alcance del proyecto

Separar las características en tres categorías.

## Obligatorio — MVP

Lo mínimo que debe tener el videojuego para considerarse terminado.

## Deseable

Características que se implementarán si existe tiempo.

## Extra

Ideas adicionales que podrían implementarse únicamente si el proyecto está adelantado.

Esto evita intentar desarrollar un videojuego demasiado grande.

---

# 26. Sistema de guardado

Indicar:

- ¿Qué información se guarda?
- ¿Cuándo se guarda?
- ¿Existen checkpoints?
- ¿Existe autoguardado?
- ¿Existen diferentes partidas?

---

# 27. Planeación

Realizar un breve cronograma de desarrollo.

Ejemplo:

| Semana | Actividad | Responsable |
| --- | --- | --- |
| 1 | GDD y concepto | Equipo |
| 2 | Prototipo del jugador | Programador |
| 3 | Mecánicas principales | Programador |
| 4 | Diseño de nivel | Diseñador |
| 5 | Enemigos | Programador |
| 6 | UI | Diseñador |
| 7 | Audio | Equipo |
| 8 | Integración | Equipo |
| 9 | Testing | Equipo |
| 10 | Correcciones | Equipo |

---

# 28. Riesgos del proyecto

Identificar problemas que podrían dificultar el desarrollo.

Ejemplos:

- Mecánica demasiado compleja.
- Falta de experiencia con el motor.
- Demasiados niveles.
- Dependencia de assets externos.
- Multijugador.
- Inteligencia artificial compleja.
- Poco tiempo de desarrollo.

Para cada riesgo se recomienda indicar una posible solución.

---

# 29. Testing

Definir cómo probarán el videojuego.

Evaluar:

- Bugs.
- Controles.
- Dificultad.
- Comprensión de objetivos.
- Rendimiento.
- Balance.
- Experiencia del jugador.

Registrar los problemas encontrados y las correcciones realizadas.

---

# 30. Criterios para considerar el juego terminado

El equipo deberá establecer claramente cuándo considera que el proyecto está completo.

Por ejemplo:

- El juego puede iniciarse y terminarse.
- Existe al menos un nivel completo.
- Las mecánicas principales funcionan.
- No existen errores que impidan continuar.
- Existe condición de victoria.
- Existe condición de derrota.
- UI funcional.
- Audio implementado.
- Ejecutable generado.