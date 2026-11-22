# Análisis: Rúbrica del profesor vs GDD de compañeros

> **Histórico (septiembre 2026).** Este análisis guió el desarrollo. El estado actual, criterio por
> criterio, está en [`02-checklist-rubrica.md`](02-checklist-rubrica.md).

Puntaje total: **100** (70 generales + 30 específicos 3D).

Este documento marca **huecos peligrosos**. Si no se corrigen en el GDD definitivo, pueden bajar mucho la calificación aunque el juego “se sienta cool”.

---

## Condiciones mínimas para aprobar (no negociables)

Del profesor: build `.exe`, gameplay real, victoria/derrota, mecánicas del GDD implementadas, sin crash en demo, defensa individual.

El GDD de compañeros **sí apunta** a esto en el punto 30. Bien. Hay que **cumplirlo de verdad**, no solo escribirlo.

---

## Alertas críticas (arreglar en GDD definitivo)

### 1. “Al menos 3 niveles/escenarios jugables” (3 pts + 2 pts relacionados)

La rúbrica pide:

- Por lo menos **3 niveles/escenarios** completamente jugables.
- Un **segundo** nivel/escenario/fase que **modifique** la experiencia.

El GDD actual dice: **1 piso / 1 nivel MVP**.

**Solución recomendada (realista):** no modelar 3 edificios enteros. Definir **3 escenarios/fases** dentro del mismo campus, por ejemplo:

| Escenario | Qué cambia |
| --- | --- |
| Nivel 1 — Laboratorio + pasillo A | Enemigo lento, 1 llave, tutorial implícito |
| Nivel 2 — Ala de aulas / labs | Tarjetas, más escondites, IA más agresiva |
| Nivel 3 — Subestación + portón | Apagones, chase final, objetivo de escape |

Cada uno = escena Unity o zona con carga / transición clara. Cumple rúbrica sin inflar el alcance a “toda la UTEZ”.

### 2. Visión “Phasmophobia / DBD / Rust / The Forest” vs GDD actual

El GDD de compañeros es **single player**, sigilo, sin combate, estilo *Alien Isolation*.

Tus referencias pedidas son mayormente **multiplayer / extracción / crafting / asymétrico**.

| Si eliges… | Impacto en proyecto escolar |
| --- | --- |
| Solo (recomendado MVP) | Entregable en 16 semanas; IA 1 enemigo |
| Coop 2–4 (Phasmophobia-like) | Networking = riesgo altísimo; casi siempre se come el semestre |
| Asimétrico DBD | Peor aún (balance + netcode) |
| Survival crafting Rust/Forest | Alcance enorme (inventario, crafting, base) |

**Recomendación fuerte:** mantener **1 jugador** para el MVP calificable, y tomar **sensaciones** de esos juegos (tensión, voz/proximidad simulada con audio, objetivos de escape, campus hostil), **no** el multiplayer completo. Multiplayer = Extra post-entrega si sobra tiempo.

### 3. UI / HUD minimalista vs rúbrica

Rúbrica pide HUD que muestre info necesaria y responda dinámicamente.

GDD dice “casi sin HUD”. Eso está bien estéticamente **si** igual hay feedback claro: objetivos en pausa, prompt “E - Abrir”, batería visible en linterna, viñeta de estamina. Hay que documentarlo como **HUD diegético** para no perder esos puntos.

### 4. Animaciones (criterios 3D)

Rúbrica 3D pide animaciones y transiciones. El GDD casi no detalla animaciones del jugador/enemigo. Hay que listar un set mínimo:

- Enemigo: Idle, Walk, Chase, Catch
- Puertas: Open/Close
- Jugador: bobbing + linterna on/off (mínimo)

### 5. Economía “No aplica”

Correcto para alcance. La rúbrica pide “sistema de vida, puntuación, recursos, tiempo u objetivo”. Ustedes cubren con: **estamina + batería + objetivos/llaves**. Documentarlo explícitamente como “sistemas de recursos”.

---

## Mapa rápido de puntos (generales) — intención de cumplimiento

| Rubro | ¿GDD compañeros lo cubre? | Acción |
| --- | --- | --- |
| Gameplay / loop / mecánicas | Parcial (mecánicas listadas poco profundas) | Detallar en GDD definitivo §4–5 |
| Controles + deltaTime | Controles sí; deltaTime no se menciona | Añadir en §14 y guía técnica |
| Sistemas / win-lose | Sí | Refinar |
| 3 niveles + progresión | **Débil** | Redefinir 3 escenarios |
| UI/HUD/menús | Parcial | Mockups + diegesis |
| Enemigos/IA | Sí (fuerte) | Mantener FSM; no sobreprometer “aprende todo” |
| Audio | Sí | Asignar responsable |
| Build | Sí en criterios | Checklist de entrega |
| Defensa individual | No es GDD | Cada quien explica su módulo |

---

## Elementos “sobresalientes” (opcionales)

IA avanzada, inventario, opciones de audio: **sí conviene** tocar inventario + IA + opciones volumen. Multiplayer / procedural: **no** para calificación base.
