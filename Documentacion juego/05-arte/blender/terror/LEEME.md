# Terror (Blender y texturas)

Lo que solo existe en la versión de terror del edificio (ronda 8, 2026-09-19). La guía completa
del tema: `02-tecnico/22-tema-terror.md`.

Se corren con Blender **en segundo plano** (desde `05-arte/blender`):

| Script | Qué hace | Cómo |
| --- | --- | --- |
| `texturas_deterioro.py` | Las dos texturas del deterioro, que se repiten sin costura: `T_Terror_Descascarado.png` (2048: dónde se cae la pintura, grietas, placas, poros) y `T_Terror_Mugre.png` (1024: mugre, chorros, manchas de humedad, variación). Van directo a `Assets/_Project/Art/Terror/Textures/`. Con `--prueba` deja una vista previa en `previas/` | `"…/Blender 5.2/5.2/python/bin/python.exe" terror/texturas_deterioro.py --prueba` |
| `basura.py` | Las 16 piezas de basura (`TN_UTEZ_Terror.blend`): plafón roto (3 pedazos y media loseta), 3 hojas, 2 bolas de papel, 2 latas, 2 de tierra, escombro, escamas de pintura y cartón. Hornea (~40 s), exporta `SM_Basura_*.fbx` y copia todo a `Art/Terror/{Models,Textures}/Basura/` | `"…/blender.exe" -b --python terror/basura.py` |

Después, en Unity: `Tools → TurnoNocturno → Tema → 6` (materiales y prefabs de la basura) y
`5` (repartirla en las escenas).

`basura.py` reusa `props/proplib.py` (primitivas, recetas de material, horneado y exportación)
con su propio `.blend` y sus carpetas de salida (`~/Downloads/TN_UTEZ_TerrorBake`,
`…TerrorFBX`).

## Trampas

- `publicar()` de proplib recibe los **nombres** de los materiales, no los materiales.
- En `(1 - t) ** 1.6`, con `t > 1` sale NaN y deja la textura negra: se recorta `t` antes.
- Si el deterioro sale en manchones grandes ("piel de vaca"), bajar el peso de la zona grande
  en `descascarado()` y subir el de las placas.
- Tras cambiar reglas del importador en Unity, reimportar `Art/Terror/*/Basura`: lo que entró
  antes se queda con las reglas viejas (el normal como textura común).
