import bpy, sys, importlib
p = r"C:\Users\oscar\Documents\Documentacion juego\05-arte\blender\props"
if p not in sys.path: sys.path.insert(0, p)
import proplib; importlib.reload(proplib)
from proplib import *

# Un FBX por pieza (SM_*) a ~/Downloads/TN_UTEZ_PropsFBX. Copiarlos, junto con las
# texturas de TN_UTEZ_PropsBake, a Assets/_Project/Art/{Models,Textures}/Props/ y
# correr en Unity Tools > TurnoNocturno > Props UTEZ.
abrir()
piezas = sorted(o.name for o in kit().objects if o.name.startswith("BK_"))
exportar(piezas)
for n in piezas:
    print(resumen(bpy.data.objects[n]))
