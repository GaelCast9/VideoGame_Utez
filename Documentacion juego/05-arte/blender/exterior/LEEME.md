# Scripts del exterior de Docencia 4

Trabajan sobre `../TN_UTEZ_Docencia4_Exterior.blend` **sin interfaz** (no hace falta cerrar el
Blender que tenga abierto las aulas):

```
"C:/Program Files/Blender Foundation/Blender 5.2/blender.exe" -b ../TN_UTEZ_Docencia4_Exterior.blend --python 01_crecer_d4.py
```

| # | Script | Qué hace |
| --- | --- | --- |
| 01 | `01_crecer_d4.py` | Crece el edificio para que le quepa el interior: fondo 14 → 21 m, lado del letrero 5 → 11 crujías. Recorre 21 m al sur el jardín en terrazas y continúa la franja del frente. Marca la escena con `d4_crecido` y **no se aplica dos veces** |

Respaldo previo: `../_respaldos/TN_UTEZ_Docencia4_Exterior_2026-09-16_antes-de-crecer.blend`.

## Encaje con el interior (7.7.2)

`exterior = giro 180° alrededor de Z (interior) + (−10.3255, −20.0, 0)` en coordenadas de
Blender. Es giro, no espejo: en los dos archivos, mirando la fachada de acceso desde afuera, el ala
de aulas queda a la izquierda.

| Qué | Interior | Exterior |
| --- | --- | --- |
| cara exterior del muro de fachada | x = −9.9755 | x = −0.35 (cara interior de la bahía del frente) |
| fondo del bloque central | x = 10.3045 | x = −20.63 (bahía trasera por dentro en −20.65) |
| remate del pasillo (EXIT) | y = 17.78 | y = −37.78 (testero sur por dentro en −38.08) |
| centro del acceso principal | y = −21.75 | y = 1.75 (centro de la bahía de acceso) |
| eje del pasillo | x = 0 | x = −10.33 (acceso lateral) |

## Nivel 3 (2026-11-21)

| # | Script | Qué hace |
| --- | --- | --- |
| 02 | `02_nivel3_piezas.py` | **Guarda el .blend.** Lo de abajo, sin aplicarse dos veces (marcas `d4_*` en la escena). Respaldo previo: `_respaldos/TN_UTEZ_Docencia4_Exterior_2026-11-21_antes-nivel3.blend` |
| 03 | `03_exportar_unity.py` | **No guarda.** Hornea 9 mosaicos repetibles, pone UV de caja en coordenadas de mundo y exporta `D4_Exterior.fbx`, `D4_PortonHoja.fbx` y `D4_Exterior.json` al proyecto de Unity |

Qué hace `02_nivel3_piezas.py`:
- **Arregla el modelo:**
  - la malla del estacionamiento estaba girada 90°;
  - el apron hacía z-fighting con el andador;
  - la vialidad no seguía al norte;
  - del andador no se podía bajar al estacionamiento: hay escalera nueva, con cortes en el muro de
    contención y en el terreno;
  - los topiarios tapaban la rampa.
- **Agrega las piezas del juego** en la colección `Nivel3`: el portón corredizo, la cerca
  perimetral, las barreras, los coches, los contenedores y el letrero del gabinete.

Después, en Unity: `Tools → TurnoNocturno → Nivel 3 → 1`. Guía completa:
`Documentacion juego/02-tecnico/26-nivel3-exterior.md`.
