import bpy, sys, importlib, time
p = r"C:\Users\oscar\Documents\Documentacion juego\05-arte\blender"
if p not in sys.path: sys.path.insert(0, p)
import bakelib; importlib.reload(bakelib)
from bakelib import *

# Horneado de las piezas de acabado del kit de aulas (piso, plafon, muros, gradas,
# escalera) y de las del bloque central.
#
# Resoluciones (2026-09-16): la loseta del pasillo esta horneada a ~1000 px/m.
# Con BK_Floor a 512 (256 px/m) las aulas se veian claramente peores: piso y plafon
# van a 2048 (1024 px/m) y los muros de 2 m tambien.
#
# BK_Faja se hornea a la altura donde se usa (3.05): Mat_UTEZ_WallBeige oscurece los
# primeros 0.85 m sobre el piso (usa Z de mundo) y la faja no esta al ras del piso.
#
# Cualquier pieza que se rehaga con commit() pierde sus UV: HAY que hornearla otra
# vez antes de exportar, o el FBX sale sin UV.
OUT = r"C:\Users\oscar\Downloads\TN_UTEZ_AulasBake"
setup(samples=40)
PLAN = [
    # acabados (11_acabados_pasillo.py)
    ("BK_Floor", 2048, 0.0), ("BK_Ceil", 2048, 0.0),
    ("BK_Wall", 2048, 0.0), ("BK_WallWin", 2048, 0.0),
    ("BK_WallVino", 1024, 0.0), ("BK_Faja", 1024, 3.05),
    ("BK_GradasLab", 2048, 0.0), ("BK_EscaleraU", 2048, 0.0),
    # bloque central (09_kit_bloque_central.py) — los vidrios no se hornean
    ("BK_MuroCortina", 512, 0.0), ("BK_AccesoPrincipal", 1024, 0.0),
    ("BK_Cancel", 512, 0.0), ("BK_CancelVano", 512, 0.0), ("BK_CancelPuerta", 512, 0.0),
    ("BK_PilarVino", 1024, 0.0), ("BK_BarandalHueco", 1024, 0.0),
    # claraboya (13_claraboya.py): con emision
    ("BK_Claraboya", 512, 0.0),
    # banos y ala de soporte (14_kit_banos.py). BK_Espejo NO se hornea: en Unity
    # lleva un Lit metalico para que el reflection probe le haga el reflejo.
    ("BK_WallPuerta", 1024, 0.0), ("BK_WallPuertaCerrada", 1024, 0.0),
    ("BK_WallAzulejo", 2048, 0.0), ("BK_Lavabo", 1024, 0.0),
    ("BK_MamparaWC", 1024, 0.0), ("BK_MamparaPuerta", 512, 0.0),
    ("BK_MamparaMesa", 512, 0.0), ("BK_Inodoro", 512, 0.0),
    ("BK_Mingitorio", 512, 0.0), ("BK_PC", 512, 0.0),
    ("BK_Estante", 512, 0.0), ("BK_Cubeta", 256, 0.0), ("BK_Secador", 256, 0.0),
    # puertas de verdad (16_puertas.py, ronda 10)
    ("BK_HojaPuerta", 1024, 0.0), ("BK_WallVano", 1024, 0.0),
]
EMISION = {"BK_Claraboya"}
solo = [a for a in sys.argv if a.startswith("--solo=")] + ([f"--solo={SOLO}"] if "SOLO" in globals() else [])
if solo:
    quiero = set(solo[0][7:].split(","))
    PLAN = [x for x in PLAN if x[0] in quiero]

t0 = time.time()
for nom, size, z in PLAN:
    o = bpy.data.objects[nom]
    antes = tuple(o.location)
    o.location = (antes[0], antes[1], z)
    o.hide_render = False
    try:
        bake_piece(o, OUT, size=size, emision=nom in EMISION)
    finally:
        o.hide_render = True
        o.location = antes
    print(f"  horneada {nom} ({size}) {time.time()-t0:.0f} s")
print(f"horneadas {len(PLAN)} piezas en {time.time()-t0:.0f} s")
bpy.ops.wm.save_mainfile()
