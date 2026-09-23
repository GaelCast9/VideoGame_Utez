import bpy, bmesh, sys, importlib, math, random
p = r"C:\Users\oscar\Documents\Documentacion juego\05-arte\blender\props"
if p not in sys.path: sys.path.insert(0, p)
import proplib; importlib.reload(proplib)
from proplib import *

# Bateria "TERROR-D 9V" (ref. del usuario): bloque de lata oxidada con cantos
# redondos, tapa con costura, un borne redondo grande en la punta y una etiqueta de
# papel rota. Acostada: largo en X (el borne en -X), la etiqueta al frente (-Y).
# Mas grande que una 9V real (9 x 5 x 3.5 cm) para que se vea en el piso.

abrir()
rnd = random.Random(9)

OXIDO = m_metal("Mat_Prop_LataOxidada", (0.30, 0.19, 0.11), rugos=0.7, oxido=1.0, escala=90.0,
                suciedad=0.7)
BORNE = m_metal("Mat_Prop_Borne", (0.55, 0.52, 0.46), rugos=0.35, oxido=0.35, escala=200.0)
ETIQ = m_papel("Mat_Prop_EtiquetaBateria", (0.82, 0.79, 0.68), manchas=0.8, escala=160.0)
TINTA = m_color("Mat_Prop_TintaNegra", (0.04, 0.035, 0.03), rugos=0.7, ruido=0.3, escala=300.0)
MATS = [OXIDO, BORNE, ETIQ, TINTA]

L, A, H = 0.090, 0.050, 0.035
bm = bmesh.new()
box(bm, (0, 0, H / 2), (L, A, H), 0, bev=0.0045, segs=2)
# costura de la tapa, cerca del borne
box(bm, (-L / 2 + 0.013, 0, H / 2), (0.004, A + 0.0012, H + 0.0012), 0, bev=0.0015)
# cara del borne con un reborde y el borne redondo
box(bm, (-L / 2 - 0.0004, 0, H / 2), (0.002, A - 0.010, H - 0.010), 0, bev=0.001)
tnlib.cyl(bm, (-L / 2 - 0.004, 0.0, H / 2), 0.0085, 0.0085, 0.006, 1, segs=20, axis="X")
tnlib.cyl(bm, (-L / 2 - 0.0085, 0.0, H / 2), 0.0042, 0.0038, 0.004, 1, segs=14, axis="X")
# polo negativo: un aro chico al lado
toro(bm, (-L / 2 - 0.0012, 0.015, H / 2 + 0.004), 0.0035, 0.0008, 10, 5, 1, eje="X")

# etiqueta: poligono con bordes rotos, un poco despegada de la lata
YE = -A / 2 - 0.0004
w, h = 0.058, 0.026
pts = []
for k in range(10):
    pts.append((-w / 2 + w * k / 9, -h / 2 + rnd.uniform(-0.0012, 0.0012)))
for k in range(1, 7):
    pts.append((w / 2 + rnd.uniform(-0.0015, 0.0005), -h / 2 + h * k / 6))
for k in range(1, 10):
    pts.append((w / 2 - w * k / 9, h / 2 + rnd.uniform(-0.0015, 0.0008)))
for k in range(1, 6):
    pts.append((-w / 2 + rnd.uniform(-0.0008, 0.0015), h / 2 - h * k / 6))
# esquina arrancada
pts = [(x, y) for x, y in pts if not (x > w / 2 - 0.012 and y > h / 2 - 0.008)]
pts.insert(next(i for i, (x, y) in enumerate(pts) if y > h / 2 - 0.009 and x > 0), (w / 2 - 0.012, h / 2 - 0.009))
cx0 = 0.006
tnlib.slab_y(bm, [(cx0 + x, H / 2 + y) for x, y in pts], YE - 0.0005, YE, 2)
M = en_cara((cx0 - 0.001, YE - 0.0006, H / 2 + 0.002), (1, 0, 0), (0, 0, 1), (0, -1, 0))
texto(bm, "TERROR-D", 0.0065, M, 3, fuente_ttf="consolab.ttf", ancho_max=0.046)
M = en_cara((cx0 + 0.012, YE - 0.0006, H / 2 - 0.009), (1, 0, 0), (0, 0, 1), (0, -1, 0))
texto(bm, "9V", 0.0075, M, 3, fuente_ttf="consolab.ttf")
for k in range(2):
    box(bm, (cx0 - 0.012, YE - 0.00055, H / 2 - 0.006 - 0.0025 * k), (0.018, 0.0001, 0.0006), 3)

ob = publicar("Bateria", bm, [m.name for m in MATS], x=0.0, calcas={3: (0, -1, 0)})
print(resumen(ob))
guardar()
