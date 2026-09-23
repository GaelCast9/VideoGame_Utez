import bpy, bmesh, sys, importlib
p = r"C:\Users\oscar\Documents\Documentacion juego\05-arte\blender"
if p not in sys.path: sys.path.insert(0, p)
import tnlib; importlib.reload(tnlib)
from tnlib import *

# BK_Claraboya rehecha (2026-09-16), como en 08-laboratorio-computo-claraboya.jpeg:
# un hueco cuadrado en el plafon con marco, paredes y una piramide de vidrio.
#
# La anterior era una caja maciza de 1.32 con un rombo encima: desde abajo solo se
# veia un cuadro negro, y con el plafon del pasillo asomaban las puntas del rombo.
#
# Va a la altura del plafon del PASILLO (placa por abajo en 3.0775), no a la de las
# losas viejas (3.05): en Unity ya no se le suma nada. El hueco mide 2 x 2 placas
# (1.00) y se centra en una junta de la reticula del pasillo, asi las placas de
# alrededor quedan enteras. El marco (1.10) tapa la junta del borde.
# Despues: hornear con emision (10 s) y exportar (08).

kit = coll("Kit_Piezas")
H0 = 3.0775                      # cara de abajo de las placas
A, L = 1.00, 1.10                # hueco libre / marco por fuera
POZO = 0.30                      # alto de las paredes del hueco
PICO = 0.22                      # alto de la piramide
MARCO, VIDRIO = "Mat_Aula_RejillaT", "Mat_Aula_Claraboya"

bm = bmesh.new()
# marco: 4 listones de 5 cm, 5 mm por debajo de las placas
t, e = (L - A) / 2, 0.015
for s in (-1, 1):
    box(bm, (s * (A + t) / 2, 0, H0 - 0.005 + e / 2), (t, L, e), 0)
    box(bm, (0, s * (A + t) / 2, H0 - 0.005 + e / 2), (A, t, e), 0)
# paredes del hueco
g = 0.02
for s in (-1, 1):
    box(bm, (s * (A + g) / 2, 0, H0 + POZO / 2), (g, A + 2 * g, POZO), 0)
    box(bm, (0, s * (A + g) / 2, H0 + POZO / 2), (A, g, POZO), 0)
# cruz de la piramide, a la altura de su base
zc = H0 + POZO - 0.015
box(bm, (0, 0, zc), (A, 0.03, 0.03), 0)
box(bm, (0, 0, zc), (0.03, A, 0.03), 0)
# piramide: solido cerrado (para que las normales salgan hacia afuera) al que luego
# se le quita la base y se le voltean las caras inclinadas: se ve desde ABAJO
zb, h = H0 + POZO, A / 2
base = [bm.verts.new(v) for v in ((-h, -h, zb), (h, -h, zb), (h, h, zb), (-h, h, zb))]
pico = bm.verts.new((0.0, 0.0, zb + PICO))
caras = [bm.faces.new(list(reversed(base)))]
for i in range(4):
    caras.append(bm.faces.new((base[i], base[(i + 1) % 4], pico)))
for f in caras:
    f.material_index = 1

ob = commit("BK_Claraboya", bm, [MARCO, VIDRIO], kit)
bm = bmesh.new()
bm.from_mesh(ob.data)
vid = [f for f in bm.faces if f.material_index == 1]
bmesh.ops.delete(bm, geom=[f for f in vid if f.normal.z < -0.9], context="FACES_ONLY")
bmesh.ops.reverse_faces(bm, faces=[f for f in bm.faces if f.material_index == 1])
# caras que nunca se ven: las de arriba de marco, paredes y cruz
bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.material_index == 0 and f.normal.z > 0.9],
                 context="FACES_ONLY")
bm.to_mesh(ob.data); bm.free(); ob.data.update()
ob.location = (40.0, 0.0, 0.0)
ob.hide_render = True
print(f"BK_Claraboya: {len(ob.data.polygons)} caras | hueco {A:.2f} marco {L:.2f} | "
      f"de {H0 - 0.005:.4f} a {zb + PICO:.4f}")
bpy.ops.wm.save_mainfile()
