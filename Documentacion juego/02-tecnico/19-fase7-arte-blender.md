# Fase 7.1 — Plan de arte UTEZ + carpetas

## Respuesta corta (alcance)

**No** modelamos toda la universidad de golpe.  
Eso es el riesgo #1 del GDD (“querer modelar todo el campus”).

### Orden realista (excelente, no infinito)

1. **Kit modular** (pared, piso, techo, puerta, marco, locker, pupitre)  
2. **Un edificio interior** = lo que ya juegas (Lab + pasillo + aula) → Level_01  
3. **Fachada / exterior** de ese edificio (cuando el interior se vea bien)  
4. **Más salones / alas** reutilizando el mismo kit  
5. Solo después: más edificios del campus

Así la UTEZ se siente real **por piezas**, no como un mapa vacío enorme.

---

## ¿Fotos de referencia?

**Sí, ayudan mucho.** No hace falta arquitectura perfecta: queremos **estilo reconocible** (UTEZ Emiliano Zapata, Morelos) en lowpoly/PSX.

### Qué fotos pasar (prioridad)

| Prioridad | Qué fotografiar | Carpeta |
| --- | --- | --- |
| Alta | Pasillos nocturnos / iluminación | `05-arte/referencias-utez/03-pasillos` |
| Alta | Aula típica (pupitres, pizarrón, ventanas) | `…/04-aulas-salones` |
| Alta | Lab / taller si aplica | `…/05-labs` |
| Media | Fachada del edificio que usaremos | `…/02-edificio-fachada` |
| Media | Exterior general del campus | `…/01-exteriores` |
| Baja | Detalles (letreros, lockers, puertas) | `…/06-detalles-props` |

**Tips:** 5–15 fotos bien elegidas > 200 random. De día y de noche si puedes. Ángulos rectos de pasillo ayudan a modelar.

Puedes pegarlas en el chat o dejarlas en esas carpetas y me dices “ya están”.

---

## Dónde va cada cosa

### A) Referencias + archivos `.blend` (trabajo en Blender)

```
C:\Users\oscar\Documents\Documentacion juego\05-arte\
  referencias-utez\     ← fotos
  blender\              ← archivos .blend (fuente)
```

**En Blender ahora:**  
`File → Save As…` → guarda aquí:

`C:\Users\oscar\Documents\Documentacion juego\05-arte\blender\TN_UTEZ_KitModular.blend`

No guardes el `.blend` dentro de `Assets/` de Unity (ensucia el proyecto).

### B) Lo que Unity usa (export)

```
…\TurnoNocturnoUTEZ\Assets\_Project\Art\
  Models\      ← FBX exportados desde Blender
  Textures\    ← texturas
  Materials\   ← materiales URP (ya hay)
  Prefabs\     ← prefabs del kit
```

Flujo: **Blender modela → Export FBX → Models/** → yo lo conecto a Level_01.

---

## Blender MCP (para que yo te ayude dentro de Blender)

1. Blender abierto (ya lo tienes).  
2. Tecla **N** en el viewport → pestaña **BlenderMCP** / **Blender MCP**.  
3. **Start MCP Server**.  
4. Déjalo así mientras trabajamos.

Si el addon pide update: en terminal  
`uvx blender-mcp install-addon`  
luego disable/enable el addon y otra vez Start Server.

---

## Método de trabajo (acordado contigo)

**Uno por uno → pieza en `Kit_Piezas` → clonar en el pasillo.**  
La UTEZ se parece en casi todo; este kit se reutiliza.

| # | Pieza | Estado |
| --- | --- | --- |
| 1 | **Piso** loseta 50×50, color carne, 9 de ancho | ✅ |
| 2 | **Banca** de concreto/cantera (separada) | ✅ |
| 3 | **Techo** tabla roca + **lámpara** empotrada | ✅ |
| 4 | **Extintor** | ✅ |
| 5 | **Puerta de vidrio** | ✅ |
| 6 | **Pilar rojo / muro beige** (salidos) | ✅ |
| 7 | **Puerta de aula** (pegada al pilar) | ✅ |

### Piso ✅
- Pieza maestra: `Kit_Floor_Tile_050` (en `Kit_Piezas`, a un lado)
- Losetas **cuadradas reales** (ya no textura tipo tabique)
- **9** de ancho × 32 de largo
- Color **carne/beige** + juntas grises

### Banca ✅
- Pieza: `Kit_Bench_UTEZ` — **banca normal** (asiento + 2 patas, sin adornos/puntos)
- **3** copias pegadas a la pared, según la foto: `Place_Bench_L0`, `Place_Bench_R0`, `Place_Bench_R1`

### Extintor ✅
- Pieza: `Kit_Extinguisher_UTEZ`
- Manguera **simple** pegada al cuerpo (tubo vertical + clip + boquilla), sin curva flotante
- Piso / pared en pilares como en las fotos

### Techo + lámpara ✅
- `Kit_Ceiling_Tile_050` — loseta blanca tipo tabla roca (misma grilla 9×32 que el piso)
- `Kit_CeilingLamp_050` — panel empotrado 50×50
- En pasillo: `CeilTile_*` + `Place_Lamp_*`
- Patrón: **1 lámpara cada 3 cuadros** a lo largo; **2 hileras** (izq/der), escalonadas; algunas apagadas como en la foto
- Area lights solo en las encendidas

### Extintor ✅
- Pieza: `Kit_Extinguisher_UTEZ` (cilindro rojo, manguera, etiqueta, manija, soporte)
- Ubicación según fotos del pasillo:
  - **En el piso** junto a pilares (`Place_Ext_Floor_*`) — como el de la izquierda en la foto
  - **Colgado a media altura** en el pilar rojo (~1 m+) (`Place_Ext_Wall_*`) — como el de la derecha
- Manguera: curva continua unida a la boquilla (rehecha)

### Puerta de vidrio ✅
- Pieza: `Kit_DoorGlass_UTEZ` (marco aluminio oscuro, 4 paneles de vidrio, barra)
- En pasillo: `Place_Door_L` + `Place_Door_R` al fondo
- Letrero verde `ExitSign` con texto blanco **EXIT** (`ExitSign_Text`) + muros laterales de remate
- Vidrios de franja superior (`Win_*_Glass`) también con material de transmisión

### Pilar + muro ✅
- `Kit_PillarRed_UTEZ` — pilares rojos **salidos ~14 cm** respecto al muro
- `Kit_WallBay_UTEZ` — muro beige hundido + **zócalo oscuro** + ventanas arriba (marco/montantes/vidrio)
- En pasillo: `Place_Pillar_*` (12) y `Place_Wall_*` (10)

### Props según foto `utez-pasillo-01` ✅
- **Bancas (3):** `Place_Bench_L0` (izq. frente), `Place_Bench_R0` / `Place_Bench_R1` (der.)
- **Extintores (2):** `Place_Ext_Floor_L0` (piso, pilar izq.), `Place_Ext_Wall_R1` (colgado, 2.º pilar der.)

### Escala del pasillo ✅
- Loseta **50 cm**; **14 losetas (7.0 m)** entre centros de pilares
- Piso/techo: **9 × 71** losetas (**35.5 m** de largo, y de −17.75 a +17.75)
- Muro entre pilares: vano **6.5 m**
- Pilares: 6 por lado, en y = ±3.5, ±10.5, ±17.5

> Corregido el 2026-09-06. Antes decía 13 losetas / vano 6.0 m / 32.5 m: el pitch real estaba
> en 13 losetas y la regla es **14**. Se alargó el pasillo a 35.5 m para cuadrarlo (nunca se
> acorta) sin mover ni una loseta de la retícula existente.

Archivo: `05-arte/blender/TN_UTEZ_KitModular_Claude.blend`

---

## Fase 7.2 — Horneado y export a Unity ✅

Los materiales de Blender son **procedurales** y no viajan a Unity, así que se hornearon a
texturas. Cada pieza colapsa todos sus materiales en **uno solo** (el muro traía 4, el
extintor 5) → 1 draw call por pieza. Total del pasillo armado: ~17 000 polígonos.

| Salida | Dónde |
| --- | --- |
| 15 mallas `SM_*.fbx` + `layout.json` | `Assets/_Project/Art/Models/PasilloUTEZ/` |
| 66 texturas PNG | `Assets/_Project/Art/Textures/PasilloUTEZ/` |
| Materiales URP `Mat_UTEZ_*` | `Assets/_Project/Art/Materials/PasilloUTEZ/` |
| Prefabs del kit | `Assets/_Project/Art/Prefabs/PasilloUTEZ/` |

Mapas por pieza: `_BaseColor`, `_Normal`, `_MetallicSmoothness` (RGB = metallic, A =
smoothness, ya en formato Unity), `_Occlusion`, más `_Emission` y `_Opacity` donde aplica.

**Emisión**: el PNG guarda solo el color; la intensidad va en el color HDR del material.
`CeilingLampOn` ×11 · `ExitText` ×12 · `ExitSign` ×1.7.

**Vidrio**: horneado opaco en su aspecto nocturno (casi negro, smoothness 0.93). Es como se ve
en el render y no cuesta overdraw. La máscara `_Opacity` está exportada por si algún día se
quiere vidrio transparente de verdad.

**Pieza nueva `EndCap`**: el muro de fondo eran 6 objetos sueltos fuera de `Kit_Piezas` y no
se había horneado. Se unieron en una sola pieza.

### Puerta de aula ✅

`Kit_WallBay_Door_UTEZ` → pieza `WallBayDoor`: la bahía de muro con la puerta **pegada al
pilar**, como en `utez-pasillo-02.jpeg`. Vano en y 1.95..3.05 local (deja 0.20 m hasta el
pilar), hoja crema lisa de 0.98 × 2.12 m retranqueada en su marco, manivela oscura.

El conjunto es **simétrico en X**, así que la misma pieza sirve en el muro izquierdo y en el
derecho sin rotar, y las puertas quedan enfrentadas de dos en dos junto a cada pilar.

**Son 4 puertas, no una por bahía** (dato del edificio real): junto al pilar **y = −17.5**
(que queda detrás del arranque) y junto al pilar **y = +3.5**, en muro izquierdo y derecho.
Los pilares −10.5, −3.5, +10.5 y +17.5 no llevan puerta porque **las aulas abarcan esos
tramos**. El pasillo queda con 4 bahías `WallBayDoor` y 6 `WallBay` lisas.

La bahía centrada en y = −14 lleva su puerta en el extremo −Y, así que va **rotada 180° en Z**;
la de y = 0 va sin rotar. `Place_Ext_Floor_L0` se movió a y = −14.3 porque caía en el vano.

**Las aulas se cargan como escenas aparte** (aditivas), no dentro del pasillo.

### Herramientas en Unity

- `Dev_PasilloUTEZ_Importer.cs` — AssetPostprocessor. Ajusta **solo** los importers de
  `Art/Textures/PasilloUTEZ` y `Art/Models/PasilloUTEZ` (normal maps, sRGB, alpha del
  metallic, UV2 de lightmap, Bake Axis Conversion). No toca nada más del proyecto.
- `Dev_SetupPasilloUTEZ.cs` — menú `Tools/TurnoNocturno/Pasillo UTEZ/`:
  1. Crear materiales y prefabs
  2. Construir en la escena abierta (lee `layout.json`: 1360 piezas + colisiones + luces)
  3. Borrar pasillo de la escena

  La conversión de ejes Blender→Unity **no se asume**: se mide comparando la malla del
  extintor ya importada contra sus cotas conocidas en Blender.

  Las colisiones no son 1278 colliders de loseta: piso y techo son **dos cajas**, y solo
  muros, pilares, bancas, puertas y `EndCap` llevan `BoxCollider` propio.

### Pendientes conocidos

1. Se perdió la variación pieza a pieza (en Blender cada loseta tenía tinte propio y la veta
   del piso era continua). Recuperar con `MaterialPropertyBlock` por instancia o color por vértice.
2. 639 losetas de piso + 639 de techo son objetos sueltos. Van marcadas como *Static*; si
   hace falta, combinarlas por tramo.
3. Las luces se crean como **Point** con posición y color traídos de Blender, pero **sin
   afinar** para el juego. Los watts de Blender no se traducen 1:1 a Unity.
4. Las 10 puertas de aula ya están, pero **no llevan a ningún lado**: son geometría, no acceso.
   Falta el interior del aula y decidir cuáles se abren de verdad (hay `Door.cs` en
   `Scripts/World/`) y cuáles son decorado.
