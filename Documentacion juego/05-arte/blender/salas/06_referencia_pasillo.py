import bpy, bmesh, sys, importlib
p = r"C:\Users\oscar\Documents\Documentacion juego\05-arte\blender"
if p not in sys.path: sys.path.insert(0, p)
import tnlib; importlib.reload(tnlib)
from tnlib import *

# Muro del pasillo, SOLO como referencia para los renders de Blender.
# En Unity lo pone la escena del pasillo. Se rehace con los tramos nuevos.
ref = coll("Referencia_Pasillo")
for o in list(ref.objects):
    bpy.data.objects.remove(o, do_unlink=True)
mat("Mat_Ref_Pasillo", base=(0.62, 0.56, 0.45), rough=0.9)
CX, TH, H, VW, VH = 1.768, 0.135, 3.05, 1.06, 2.16

def muro(nombre, S, y0, y1, ypuerta):
    bm = bmesh.new()
    tramos = [(y0, ypuerta - VW / 2), (ypuerta + VW / 2, y1)]
    for a0, a1 in tramos:
        if a1 - a0 < 0.01: continue
        box(bm, (S * CX, (a0 + a1) / 2, H / 2), (TH, a1 - a0, H), 0)
    box(bm, (S * CX, ypuerta, (VH + H) / 2), (TH, VW, H - VH), 0)
    commit(nombre, bm, ["Mat_Ref_Pasillo"], ref)

muro("Ref_Muro_Lab",   -1, -17.50,  -3.50, -16.50)   # laboratorio
muro("Ref_Muro_A103",  +1, -17.50,  -3.50, -16.50)
muro("Ref_Muro_A101",  +1,  -3.50,  10.50,   2.50)
muro("Ref_Muro_A102",  -1,  -3.50,  10.50,   2.50)
print("referencia:", [o.name for o in ref.objects])
bpy.ops.wm.save_mainfile()
