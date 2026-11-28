# Producción: roles, audio y animación

## Principio

En un integrador de 16 semanas, **roles claros > talento disperso**. Una persona puede llevar 2 roles chicos; nadie debería “hacer un poco de todo” sin dueño.

---

## Matriz RACI simplificada (rellenar nombres)

| Entregable | Responsable | Apoya |
| --- | --- | --- |
| GDD definitivo | | Todo el equipo valida |
| Player + cámara + input | | |
| IA enemiga + NavMesh | | Level design (waypoints) |
| Blockout 3 niveles | | Arte (medidas reales) |
| Props / módulos Blender | | |
| Iluminación URP + bake | | |
| UI menús + prompts | | |
| Audio SFX + música dron | | Programación (hooks) |
| Animaciones enemigo/puertas | | Arte 3D |
| Build `.exe` + QA | | Todos prueban |

---

## Pipeline de audio (práctico)

> **Cómo quedó hecho (2026-09-18, ronda 7):** descargas de Kenney y Mixkit en
> `05-arte/audio/descargas/` → `preparar.py` (recorta, nivela, mono/estéreo, bucles) →
> `Assets/_Project/Audio/<grupo>/` → menú `Tools → TurnoNocturno → Sonido → 1` arma
> `BancoSonidos` → `SonidosJuego` los toca ante los eventos del juego. Sin Audio Mixer: un volumen
> por familia en el banco. Guía completa: `05-arte/audio/LEEME.md`; créditos:
> `05-arte/audio/CREDITOS.md`.

1. Lista de sonidos mínimos (checklist abajo).
2. Bajar / grabar con licencia clara.
3. Editar en **Audacity** o **Waveform Free** o **Reaper**.
4. Importar a Unity (`Audio/SFX`, `Audio/Music`).
5. Enrutar por **Audio Mixer** (Master / Music / SFX / UI).
6. Código: `AudioManager.Play("ChaseStart")` ante eventos.

### Lista mínima de audio (MVP)

**Música / ambiente**

- [x] Dron menú — la cama de ambiente, bajita
- [x] Ambiente exploración (loop bajo) — `Ambiente_Terror` + una capa al azar
- [x] Capa de tensión (enemigo cerca) — latido que se acelera con el miedo, sustos lejanos
- [x] Stinger / música chase — `Golpe_Susto` + `Inicio_Persecucion`, `Cama_Persecucion`

**SFX jugador**

- [x] Pasos (walk / run / crouch) — loseta (hay madera de reserva; por superficie, después)
- [x] Respiración / jadeo (estamina baja)
- [x] Linterna on/off (y batería)
- [x] Interact (recoger, abrir)
- [x] Lanzar objeto + impacto (golpe por material)

**SFX mundo**

- [x] Puerta abrir/cerrar/trabada (y llave, y portazo del monstruo)
- [x] Locker open/enter
- [x] Eléctrico / fusible
- [x] Ambientes: zumbido luces, viento pasillo (y goteo)

**SFX enemigo**

- [x] Pasos graves (distancia = información)
- [x] Vocalización idle / alert / chase (respira, gruñe, jadea, grita)
- [x] Jumpscare / catch (rugido + `Fin_Partida`)

**UI**

- [x] Click menú (e inventario, error, objetivo completado)
- [x] Game over / victoria sting (`Fin_Partida` / campana `Fin_Nivel`)

---

## Pipeline de animación (MVP)

| Asset | Anims mínimas | Dónde |
| --- | --- | --- |
| Entidad | Idle, Walk, Chase, Catch | Blender → Animator |
| Puerta | Closed ↔ Open | Unity Animation o Blender |
| Locker | Open / Close | Simple |
| Manos FPS (opc.) | Idle linterna, interact | Si hay tiempo |

Prioridad: **enemigo + puertas**. Manos FPS son polish.

> **Cómo quedó hecho (2026-11-22):** sin clips ni Animator. Todo se anima por código, desde la pose
> de reposo, cada cuadro:
>
> | Asset | Cómo se anima | Dónde |
> | --- | --- | --- |
> | Entidad | IK de cuatro patas, cabeza, cola, alas; **postura por estado** (oye, persigue, busca, atrapa) | `Enemy/CriaturaProcedural.cs` |
> | Atrapada | La cámara gira hacia la entidad, tiembla y se cierra | `Player/AtrapadaJugador.cs` |
> | Puertas | Giro suave; la entidad las abre de golpe con rebote | `World/PuertaSala.cs` |
> | Mano FPS | Empuña la linterna, va por los objetos, lanza, se mece | `Player/ManosPrimeraPersona.cs` |
> | Cuerpo del jugador | Paso, respiración, agacharse (sombra y espejos) | `Player/CuerpoJugador.cs` |
> | Grabadora | Carretes que giran al guardar | `World/CheckpointTerminal.cs` |
> | Locker | *No:* la hoja viene en la misma malla | Pendiente opcional |
>
> Detalle en `02-tecnico/28-animaciones.md`.

---

## Reparto para la defensa (2026-11-22)

En la defensa individual (5 puntos y el 30 % de la unidad en 3 preguntas por persona) a cada
integrante le pueden preguntar de cualquier parte. Conviene que cada quien domine **un bloque a
fondo** y repase las preguntas generales de `04-rubrica/03-guia-defensa.md`. Repartan los bloques
y pongan su nombre:

| Bloque | Sistemas | Integrante |
| --- | --- | --- |
| 1. Jugador | Movimiento y `deltaTime`, estamina, cámara, linterna, mano y cuerpo | |
| 2. Interacción y objetos | `Interactor`, inventario, barra rápida, recoger, lanzar, ruido | |
| 3. IA | `EnemyBrain` (FSM), NavMesh, escondites, dificultad, puertas | |
| 4. Niveles y progresión | Los niveles, la explanada y sus puertas (`Campana`), salidas, tablero y portón, `RunProgress`, guardado | |
| 7. Edificios del equipo | Docencia 3 y el CEDIM (Lalo), el Auditorio (Josué), las Poolrooms (PanAdir): cada autor explica el suyo (`32`, `33`, `34`) | Lalo, Josué, PanAdir |
| 5. Interfaz y flujo | Menús, pausa, HUD, `TemaUI`, pantallas finales, gráficos ajustables | |
| 6. Arte, luz y audio | Blender por scripts, tema de terror, niebla, animación procedural, sonidos | |

---

## Referencias de “sensación” (no de sistemas completos)

| Juego | Qué SÍ tomamos | Qué NO tomamos en MVP |
| --- | --- | --- |
| Phasmophobia | Tensión de investigar en oscuridad, objetos con propósito, audio direccional | Lobby online, evidencias complejas, voz proximity real |
| PEAK / R.E.P.O | Objetivo de “entrar → lograr → salir”, cooperación emocional | Netcode, economía de loot online |
| Rust / The Forest | Campus como territorio hostil, escasez (batería) | Crafting profundo, bases, PvP |
| Dead by Daylight | Persecución, escondites, presión del killer | Asimétrico multiplayer |
| Alien Isolation / Amnesia | IA persecutoria, vulnerabilidad | — (esto SÍ es el núcleo jugable recomendado) |
