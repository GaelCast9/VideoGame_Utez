import bpy, bmesh, sys, importlib, math
p = r"C:\Users\oscar\Documents\Documentacion juego\05-arte\blender"
if p not in sys.path: sys.path.insert(0, p)
import tnlib; importlib.reload(tnlib)
from tnlib import *

kit = coll("Kit_Piezas")
# Acabados: los del PASILLO (ver 11_acabados_pasillo.py, que hay que correr ANTES
# de este script para que existan los materiales).
PISO, PLAFON, REJILLA = "Mat_Aula_PisoPasillo", "Mat_Aula_PlafonPasillo", "Mat_UTEZ_CeilingGrid"
MURO, ZOCLO = "Mat_UTEZ_WallBeige", "Mat_UTEZ_Baseboard"
for _m in (PISO, PLAFON, REJILLA, MURO, ZOCLO):
    assert _m in bpy.data.materials, f"falta {_m}: corre 11_acabados_pasillo.py primero"

# El pilar del pasillo va cada 7.00 m. Un aula abarca 2 crujias = 14.00 m, y eso
# con modulo de 2.60 no da entero. Se pasa a 2.00 (7 modulos) con loseta de 0.50,
# que ademas es la MISMA loseta del pasillo.
MOD, TILE, H, TH = 2.00, 0.50, 3.05, 0.14
ZB, ZT = 1.75, 2.65

# --- loseta a 0.50
m = bpy.data.materials["Mat_Aula_Piso"]
for nodo in m.node_tree.nodes:
    if nodo.type == "MATH" and nodo.operation == "MULTIPLY":
        nodo.inputs[1].default_value = 1.0 / TILE
    if nodo.type == "MATH" and nodo.operation == "LESS_THAN":
        nodo.inputs[1].default_value = 0.012 / TILE

def zoclo(bm, mi):
    box(bm, (-TH / 2 + 0.008, 0, 0.06), (0.018, MOD, 0.12), mi)
    box(bm, ( TH / 2 - 0.008, 0, 0.06), (0.018, MOD, 0.12), mi)

# --- PISO
bm = bmesh.new()
box(bm, (0, 0, -0.02), (MOD, MOD, 0.04), 0)
commit("BK_Floor", bm, [PISO], kit)

# --- PLAFON
bm = bmesh.new()
box(bm, (0, 0, H + 0.015), (MOD, MOD, 0.03), 0)
paso = MOD / 4.0
for i in range(4):
    v = -MOD / 2 + i * paso
    box(bm, (v, 0, H - 0.012), (0.024, MOD, 0.024), 1)
    box(bm, (0, v, H - 0.012), (MOD, 0.024, 0.024), 1)
commit("BK_Ceil", bm, [PLAFON, REJILLA], kit)

# --- MUROS LISOS
for nombre, mmuro in (("BK_Wall", MURO), ("BK_WallVino", "Mat_Aula_Vino")):
    bm = bmesh.new()
    box(bm, (0, 0, H / 2), (TH, MOD, H), 0)
    zoclo(bm, 1)
    commit(nombre, bm, [mmuro, ZOCLO], kit)

# --- MURO CON BANDA DE VENTANA Y FRANJA VINO
bm = bmesh.new()
box(bm, (0, 0, (ZB - 0.26) / 2), (TH, MOD, ZB - 0.26), 0)
box(bm, (0, 0, ZB - 0.13), (TH + 0.008, MOD, 0.26), 4)
box(bm, (0, 0, (ZT + H) / 2), (TH, MOD, H - ZT), 0)
zoclo(bm, 3)
box(bm, (0, 0, ZB + 0.035), (TH + 0.01, MOD, 0.07), 1)
box(bm, (0, 0, ZT - 0.035), (TH + 0.01, MOD, 0.07), 1)
for y in (-MOD / 2 + 0.035, 0.0, MOD / 2 - 0.035):
    box(bm, (0, y, (ZB + ZT) / 2), (TH + 0.01, 0.07, ZT - ZB), 1)
box(bm, (0, 0, (ZB + ZT) / 2), (0.028, MOD - 0.10, ZT - ZB - 0.10), 2)
commit("BK_WallWin", bm, [MURO, "Mat_Aula_Marco", "Mat_Aula_Vidrio",
                          ZOCLO, "Mat_Aula_Vino"], kit)

# --- CANTO DE LOSA
bm = bmesh.new()
box(bm, (0, 0, 0.225), (TH, MOD, 0.45), 0)
box(bm, (-TH / 2 + 0.006, 0, 0.42), (0.014, MOD, 0.06), 1)
box(bm, ( TH / 2 - 0.006, 0, 0.42), (0.014, MOD, 0.06), 1)
commit("BK_Faja", bm, [MURO, ZOCLO], kit)

# El muro contra el pasillo (BK_MuroPasillo) ya no existe: desde 2026-09-16 los
# muros del bloque central se arman con BK_Wall escalado (ver 04_vestibulo.py).
# Una pieza de 20 m en una sola textura se veia borrosa junto al pasillo.

for o in kit.objects:
    o.location = (40.0, 0.0, 0.0)
    o.hide_render = True
print(f"kit remodulado a {MOD} m, loseta {TILE} m")
print("  aula = 7 x 4 modulos = 14.00 x 8.00 m")
print("  edificio = 4.50 + 2 x 8.00 + muros = 19.95 m de fondo")
bpy.ops.wm.save_mainfile()
