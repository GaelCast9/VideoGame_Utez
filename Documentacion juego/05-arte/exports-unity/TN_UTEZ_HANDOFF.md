# TN_UTEZ — Pasillo modular: entrega para Unity

Kit modular del pasillo real de UTEZ (Emiliano Zapata, Morelos) para **Turno Nocturno: UTEZ**
(horror stealth). Hecho en Blender 5.2, estilo lowpoly / PSX-lite. Todo está listo para importar.

## Carpetas

```
Downloads/
├── TN_UTEZ_KitModular_Claude.blend   fuente (procedural + horneado)
├── TN_UTEZ_FBX/                      14 mallas SM_*.fbx + layout.json   (524 KB)
├── TN_UTEZ_Bake/                     61 texturas PNG + LEEME-Unity.md   (21 MB)
├── TN_UTEZ_Pasillo_EXIT.png          render de referencia (procedural)
└── TN_UTEZ_Pasillo_Horneado.png      el mismo plano con las texturas horneadas
```

## Las 14 piezas

`FloorTile` · `CeilingTile` · `PillarRed` · `WallBay` · `EndCap` · `Bench` · `Extinguisher` ·
`DoorGlass` · `CeilingLampOn` · `CeilingLampOff` · `ExitSign` · `ExitText` · `FloorGrout` · `CeilingGrid`

Cada FBX es **una malla con un solo material** (el muro venía con 4 y el extintor con 5; se
colapsaron al hornear). Total del pasillo armado: ~17 000 polígonos.

## Medidas del kit (no cambiarlas)

- Unidades en **metros**, escala 1:1.
- Loseta de piso y de techo: **0.50 m** de paso.
- Distancia entre centros de pilares: **7.0 m = 14 losetas**.
- Los pilares rojos **sobresalen 14 cm** de la cara del muro beige.
- Pasillo: 35.5 m de largo, 3.401 m de ancho libre, 3.05 m de altura.
- El letrero del fondo dice **EXIT** y debe seguir siendo legible desde el arranque.

## Importar en Unity

1. Copia `TN_UTEZ_FBX/` y `TN_UTEZ_Bake/` dentro de `Assets/`.
2. Los FBX ya vienen con **Y arriba, −Z al frente, escala aplicada**: importa con Scale Factor 1.
3. Ajustes de textura por sufijo:

   | Sufijo | sRGB | Tipo |
   |---|---|---|
   | `_BaseColor` | sí | Default |
   | `_Normal` | no | **Normal map** |
   | `_MetallicSmoothness` | no | Default + **Alpha Source: Input Texture Alpha** |
   | `_Occlusion` | no | Default |
   | `_Emission` | sí | Default |
   | `_Opacity` | no | Default (solo WallBay y DoorGlass) |

4. Un material URP Lit por pieza. `_MetallicSmoothness` va al slot Metallic con
   **Source: Metallic Alpha** (viene empaquetado RGB = metallic, A = smoothness).
5. **Emisión**: el PNG guarda solo el color; la intensidad va en el color HDR del material.
   `CeilingLampOn` ×11 · `ExitText` ×12 · `ExitSign` ×1.7.

## layout.json

`TN_UTEZ_FBX/layout.json` trae **1360 instancias** con `pieza`, `pos`, `rot_deg` (y `escala` si
no es 1) más las 35 luces, para reconstruir el pasillo por script en vez de a mano.

Las coordenadas están **en el espacio de Blender (Z arriba, +Y hacia las puertas EXIT)**.
Conversión: `unity = (bx, bz, by)`. **Esto no está verificado dentro de Unity** — si el pasillo
sale espejeado, invierte el eje Z y listo.

Las luces `Bounce_Floor_*` **no se exportaron a propósito**: son un truco de rebote para EEVEE.
Unity lo resuelve con su propio GI. Sí están las 35 útiles (34 paneles de techo + la luz fría
del exterior tras las puertas), con posición y color; los watts son de Blender y solo sirven
como referencia relativa.

## Pendientes conocidos (no son bugs)

1. **Variación pieza a pieza perdida.** En Blender cada loseta tenía tinte propio y la veta del
   piso era continua a lo largo de los 35 m. Al hornear una sola loseta, las 639 quedan
   idénticas. Recuperarlo con un `MaterialPropertyBlock` de tinte aleatorio por instancia, o
   color por vértice.
2. **639 losetas de piso + 639 de techo son objetos sueltos** (~1278 draw calls). Marcarlas
   como *Static* para el batching, o combinarlas por tramo.
3. **El vidrio está horneado opaco** en su aspecto nocturno (casi negro, smoothness 0.93), que
   es como se ve en el render y no cuesta overdraw. Si algún día se quiere vidrio real, la
   máscara `_Opacity` (1 = opaco, 0 = vidrio) ya está exportada.
4. Densidad de téxel del muro ≈ 200–430 px/m. Correcto para PSX-lite; subir `WallBay` a 4096
   si se quiere más fino.
