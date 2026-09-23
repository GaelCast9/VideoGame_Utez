import bpy, bmesh, sys, importlib, math
p = r"C:\Users\oscar\Documents\Documentacion juego\05-arte\blender"
if p not in sys.path: sys.path.insert(0, p)
import tnlib; importlib.reload(tnlib)
from tnlib import *

kit = coll("Kit_Piezas")
mat("Mat_Aula_Concreto", base=(0.585, 0.570, 0.540), rough=0.82, spec=0.28)

W, GAP = 2.40, 0.25
HUELLA, PERALTE, N = 0.29, 0.175, 10
LARGO = N * HUELLA            # 2.90
DESC  = 2.30                  # el descanso llega HASTA la fachada: 2.90+2.30 = 5.20
WT    = 2 * W + GAP           # 5.05
FIN   = LARGO + DESC          # 5.20
H1, H2 = N * PERALTE, 2 * N * PERALTE

PISO, NARIZ, RAIL, VIDRIO, CONC = 0, 1, 2, 3, 4
MATS = ["Mat_Aula_PisoPasillo", "Mat_Aula_Zoclo", "Mat_Aula_Barandal",
        "Mat_Aula_VidrioRail", "Mat_Aula_Concreto"]

# El tramo de subida va en el carril de x ALTO y el de vuelta en el de x bajo:
# asi, subiendo, la media vuelta queda a la IZQUIERDA.
XA, XB = W + GAP, 0.0

def _perfil(bm, ejeX, a0, a1, z0, z1, y_o_x):
    """Pretil + tubo bajo + vidrio + tubo alto entre dos puntos."""
    if ejeX:
        f = lambda po, e0, e1, mi: slab_y(bm, po, e0, e1, mi)
    else:
        f = lambda po, e0, e1, mi: slab_x(bm, po, e0, e1, mi)
    c = y_o_x
    f([(a0, z0), (a1, z1), (a1, z1 + 0.34), (a0, z0 + 0.34)], c - 0.055, c + 0.055, CONC)
    f([(a0, z0 + 0.33), (a1, z1 + 0.33), (a1, z1 + 0.375), (a0, z0 + 0.375)],
      c - 0.030, c + 0.030, RAIL)
    f([(a0 + 0.06, z0 + 0.38), (a1 - 0.06, z1 + 0.38),
       (a1 - 0.06, z1 + 0.86), (a0 + 0.06, z0 + 0.86)], c - 0.008, c + 0.008, VIDRIO)
    f([(a0, z0 + 0.90), (a1, z1 + 0.90), (a1, z1 + 0.965), (a0, z0 + 0.965)],
      c - 0.036, c + 0.036, RAIL)
    n = max(2, int(round(abs(a1 - a0) / 1.05)))
    for k in range(n + 1):
        t = k / n
        a, z = a0 + t * (a1 - a0), z0 + t * (z1 - z0)
        pos = (a, c, z + 0.63) if ejeX else (c, a, z + 0.63)
        box(bm, pos, (0.052, 0.052, 0.62), RAIL)

def rail_y(bm, x, y0, y1, z0, z1):   _perfil(bm, False, y0, y1, z0, z1, x)
def rail_x(bm, y, x0, x1, z):        _perfil(bm, True,  x0, x1, z,  z,  y)

bm = bmesh.new()

# ---- tramo de subida (carril alto), macizo hasta el suelo
for i in range(N):
    z = (i + 1) * PERALTE
    box(bm, (XA + W / 2, i * HUELLA + HUELLA / 2, z / 2), (W, HUELLA, z), PISO)
    box(bm, (XA + W / 2, i * HUELLA + 0.012, z - 0.012), (W, 0.024, 0.024), NARIZ)

# ---- descanso: ancho completo y hasta la fachada
box(bm, (WT / 2, (LARGO + FIN) / 2, H1 - 0.10), (WT, DESC, 0.20), PISO)
box(bm, (WT / 2, LARGO + 0.012, H1 - 0.012), (WT, 0.024, 0.024), NARIZ)

# ---- tramo de vuelta (carril bajo), con sofito liso
slab_x(bm, [(0.0, H2 - 0.34), (LARGO, H1 - 0.34), (LARGO, H1), (0.0, H2)], XB, XB + W, PISO)
for j in range(N):
    z = H1 + (j + 1) * PERALTE
    y = LARGO - j * HUELLA - HUELLA / 2
    box(bm, (XB + W / 2, y, z - 0.11), (W, HUELLA, 0.22), PISO)
    box(bm, (XB + W / 2, y + HUELLA / 2 - 0.012, z - 0.012), (W, 0.024, 0.024), NARIZ)

# ---- barandales
rail_y(bm, XA + W, 0.0, LARGO, 0.0, H1)      # subida, lado exterior
rail_y(bm, XA,     0.0, LARGO, 0.0, H1)      # subida, lado del ojo
rail_y(bm, XB + W, LARGO, 0.0, H1, H2)       # vuelta, lado del ojo
rail_y(bm, XB,     LARGO, 0.0, H1, H2)       # vuelta, lado exterior
# los dos lados del DESCANSO: aqui hay 1.75 m de caida y no habia nada
rail_y(bm, XA + W, LARGO, FIN, H1, H1)
rail_y(bm, XB,     LARGO, FIN, H1, H1)
# cierre del ojo en la vuelta, con su vidrio
rail_x(bm, LARGO, XB + W, XA, H1)

weld(bm)
esc = commit("BK_EscaleraU", bm, MATS, kit)
esc.location = (40.0, 0.0, 0.0); esc.hide_render = True

# ---- barandal de planta alta: con zocalo de concreto, como en la foto
bm = bmesh.new()
R, V, C = 0, 1, 2
box(bm, (0, 0, 0.115), (1.30, 0.115, 0.23), C)
box(bm, (0, 0, 0.355), (1.30, 0.060, 0.045), R)
box(bm, (0, 0, 0.620), (1.22, 0.012, 0.480), V)
box(bm, (0, 0, 0.932), (1.30, 0.072, 0.065), R)
for x in (-0.625, 0.625):
    box(bm, (x, 0, 0.545), (0.052, 0.052, 0.63), R)
b = commit("BK_Barandal", bm, ["Mat_Aula_Barandal", "Mat_Aula_VidrioRail",
                               "Mat_Aula_Concreto"], kit)
b.location = (40.0, 0.0, 0.0); b.hide_render = True

print("BK_EscaleraU:", len(esc.data.polygons), "polys |", f"{WT:.2f} x {FIN:.2f} m")
print("BK_Barandal:", len(b.data.polygons), "polys")
bpy.ops.wm.save_mainfile()
