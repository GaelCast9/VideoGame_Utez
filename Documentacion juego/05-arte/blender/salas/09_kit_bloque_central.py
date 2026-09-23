import bpy, bmesh, sys, importlib, math
p = r"C:\Users\oscar\Documents\Documentacion juego\05-arte\blender"
if p not in sys.path: sys.path.insert(0, p)
import tnlib; importlib.reload(tnlib)
from tnlib import *

# Piezas del BLOQUE CENTRAL de Docencia 4 (acceso + vestibulo + escalera).
#
# El bloque ocupa TODO el fondo del edificio, igual que el ala: lobby al frente
# (en linea con el Lab), cruce del pasillo al centro y escalera al fondo (en
# linea con las aulas de atras). Ver 04-acceso-vestibulo-interior.jpeg: desde el
# lobby se ve la escalera de frente y el pasillo de las aulas sale a la IZQUIERDA.
#
# Coordenadas de Blender (Unity = -x, z, -y):
#   fachada de acceso  x = -9.8355   (la misma cara que las ventanas del Lab)
#   fachada trasera    x = +10.1645  (0.33 m mas afuera que las aulas: 10 modulos)
#   lado del ala       y = -17.75    (boca del pasillo)
#   lado norte         y = -25.75

kit = coll("Kit_Piezas")
mat("Mat_Aula_Concreto", base=(0.585, 0.570, 0.540), rough=0.82, spec=0.28)

MOD, TH, H = 2.00, 0.14, 3.05
XF, XB = -9.8355, 10.1645
VANO = 2.06                      # canto exterior del pilar del pasillo
DINTEL = 2.42                    # altura de cabezal de puertas y cancel

def aparcar(ob):
    ob.location = (40.0, 0.0, 0.0)
    ob.hide_render = True
    return ob

# ---------------------------------------------------------------- MURO CORTINA
# Modulo de 2.00 (antes 2.60 colocado cada 2.00: se encimaban 67 cm). Corre en Y.
# Montante solo en el extremo -Y y al centro: el siguiente modulo cierra el +Y.
MARCO, VIDRIO = 0, 1
bm = bmesh.new()
box(bm, (0, 0, 0.05), (TH, MOD, 0.10), MARCO)                    # solera
box(bm, (0, 0, 3.00), (TH, MOD, 0.10), MARCO)                    # cabezal
for y in (-MOD / 2 + 0.0375, 0.0):
    box(bm, (0, y, 1.55), (TH, 0.075, 2.90), MARCO)              # montantes
box(bm, (0, 0, 1.98), (TH, MOD, 0.075), MARCO)                   # travesano
box(bm, (0, 0, 1.55), (0.032, MOD, 2.86), VIDRIO)
aparcar(commit("BK_MuroCortina", bm, ["Mat_Aula_Marco", "Mat_Aula_Vidrio"], kit))

# ---------------------------------------------------------------- ACCESO PRINCIPAL
# 4.00 m = 2 modulos: doble hoja al centro y dos fijos laterales, con montante
# sobre las hojas (04-acceso-principal-frontal.jpeg). Corre en Y.
MARCO, VIDRIO, METAL = 0, 1, 2
AW = 2 * MOD
HOJA = 1.02
bm = bmesh.new()
box(bm, (0, 0, 3.00), (TH, AW, 0.10), MARCO)                     # cabezal
box(bm, (0, 0, DINTEL), (0.16, AW, 0.10), MARCO)                 # travesano de puertas
for y in (-AW / 2 + 0.0375, -HOJA - 0.0375, HOJA + 0.0375, AW / 2 - 0.0375):
    box(bm, (0, y, H / 2), (TH, 0.075, H), MARCO)                # jambas y montantes
for s in (-1, 1):
    yc = s * (HOJA + 0.075 + (AW / 2 - HOJA - 0.15) / 2)
    box(bm, (0, yc, 0.05), (TH, AW / 2 - HOJA - 0.15, 0.10), MARCO)   # solera del fijo
    box(bm, (0, yc, 1.55), (0.032, AW / 2 - HOJA - 0.075, 2.86), VIDRIO)
box(bm, (0, 0, (DINTEL + 2.95) / 2), (0.032, 2 * HOJA, 2.95 - DINTEL), VIDRIO)
for s in (-1, 1):
    yc = s * HOJA / 2
    box(bm, (0, yc, 1.19), (0.05, HOJA - 0.02, 2.30), VIDRIO)       # hoja
    box(bm, (0, s * (HOJA - 0.045), 1.19), (0.06, 0.07, 2.34), MARCO)   # larguero
    box(bm, (0, s * 0.035, 1.19), (0.06, 0.07, 2.34), MARCO)
    box(bm, (0, yc, 0.08), (0.06, HOJA - 0.02, 0.14), MARCO)        # zoclo de hoja
    box(bm, (0, yc, 2.33), (0.06, HOJA - 0.02, 0.07), MARCO)
    for cara in (-1, 1):
        box(bm, (cara * 0.06, yc, 1.05), (0.03, HOJA - 0.30, 0.035), METAL)  # barra
aparcar(commit("BK_AccesoPrincipal", bm,
               ["Mat_Aula_Marco", "Mat_Aula_Vidrio", "Mat_Aula_Metal"], kit))

# ---------------------------------------------------------------- CANCELES
# Cancel de aluminio y vidrio entre lobby y cruce (y el acceso al ala norte).
# Tres variantes del mismo modulo de 2.00 que corre en Y:
#   BK_Cancel        fijo
#   BK_CancelVano    doble puerta ABIERTA a 90 grados hacia -X (el lobby):
#                    en la foto estan abiertas y hay que poder pasar
#   BK_CancelPuerta  doble puerta cerrada (ala de Soporte y Sistemas)
#
# El vidrio del cancel del lobby va en pieza APARTE (BK_CancelVidrio,
# BK_CancelVanoVidrio): cada pieza sale de Blender con UN material, y en la foto
# 04-acceso-vestibulo-interior.jpeg se ve a traves del cancel. En Unity esas dos
# piezas llevan material transparente. El cancel del ala norte se queda opaco:
# detras no hay nada modelado.
CT = 0.10
def marco_cancel(bm, bv, fijo):
    box(bm, (0, 0, 3.00), (CT, MOD, 0.10), MARCO)
    box(bm, (0, 0, DINTEL), (CT + 0.02, MOD, 0.09), MARCO)
    box(bm, (0, -MOD / 2 + 0.0375, H / 2), (CT, 0.075, H), MARCO)
    box(bm, (0, MOD / 2 - 0.0375, H / 2), (CT, 0.075, H), MARCO)
    box(bv, (0, 0, (DINTEL + 2.95) / 2), (0.024, MOD - 0.10, 2.95 - DINTEL), VIDRIO)
    if fijo:
        box(bm, (0, 0, 0.05), (CT, MOD, 0.10), MARCO)
        box(bm, (0, 0, 0.95), (CT, MOD, 0.06), MARCO)
        box(bv, (0, 0, (0.10 + DINTEL) / 2), (0.024, MOD - 0.10, DINTEL - 0.14), VIDRIO)

def hoja(bm, bv, eje_y, x0, ancho, abierta, lado):
    """Hoja de 2.30 de alto. Cerrada corre en Y desde eje_y; abierta corre en -X."""
    if abierta:
        xc = x0 - ancho / 2
        box(bv, (xc, eje_y, 1.19), (ancho - 0.02, 0.020, 2.30), VIDRIO)
        for xx in (x0 - 0.035, x0 - ancho + 0.035):
            box(bm, (xx, eje_y, 1.19), (0.07, 0.055, 2.34), MARCO)
        box(bm, (xc, eje_y, 0.08), (ancho - 0.02, 0.055, 0.14), MARCO)
        box(bm, (xc, eje_y, 2.33), (ancho - 0.02, 0.055, 0.07), MARCO)
        box(bm, (xc, eje_y + lado * 0.05, 1.05), (ancho - 0.30, 0.03, 0.035), METAL)
    else:
        yc = eje_y + lado * ancho / 2
        box(bv, (0, yc, 1.19), (0.045, ancho - 0.02, 2.30), VIDRIO)
        for yy in (eje_y + lado * 0.035, eje_y + lado * (ancho - 0.035)):
            box(bm, (0, yy, 1.19), (0.055, 0.07, 2.34), MARCO)
        box(bm, (0, yc, 0.08), (0.055, ancho - 0.02, 0.14), MARCO)
        box(bm, (0, yc, 2.33), (0.055, ancho - 0.02, 0.07), MARCO)
        for cara in (-1, 1):
            box(bm, (cara * 0.05, yc, 1.05), (0.03, ancho - 0.30, 0.035), METAL)

MATS_C = ["Mat_Aula_Marco", "Mat_Aula_Vidrio", "Mat_Aula_Metal"]
LUZ = MOD / 2 - 0.075            # borde interior de la jamba
HW = LUZ                         # cada hoja ocupa media luz

bm, bv = bmesh.new(), bmesh.new()
marco_cancel(bm, bv, fijo=True)
aparcar(commit("BK_Cancel", bm, MATS_C, kit))
aparcar(commit("BK_CancelVidrio", bv, MATS_C, kit))

bm, bv = bmesh.new(), bmesh.new()
marco_cancel(bm, bv, fijo=False)
hoja(bm, bv, -LUZ + 0.03, -0.04, HW - 0.05, True, +1)
hoja(bm, bv,  LUZ - 0.03, -0.04, HW - 0.05, True, -1)
aparcar(commit("BK_CancelVano", bm, MATS_C, kit))
aparcar(commit("BK_CancelVanoVidrio", bv, MATS_C, kit))

bm = bmesh.new()                 # opaco: el vidrio va en la misma malla
marco_cancel(bm, bm, fijo=False)
hoja(bm, bm, -LUZ, 0, HW, False, +1)
hoja(bm, bm,  LUZ, 0, HW, False, -1)
aparcar(commit("BK_CancelPuerta", bm, MATS_C, kit))

# ---------------------------------------------------------------- PILAR VINO
# El mismo pilar rojo que flanquea las bocas de pasillo (0.50 x 0.50). Mide 3.10
# como el SM_PillarRed del pasillo, porque desde 2026-09-16 TAMBIEN sustituye a
# ese (Unity usa este modelo en el prefab PillarRed): el del pasillo salia naranja.
HP = 3.10
bm = bmesh.new()
box(bm, (0, 0, HP / 2), (0.50, 0.50, HP), 0)
box(bm, (0, 0, 0.06), (0.518, 0.518, 0.12), 1)
aparcar(commit("BK_PilarVino", bm, ["Mat_Aula_Vino", "Mat_Aula_Zoclo"], kit))

# El muro del cruce (BK_MuroPasillo, 20.28 m en una sola textura) se retiro: se
# veia borroso al lado del pasillo. Ahora son modulos BK_Wall escalados.
vieja = bpy.data.objects.get("BK_MuroPasillo")
if vieja is not None:
    me = vieja.data
    bpy.data.objects.remove(vieja, do_unlink=True)
    if me.users == 0:
        bpy.data.meshes.remove(me)

# ---------------------------------------------------------------- BARANDAL DEL HUECO
# UNA pieza en coordenadas de mundo (se coloca en el origen): los modulos de
# 1.30 no dan las longitudes del hueco y encimarlos parpadea. Mismo perfil que
# la escalera: pretil de concreto, tubo bajo, vidrio, pasamanos y postes.
RAIL, VID, CONC = 0, 1, 2
def perfil(bm, eje_x, a0, a1, z0, z1, c):
    f = (lambda po, e0, e1, mi: slab_y(bm, po, e0, e1, mi)) if eje_x else \
        (lambda po, e0, e1, mi: slab_x(bm, po, e0, e1, mi))
    f([(a0, z0), (a1, z1), (a1, z1 + 0.34), (a0, z0 + 0.34)], c - 0.055, c + 0.055, CONC)
    f([(a0, z0 + 0.33), (a1, z1 + 0.33), (a1, z1 + 0.375), (a0, z0 + 0.375)],
      c - 0.030, c + 0.030, RAIL)
    f([(a0 + 0.06, z0 + 0.38), (a1 - 0.06, z1 + 0.38),
       (a1 - 0.06, z1 + 0.86), (a0 + 0.06, z0 + 0.86)], c - 0.008, c + 0.008, VID)
    f([(a0, z0 + 0.90), (a1, z1 + 0.90), (a1, z1 + 0.965), (a0, z0 + 0.965)],
      c - 0.036, c + 0.036, RAIL)
    n = max(2, int(round(abs(a1 - a0) / 1.05)))
    for k in range(n + 1):
        t = k / n
        a, z = a0 + t * (a1 - a0), z0 + t * (z1 - z0)
        pos = (a, c, z + 0.63) if eje_x else (c, a, z + 0.63)
        box(bm, pos, (0.052, 0.052, 0.62), RAIL)

H2 = 3.50
XS = 4.1645                      # arranque de la escalera = borde del hueco
YV = -23.75                      # borde norte del hueco
LOC_Y = -18.295                  # origen de BK_EscaleraU (ver 04_vestibulo.py)
bm = bmesh.new()
# planta alta, borde norte del hueco (a todo lo largo, hasta el muro cortina)
perfil(bm, True, XS - 0.115, XB, H2, H2, YV - 0.06)
# planta alta, borde del arranque: solo sobre el tramo de SUBIDA; sobre el de
# vuelta es por donde se llega, y el ojo ya lo cierra el barandal de la escalera
perfil(bm, False, YV - 0.115, LOC_Y - 2.42, H2, H2, XS - 0.06)
# descanso: su borde trasero da a la franja de doble altura contra el vidrio
perfil(bm, False, LOC_Y - 5.05, LOC_Y, 1.75, 1.75, XS + 5.20 - 0.055)
weld(bm)
aparcar(commit("BK_BarandalHueco", bm,
               ["Mat_Aula_Barandal", "Mat_Aula_VidrioRail", "Mat_Aula_Concreto"], kit))

nuevas = ["BK_MuroCortina", "BK_AccesoPrincipal", "BK_Cancel", "BK_CancelVidrio",
          "BK_CancelVano", "BK_CancelVanoVidrio", "BK_CancelPuerta", "BK_PilarVino",
          "BK_BarandalHueco"]
for nm in nuevas:
    o = bpy.data.objects[nm]
    d = o.dimensions
    print(f"{nm:20} {len(o.data.polygons):5} polys  {d.x:6.2f} x {d.y:6.2f} x {d.z:5.2f}")
print("kit:", len(kit.objects), "piezas")
bpy.ops.wm.save_mainfile()
