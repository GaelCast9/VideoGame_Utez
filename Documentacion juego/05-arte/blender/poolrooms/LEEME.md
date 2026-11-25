# Scripts de Blender — Poolrooms UTEZ y Jefe Araña

Genera desde cero `../TN_UTEZ_Poolrooms.blend`, las 14 texturas repetibles, las 15 piezas arquitectónicas modulares, el Jefe Araña (`SM_PoolSpider.fbx`), la Válvula Hidráulica (`SM_PoolValve.fbx`) y el archivo de ensamblado `layout_poolrooms.json` **sin interfaz** (en modo batch):

```powershell
"D:/blender.exe" -b --python "Documentacion juego/05-arte/blender/poolrooms/01_poolrooms.py"
```

| # | Script | Qué hace |
| --- | --- | --- |
| 01 | `01_poolrooms.py` | Crea y guarda `TN_UTEZ_Poolrooms.blend`, genera los mapas `BaseColor`, `Normal`, `MetallicSmoothness` y `Emission` en `Assets/_Project/Art/Textures/PoolroomsUTEZ/`, y exporta los 17 FBX + `layout_poolrooms.json` a `Assets/_Project/Art/Models/PoolroomsUTEZ/` |

## Contenido del Kit (`TN_UTEZ_Poolrooms.blend`)

- **`Kit_Poolrooms` (15 piezas modulares de 4 × 4 m):**
  - `PoolFloor` (piso sumergido de azulejo cian a `z = 0.0 m`)
  - `PoolWalkway` (plataforma seca de azulejo blanco a `z = 0.45 m`)
  - `PoolBridge` (puente elevado sobre agua a `z = 0.45 m`)
  - `PoolStepEdge` (escalón sumergido perimetral a `z = 0.23 m` en toda orilla agua ↔ seco)
  - `PoolStairs`, `PoolWall`, `PoolWallArch`, `PoolWallWindow`, `PoolPillar`, `PoolPillarRound`, `PoolCeil`, `PoolSkylight`, `PoolLadder` (escalerilla cromada curva anclada de `z = 0.0` a `z = 0.45 m`), `PoolSlideTube`, `PoolWater`.
- **`Kit_Characters` (`SM_PoolSpider.fbx`):**
  - Geometría curva orgánica (`ellipsoid` + `limb_segment`) con jerarquía lista para animación procedural en Unity: `Body` (cefalotórax, cintura, abdomen con marcas rojas emisivas, 8 ojos esféricos y pedipalpos), `Mandible_L`, `Mandible_R` y las 8 patas `Leg_L0..3` y `Leg_R0..3`.
- **`Kit_Interactables` (`SM_PoolValve.fbx`):**
  - Tubería bridada (`PoolValve`) con hijo giratorio `Wheel` modelado con un aro toroidal continuo (`torus_ring`), perillas esféricas y 6 rayos cilíndricos.

Después de correr el script en Blender, en Unity se ejecuta:
`Tools → TurnoNocturno → Poolrooms UTEZ → Todo (1 + 2)`.
Guía técnica completa: [`../../02-tecnico/32-nivel-poolrooms.md`](../../02-tecnico/32-nivel-poolrooms.md).
