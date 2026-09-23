import bpy, sys, importlib, time
p = r"C:\Users\oscar\Documents\Documentacion juego\05-arte\blender"
if p not in sys.path: sys.path.insert(0, p)
import bakelib; importlib.reload(bakelib)
from bakelib import *
# Solo las piezas del bloque central (09_kit_bloque_central.py). Los vidrios del
# cancel del lobby NO se hornean: en Unity llevan material transparente plano.
OUT = r"C:\Users\oscar\Downloads\TN_UTEZ_AulasBake"
setup(samples=40)
PLAN = [("BK_MuroCortina", 512), ("BK_AccesoPrincipal", 1024),
        ("BK_Cancel", 512), ("BK_CancelVano", 512), ("BK_CancelPuerta", 512),
        ("BK_PilarVino", 512), ("BK_MuroPasillo", 2048), ("BK_BarandalHueco", 1024)]
t0 = time.time()
for nom, size in PLAN:
    o = bpy.data.objects[nom]
    o.hide_render = False
    bake_piece(o, OUT, size=size)
    o.hide_render = True
    print("  horneada", nom, f"{time.time()-t0:.0f} s")
print(f"horneadas {len(PLAN)} piezas en {time.time()-t0:.0f} s")
bpy.ops.wm.save_mainfile()
