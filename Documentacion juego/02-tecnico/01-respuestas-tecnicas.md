# Respuestas técnicas — Unity, Blender, IA, MCP, stack

Documento para alguien que **nunca ha usado Unity**. Lenguaje directo.

---

## 1. ¿Qué es Unity y qué es Blender?

| Herramienta | Para qué sirve en TU juego |
| --- | --- |
| **Unity** | El **motor**: aquí se arma el juego jugable. Escenas, jugador, enemigo, luces, UI, física, build `.exe`. Se programa en **C#**. |
| **Blender** | El **taller 3D**: modelos (pasillos, aulas, props, personaje, entidad), UVs, texturas básicas, animaciones. **No** es el juego; es donde fabricas los assets y luego los **importas** a Unity (`.fbx`). |

**Flujo típico:**

```
Fotos UTEZ → Blockout en Unity (cajas grises)
     ↓
Modelos modulares en Blender (pared, puerta, pupitre…)
     ↓
Importar a Unity → iluminar, scripts, IA, audio → Build
```

Sí: para “replicar la universidad” usarás **los dos**. Blender para piezas; Unity para ensamblar el campus jugable. Empieza siempre con **blockout** (formas grises) en Unity; no modeles todo el campus en Blender desde el día 1.

---

## 2. ¿Hay frameworks / librerías / dependencias?

En Unity no es como Node (`npm`) o .NET web puro, pero sí hay “paquetes”:

| Concepto | Qué es | Ejemplos que sí vas a usar |
| --- | --- | --- |
| **Unity Package Manager (UPM)** | Dependencias oficiales del motor | Input System, Cinemachine, AI Navigation (NavMesh), URP |
| **Asset Store / packages** | Assets o sistemas listos | ProBuilder (blockout), TextMeshPro (UI texto) |
| **NuGet / DLLs** | Menos común en juegos académicos | Solo si hace falta |
| **Tu código C#** | Scripts en `Assets/Scripts/` | PlayerController, EnemyAI, Inventory… |

**Stack recomendado para este proyecto (MVP escolar):**

- Unity **6** o **2022 LTS** (elige UNA y no cambies)
- Render Pipeline: **URP** (Universal Render Pipeline) — mejor para terror + linterna + rendimiento
- Input: **New Input System**
- Navegación IA: **AI Navigation** (NavMesh)
- UI: **UI Toolkit** o uGUI clásico + TextMeshPro (uGUI es más fácil para principiantes)
- Lenguaje: **C#** (obligatorio según tu curso)

No necesitas un “framework” tipo React. Unity **es** el framework.

---

## 3. Cómo se conecta la IA (Cursor / Claude / Codex) con Unity y Blender

### Blender

Ya tienes MCP de Blender (`user-blender` en Cursor). Sirve para: info de escena, ejecutar código Python en Blender, assets. Útil para modelado asistido.

### Unity

Unity **no trae MCP oficial nativo** tan maduro como Blender. Opciones reales:

| Opción | Pros | Contras | Recomendación |
| --- | --- | --- | --- |
| **Cursor editando scripts C# + tú en Unity Editor** | Simple, estable, no se rompe | La IA no “ve” la escena sola | **Principal para el curso** |
| **Unity MCP / bridges comunitarios** (p. ej. bridges que exponen el Editor) | La IA puede manipular escenas | Inestable, setup, tokens, riesgo de romper escenas | Opcional más adelante |
| **Claude Code / Codex en terminal** sobre el repo | Buenos para refactors y scripts | No ven Hierarchy/Inspector | Complemento de código |
| **Fotos / capturas del Editor** pegadas en el chat | La IA entiende tu escena | Manual | Muy útil cuando estás perdido |

**Mejor flujo práctico (ahorra tokens):**

1. **1 IA principal de coding** (Cursor Agent o Claude Code) para C# y arquitectura.
2. **Tú** haces en Unity lo visual: Hierarchy, Prefabs, Lighting, NavMesh bake.
3. Blender MCP solo cuando toque modelar/arreglar assets.
4. No pagues 3 suscripciones “por si acaso”. Con **1 fuerte + Cursor** alcanza. Segunda suscripción solo si la primera se te acaba o quieres un modelo distinto para diseño/audio docs.

**Sobre “combinar Cursor + Claude Code + Codex”:**  
Se puede, pero duplica costo y contexto. Regla: **una IA escribe código; la otra revisa o documenta**. No las hagas las tres lo mismo.

---

## 4. Quién hace sonido y animaciones

### Roles recomendados (equipo de ~6)

| Rol | Responsabilidad | Herramientas |
| --- | --- | --- |
| Programación (2) | Player, IA, inventarios, UI lógica, build | Unity + C# + Cursor |
| Nivel / Level Design (1) | Blockout, flujo de mapa, puzzles, NavMesh | Unity ProBuilder |
| Arte 3D (1–2) | Módulos UTEZ, props, entidad | Blender |
| Audio (1, puede ser compartido) | Ambiente, pasos, chase stinger, UI | Ver abajo |
| Animación | Puertas, jumpscare, idle/walk entidad, manos FPS | Blender → Unity Animator |

### Audio — herramientas

| Herramienta | Para qué | Notas |
| --- | --- | --- |
| **Reaper** (gratis eval / barato) | Editar SFX y loops | Estándar indie |
| **Audacity** (gratis) | Cortes rápidos, ruido, normalizar | Suficiente para MVP |
| **Waveform Free (Tracktion)** | DAW completa gratis | Buena si alguien del equipo ya la vio en videos |
| **Freesound.org / Pixabay / OpenGameArt** | SFX con licencia | Citar siempre en créditos |
| **Unity Audio Mixer** | Volúmenes, ducking en chase | Obligatoria en motor |
| **Bosca Ceoil / BeepBox / GarageBand** | Música simple / dron | Si nadie es músico |

Para terror universitario: **80% ambiente + pasos + respiración + 1 tema de chase**. No necesitas orquesta.

### Animaciones — flujo

1. Rig simple en Blender (o Mixamo para humanoide si aplica).
2. Export `.fbx` con animaciones.
3. En Unity: **Animator Controller** (Idle → Walk → Chase → Attack/Catch).
4. Para jugador en 1ª persona: a menudo solo **manos + linterna** animadas, no cuerpo completo.

---

## 5. Arquitectura de carpetas (como software modular)

Sí: se parece a una arquitectura modular. En Unity la unidad modular es el **Prefab + Script + ScriptableObject**, no carpetas solas; pero las carpetas organizan el cerebro del equipo.

### Estructura recomendada de `Assets/`

```
Assets/
  _Project/                 ← TODO lo vuestro (evita mezclar con packages)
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
      UI/
    Scenes/
      Boot.unity
      MainMenu.unity
      Level_01.unity
      Level_02.unity
      Level_03.unity
    Scripts/
      Core/           ← GameManager, SceneLoader, Save
      Player/
      Enemy/
      Interaction/
      Inventory/
      UI/
      Systems/        ← Audio, Lighting, Objectives
    ScriptableObjects/
      Items/
      EnemyProfiles/
    Settings/         ← Input Actions, URP assets
  ThirdParty/             ← assets externos, nunca tocar scripts a lo loco
```

### Patrones de código recomendados (MVP)

| Patrón | Uso |
| --- | --- |
| **Componentes** (MonoBehaviour) | Una responsabilidad por script (`PlayerMove`, `Flashlight`, `Interactor`) |
| **ScriptableObjects** | Datos: items, perfiles de enemigo, dificultad — sin hardcodear números |
| **Singleton ligero / Service Locator** | Solo `GameManager`, `AudioManager` (no abuses) |
| **FSM (máquina de estados)** | IA del enemigo (Idle → Investigate → Chase → Search) |
| **Eventos (C# events / UnityEvents)** | “Jugador hizo ruido”, “Puerta abierta”, “Game Over” — desacopla sistemas |
| **Interfaces** | `IInteractable`, `IHideSpot`, `INoiseSource` |

Esto es el equivalente a **arquitectura modular** en juegos. No necesitas Clean Architecture completa para un integrador; sí necesitas **separación clara** para que 6 personas no se pisen.

Detalle completo → `02-tecnico/02-arquitectura-unity.md` (se ampliará cuando cerremos el GDD).

---

## 6. Cómo te voy a enseñar Unity en el proceso

Cuando implementemos algo, siempre en este formato:

1. **Qué es** (concepto Unity: Scene, GameObject, Component, Prefab…)
2. **Dónde se hace en la UI** (Hierarchy / Inspector / Project)
3. **Qué es código** vs **qué es configuración en Inspector**
4. **Cómo lo modificas tú** sin tocar código (si aplica)

Ejemplo: la velocidad del jugador suele ser un `float` en el Inspector del script; no hay que recompilar lógica para tunearla.
