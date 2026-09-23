# Scripts de las salas interiores (Docencia 4)

Construyen `TN_UTEZ_Aulas.blend`. Se mandan a Blender por BlenderMCP:

```
python bmcp.py < 03_lab_computo.py
```

`bmcp.py` habla JSON crudo por TCP 127.0.0.1:9876. Blender tiene que estar abierto con el
addon de BlenderMCP escuchando y con `TN_UTEZ_Aulas.blend` cargado.

## Orden

| # | Script | Qué hace |
| --- | --- | --- |
| 11 | `11_acabados_pasillo.py` | Trae los materiales del **pasillo** (loseta, plafón, muro, zoclo) y los pone en las piezas del kit. **Va antes que todo**: el 01 los necesita |
| 01 | `01_kit_modulo200.py` | Rehace el kit al módulo de **2.00 m** (loseta 0.50) con los acabados del pasillo. Toca piezas compartidas. |
| 02 | `02_aulas.py` | `Aula_101`, `Aula_102`, `Aula_103` |
| 03 | `03_lab_computo.py` | `Lab_Computo` (2 crujías, 3 gradas hasta los dos muros con nariz que sigue a las mesas, dos pasos transversales entre las alas en diagonal y el tramo recto —A de 1.25 junto a la TV y B de 1.15 junto al locker—, 40 puestos). Imprime los pasos que quedan. **Rehace `BK_GradasLab`: hornearla otra vez antes del 08** |
| 04 | `04_vestibulo.py` | `Vestibulo` = **bloque central** (lobby + cruce + escalera). Usa las piezas del 09 |
| 05 | `05_escalera_u.py` | `BK_EscaleraU` + `BK_Barandal` — diseño **en pausa**, el usuario va a mandar fotos nuevas |
| 06 | `06_referencia_pasillo.py` | Muros de contexto solo para renders, `hide_render` en el export |
| 07 | `07_hornear.py` | Hornea piso, plafón, muros, gradas, escalera, bloque central y claraboya (con emisión). `SOLO = "BK_Floor,BK_Ceil"` antes del script para hornear solo esas |
| 08 | `08_exportar_fbx.py` | 48 FBX + `layout_aulas.json` (con `escala` por instancia) a `~/Downloads/TN_UTEZ_AulasFBX` |
| 09 | `09_kit_bloque_central.py` | Piezas del bloque central: muro cortina 2 m, acceso 4 m, canceles (+ vidrio aparte), pilar vino de 3.10 (también es el del pasillo), barandal del hueco. **Correr antes del 04** |
| 10 | `10_hornear_bloque_central.py` | Hornea solo las piezas del 09 (los vidrios no se hornean) |
| 12 | `12_caras_ocultas.py` | Quita la cara de abajo de `BK_Floor` y la de arriba de `BK_Ceil` (se llevaban la mitad del atlas). Después, hornear esas dos |
| 13 | `13_claraboya.py` | `BK_Claraboya`: hueco de 2 × 2 placas con marco, paredes y pirámide de vidrio, a la altura del plafón del pasillo. **Correr antes del 03** |
| 14 | `14_kit_banos.py` | Piezas de baños y del ala de soporte: `BK_WallPuerta` / `BK_WallPuertaCerrada` (módulo de **1.00 m**), `BK_WallAzulejo`, `BK_Lavabo`, `BK_Espejo`, `BK_Inodoro`, `BK_Mingitorio`, `BK_MamparaWC`, `BK_MamparaPuerta`, `BK_MamparaMesa`, `BK_PC`, `BK_Estante`, `BK_Cubeta`, `BK_Secador` |
| 15 | `15_ala_soporte.py` | `Ala_Soporte` (pasillo del ala, centro de cómputo, oficina de soporte, baño de hombres y los cuartos del fondo) y `Bano_Mujeres`. **Después del 04**: la puerta del baño de hombres va en el muro norte del bloque |
| 16 | `16_puertas.py` | **Puertas de verdad** (ronda 10): recorta el hueco de la puerta en `SM_WallBayDoor.fbx` del pasillo (lo importa, lo parte, borra el panel y lo re-exporta al proyecto de Unity; el original vive en `_fuentes/`), y hace `BK_HojaPuerta` (la hoja, origen en la bisagra) y `BK_WallVano` (modulo de 1.00 m con hueco, sin hoja) |

Orden completo desde cero: **11 → 01 → 12 → 05 → 09 → 13 → 14 → 16 → 02 → 03 → 04 → 15 → 07 → 08**.
Solo el bloque central: **09 → 04 → 07 → 08**. Solo el ala y los baños: **14 → 04 → 15 → 07 → 08**.

Para revisar sin abrir Blender hay dos scripts sueltos (no tocan el .blend):
`vista_planta.py` (render cenital de todo lo ensamblado, esconde plafones y lámparas) y
`vista_camara.py` (vista en perspectiva; se le definen `POS`, `MIRA`, `SALIDA` y `LENTE`
antes de mandarlo).

Respaldos del blend antes de cambios grandes: `../_respaldos/`.

## Piso y plafón: los pone Unity con las piezas del pasillo

Desde el 2026-09-16 (3a parte) `BK_Floor`, `BK_Ceil`, `BK_LampOn` y `BK_LampOff` solo sirven para
ver la sala en Blender. Cada sala guarda en su colección la propiedad `losas` (JSON), y el 08 la
exporta en `layout_aulas.json`:

```
{"tipo": "piso"|"techo", "x0", "x1", "y0", "y1", "z",      rectangulo y nivel (Blender)
 "huecos": [x0, x1, y0, y1, ...],                          sin losetas (claraboya)
 "frente_x": [x, y, x, y, ...],                            nariz de grada (x maxima segun y)
 "anclar": true, "ancla_x",                                junta de losetas en la nariz
 "macizo": true, "desde"}                                  colision maciza desde 'desde'
```

`Dev_LosasPasilloUTEZ.cs` las llena con `FloorTile` / `CeilingTile` del pasillo en **su** retícula
(juntas en múltiplos impares de 0.25), las corta con planos en los bordes y cambia cada lámpara por
la del pasillo (luz a 3.068). El piso queda a 0.04 y el plafón a 3.0775, como en el pasillo:
`Dev_SetupAulasUTEZ.Ajustes` sube 4 cm lo que va en el piso y 2.75 cm lo que cuelga del plafón.
Los plafones pasan sobre los muros exteriores (el muro llega a 3.05).

Después del 08 hay que copiar los FBX y el JSON a
`Assets/_Project/Art/Models/AulasUTEZ/` y correr en Unity
`Tools → TurnoNocturno → Aulas UTEZ → 1, 2, 3` (el 3 ya no conecta teletransportes: pone las hojas de las puertas y el `CargadorSalas`) y **4**, y si cambió el pilar vino,
`Pasillo UTEZ → 5 - Pilares vino` (el 4 vuelve a poner la subida a la
planta alta dentro de la escena del vestíbulo; el 2 la borra al regenerarla). Las texturas
horneadas van a `Assets/_Project/Art/Textures/AulasUTEZ/`.

## Dos trampas que ya costaron caro

1. **`commit()` sobre una pieza del kit deja huérfanas las instancias ya colocadas.** Después
   de tocar el 01 hay que volver a correr 02, 03 y 04 — todas.
2. **Los muros de linde van DENTRO de cada sala.** Hacia afuera, dos salas contiguas se
   invaden 14 cm en el linde que comparten.
3. **Una pieza que se rehace con `commit()` pierde sus UV.** Hay que hornearla otra vez antes de
   exportar, o el FBX sale sin UV y en Unity la textura cae en cualquier lado.
4. **El horneado reparte la textura por área.** Una cara que nunca se ve (la de abajo de una losa)
   se lleva su parte del atlas: quitarla antes de hornear.
