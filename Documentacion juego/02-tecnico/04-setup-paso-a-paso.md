# Setup desde cero — Unity 6.6 + MCP + Blender

**Unity:** 6.6 (`6000.6.0f1`)  
**MCP Unity elegido:** **MCP for Unity (CoplayDev)** — gratis, hecho para Cursor, más control del Editor sin pagar Unity AI.  
**MCP Blender:** addon Blender MCP + servidor `uvx blender-mcp` (ya aparece en Cursor como `user-blender` cuando está activo).

> Honestidad: “casi sin intervenciones” = yo hago scripts + (con MCP) objetos/escena. Tú aún debes: abrir Unity/Blender, dar Play, aprobar instalaciones, y a veces un clic de configuración. Eso es normal.

---

## Orden de pasos (no saltes)

| Paso | Qué | Estado |
| --- | --- | --- |
| 0 | Instalar `uv` (Python runner para MCPs) | **LISTO** (`uv 0.12.7` en tu PC) |
| 1 | Crear proyecto Unity (URP 3D) | **LISTO** — Unity `6000.6.0f1` |
| 2 | Abrir proyecto en Cursor (multi-root con docs) | **LISTO** (workspace multi-root) |
| 3 | Instalar MCP for Unity (CoplayDev) | **LISTO** (v10.2.0) |
| 4 | Conectar Cursor ↔ Unity | **LISTO** (48 tools, HTTP 8080) |
| 5 | Primer test: cubo / jugador | **LISTO** (Ground + MCP_TestCube creados vía MCP) → siguiente: jugador 1ª persona |
| 6 | Blender desde cero + Start MCP Server | Después del prototipo básico |

**Ruta real del proyecto Unity:**  
`C:\Users\oscar\Documents\GitHub\TurnoNocturnoUTEZ\TurnoNocturnoUTEZ`  
(Hub anidó nombre + carpeta; trabajamos en la carpeta interna que tiene `Assets`.)

---

## PASO 0 — Instalar `uv` (necesario para Unity MCP y Blender MCP)

Abre **PowerShell** o la terminal de Cursor y ejecuta:

```powershell
powershell -ExecutionPolicy ByPass -c "irm https://astral.sh/uv/install.ps1 | iex"
```

Cierra y vuelve a abrir la terminal. Verifica:

```powershell
uv --version
uvx --version
```

Si falla, reinicia Cursor completo.

---

## PASO 1 — Crear el proyecto en Unity Hub (haz esto AHORA)

En la pantalla que tienes (**Configuración Inicial**):

1. Abajo a la derecha: haz clic en **Omitir configuración**  
   (el tutorial “Get Started” no es nuestro juego; lo saltamos).
2. Ve a la pestaña **Proyectos** (menú izquierdo).
3. Clic en **Nuevo proyecto** (o “New project”).
4. Arriba, asegúrate de que el Editor sea **Unity 6.6 (6000.6.0f1)**.
5. Elige plantilla:
   - **Universal 3D** / **3D (URP)** / **URP**  
   - Nombre exacto puede variar; lo importante es que diga **URP** o **Universal**.
   - **NO** elijas “Built-in”, “HDRP”, ni “2D”.
6. **Nombre del proyecto:** `TurnoNocturnoUTEZ`
7. **Ubicación:**  
   `C:\Users\oscar\Documents\GitHub\TurnoNocturnoUTEZ`  
   (o `C:\Users\oscar\Documents\TurnoNocturnoUTEZ` si no usas GitHub folder).  
   Crea la carpeta padre si hace falta; Hub crea la del proyecto.
8. Clic en **Crear proyecto** / **Create project**.
9. Espera a que abra el Editor (primera vez tarda varios minutos).

Cuando el Editor esté abierto y veas Hierarchy / Scene / Game / Inspector, **responde aquí**:

- “Proyecto creado” + la **ruta completa** de la carpeta  
- Captura si quieres

→ Entonces hacemos el **PASO 2** (abrir en Cursor) y **PASO 3** (MCP).

---

## PASO 2 — Abrir el proyecto en Cursor

Cuando exista el proyecto:

1. En Cursor: **File → Add Folder to Workspace…**
2. Agrega la carpeta del juego Unity (`TurnoNocturnoUTEZ`).
3. Mantén también `Documentacion juego` (multi-root).
4. Guarda el workspace si te lo pide.

Así yo puedo editar `Assets/.../*.cs` directamente.

---

## PASO 3 — Instalar MCP for Unity (CoplayDev)

Con el proyecto ya abierto en Unity:

1. Menú **Window → Package Manager**
2. Botón **+** (arriba izquierda) → **Add package from git URL…**
3. Pega exactamente:

```
https://github.com/CoplayDev/unity-mcp.git?path=/MCPForUnity#main
```

4. **Add** y espera a que compile (puede tardar).
5. Menú **Window → MCP for Unity**
6. Si pide Python/`uv`, sigue el asistente o elige la ruta de `uv.exe`.
7. Selecciona cliente **Cursor** → **Auto Configure** / **Configure All Detected Clients**.
8. Deja el **Unity Bridge** en Running / Start Bridge.
9. En Cursor: **Settings → MCP** → debe aparecer Unity (verde). Reinicia Cursor si hace falta.

### ¿Por qué no el MCP oficial de Unity?

El oficial (AI Assistant) en Unity 6 a menudo pide cuenta Cloud / trial de Unity AI.  
**CoplayDev** es el que mejor encaja con Cursor gratis y con control real del Editor para un proyecto escolar.

---

## PASO 4 — Test rápido Unity MCP

Con Unity abierto + MCP verde, en este chat pediremos:

> “Crea un cubo en (0,1,0) y un plano en el origen”

Si aparece en Hierarchy: conexión OK.

---

## PASO 5 — Blender desde cero (después o en paralelo)

### Qué es cada zona (lo mínimo)

- **Viewport 3D:** la vista donde ves/modelas.
- **Outliner** (arriba derecha): lista de objetos (como Hierarchy de Unity).
- **Properties** (abajo derecha): materiales, modificadores, etc.
- **Navegación:** clic medio = orbitar, Shift+clic medio = pan, rueda = zoom.

### Activar Blender MCP

1. Abre Blender.
2. Si el addon no está: en terminal  
   `uvx blender-mcp install-addon`  
   Luego en Blender: **Edit → Preferences → Add-ons** → busca **Blender MCP** → enable.
3. En el Viewport, panel lateral (**N**): pestaña **Blender MCP** → **Start MCP Server**.
4. Déjalo abierto. En Cursor el MCP blender debe conectar.

Hasta que no pulses **Start MCP Server**, yo no puedo hablar con Blender (por eso falló antes).

### Flujo arte del juego

No modelamos la UTEZ el día 1. Orden:

1. Jugador jugable en Unity (cajas).
2. En Blender: un módulo (pared + puerta).
3. Export `.fbx` → Unity.

---

## Checklist anti-errores

- [ ] Solo **una** instancia de Unity con el proyecto
- [ ] Unity Editor abierto mientras usamos Unity MCP
- [ ] Blender abierto + **Start MCP Server** mientras usamos Blender MCP
- [ ] `uv` / `uvx` instalados
- [ ] Proyecto en ruta **sin caracteres raros** (evita acentos en la ruta del `.unity` proyecto si puedes)

---

## Siguiente mensaje tuyo

Solo confirma el **PASO 1** (proyecto creado + ruta).  
No instales el MCP todavía hasta que el Editor abra bien — lo hacemos juntos en el paso 3.
