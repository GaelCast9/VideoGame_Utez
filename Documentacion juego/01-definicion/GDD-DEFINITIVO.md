# GAME DESIGN DOCUMENT (GDD) — DEFINITIVO

# TURNO NOCTURNO: UTEZ

**Versión:** 3.0 — el juego como quedó construido (2026-11-22)
**Proyecto:** Integrador (10mo cuatrimestre), Universidad Tecnológica Emiliano Zapata (UTEZ)
**Plataforma:** Windows (PC)
**Motor:** Unity 6.6 (URP) + C#
**Modelado 3D:** Blender 5.2 (todo por scripts de Python)
**Equipo:** Mesino Escobar Diego Adir, Brito Vega Victor Javier, Rosales García Josue Manuel,
Casarrubias Alemán José Eduardo, Castañeda Beltrán Gael, Garduño Cruz Sergio Jhoel
**Duración de una partida:** 45–75 minutos (Docencia 4, el apagón, la explanada y sus cuatro edificios)

> **Cómo leer este documento.** Sigue las 30 secciones del GDD del equipo
> (`00-fuentes/GDD_Turno_Nocturno_UTEZ.md`, v2.0) y de la plantilla del profesor, pero describe
> lo que **sí está en el juego**. Lo que la v2.0 proponía y no se hizo aparece marcado como
> *no implementado*: así nadie lo promete en la defensa. Los detalles técnicos de cada sistema
> están en `02-tecnico/` (se cita el archivo en cada sección).

## Cambios respecto al GDD v2.0

| v2.0 decía | El juego final | Por qué |
| --- | --- | --- |
| Tarjetas de acceso de 3 niveles de seguridad | **Llave de aula** (nivel 1) y **fusible industrial** (niveles 2 y 3) | La rúbrica pide 3 niveles jugables de inicio a fin; con un objetivo claro por nivel cada uno se termina y se entiende sin tutorial |
| IA que "recuerda" dónde te escondes | La IA **revisa los escondites cercanos al último lugar donde te vio** (radio y cantidad según dificultad) y **sube de dificultad con cada nivel** | Más predecible de balancear y de explicar. *La memoria de escondites no está implementada* |
| La entidad investiga la luz de la linterna | Investiga **ruidos** (pasos, puertas, objetos lanzados, el tablero, el motor del portón) y persigue lo que **ve** | *Detectar el haz de la linterna no está implementado* |
| Agacharse reduce ruido y visibilidad | Agacharse **reduce el ruido** de los pasos (1.5 m contra 6 caminando y 12 corriendo) | *La visibilidad no cambia al agacharse* |
| Jumpscare al ser atrapado | **La atrapada**: un segundo en que la cámara gira hacia el monstruo, que se yergue y se lanza; luego la pantalla "TE ENCONTRÓ" | Se entiende qué pasó; el susto llega sin cortar a negro |
| Estilo PSX / low-poly | **Realista**, con un tema de terror (deterioro, lámparas fundidas, niebla) | Se probó el estilo PSX y se descartó; el realista con 5 niveles de gráficos corre en las PCs del equipo |
| Cinemática introductoria | Letrero del nivel y textos de objetivo | *No hay cinemática* |
| Notas de guardias, pizarrones, altavoces | *No implementado* | Alcance |
| Guardar en "terminales de checkpoint" | Guardar en una **grabadora de carrete** | Encaja con el turno de noche (el personaje "graba" su progreso) |
| 1 nivel MVP; varios pisos y apagones como extra | **3 niveles**, dos plantas en el edificio, apagón (nivel 2) y exterior (nivel 3) | Los extras se hicieron |

---

# 1. Información general

| Elemento | Descripción |
| --- | --- |
| **Nombre del juego** | **Turno Nocturno: UTEZ** |
| **Concepto / Pitch** | Terror de supervivencia en primera persona: un estudiante que se quedó dormido en Docencia 4 de la UTEZ tiene que salir del campus de noche, sin poder pelear, escondiéndose y distrayendo a una entidad que patrulla, oye y busca |
| **Género** | Terror, supervivencia, sigilo |
| **Subgénero** | Horror de persecución con objetivos de escape |
| **Plataforma** | Windows (PC) |
| **Audiencia** | 15 años en adelante; estudiantes y jugadores de terror de tensión (*Alien: Isolation*, *Amnesia*). No hace falta experiencia |
| **Clasificación ESRB** | T (Teen): tensión, sustos, violencia implícita |
| **Tipo de arte** | 3D realista en URP, con un tema de terror sobre el edificio real de Docencia 4 |
| **Tecnología** | Unity 6.6 (URP, Forward+), C#, Input System, NavMesh (AI Navigation), Blender 5.2 por scripts |

# 2. Visión del juego

### Concepto principal

Elías, estudiante de ingeniería, se queda dormido en el laboratorio de Docencia 4 terminando su
proyecto integrador. Despierta de noche: el edificio está cerrado y algo camina por los pasillos.
La partida son tres actos en el mismo lugar:

1. **El edificio** — conseguir la llave en el laboratorio de la planta alta y salir por el EXIT.
2. **El apagón** — el mismo edificio sin luz: encontrar el fusible en la bodega del ala de
   Soporte y salir por el acceso principal.
3. **El estacionamiento** — afuera: darle corriente al portón del campus con el fusible y cruzarlo.

### Pilares de diseño

1. **Vulnerabilidad absoluta:** no se puede atacar; solo esconderse, huir o distraer.
2. **Progresión por descubrimiento:** cada nivel tiene un objeto que abre la salida.
3. **El gato y el ratón:** la entidad se vuelve más rápida, ve y oye más con cada nivel.
4. **Alcance controlado:** un solo edificio real, bien hecho, en lugar de todo el campus.

# 3. Experiencia de juego

| Emoción | Cómo la produce el juego |
| --- | --- |
| **Tensión constante** | Lámparas que fallan; la del techo enloquece cuando la entidad está cerca (`LamparaTerror`); sus pasos se oyen donde pisa cada pata; música de persecución |
| **Aislamiento y paranoia** | Un edificio conocido (Docencia 4 reconstruida desde fotos) vacío, con niebla y plafón roto; el HUD casi no aparece (`HudMinimo`) |
| **El susto de verla** | Avistamiento (`Avistamiento`): al ver a la entidad por primera vez en un rato suena un golpe grave, el edificio se calla y la linterna titubea |
| **Alivio y triunfo** | La tarjeta de capítulo al terminar un nivel; en el nivel 3, el estacionamiento que se ilumina al poner el fusible y la pantalla "ESCAPASTE" |

# 4. Gameplay

### Bucle principal

```mermaid
flowchart TD
    A[Explorar el nivel con la linterna] --> B{¿La entidad te oyó o te vio?}
    B -- Te oyó --> I[Investiga el ruido]
    B -- Te vio --> C[Te persigue]
    C --> H[Huir, esconderse o distraer]
    H --> S{¿Te perdió?}
    S -- Sí --> R[Revisa los escondites cercanos]
    S -- No --> X[Te atrapa: derrota]
    R --> A
    I --> A
    B -- No --> D[Encontrar el objeto del nivel]
    D --> E[Llevarlo a la salida]
    E --> F{¿Último nivel?}
    F -- No --> T[Tarjeta de capítulo] --> A
    F -- Sí --> V[Cruzar el portón: victoria]
```

### Acciones del jugador

Caminar, correr (gasta estamina), agacharse (pasos casi silenciosos), mirar, prender y apagar la
linterna, interactuar (recoger, abrir puertas, esconderse, poner el fusible, guardar), lanzar
objetos para distraer, cambiar el objeto en la mano y ordenar el inventario.

# 5. Mecánicas

| Mecánica | Cómo funciona | Doc |
| --- | --- | --- |
| **Movimiento** | `CharacterController`: caminar 3.5 m/s, correr 6 m/s, agacharse 1.75 m/s. Estamina de 100 que se gasta a 22/s corriendo y se recupera a 14/s | `05-jugador-primera-persona.md` |
| **Linterna** | Batería de 100 que se gasta a 1.5/s encendida (67 s). Cada nivel empieza con 40; cada batería recarga 40. Con poca batería titubea | `06-fase2-prefab-linterna.md`, `29-balance-y-revision.md` |
| **Interacción** | Rayo desde la cámara; lo que mira el jugador muestra su aviso ("[E] Abrir…") | `07-fase2-interaccion.md` |
| **Inventario** | Inventario en cuadrícula (Tab / I) y barra rápida de 4 lugares (1–4 o rueda); la mano en primera persona lleva lo que eliges | `08-fase2-inventario.md` |
| **Ruido y distractores** | Los pasos, las puertas y los objetos lanzados son ruido con radio (`NoiseBus`); la entidad va a investigarlo. Clic derecho lanza el objeto en la mano | `09-fase2-ruido.md`, `10-fase2-distractores.md` |
| **Escondites** | Casilleros (en el edificio) y contenedores de basura (afuera). Hay casilleros **sellados** que la entidad no revisa | `12-fase3-escondite.md` |
| **Puertas** | Las de las salas giran sobre su bisagra; las salas se cargan al acercarse. La entidad también las abre, de golpe | `20-fase7-interior-docencia4.md`, `28-animaciones.md` |
| **Guardado** | La grabadora de carrete guarda el progreso | §26 |

# 6. Condiciones de victoria y derrota

| | Condición |
| --- | --- |
| **Nivel 1** | Llegar al EXIT con la **llave** (está en el laboratorio de la planta alta) |
| **Nivel 2** | Llegar al acceso principal con el **fusible** (bodega del ala de Soporte) |
| **Nivel 3 — victoria** | Poner el fusible en el **gabinete eléctrico** y **cruzar el portón** cuando abre |
| **Derrota** | Que la entidad te atrape: la atrapada (1 s) y la pantalla "TE ENCONTRÓ", con *Reintentar (R)* o *Menú principal (M)* |
| **Sin el objeto** | La salida avisa qué falta ("Te falta el fusible: está en la bodega…") |

# 7. Progresión

- **Por niveles:** Docencia 4 → Docencia 4 sin luz → **la explanada** (el estacionamiento), que es
  el lobby de la campaña (2026-11-28, `02-tecnico/34-explanada-lobby.md`):
  - desde ella se entra a cuatro edificios: Docencia 3, el Auditorio, el CEDIM y las Poolrooms;
  - al terminar cada uno vuelves frente a su puerta;
  - el CEDIM se abre con Docencia 3 evacuado y las Poolrooms con dos edificios evacuados;
  - el portón abre con los cuatro evacuados y el fusible.

  Cada nivel cambia la experiencia: el 2 es el mismo mapa a oscuras; la explanada es abierta, a la
  intemperie; cada edificio tiene su propia amenaza.
- **Por dificultad:** la entidad va en Fácil, Media y Difícil en los niveles 1, 2 y 3
  (`LevelBootstrap` pone la de cada nivel). El `DifficultyDirector` sabe subirla dentro del nivel
  (al recoger la llave o al dar corriente), pero esa escalada está **apagada**: cada nivel tiene la
  suya.
- **Por objetos:** `RunProgress` guarda el inventario al completar cada nivel. El nivel 2 empieza con
  las manos vacías, porque la llave ya se usó para salir del 1 y nada del 2 la pide. De la explanada
  en adelante, el inventario entra y sale de cada edificio (`restoreRunItems`). Lo recogido en la
  explanada no reaparece al volver.

# 8. Historia y narrativa

### Sinopsis

Es final de cuatrimestre. Elías se queda dormido en el laboratorio de Docencia 4. Despierta cerca
de la medianoche: no hay nadie, las salidas están cerradas y algo distorsionado ronda los pasillos.
Primero encuentra la llave de un aula y sale al pasillo; después la luz se va en todo el edificio y
necesita un fusible; ya afuera, el portón del campus no tiene corriente.

### Cómo se cuenta

Sin diálogos. Lo cuentan:
- **la introducción de cada nivel** (`Prologo`), unas páginas sobre negro con el juego congelado:
  - en el nivel 1 (partida nueva): qué le pasó a Elías, que algo ronda los pasillos, el objetivo
    y los controles;
  - en los niveles 2 y 3, al llegar: qué cambió y qué hay que hacer;
- **el objetivo**, siempre arriba a la izquierda (`GuiaNivel`), y el plano del edificio (M);
- el letrero del nivel y el propio lugar.

La frase de la derrota: *"Nadie más estaba de turno esta noche."*

*No implementado:* notas de guardias, pizarrones con mensajes, anuncios por altavoz.

# 9. Mundo del juego

**Docencia 4 de la UTEZ**, reconstruido a partir de fotos y medidas del edificio real:

- **Planta baja:** pasillo de 35.5 m con pilares vino, aulas 101, 102 y 103, laboratorio de
  cómputo, baños de alumnos, vestíbulo con escalera y el ala de Soporte y Sistemas (centro de
  cómputo, oficina, bodega, baños de docentes).
- **Planta alta:** el mismo pasillo con las aulas 201 y 202, el laboratorio 2 y el baño, y una
  ventana al fondo.
- **Exterior:** el andador entre Docencia 4 y su edificio gemelo, el andén y la rampa, el
  estacionamiento con su cerca, la vialidad y el portón del campus.

La versión **de terror** del mismo edificio: pintura que se cae, plafón roto, casi todas las
lámparas fundidas, basura y niebla (`22-tema-terror.md`).

# 10. Diseño de niveles

| | Nivel 1 — Docencia 4 | Nivel 2 — Apagón | Nivel 3 — El estacionamiento |
| --- | --- | --- | --- |
| **Empiezas** | En el pasillo, junto al vestíbulo | En el EXIT, donde acabó el nivel 1 | En el apron del acceso principal |
| **Objetivo** | La llave, en el laboratorio de arriba | El fusible, en la bodega de Soporte | Darle corriente al portón y cruzarlo |
| **Salida** | EXIT lateral | Acceso principal | Portón sobre la vialidad |
| **Entidad** | Fácil. Sube por la escalera y entra a las salas | Media | Difícil; oye el motor del portón |
| **Escondites** | 10 casilleros (uno sellado por zona) | Los mismos | 2 contenedores de basura; los coches como cobertura |
| **Luz** | Lámparas de terror | Apagón: lámparas muriendo y 14 luces de emergencia rojas | Luna, farolas del andador; las del estacionamiento prenden con el fusible |
| **Diseño** | Dos plantas; las salas se cargan al acercarte | El mismo mapa, otro juego: casi a oscuras | Abierto, con una vuelta (andador–escalera–estacionamiento–rampa–andén) para perder a la entidad |
| **Doc** | `20-fase7-interior-docencia4.md` | `25-nivel2-apagon.md` | `26-nivel3-exterior.md` |

**Los edificios de la explanada** (2026-11-25 al 28, del equipo; detalle en `34-explanada-lobby.md`):

| | Docencia 3 | Auditorio | CEDIM | Poolrooms |
| --- | --- | --- | --- | --- |
| **Autor** | Lalo | Josué | Lalo | PanAdir |
| **Amenaza** | El Vigilante: avanza mientras no lo miras | El Espectro (la IA de Docencia 4) | El Operador: solo se mueve por los tramos con corriente | La Araña: camina por lo seco, paredes y techo; no entra al agua |
| **Objetivo** | El registro del aula 101 y la placa del laboratorio | Las 3 piezas | Rearmar la línea y transmitir la orden | Las 3 válvulas |
| **Se abre** | Desde el inicio | Desde el inicio | Con Docencia 3 evacuado | Con 2 edificios evacuados |
| **Escondites** | Los casilleros de Docencia 4 (escondido no te encuentra) | 5 casilleros | No (el juego es cortar la corriente) | El agua y 5 escondites |
| **Doc** | `33-nivel-docencia-3.md` | `34-explanada-lobby.md` | `34-explanada-lobby.md` | `32-nivel-poolrooms.md` |

# 11. Personajes

### Elías (protagonista)

Estudiante de ingeniería de la UTEZ: sudadera vino, mochila. Sin habilidades de combate; se cansa
al correr. Modelo hecho en Blender a partir de la hoja de referencia del equipo. En primera persona
se ve su mano derecha con la linterna o con lo que lleva; su cuerpo existe para la sombra y los
reflejos (los espejos de los baños).

# 12. Enemigos

### La entidad

- **Apariencia:** criatura alta y descarnada, de extremidades largas, con alas, tentáculos y ojos
  que brillan. Modelo de Blender con 73 huesos, **animado por código** (`CriaturaProcedural`):
  pasos con IK que se plantan en el piso, respiración, espasmos.
- **Comportamiento:** patrulla; investiga ruidos; persigue lo que ve; al perderte revisa los
  escondites cercanos; te atrapa. Cada estado tiene su postura (se yergue y ladea la cabeza para
  oír, se agacha para perseguir, olfatea el piso al buscar, se lanza al atrapar).
- **En el mundo:** abre las puertas de las salas (de golpe), entra a las salas, sube por la
  escalera, no atrapa a través de los pisos, y hace fallar las lámparas cuando pasa cerca.

Detalle en §21.

# 13. Jefes

Ningún enemigo se puede vencer: el desafío es evadirlo. El más parecido a un jefe es la **Araña de
las Poolrooms** (PanAdir), con sus propias reglas de movimiento (`32-nivel-poolrooms.md`).

# 14. Controles

| Acción | Teclado y mouse | Control (gamepad) |
| --- | --- | --- |
| Moverse | `W` `A` `S` `D` | Stick izquierdo |
| Mirar | Mouse | Stick derecho |
| Correr | `Shift izquierdo` (mantener) | `L3` o `LT` |
| Agacharse | `Ctrl izquierdo` o `C` (mantener) | `B` (mantener) |
| Interactuar / recoger / esconderse | `E` | `A` |
| Linterna | `F` | `Y` |
| Lanzar el objeto en la mano | `Clic derecho` | `RT` |
| Elegir lugar de la barra rápida | `1`–`4` o rueda del mouse | `LB` / `RB` |
| Inventario | `Tab` o `I` | `Select` |
| Mapa (el juego no se pausa) | `M` | Cruceta arriba |
| Mostrar u ocultar los FPS | `F3` | — |
| Pausa | `Esc` (atajos 1–6; 5 = Cómo jugar) | `Start` (dentro, `A` o `B` continúan) |
| Introducción del nivel | `E`, `Espacio`, `Enter` o clic siguen; `Esc` la salta | `A` sigue; `B` la salta |
| En las pantallas finales | `R` reintentar, `M` / `E` menú | `A` reintentar o seguir, `B` menú |
| Menú principal | Mouse | `A` empieza (o continúa); los botones son con mouse |

En **Opciones** (menú principal y pausa): **sensibilidad del mouse** (0.3× a 3×) e **invertir el
eje vertical**. *No implementado:* reasignar teclas; navegar los menús con el control (los botones
de IMGUI son con mouse).

# 15. Cámara

- **Primera persona**, a la altura de los ojos; baja al agacharse.
- La mano y la linterna se mecen al caminar y se quedan atrás al girar (`ManosPrimeraPersona`).
- **Al ser atrapado** la cámara gira hacia la cabeza de la entidad, tiembla y se cierra
  (`AtrapadaJugador`).
- **Al esconderse** la cámara queda dentro del casillero o contenedor, mirando por la rendija.
- **Menú principal:** una cámara que "respira" a la entrada del pasillo (`CamaraMenu`).

# 16. UI, HUD y GUI

- **HUD mínimo** (por defecto, `HudMinimo`): sin barras fijas. La barra rápida aparece al cambiar
  de objeto, la estamina mientras se gasta, la batería al usar la linterna o cuando queda poca, y un
  punto de mira casi invisible solo si hay algo con qué interactuar. Se puede poner "siempre
  visible" en las opciones de la pausa.
- **Avisos:** "[E] Esconderse" con la tecla dibujada; los avisos del juego en una franja oscura; el
  letrero del nivel en máquina de escribir.
- **Tutorial (nivel 1):** cada consejo sale una vez, cuando hace falta: moverse y la linterna al
  empezar, el inventario al recoger, lanzar al tener algo lanzable, esconderse cuando la entidad te
  oye o te persigue, recuperar el aire (`TutorialInicial`).
- **Nunca solo** (2026-11-22, `02-tecnico/31-guia-del-jugador.md`):
  - **introducción** de cada nivel con el contexto y el objetivo (`Prologo`);
  - **objetivo siempre en pantalla**, arriba a la izquierda, con "sube" o "baja por la escalera" si
    está en otra planta, y pistas si pasa mucho sin avanzar (`GuiaNivel`);
  - **mapa** (M): plano de evacuación sacado del NavMesh, con las dos plantas, las salas, la
    escalera, los escondites, la salida, el objetivo con su distancia y "usted está aquí" (`MapaNivel`);
  - **los objetos que se pueden recoger brillan** en el borde (`BrilloObjeto`);
  - **Cómo jugar** en la pausa y en el menú principal (`ComoJugar`).
- **FPS** arriba a la derecha desde el inicio; F3 los oculta.
- **Pantallas:** menú principal, opciones (volumen, gráficos), pausa con los objetivos del nivel,
  cómo jugar, mapa, introducción, tarjeta de capítulo, derrota y victoria.
- **Identidad (`TemaUI`):** vino UTEZ, hueso y amarillo fluorescente; fuentes Special Elite
  (títulos) y Barlow Condensed (texto). Detalle en `27-interfaz-tema.md`.

# 17. Flujo de pantallas

```mermaid
flowchart LR
    M[Menú principal] -->|Nueva partida| L1[Nivel 1]
    M -->|Continuar| G[Último guardado]
    M --> O[Opciones / Gráficos]
    L1 -->|EXIT con la llave| C1[Tarjeta: Nivel 2] --> L2[Nivel 2]
    L2 -->|Acceso con el fusible| C2[Tarjeta: Nivel 3] --> L3[La explanada]
    L3 -->|Puerta de un edificio| E[Docencia 3 / Auditorio / CEDIM / Poolrooms]
    E -->|Edificio evacuado| L3
    L3 -->|4/4 + fusible: cruzar el portón| V[ESCAPASTE]
    L1 & L2 & L3 -->|Esc| P[Pausa]
    P -->|Continuar| L1
    L1 & L2 & L3 -->|Atrapado| D[TE ENCONTRÓ]
    D -->|R| L1
    D -->|M| M
    V -->|M| M
```

# 18. Sistema de objetos

| Objeto | Categoría | Uso |
| --- | --- | --- |
| Linterna | Equipo | Se prende y apaga con `F`; gasta batería |
| Batería | Consumible | Recarga 40; si la linterna está llena, se guarda para después |
| Llave de aula | Objetivo (nivel 1) | Abre la salida del nivel 1 |
| Fusible industrial | Objetivo (niveles 2 y 3) | Abre la salida del nivel 2; da corriente al portón en el 3 |
| Lata, piedra, ladrillo, llave inglesa, engrane, libro, taza, matraz, teclado, grapadora, tiza | Distractores | Se lanzan para hacer ruido lejos |

# 19. Economía del juego

**No aplica:** no hay dinero ni tienda. Los recursos son la batería, la estamina y los objetos
para lanzar, todos con límites (la batería entre 0 y 100, la estamina entre 0 y 100, los objetos
apilables con máximo).

# 20. Sistema de dificultad

Perfiles en `ScriptableObjects/Enemy/EnemyDifficulty_*.asset` (ajustados el 2026-11-22):

| | Fácil (nivel 1) | Media (nivel 2) | Difícil (nivel 3) |
| --- | --- | --- | --- |
| Vista | 10 m, 60° | 12.5 m, 70° | 15 m, 80° |
| Oído | ×0.8 | ×1.0 | ×1.25 |
| Patrulla / investiga | 1.35 / 1.85 m/s | 1.7 / 2.25 m/s | 2.1 / 2.7 m/s |
| **Persecución** | **3.0 m/s** (caminando aún te le escapas) | **3.6 m/s** (hay que correr) | **4.2 m/s** (hay que esconderse) |
| Escondites que revisa | 2, en 11 m | 3, en 14 m | 4, en 16 m |
| Espera antes de empezar | 12 s | 8 s | 4 s |

La dificultad la pone cada nivel al empezar; la escalada dentro del nivel está apagada
(`disableDynamicEscalation` en `LevelBootstrap`).

# 21. Inteligencia Artificial

Máquina de estados finita sobre un `NavMeshAgent` (`EnemyBrain`):

| Estado | Entra cuando | Hace |
| --- | --- | --- |
| **Patrulla** (Wander) | Al empezar, o tras buscar sin éxito | Recorre puntos de ronda |
| **Investiga** | Oye un ruido dentro de su radio (multiplicado por su oído) | Va al punto del ruido y espera ahí |
| **Persigue** | Te ve: dentro de su distancia y ángulo, sin nada en medio (raycast) | Corre hacia ti. Si deja de verte, te sigue 2 s más (te oye correr) y luego va a donde te vio por última vez |
| **Busca** | Te pierde de vista o te escondes | Revisa los escondites cercanos al **último lugar donde te vio**, del mismo piso; si te vio meterte, va directo a ese. Si te encuentra dentro, te saca |
| **Atrapa** | Llega a menos de su distancia de captura, en el mismo piso | La atrapada y la derrota |

- **NavMesh** horneado con todas las salas de los dos pisos y la escalera, radio de agente 0.30
  (para pasar por puertas de 1 m), voxel 0.10. En el nivel 3, solo la zona jugable (voxel 0.15).
- **Puertas:** si tiene una puerta de sala cerrada delante, la abre, espera a que gire y pasa.
- **Pisos:** no te atrapa ni revisa escondites a través del piso; te sigue por la escalera. Un ruido
  de otro piso lo oye con el 35 % de su alcance (la losa lo apaga).

Detalle en `14-fase4-enemigo-ia.md`, `15-fase4-search-escondites.md` y `16-fase4-dificultad.md`.

# 22. Arte

- **Dirección:** realista, sobre el edificio real, con un tema de terror. El estilo PSX se probó y
  se descartó.
- **Producción:** todo se modela en **Blender por scripts de Python**: el kit modular del pasillo,
  las salas, los objetos, el personaje, la entidad y el exterior. Los materiales procedurales se
  hornean a texturas para URP.
- **Iluminación:** lámparas de terror que fallan, luces de emergencia rojas en el apagón, la luna,
  las farolas y la niebla volumétrica propia (`NieblaVolumetrica`). La linterna es la luz principal.
- **Rendimiento:** 5 niveles de gráficos (Muy bajo a Ultra) con detección de la PC, occlusion
  culling, gestor de sombras, carga de salas por cercanía.

Detalle en `19`–`23` y `26` de `02-tecnico/`.

# 23. Audio

- **Ambiente:** dron de terror con capas (viento, aullido) y goteo; zumbido de las lámparas.
- **Persecución:** grito al empezar, música de persecución.
- **La entidad:** respiración y gruñidos en 3D; cada pata suena donde se planta.
- **Jugador:** pasos, respiración agitada y latido con el miedo, la linterna, las
  puertas, los casilleros, recoger y lanzar.
- **Mundo:** el tablero, el portón, los sustos lejanos, la campana de nivel completo.
- **Interfaz:** clics y confirmaciones.
- **Voces:** ninguna.

Sonidos de Kenney (CC0) y Mixkit (licencia gratuita). Créditos en `05-arte/audio/CREDITOS.md`.

# 24. Referencias

| Videojuego | Lo que se tomó |
| --- | --- |
| *Alien: Isolation* | Una entidad invencible que oye, investiga y revisa escondites |
| *Amnesia: The Dark Descent* | Vulnerabilidad total; la luz como recurso |
| *Resident Evil 2 (Remake)* | Un mapa conocido que se recorre otra vez con otra amenaza (el nivel 2) |

# 25. Alcance del proyecto

| Elemento | v2.0 | Estado |
| --- | --- | --- |
| Un nivel jugable (un piso de un edificio) | MVP | ✅ y más: tres niveles |
| Movimiento, linterna e inventario | MVP | ✅ |
| IA con FSM (patrulla, investigar, perseguir, atrapar) | MVP | ✅ y además buscar |
| Llaves y puertas bloqueadas | MVP | ✅ (llave y fusible) |
| Memoria de escondites | Deseable | ❌ (revisa escondites cercanos) |
| Sonido ambiental avanzado | Deseable | ✅ |
| Varios pisos o edificios | Extra | ✅ (dos plantas y exterior) |
| Apagones | Extra | ✅ (nivel 2) |
| Opciones gráficas | Sobresaliente (rúbrica) | ✅ (5 niveles) |
| Inventario | Sobresaliente (rúbrica) | ✅ |
| Dificultad adaptativa | Sobresaliente (rúbrica) | Parcial: sube por nivel (Fácil, Media, Difícil). La escalada dentro del nivel (`DifficultyDirector`) existe pero está apagada |
| Shader programming | Sobresaliente (rúbrica) | ✅ (niebla volumétrica, deterioro) |
| Configuración de controles (sensibilidad, invertir Y) | Sobresaliente (rúbrica) | ✅ |
| Tutorial integrado | Sobresaliente (rúbrica) | ✅ (introducción con controles, consejos de una vez en el nivel 1, objetivo siempre en pantalla, mapa) |
| Soporte de control (gamepad) | Sobresaliente (rúbrica) | ✅ (en el juego y las pantallas finales; los menús con mouse) |
| Reasignar teclas | Sobresaliente (rúbrica) | No |

# 26. Sistema de guardado

- **Dónde:** en las grabadoras de carrete (`CheckpointTerminal`): al usarla, los carretes giran y
  se guarda. También desde la pausa ("Guardar progreso").
- **Qué guarda:** nivel, posición, inventario, batería y estamina, en `PlayerPrefs`.
- **Ranuras:** una (se sobrescribe). **Continuar** en el menú principal dice el nivel guardado.

Detalle en `18-fase6-menus-ui-guardado.md`.

# 27. Planeación

| Fase | Qué | Cuándo |
| --- | --- | --- |
| 0–6 | Setup, jugador, sistemas, mundo gris, IA, tres escenarios, menús y guardado | Hasta 2026-09 |
| 7 | Arte en Blender: pasillo, salas, vestíbulo, planta alta, tema de terror, exterior | 2026-09 a 2026-11 |
| 8 | Audio | 2026-09-18 |
| Recta final | Gráficos ajustables, nivel 2, nivel 3, interfaz, animaciones, balance | 2026-11-21 y 22 |
| Pendiente | Extras baratos, build `.exe` y prueba del equipo | Antes de 2026-12-05 |

Plan completo: `03-produccion/02-plan-maestro-fases.md`.

# 28. Riesgos y mitigación

| Riesgo | Qué pasó | Mitigación |
| --- | --- | --- |
| La IA se atora en las paredes | Las puertas de 1 m no cabían con el radio de agente de 0.50 | Radio 0.30 y NavMesh horneado con las salas abiertas |
| Querer hacer todo el campus | — | Un edificio y su exterior inmediato |
| La iluminación baja los FPS | Al equipo no le corría | 5 niveles de gráficos, occlusion culling, gestor de sombras |
| **El editor se cerraba** | Error del GPU Resident Drawer de URP en Unity 6.6 | Apagado en todos los niveles (`25-nivel2-apagon.md`) |
| El build pierde variantes de sombreador | URP quita las que ningún asset usa | Un URP asset por nivel de gráficos (`23-opciones-graficos.md`) |

# 29. Testing

- **Pruebas en Play automatizadas** por el editor: recorridos con el `CharacterController` del
  jugador (que se pueda caminar y que no se pueda salir del mapa), caminos del NavMesh, la IA en
  cada estado, cada pantalla.
- **Balance:** linterna, persecución y baterías revisadas (`29-balance-y-revision.md`).
- **Pendiente:** que el equipo juegue el `.exe` en sus PCs y reporte.

# 30. Criterios de terminado

| Criterio (v2.0) | Estado |
| --- | --- |
| Inicia en el menú principal, se juega de principio a fin y muestra victoria y derrota | ✅ |
| La IA patrulla, detecta, persigue y atrapa | ✅ |
| Los puzzles (llave, fusible) llevan hasta la salida | ✅ |
| El `.exe` corre sin cierres en Windows | ✅ 2026-11-22: el menú y los tres niveles abren sin excepciones (`02-tecnico/30-build-exe.md`). Falta que el equipo lo juegue completo en sus PCs |
