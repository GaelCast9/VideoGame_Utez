import bpy, sys, importlib, os
p = r"C:\Users\oscar\Documents\Documentacion juego\05-arte\blender\props"
if p not in sys.path: sys.path.insert(0, p)
import proplib; importlib.reload(proplib)
from proplib import *
import criatura; importlib.reload(criatura)
import numpy as np

# Repinta el monstruo SIN volver a modelarlo: le pone los materiales "con sangre"
# (proplib.materiales_monstruo) a la malla alta y a la de juego, hueco por hueco.
# Después: 12_monstruo_exportar.py (hornea y exporta).
#   blender -b TN_UTEZ_Personajes.blend --python props/17_monstruo_pintar.py
proplib.ARCHIVO = os.path.join(proplib.RAIZ, "TN_UTEZ_Personajes.blend")
abrir()
ob_alto = bpy.data.objects["BK_MonstruoAlto"]
alto = ob_alto.data
# hebras: la carne de brazos, piernas y torso como haces de cuerdas separados por surcos (la
# segunda hoja es un amasijo de fibras). Una sola vez: la malla alta queda marcada.
if not ob_alto.get("hebras"):
    arm = bpy.data.objects["Arm_Monstruo"]
    segs = np.array([[tuple(arm.matrix_world @ b.head_local), tuple(arm.matrix_world @ b.tail_local)]
                     for b in arm.data.bones], dtype=np.float64)
    n = len(alto.vertices)
    mi = np.empty(len(alto.polygons), dtype=np.int32)
    alto.polygons.foreach_get("material_index", mi)
    tot = np.empty(len(alto.polygons), dtype=np.int32)
    alto.polygons.foreach_get("loop_total", tot)
    vi = np.empty(len(alto.loops), dtype=np.int32)
    alto.loops.foreach_get("vertex_index", vi)
    carne = np.zeros(n, bool)
    carne[vi[np.repeat(mi == 0, tot)]] = True
    co = np.empty(n * 3)
    alto.vertices.foreach_get("co", co)
    co = co.reshape(n, 3)
    craneo = (((co - np.array((0.0, -0.49, 1.66))) / np.array((0.12, 0.16, 0.16))) ** 2).sum(1) < 1.0
    criatura.fibras(alto, segs, fuerza=0.0030, escala=70.0, largo=0.12, semilla=11.0,
                    mascara=carne & ~craneo, crestas=True)
    ob_alto["hebras"] = 1
    print("hebras en", int((carne & ~craneo).sum()), "vértices")
# la curvatura de la malla alta (cada fibra y los surcos grandes): con eso pinta la carne
for nombre, esc, an, su, qf in (("curv_f", 0.0007, 1, 0, 8), ("curv_g", 0.0045, 10, 2, 0)):
    v = criatura.curvatura(alto, nombre, escala=esc, anillos=an, suavizar=su, quitar_forma=qf)
    print(nombre, "percentiles 5/50/95:", np.round(np.percentile(v, [5, 50, 95]), 3))
mats = materiales_monstruo()      # (nuevo_mat quita los viejos: se vuelven a poner abajo)
for nombre in ("BK_MonstruoAlto", "BK_Monstruo"):
    me = bpy.data.objects[nombre].data
    # asignar por hueco no toca el material_index de las caras (materials.clear() sí)
    for i, m in enumerate(mats):
        if i < len(me.materials):
            me.materials[i] = m
    print(nombre, [m.name if m else None for m in me.materials])
guardar()
print("listo")
