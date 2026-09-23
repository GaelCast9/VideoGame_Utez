# README — Documentación Turno Nocturno: UTEZ

Carpeta maestra del proyecto (Unity + C# + Blender).

## Empieza aquí

1. **Plan de desarrollo (fases):** [`03-produccion/02-plan-maestro-fases.md`](03-produccion/02-plan-maestro-fases.md) ← **hoja de ruta**
2. GDD equipo: `00-fuentes/GDD_Turno_Nocturno_UTEZ.md`
3. Rúbrica: `00-fuentes/rebrica-evaluacio-juego-profesor.md`
4. Jugador actual: `02-tecnico/05-jugador-primera-persona.md`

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
| Capturas de las pruebas en Unity | `05-arte/exports-unity/` |
| Fotos de referencia del campus | `05-arte/referencias-utez/` |
| Resumen para retomar el proyecto (archivos, menús, convenciones) | `GitHub/TurnoNocturnoUTEZ/CONTEXTO-PASILLO-UTEZ.md` (junto al proyecto de Unity) |

---

## Estructura de esta carpeta

| Carpeta | Contenido |
| --- | --- |
| `00-fuentes/` | Docs originales profesor/equipo (referencia) |
| `01-definicion/` | Decisiones + GDD definitivo |
| `02-tecnico/` | Unity, MCP, arquitectura, una guía por sistema (01–21) |
| `03-produccion/` | Plan de fases, roles, lista de audio |
| `04-rubrica/` | Análisis vs evaluación |
| `05-arte/` | Blender (`blender/`, scripts en `blender/props/`), sonido (`audio/`), catálogo de objetos, referencias y capturas |

---

## Estado actual (2026-09-18)

| Pieza | Estado |
| --- | --- |
| Fases 0–6 (setup, jugador, sistemas, mundo, IA, 3 niveles, menús y guardado) | ✅ |
| Fase 7 (arte Blender + iluminación) | En curso: 7.1–7.6 ✅, sigue 7.7 (exterior). **Tema de terror** ✅ 2026-09-19 (el proyecto quedó en terror; la versión normal se conserva y se cambia con `Tools → TurnoNocturno → Tema`) |
| Fase 8 (audio) | ✅ 2026-09-18 (ronda 7) |
| Fase 9 (pulido, QA, build `.exe`) | ⬜ |
| GDD definitivo 30/30 | En paralelo |

El detalle, en el plan maestro.

**Proyecto Unity:** `C:\Users\oscar\Documents\GitHub\TurnoNocturnoUTEZ\TurnoNocturnoUTEZ`

---

## Reglas

- Seguir el **plan maestro**; no inventar alcance fuera del GDD sin anotarlo.
- Código del juego bajo `Assets/_Project/`.
- Cada sistema nuevo: explicación (qué / cómo / Inspector / prueba).
