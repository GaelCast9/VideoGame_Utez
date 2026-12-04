# README — Documentación Turno Nocturno: UTEZ

Carpeta maestra del proyecto (Unity + C# + Blender).


> **Página del juego:** https://gaelcast9.github.io/VideoGame_Utez/ (GitHub Pages, `index.html` y `web/` en la raíz del repo).
> **Descarga del `.exe`:** la última [Release](https://github.com/GaelCast9/VideoGame_Utez/releases/latest) (`TurnoNocturnoUTEZ_Windows.zip`). Para publicar una nueva: compilar, comprimir sin la carpeta `_BackUpThisFolder_ButDontShipItWithYourGame` y `gh release create vAAAA.MM.DD TurnoNocturnoUTEZ_Windows.zip --latest` (ver `02-tecnico/30-build-exe.md`).

## Empieza aquí

1. **Plan de desarrollo (fases):** [`03-produccion/02-plan-maestro-fases.md`](03-produccion/02-plan-maestro-fases.md) ← **hoja de ruta**
2. **GDD definitivo (el juego como quedó):** [`01-definicion/GDD-DEFINITIVO.md`](01-definicion/GDD-DEFINITIVO.md)
3. **Para la entrega:** [`04-rubrica/02-checklist-rubrica.md`](04-rubrica/02-checklist-rubrica.md) (dónde se cumple cada punto y el guion de la demostración) y [`04-rubrica/03-guia-defensa.md`](04-rubrica/03-guia-defensa.md) (cómo funciona cada sistema y las preguntas probables)
4. Rúbrica: `00-fuentes/rebrica-evaluacio-juego-profesor.md` · GDD original del equipo: `00-fuentes/GDD_Turno_Nocturno_UTEZ.md`

## Dónde está cada cosa (lo más consultado)

| Para… | Documento |
| --- | --- |
| Ver qué fase sigue y qué está hecho | [`03-produccion/02-plan-maestro-fases.md`](03-produccion/02-plan-maestro-fases.md) |
| El registro de trabajo del edificio, objetos, personaje, monstruo, manos y sonido (rondas 1–7) | [`02-tecnico/20-fase7-interior-docencia4.md`](02-tecnico/20-fase7-interior-docencia4.md) |
| **La versión de terror** (y la normal): cómo se cambia, cómo está hecha, el análisis de la referencia (ronda 8) | [`02-tecnico/22-tema-terror.md`](02-tecnico/22-tema-terror.md) |
| Cómo se arma cada objeto, el personaje, el monstruo y las manos en Blender (y sus trampas) | [`05-arte/blender/props/LEEME.md`](05-arte/blender/props/LEEME.md) |
| La basura y las texturas del deterioro (terror) | [`05-arte/blender/terror/LEEME.md`](05-arte/blender/terror/LEEME.md) |
| Los 74 objetos con miniatura, nombre y medidas | [`05-arte/CATALOGO-OBJETOS.md`](05-arte/CATALOGO-OBJETOS.md) |
| **El sonido:** qué suena, cómo cambiarlo, dónde buscar más | [`05-arte/audio/LEEME.md`](05-arte/audio/LEEME.md) |
| Créditos y licencias de los sonidos | [`05-arte/audio/CREDITOS.md`](05-arte/audio/CREDITOS.md) |
| **Los niveles 2 y 3**, los gráficos ajustables, la interfaz, las animaciones y el balance (recta final, noviembre) | `02-tecnico/23`–`29` |
| **El `.exe`**: cómo se compila, qué se comparte, cómo se prueba y cómo se reporta un bug | [`02-tecnico/30-build-exe.md`](02-tecnico/30-build-exe.md) |
| **Guía del jugador**: introducción de cada nivel, objetivo en pantalla, mapa, brillo de objetos y FPS | [`02-tecnico/31-guia-del-jugador.md`](02-tecnico/31-guia-del-jugador.md) |
| **La explanada como lobby**: las puertas a Docencia 3, el Auditorio, el CEDIM y las Poolrooms, y cómo se conectan | [`02-tecnico/34-explanada-lobby.md`](02-tecnico/34-explanada-lobby.md) |
| **Los edificios del equipo**: Poolrooms (`32`), Docencia 3 (`33`), CEDIM (`35`) y Auditorio (`36`) | `02-tecnico/32`, `33`, `35`, `36` |
| **Biblioteca UTEZ y el Velador** (5.º edificio): la planta de 60 × 44, los tres Veladores por zona y los libros de los estantes | [`02-tecnico/38-nivel-biblioteca.md`](02-tecnico/38-nivel-biblioteca.md) · [`02-tecnico/39-asset-de-libros.md`](02-tecnico/39-asset-de-libros.md) |
| **El video del juego**: el modo presentación (recorre todos los niveles solo) y cómo grabarlo a MP4 | [`02-tecnico/40-presentacion-y-video.md`](02-tecnico/40-presentacion-y-video.md) |
| **Estado del proyecto y siguientes pasos** (qué falta para la entrega, quién y para cuándo) | [`03-produccion/03-estado-y-siguientes-pasos.md`](03-produccion/03-estado-y-siguientes-pasos.md) |
| **Nivel Poolrooms UTEZ y Jefe Araña**: complejo no lineal de 6 alas, 3 válvulas hidráulicas, IA en suelo seco/paredes/techo y kit de Blender | [`02-tecnico/32-nivel-poolrooms.md`](02-tecnico/32-nivel-poolrooms.md) · [`05-arte/blender/poolrooms/LEEME.md`](05-arte/blender/poolrooms/LEEME.md) |
| Repartir la defensa entre el equipo | [`03-produccion/01-roles-audio-animacion.md`](03-produccion/01-roles-audio-animacion.md) (final) |
| Capturas de las pruebas en Unity | `05-arte/exports-unity/` |
| Fotos de referencia del campus | `05-arte/referencias-utez/` |
| Resumen para retomar el proyecto (archivos, menús, convenciones) | `GitHub/TurnoNocturnoUTEZ/CONTEXTO-PASILLO-UTEZ.md` (junto al proyecto de Unity) |

---

## Estructura de esta carpeta

| Carpeta | Contenido |
| --- | --- |
| `00-fuentes/` | Docs originales profesor/equipo (referencia) |
| `01-definicion/` | Decisiones + GDD definitivo |
| `02-tecnico/` | Unity, MCP, arquitectura, una guía por sistema (01–36) |
| `03-produccion/` | Plan de fases, roles, lista de audio |
| `04-rubrica/` | Checklist de la rúbrica, guía de defensa y el análisis de septiembre |
| `05-arte/` | Blender (`blender/`, scripts en `blender/props/`), sonido (`audio/`), catálogo de objetos, referencias y capturas |

---

## Estado actual (2026-11-22)

| Pieza | Estado |
| --- | --- |
| Fases 0–6 (setup, jugador, sistemas, mundo, IA, 3 niveles, menús y guardado) | ✅ |
| Fase 7 (arte Blender + iluminación) | ✅ 7.1–7.7 y animaciones (7.x). Tema de terror ✅ (la versión normal se conserva: `Tools → TurnoNocturno → Tema`) |
| Tres niveles (Docencia 4, Apagón, El estacionamiento) | ✅ 2026-11-21 |
| Interfaz propia, animaciones, balance | ✅ 2026-11-22 |
| Fase 8 (audio) | ✅ 2026-09-18 (ronda 7) |
| Fase 9 (pulido, QA, build `.exe`) | Revisión propia ✅, extras ✅, `.exe` ✅ 2026-11-22 (`02-tecnico/30-build-exe.md`); falta la prueba del equipo |
| GDD definitivo 30/30 | ✅ 2026-11-22 |

El detalle, en el plan maestro.

**Proyecto Unity:** `C:\Users\oscar\Documents\GitHub\TurnoNocturnoUTEZ\TurnoNocturnoUTEZ`

---

## Reglas

- Seguir el **plan maestro**; no inventar alcance fuera del GDD sin anotarlo.
- Código del juego bajo `Assets/_Project/`.
- Cada sistema nuevo: explicación (qué / cómo / Inspector / prueba).
