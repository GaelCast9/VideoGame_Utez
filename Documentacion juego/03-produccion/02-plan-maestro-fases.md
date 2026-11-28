# Plan maestro de desarrollo — Turno Nocturno: UTEZ

**Fuente de diseño:** GDD de compañeros (`00-fuentes/GDD_Turno_Nocturno_UTEZ.md`)  
**Evaluación:** Rúbrica 3D (`00-fuentes/rebrica-evaluacio-juego-profesor.md`)  
**Motor:** Unity 6.6 URP + C# + Blender + MCP (Cursor ↔ Unity)

Este documento es la **hoja de ruta**. No se salta una fase completa sin cerrar su checklist.  
Cada fase tiene: objetivo, subfases, carpetas/scripts esperados, criterio de “listo”, y qué te explico.

---

## Cómo trabajamos en este chat (regla fija)

En **cada** entrega / subfase yo te digo:

1. **Qué hicimos** (archivos / objetos en Hierarchy).
2. **Cómo funciona** (concepto Unity o C# en lenguaje simple).
3. **Qué es código vs Inspector** (qué puedes tunear tú sin programar).
4. **Dónde vive** en la estructura de carpetas.
5. **Cómo probarlo** (Play + checklist corta).
6. **Qué queda pendiente** de esa subfase.

Tú: Unity abierto + MCP Running cuando toque escena; Play; reportar errores.

---

## Estructura de carpetas obligatoria (no improvisar)

```
Assets/
  _Project/
    Art/
      Models/
      Materials/
      Textures/
      Animations/
    Audio/
      Music/
      SFX/
      Mixers/
    Prefabs/
      Player/
      Enemies/
      Props/
      Interactables/
      UI/
    Scenes/
      Boot.unity          (más adelante)
      MainMenu.unity
      Dev_Sandbox.unity   (pruebas mecánicas — ahora SampleScene)
      Level_01.unity
      Level_02.unity
      Level_03.unity
    Scripts/
      Core/
      Player/             ← YA (PlayerMotor, PlayerLook, PlayerSetup)
      Flashlight/
      Interaction/
      Inventory/
      World/              (puertas, hide, noise)
      Enemy/
      UI/
      Systems/            (Audio, Save, Objectives)
    ScriptableObjects/
      Items/
      Enemy/
      Audio/
    Settings/
  Scenes/                 (template URP — migrar o dejar SampleScene)
  Settings/               (URP del template)
```

**Reglas:**

- Código del juego **solo** bajo `Assets/_Project/`.
- Un script ≈ una responsabilidad.
- Datos tuneables → `[SerializeField]` o ScriptableObject.
- Prefabs para todo lo reutilizable (puerta, locker, batería, enemigo).
- No editar 6 personas la misma escena grande: blockout por secciones / prefabs de aula.

Detalle vivo: `02-tecnico/02-arquitectura-unity.md`

---

## Mapa de fases (vista rápida)

| Fase | Nombre | Estado |
| --- | --- | --- |
| 0 | Setup (Unity, MCP, docs, repo) | **HECHA** |
| 1 | Prototipo jugador | **HECHA** (movimiento base) |
| 2 | Sistemas del jugador (linterna, interact, inventario, ruido) | **HECHA** ✅ |
| 3 | Mundo jugable (blockout, puertas, hide…) | **HECHA** ✅ |
| 4 | Enemigo IA (FSM + NavMesh) | **HECHA** (4.1–4.7 ✅) |
| 5 | Tres escenarios + progresión (rúbrica) | **HECHA** (5.1–5.5 ✅) |
| 6 | Menús, UI, victoria/derrota, guardado | **HECHA** (6.1–6.7 ✅; 6.7 = opciones de gráficos, 2026-11-21) |
| 7 | Arte Blender + iluminación | **HECHA** (7.1–7.7 y 7.x ✅ + terror ✅ + baños y ala de soporte ✅; 7.8–7.9 pospuestas a propósito) |
| 8 | Audio | **HECHA** (2026-09-18, ronda 7: 8.2–8.4 ✅; 8.1 con los volúmenes del banco) |
| 9 | Pulido, testing, build `.exe` | `.exe` ✅ 2026-11-22; falta la prueba del equipo |
| D | Documentación GDD 30 pts (en paralelo, sin bloquear código) | **HECHA** 2026-11-22 (GDD definitivo, checklist de rúbrica, guía de defensa) |

---

# FASE 0 — Setup

**Objetivo:** Poder trabajar con Cursor ↔ Unity sin fricción.

### Subfases

| ID | Subfase | Estado |
| --- | --- | --- |
| 0.1 | Proyecto Unity URP creado | ✅ |
| 0.2 | Docs en `Documentacion juego` | ✅ |
| 0.3 | MCP for Unity (CoplayDev) + Cursor | ✅ |
| 0.4 | Blender MCP (addon + Start Server) | ⬜ cuando toque arte |
| 0.5 | Git + `.gitignore` Unity en el repo del juego | ⬜ recomendado pronto |

**Criterio listo:** MCP verde, escena abre, se pueden crear objetos desde el chat.

---

# FASE 1 — Prototipo jugador ✅

**Objetivo:** Caminar en 1ª persona como en el GDD (base).

### Subfases

| ID | Subfase | Estado | Notas |
| --- | --- | --- | --- |
| 1.1 | Carpetas `_Project/Scripts/Player` | ✅ | |
| 1.2 | `PlayerMotor` (WASD, sprint, crouch, estamina, gravedad) | ✅ | |
| 1.3 | `PlayerLook` (mouse, ESC) | ✅ | |
| 1.4 | CharacterController + cámara FP en escena | ✅ | |
| 1.5 | Prefab `Player` | ✅ | Hecho en 2.1 |
| 1.6 | Head bobbing leve (GDD cámara) | ⬜ | Opcional polish Fase 2/8 |

**Qué aprendiste / recordar:**

- **GameObject + Components** = piezas en Hierarchy.
- **CharacterController** = movimiento sin Rigidbody físico completo.
- **Scripts** = lógica; números en **Inspector** = balance.
- **`Time.deltaTime`** = movimiento independiente de FPS (rúbrica).

**Criterio listo:** Play → moverse, mirar, sprint, agachar. ✅ (tú confirmaste)

Guía: `02-tecnico/05-jugador-primera-persona.md`

---

# FASE 2 — Sistemas del jugador ← **SIGUIENTE**

**Objetivo:** Completar lo que el GDD pide del jugador antes del enemigo complejo.

### Subfases (orden estricto)

| ID | Subfase | Scripts / assets | Explicaré |
| --- | --- | --- | --- |
| 2.1 | Prefab Player + limpieza escena Dev | Prefab en `Prefabs/Player/` ✅ | Qué es un Prefab y por qué |
| 2.2 | Linterna + batería | `FlashlightController` ✅ | Light Spot, consumo, F |
| 2.3 | Interacción genérica (E) | `Interactor`, `IInteractable` ✅ | Raycast, interfaces |
| 2.4 | Inventario simple | `Inventory`, `ItemDefinition` (SO) ✅ | ScriptableObjects |
| 2.5 | Recoger items (baterías, llaves test) | `ItemPickup` ✅ | Triggers / Interact |
| 2.6 | Sistema de ruido | `NoiseBus`, `PlayerNoiseEmitter` ✅ | Eventos C# / broadcast |
| 2.7 | Lanzar distractor | `DistractorThrower`, `DistractorProjectile` ✅ | Instanciar + física + ruido |

**Criterio listo Fase 2:**

- [x] F enciende/apaga linterna; batería baja y se recarga con item.
- [x] E recoge objeto y aparece en inventario (aunque sea log/UI mínima).
- [x] Sprint/pasos/lanzar generan “ruido” detectable (aunque aún no haya enemigo: debug gizmo o log).
- [x] Prefab Player reutilizable.

**Rúbrica que avanza:** controles, sistemas de recursos, feedback.

---

# FASE 3 — Mundo jugable (sin arte final)

**Objetivo:** Loop de escape con puzzles de acceso (GDD core loop).

### Subfases

| ID | Subfase | Contenido |
| --- | --- | --- |
| 3.1 | Blockout pasillo + 2 aulas (ProBuilder o cubos) | Escala humana ✅ |
| 3.2 | Puertas (abrir/cerrar + bloqueadas) | `Door` ✅ |
| 3.3 | Llaves / tarjetas nivel 1–2 | Items + `KeycardReader` |
| 3.4 | Escondites (locker) | `HideSpot` ✅ |
| 3.5 | Fusible + subestación (puzzle salida) | `ElectricalPanel` ✅ |
| 3.6 | Objectives / tracker | `ObjectiveTracker` ✅ |

**Criterio listo:** Sin enemigo aún, puedes recorrer: encontrar llave → abrir puerta → esconderte → colocar fusible (o simular victoria).

**Nota rúbrica:** el blockout debe poder partirse luego en **3 escenarios** (Fase 5).

---

# FASE 4 — Enemigo (IA)

**Objetivo:** Entidad invencible con FSM (GDD §12–13, §21).

### Subfases

| ID | Subfase | Estados |
| --- | --- | --- |
| 4.1 | NavMesh bake en blockout | ✅ |
| 4.2 | Enemigo placeholder + `EnemyBrain` | Idle/Wander ✅ |
| 4.3 | Visión (cono + raycast) | Chase ✅ |
| 4.4 | Oído (escucha NoiseEmitter) | Investigate ✅ |
| 4.5 | Catch → Game Over | ✅ |
| 4.6 | Search + sellados **por edificio** (1 rojo / 5 lockers) | ✅ |
| 4.7 | Escalado por fase (perfiles SO) + alerta al jugador | ✅ |

**Criterio listo (4.1–4.5):** Patrulla → te ve → persigue → atrapa; oye un distractor → investiga.  
**4.6:** Search; sellados rojos **por edificio** (regla 1/5); IA abre puertas y espera. Guía: `02-tecnico/15-fase4-search-escondites.md`  
**4.7:** Fácil → Media (llave) → Alta (energía) + alerta on-screen. Guía: `02-tecnico/16-fase4-dificultad.md`  
Salida: piso exterior + victoria al cruzar el portón.

---

# FASE 5 — Tres escenarios + progresión (rúbrica)

**Objetivo:** Cumplir “≥3 niveles/escenarios” y progresión.

| ID | Escenario | Qué cambia | Estado |
| --- | --- | --- | --- |
| 5.1 | `Level_01` — Lab + pasillo | Easy, llave, completo | ✅ |
| 5.2 | `Level_02` — Ala aulas | Media, fusible, completo | ✅ |
| 5.3 | `Level_03` — Subestación + portón | Alta, escape | ✅ |
| 5.4 | Flujo entre niveles | Carga L01→L02→L03 | ✅ |
| 5.5 | Victoria en Level_03 | VictoryDirector al escapar | ✅ |

Guía: `02-tecnico/17-fase5-tres-escenarios.md`  
**Cómo jugar:** abre solo `Level_01` → Play → la run carga sola L02 y L03.

---

# FASE 6 — Menús, UI, guardado

| ID | Subfase | Estado |
| --- | --- | --- |
| 6.1 | Main Menu (Nueva / Continuar / Opciones / Salir) | ✅ |
| 6.2 | Pause (ESC) | ✅ |
| 6.3 | Game Over / Victoria → menú | ✅ |
| 6.4 | Prompt “E — …” + estamina/batería | ✅ |
| 6.5 | Checkpoints en PCs (GDD §26) | ✅ |
| 6.6 | Boot scene + GameManager | ✅ |
| 6.7 | **Opciones de gráficos**: 5 niveles (Muy bajo → Ultra = lo de antes), detección de la PC, menú Opciones → Gráficos | ✅ 2026-11-21 — `02-tecnico/23-opciones-graficos.md` |

**Criterio listo:** Iniciar → jugar → pausar → morir/ganar → volver al menú sin crash. ✅  
Guía: `02-tecnico/18-fase6-menus-ui-guardado.md`

---

# FASE 7 — Arte (Blender) + iluminación

**Edificio elegido: Docencia 4.** Sus dos plantas + su exterior dan los tres escenarios de la
Fase 5. No hace falta inventar tres edificios.

| ID | Subfase | Estado |
| --- | --- | --- |
| 7.1 | Blender + MCP + carpetas + plan de alcance | ✅ |
| 7.2 | Kit modular del pasillo (Docencia 4, planta baja) | ✅ |
| 7.3 | Horneado de texturas + export FBX + materiales URP en Unity | ✅ |
| 7.4 | **El pasillo se vuelve `Level_01` jugable** (sin Blender) | ✅ 2026-09-09 |
| 7.5 | Aula tipo + Lab de cómputo (escenas aditivas) | ✅ 2026-09-09 |
| 7.6 | Vestíbulo + escaleras + planta alta | ✅ 2026-09-09 |
| 7.6b | **Versión de terror** del edificio (la normal se conserva; se cambia con `Tools → TurnoNocturno → Tema`) | ✅ 2026-09-19 — `02-tecnico/22-tema-terror.md` |
| 7.6c | **Baños de alumnos y ala de Soporte y Sistemas** (centro de cómputo, oficina de soporte, bodega y baños de docentes) | ✅ 2026-09-23 — `02-tecnico/20-fase7-interior-docencia4.md` (ronda 9) |
| 7.6d | **Puertas de verdad, paso libre y optimización** (streaming de salas, sombras, mipmaps) | ✅ 2026-09-23 — ronda 10 |
| 7.6e | **Planta alta con salas**: Aula 201, Aula 202, Laboratorio 2 y baño, repetidas de las de abajo | ✅ 2026-11-21 — `20-fase7-interior-docencia4.md` ("Planta alta con salas") |
| 7.6f | **Juego de la planta alta**: la llave arriba, casilleros, objetos, el monstruo sube por la escalera, ventana al fondo | ✅ 2026-11-21 — `20-fase7-interior-docencia4.md` ("Planta alta: el juego") |
| 7.7 | Exterior conectado + Level_03 (salida al portón) | ✅ 2026-11-21 — `02-tecnico/26-nivel3-exterior.md` |
| 7.8 | Detalle de entorno + Docencia 3 con su desnivel | **Pospuesto a propósito** |
| 7.9 | Resto del campus (extra, no rúbrica) | Pendiente |
| 7.x | Animaciones mínimas (puerta, enemigo idle/walk/catch) | ✅ 2026-11-22 — posturas por estado, la atrapada, la puerta empujada (`02-tecnico/28-animaciones.md`) |

**Por qué el interior va antes que el detalle del exterior:** el arte todavía no se juega
(el pasillo vive en una escena de prueba), y el interior es lo que define la huella real del
edificio — detallar el jardín antes es arriesgarse a rehacerlo. Razones completas y tareas
por subfase en la guía.

**Alcance:** 1 edificio / kit modular primero → salones → no todo el campus de golpe.  
Guía interior + orden de trabajo: `02-tecnico/20-fase7-interior-docencia4.md`  
Guía del pasillo: `02-tecnico/19-fase7-arte-blender.md`  
Refs: `05-arte/referencias-utez/` · Blends: `05-arte/blender/`

---

# FASE 8 — Audio ✅ **HECHA (2026-09-18)**

| ID | Subfase | Estado |
| --- | --- | --- |
| 8.1 | Audio Mixer (Master / Music / SFX) | ✅ Sin mixer: un volumen por familia en `BancoSonidos.asset` + el volumen maestro de los menús |
| 8.2 | Pasos, linterna, puertas, UI | ✅ |
| 8.3 | Ambiente + stinger chase | ✅ (más sustos lejanos, latido por miedo, campana al completar el nivel) |
| 8.4 | Pasos enemigo (información de distancia) | ✅ Cada pata que planta suena donde pisa; respiración y gruñidos en 3D |

Sonidos de Kenney (CC0) y Mixkit (licencia gratuita para videojuegos).  
Guía (qué suena, cómo cambiarlo, dónde buscar más): `05-arte/audio/LEEME.md` ·
Créditos: `05-arte/audio/CREDITOS.md` · Registro: `02-tecnico/20-fase7-interior-docencia4.md`
→ "ronda 7".  
Lista de sonidos: `03-produccion/01-roles-audio-animacion.md`

---

# FASE 9 — Pulido, QA, build

| ID | Subfase |
| --- | --- |
| 9.1 | Pass de bugs (checklist rúbrica) — revisión propia ✅ 2026-11-22; falta lo que reporte el equipo con el `.exe` |
| 9.2 | Balance IA / batería / estamina ✅ 2026-11-22 (`02-tecnico/29-balance-y-revision.md`) |
| 9.3 | Build Windows `.exe` ✅ 2026-11-22 (`02-tecnico/30-build-exe.md`) |
| 9.4 | Ensayo de defensa (cada quién explica su módulo) — pendiente; material: `04-rubrica/03-guia-defensa.md` |
| 9.5 | Criterios GDD §30 cumplidos ✅ (falta la partida completa del equipo en el `.exe`) |

---

# FASE D — Documentación (paralelo, no bloquea)

| ID | Entrega |
| --- | --- |
| D.1 | GDD definitivo 30 pts (refinar el de compañeros) |
| D.2 | Checklist rúbrica punto a punto |
| D.3 | Actualizar este plan al cerrar cada fase |
| D.4 | Roles del equipo con nombres |

---

## Recta final: orden acordado el 2026-11-21 (entrega en 2 semanas, ~2026-12-05)

Se revisó todo contra la rúbrica (`00-fuentes/rebrica-evaluacio-juego-profesor.md`). Los dos
riesgos serios son estos: **nunca se había hecho un `.exe`**, que es condición para aprobar, y
**los niveles 2 y 3 eran bloques grises**.

| # | Qué | Por qué (rúbrica) |
| --- | --- | --- |
| 1 | **Primer build `.exe` + limpieza** (fuera SampleScene y restos de prueba, avisos obsoletos, scripts viejos que pisan la lista del build). ✅ 2026-11-22 (`02-tecnico/30-build-exe.md`): los tres niveles y el menú abren en el `.exe` sin excepciones | Build y estabilidad 7 pts + condición mínima |
| 2 | **Nivel 2 — Apagón**: el mismo edificio a oscuras, luces de emergencia, monstruo más rápido, el fusible en el ala de Soporte. Reemplaza el bloque gris. ✅ 2026-11-21 (`02-tecnico/25-nivel2-apagon.md`), junto con **el monstruo que entra a las salas** | Materiales/iluminación, diseño 3D, "segundo nivel que modifique la experiencia" |
| 3 | **Nivel 3 — Exterior (7.7)**: vestíbulo → estacionamiento → portón, con el exterior de Blender. ✅ 2026-11-21 (`02-tecnico/26-nivel3-exterior.md`) | Ídem + cierre de la run |
| 4 | **Interfaz con identidad**: un tema propio para menús y HUD, y el menú principal con el pasillo de fondo. ✅ 2026-11-22 (`02-tecnico/27-interfaz-tema.md`) | UI coherente con el arte (2 pts), legibilidad |
| 5 | **Animaciones (7.x)**: estados claros del monstruo, puertas y manos. ✅ 2026-11-22 (`02-tecnico/28-animaciones.md`) | Modelos y animaciones (6 pts) |
| 6 | **Bugs y balance (9.1-9.2)** con lo que reporte el equipo jugando el `.exe`. Revisión propia ✅ 2026-11-22 (`02-tecnico/29-balance-y-revision.md`); falta lo que reporte el equipo | Estabilidad |
| 7 | **GDD definitivo, checklist de rúbrica, roles y guía de defensa (D, 9.4)**. ✅ 2026-11-22 (`01-definicion/GDD-DEFINITIVO.md`, `04-rubrica/02-checklist-rubrica.md`, `04-rubrica/03-guia-defensa.md`) | Defensa individual 5 pts + 30 % en preguntas |
| 8 | Extras baratos: sensibilidad del mouse, control, tutorial de los primeros minutos. ✅ 2026-11-22 (sensibilidad e invertir Y; control en el juego; tutorial de una vez en el nivel 1) | Sobresalientes |

**Decisiones del 2026-11-21:** el nivel 2 es "Apagón". **El monstruo puede entrar a las salas**
(cierra la decisión abierta desde 7.5). El experimento PSX se descartó: se borró su stash.

---

## Checklist anti-olvido (siempre visible)

- [ ] ¿Está en `_Project/`?
- [ ] ¿Hay Prefab si se reutiliza?
- [ ] ¿Números en Inspector / ScriptableObject?
- [ ] ¿Documentado en un MD corto de la fase?
- [ ] ¿Probado en Play?
- [ ] ¿Avanza GDD o rúbrica? Si no, ¿por qué lo hacemos?

---

## Estado al 2026-11-21

- Fases 0-6 y 8: ✅. Además 6.7, las opciones de gráficos (5 niveles y detección de la PC).
- Fase 7: 7.1-7.6f ✅. Docencia 4 con **dos plantas jugables**: la llave está arriba, el
  monstruo sube por la escalera y hay ventana al fondo del pasillo de arriba. Occlusion culling
  re-horneado.
- 2026-11-21, segunda parte: el **nivel 2 (Apagón)** y el **nivel 3 (el estacionamiento, con el
  exterior de Blender)** reemplazan los bloques grises. Las tres partes de la run ya son
  Docencia 4. Además se arreglaron los cierres del editor: el GPU Resident Drawer quedó apagado.
- 2026-11-22: **interfaz con identidad**. Una piel propia (vino UTEZ, hueso, fluorescente; Special
  Elite y Barlow Condensed) para menús, pausa, HUD y pantallas finales, y el menú principal con el
  pasillo de terror de fondo.
- 2026-11-22: **animaciones**. El monstruo tiene una postura por estado (oye, persigue agachado, olfatea, se lanza). La atrapada dura un segundo antes de la derrota y la puerta que abre el monstruo sale de golpe.
- 2026-11-22: **balance y revisión propia**. Linterna 1.5/s con 40 al empezar. El monstruo ya alcanza caminando en Media y Difícil. Hay una segunda batería en el nivel 3 y no se puede pausar en la atrapada.
- 2026-11-22: **GDD definitivo, checklist de rúbrica, guía de defensa**. Extras: sensibilidad del mouse, soporte de control y tutorial integrado.
- 2026-11-22: **el `.exe`** (282 MB, Windows 64). La IA ahora busca donde te vio por última vez y oye menos a través del piso.
- 2026-11-22: **guía del jugador** (pedido del usuario tras el primer `.exe`): introducción de cada nivel, objetivo siempre en pantalla, mapa del edificio (M), objetos que brillan, FPS desde el inicio (F3) y "Cómo jugar" (`02-tecnico/31-guia-del-jugador.md`).
- 2026-11-24: **Nivel Poolrooms UTEZ y Jefe Araña Gigante** (`Level_Poolrooms.unity`, `02-tecnico/32-nivel-poolrooms.md`): complejo subterráneo no lineal de 6 alas (`68 × 76 m`) generado desde Blender (`05-arte/blender/poolrooms/01_poolrooms.py`), 3 válvulas hidráulicas (`PoolValve.cs`), esclusa del fusible industrial, iluminación oscura focalizada por tragaluz con sombras suaves, batería extendida 5× y Jefe Araña (`PoolSpiderBoss.cs`) que camina por suelo seco, paredes y techo sin entrar jamás al agua.
- 2026-11-25 al 27: **Docencia 3 y el CEDIM** (Lalo, `33-nivel-docencia-3.md`) y **el Auditorio** (Josué).
- 2026-11-28: **la explanada como lobby** (pedido del usuario). Se integraron los cuatro edificios del equipo: las puertas tienen estado, al terminar un edificio vuelves frente a su puerta, y el portón abre con los cuatro (`02-tecnico/34-explanada-lobby.md`). La puerta de las Poolrooms está en la malla del este.
- Siguiente: que el equipo juegue el `.exe` en sus PCs y reporte (paso 6, `02-tecnico/30-build-exe.md`).

## Estado al 2026-09-09 (histórico)

- Fase 0–6: ✅  
- Fase 7: **EN CURSO** — 7.1 a **7.6 cerradas**. Docencia 4 es recorrible: pasillo de planta
  baja, 4 aulas (una es laboratorio de cómputo), vestíbulo con escalera, **planta alta**,
  los **dos baños de alumnos** y el **ala de Soporte y Sistemas** (cómputo, soporte, bodega y
  baños de docentes). Todo como escenas aditivas. Play limpio, sin errores.  
- **Pendiente heredado de la ronda 9:** `Aula_103` se recortó a 10 m y cedió su puerta al baño
  de mujeres; se queda sin entrada hasta que se rediseñe el aula (siguiente encargo).  
- **Siguiente concreto: 7.7** — exportar el exterior a Unity y cuadrarlo con el interior.  
- Plan detallado del interior: `02-tecnico/20-fase7-interior-docencia4.md`  
- **Bloqueo resuelto:** el edificio mide **20 m de fondo**. El exterior está modelado con 14 m,
  así que **hay que ensancharlo** cuando se retome (7.7).  
- **Decisión abierta:** si el enemigo puede entrar o no a las aulas (hoy no puede).  
