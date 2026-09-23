import bpy, bmesh, sys, importlib, math
p = r"C:\Users\oscar\Documents\Documentacion juego\05-arte\blender\props"
if p not in sys.path: sys.path.insert(0, p)
import proplib; importlib.reload(proplib)
from proplib import *

# Llave de aula "A3" (hoja de referencia del usuario): laton gastado con verdin,
# arco simple, cañon redondo, paleta con dientes, argolla y ficha de laton con "A3"
# grabado. Acostada en el piso (plano XY): el arco en -X y la paleta en +X.

abrir()

LATON = m_laton("Mat_Prop_LlaveLaton", verdin=0.95, escala=260.0)
FICHA = m_laton("Mat_Prop_LlaveFicha", verdin=0.35, escala=260.0)
GRABADO = m_color("Mat_Prop_Grabado", (0.05, 0.04, 0.02), rugos=0.6, ruido=0.2, escala=400.0)
ARGOLLA = m_metal("Mat_Prop_Argolla", (0.50, 0.49, 0.46), rugos=0.3, oxido=0.4, escala=400.0)
MATS = [LATON, FICHA, GRABADO, ARGOLLA]

T = 0.0036                     # medio grosor del arco
bm = bmesh.new()
# arco: aro de seccion ovalada
antes = set(bm.verts)
toro(bm, (-0.047, 0, T), 0.0135, 0.0036, 28, 10, 0, eje="Z")
for v in bm.verts:
    if v not in antes:
        v.co.z = T + (v.co.z - T) * 0.75
# cuello y anillos
tnlib.cyl(bm, (-0.030, 0, T), 0.0046, 0.0046, 0.006, 0, segs=14, axis="X")
toro(bm, (-0.026, 0, T), 0.0046, 0.0012, 14, 6, 0, eje="X")
toro(bm, (-0.022, 0, T), 0.0040, 0.0010, 14, 6, 0, eje="X")
# cañon
tnlib.cyl(bm, (0.004, 0, T), 0.0031, 0.0031, 0.050, 0, segs=12, axis="X")
tnlib.cyl(bm, (0.0295, 0, T), 0.0027, 0.0018, 0.002, 0, segs=12, axis="X")
# paleta con dientes (perfil en XY extruido en Z)
X0, X1 = 0.014, 0.028
dientes = [(X0, -0.0022), (X1, -0.0022), (X1, -0.0080), (0.0255, -0.0080), (0.0255, -0.0105),
           (X1, -0.0105), (X1, -0.0160), (0.0235, -0.0160), (0.0235, -0.0132), (0.0205, -0.0132),
           (0.0205, -0.0160), (0.0165, -0.0160), (0.0165, -0.0118), (X0, -0.0118)]
tnlib.slab_z(bm, dientes, T - 0.0017, T + 0.0017, 0)

# argolla por el arco y ficha
toro(bm, (-0.062, 0.004, 0.0016), 0.0105, 0.0011, 24, 6, 3, eje="Z")
FX, FY = -0.083, 0.012
ficha = []
for k in range(24):
    a = math.tau * k / 24
    rx, ry = 0.0115, 0.0165
    x = rx * math.copysign(abs(math.cos(a)) ** 0.5, math.cos(a))
    y = ry * math.copysign(abs(math.sin(a)) ** 0.5, math.sin(a))
    ficha.append((FX + x, FY + y))
tnlib.slab_z(bm, ficha, 0.0, 0.0016, 1)
tnlib.cyl(bm, (FX, FY + 0.0118, 0.0017), 0.0022, 0.0022, 0.0004, 2, segs=10)
M = en_cara((FX, FY - 0.006, 0.00165), (1, 0, 0), (0, 1, 0), (0, 0, 1))
texto(bm, "A3", 0.010, M, 2, fuente_ttf="bahnschrift.ttf")
M = en_cara((FX, FY - 0.0115, 0.00165), (1, 0, 0), (0, 1, 0), (0, 0, 1))
texto(bm, "D-4", 0.0032, M, 2, fuente_ttf="bahnschrift.ttf")

ob = publicar("LlaveAula", bm, [m.name for m in MATS], x=0.0, calcas={2: (0, 0, 1)})
print(resumen(ob))
guardar()
