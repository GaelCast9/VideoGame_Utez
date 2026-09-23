# Cómo vamos a construir el juego (Cursor + Unity + Blender)

**Decisión de diseño:** nos acoplamos al GDD de compañeros (`00-fuentes/GDD_Turno_Nocturno_UTEZ.md`).  
Solo / persecución-escondite / sin armas / IA tipo Alien Isolation / campus UTEZ nocturno.

---

## Respuesta directa: ¿tiene Unity MCP?

**Sí.** Para este proyecto usamos **MCP for Unity (CoplayDev)** — mejor opción práctica con Cursor en Unity 6.6: gratis, control del Editor, sin depender de la suscripción Unity AI.

Guía paso a paso desde cero: `02-tecnico/04-setup-paso-a-paso.md`.

| Opción | Cuándo usarla |
| --- | --- |
| **CoplayDev (elegida)** | Curso + Cursor + menos fricción |
| Unity MCP oficial (AI Assistant) | Solo si ya tienes Unity AI activado y prefieres el stack oficial |

---

## Blender MCP (el que ya tienes)

En esta sesión aparece el namespace `user-blender`.

**Estado ahora:** intenté `get_addon_status` → *Could not connect to Blender*.  
Eso significa: Blender **no está abierto** o el **addon MCP no está corriendo**.

### Para conectarlo

1. Abre **Blender**.
2. Activa/ejecuta el addon de Blender MCP (el que instalaste para Cursor).
3. Déjalo escuchando (puerto del addon).
4. En Cursor, el MCP `user-blender` debe quedar verde.
5. Ahí sí: puedo leer la escena, ejecutar código, ayudarte a modelar módulos del campus.

**¿Hay algo mejor que Blender MCP?**  
Para modelar UTEZ: Blender + MCP es lo correcto. Alternativas (Maya, 3ds Max) no aportan para este proyecto.  
Para el **juego jugable**, lo “mejor” es **Unity MCP + scripts**, no Blender.

---

## Cómo te voy a ayudar a programar en Unity (paso a paso)

### Fase 0 — Setup (esta semana)

1. Crear proyecto Unity (URP, 3D).
2. Abrir **esa carpeta del proyecto** en Cursor (o multi-root con esta documentación).
3. (Opcional pero recomendado) Instalar **MCP for Unity**.
4. Crear estructura de carpetas `_Project/` como en `02-arquitectura-unity.md`.

### Fase 1 — Primer Playable (cubo que camina)

Aunque no haya modelos de la UTEZ:

- Escena con suelo + luces
- Capsule = jugador
- Script movimiento WASD + mouse look
- Sprint + crouch + stamina
- Cámara 1ª persona

Yo te entrego el C# y te digo:

- Qué GameObject crear
- Qué componentes agregar (Character Controller, etc.)
- Qué valores poner en el Inspector
- Qué es código vs qué es configuración visual

### Fase 2 — Mecánicas del GDD

En orden del GDD de compañeros:

1. Linterna + batería  
2. Interactuar (E) + puertas  
3. Inventario llaves/tarjetas  
4. Escondites (lockers)  
5. Distractores (lanzar)  
6. Enemigo NavMesh FSM  
7. Victoria / derrota  
8. Menús  
9. 3 escenarios (para rúbrica)  
10. Arte Blender encima del blockout  

### Cómo se ve una sesión típica

```
Tú: "Unity abierto, escena vacía, ¿hacemos el jugador?"
Yo: creo PlayerController.cs + te indico setup en Inspector
Tú: Play → me pegas error o dices "funciona pero gira raro"
Yo: ajustamos sensibilidad / mouse lock / deltaTime
```

Si hay MCP Unity:

```
Tú: Unity + MCP conectados
Yo: creo el objeto Player en la escena, asigno componentes, te dejo el script
```

---

## Instalación recomendada — MCP for Unity (CoplayDev)

Cuando tengas el proyecto creado:

### En Unity

1. `Window` → `Package Manager` → `+` → **Add package from git URL**
2. Pegar (versión fija recomendada):

```
https://github.com/CoplayDev/unity-mcp.git?path=/MCPForUnity#v10.0.0
```

Si `#v10.0.0` falla, probar sin tag:

```
https://github.com/CoplayDev/unity-mcp.git?path=/MCPForUnity
```

3. `Window` → `MCP for Unity` → **Configure All Detected Clients** (incluye Cursor).

### Requisitos extra

- Python 3.10+ y [`uv`](https://docs.astral.sh/uv/) (el README del package lo indica).
- Unity Editor **abierto** con el proyecto mientras usamos el MCP.

### Alternativa oficial (si usas Unity 6 + AI Assistant)

1. Instalar package AI Assistant.
2. `Edit` → `Project Settings` → `AI` → `Unity MCP` → Bridge Running.
3. Integrations → Cursor → Configure  
   o manual en MCP de Cursor con:

```json
{
  "mcpServers": {
    "unity-mcp": {
      "command": "C:\\Users\\oscar\\.unity\\relay\\relay_win.exe",
      "args": ["--mcp"]
    }
  }
}
```

4. Aprobar Pending Connection en Unity.

---

## Qué NO necesitamos para empezar mañana

- Modelar toda la UTEZ
- Multiplayer
- Sonido final
- IA “que aprende de verdad” (con FSM + ruido/visión basta al inicio)

**Sí necesitamos:** proyecto Unity creado + esta carpeta de docs + (ideal) repo Git del juego.

---

## Próximo paso concreto (tú)

Responde con esto y arrancamos el prototipo:

1. ¿Qué versión de Unity instalaste? (Help → About, o Hub)
2. ¿Ya creaste un proyecto vacío? Si sí, ¿ruta de la carpeta?
3. ¿Quieres instalar MCP Unity ahora (CoplayDev) o primero scripts a mano?
4. Blender: ¿ya tienes el addon MCP instalado? (sí/no)
