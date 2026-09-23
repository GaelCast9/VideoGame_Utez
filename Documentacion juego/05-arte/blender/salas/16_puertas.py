import bpy, bmesh, sys, importlib, math, os
p = r"C:\Users\oscar\Documents\Documentacion juego\05-arte\blender"
if p not in sys.path: sys.path.insert(0, p)
import tnlib; importlib.reload(tnlib)
from tnlib import *

# PUERTAS DE VERDAD (ronda 10, 2026-09-23).
#
# Hasta ahora las puertas del pasillo eran un dibujo en relieve sobre el muro: para
# entrar a un aula se pulsaba E y el juego TELEPORTABA al jugador. El usuario pidio
# que la puerta se abra y se entre caminando. Eso necesita tres cosas:
#
#   1. Un HUECO de verdad en la bahia del pasillo (BK_WallBayDoor). Como el kit del
#      pasillo ya no tiene script (solo queda el .blend), se recorta aqui el FBX que
#      usa Unity: se importa, se le quita el panel de la puerta pintada, se cose el
#      derrame del hueco y se vuelve a exportar con el MISMO nombre y las MISMAS UV,
#      asi que el horneado que ya existe sigue valiendo.
#      El original se guarda en salas/_fuentes/SM_WallBayDoor_original.fbx.
#   2. La HOJA suelta (BK_HojaPuerta), con el origen en la bisagra para que Unity la
#      haga girar.
#   3. Un modulo de 1.00 m con hueco y marco pero SIN hoja (BK_WallVano), para las
#      puertas de los banos (antes se usaba BK_WallPuertaCerrada, que es maciza).

kit = coll("Kit_Piezas")
MOD, H, TH = 2.00, 3.05, 0.14
MODP = 1.00
VANO_A, VANO_H = 0.86, 2.12
MURO, ZOCLO = "Mat_UTEZ_WallBeige", "Mat_UTEZ_Baseboard"

UNITY = r"C:\Users\oscar\Documents\GitHub\TurnoNocturnoUTEZ\TurnoNocturnoUTEZ\Assets\_Project\Art\Models\PasilloUTEZ"
FUENTE = os.path.join(p, "salas", "_fuentes", "SM_WallBayDoor_original.fbx")

# ---------------------------------------------------------------- 1. bahia con hueco
# Medidas de la puerta pintada, sacadas de la malla: y 2.00..3.00 (1.00 m de ancho),
# z desde el piso (-1.525) hasta 0.625 (2.15 m de alto).
DY0, DY1 = 2.00, 3.00
DZ0, DZ1 = -1.526, 0.625


def recortar_bahia():
    tmp = bpy.data.collections.get("TMP_Bahia")
    if tmp:
        for o in list(tmp.objects): bpy.data.objects.remove(o, do_unlink=True)
        bpy.data.collections.remove(tmp)
    tmp = bpy.data.collections.new("TMP_Bahia")
    bpy.context.scene.collection.children.link(tmp)

    antes = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=FUENTE)
    nuevos = [o for o in bpy.data.objects if o not in antes]
    for o in nuevos:
        for c in list(o.users_collection): c.objects.unlink(o)
        tmp.objects.link(o)
    ob = [o for o in nuevos if o.type == "MESH"][0]

    bm = bmesh.new()
    bm.from_mesh(ob.data)
    bm.faces.ensure_lookup_table()

    # 1. PARTIR el muro por los cuatro lados del hueco. Sin esto no se recorta nada:
    # las caras del muro son cuadrilateros de 6.5 m que cruzan la puerta de lado a
    # lado, y borrar "las caras de dentro" solo se llevaba el relieve de la puerta
    # pintada (la primera version de este script dejo el muro macizo).
    for co, no in (((0, DY0, 0), (0, 1, 0)), ((0, DY1, 0), (0, 1, 0)),
                   ((0, 0, DZ1), (0, 0, 1))):
        bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:],
                               plane_co=co, plane_no=no, clear_inner=False,
                               clear_outer=False)
    bm.faces.ensure_lookup_table()

    # 2. fuera lo que queda dentro del hueco (las dos caras y el relieve)
    e = 0.004
    fuera = []
    for f in bm.faces:
        c = f.calc_center_median()
        if DY0 - e < c.y < DY1 + e and DZ0 - e < c.z < DZ1 + e:
            fuera.append(f)
    bmesh.ops.delete(bm, geom=fuera, context="FACES")
    bm.verts.ensure_lookup_table()

    # Derrame del hueco: tres cuadros a mano (dos jambas y el dintel). Con
    # bmesh.ops.bridge_loops salia una telarana de caras cruzando el hueco: los dos
    # anillos de borde no se emparejaban como uno espera.
    uvlay = bm.loops.layers.uv.active
    bm.verts.ensure_lookup_table()
    t = max(abs(v.co.x) for v in bm.verts)          # medio grosor del muro
    # UV de referencia: la del vertice mas cercano al canto del hueco
    ref = (0.0, 0.0)
    mejor = 1e9
    for f in bm.faces:
        for lo in f.loops:
            v = lo.vert
            d = abs(v.co.y - DY0) + abs(v.co.z - DZ1)
            if d < mejor:
                mejor = d
                ref = tuple(lo[uvlay].uv) if uvlay else (0.0, 0.0)

    def quad(pts):
        vs = [bm.verts.new(p) for p in pts]
        f = bm.faces.new(vs)
        if uvlay:
            for lo in f.loops:
                lo[uvlay].uv = ref
        return f

    for y in (DY0, DY1):
        quad([(-t, y, DZ0), (t, y, DZ0), (t, y, DZ1), (-t, y, DZ1)])
    quad([(-t, DY0, DZ1), (t, DY0, DZ1), (t, DY1, DZ1), (-t, DY1, DZ1)])

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    bm.to_mesh(ob.data)
    bm.free()
    ob.data.update()

    # nombre estable: si la malla sale como MB_WallBayDoor.003, Unity pierde la
    # referencia del prefab en cada corrida. Hay que soltar el nombre de la corrida
    # anterior (queda un datablock con 0 usuarios hasta que se guarda el .blend).
    for me in list(bpy.data.meshes):
        if me.name.startswith("BK_WallBayDoor") and me.users == 0:
            bpy.data.meshes.remove(me)
    purge("BK_WallBayDoor")
    ob.name = "BK_WallBayDoor"
    ob.data.name = "BK_WallBayDoor"
    for o in bpy.context.scene.objects:
        o.select_set(False)
    ob.select_set(True)
    bpy.context.view_layer.objects.active = ob
    destino = os.path.join(UNITY, "SM_WallBayDoor.fbx")
    bpy.ops.export_scene.fbx(
        filepath=destino, use_selection=True, object_types={'MESH'},
        apply_scale_options='FBX_SCALE_NONE', bake_space_transform=False,
        mesh_smooth_type='FACE', use_tspace=True, use_mesh_modifiers=True,
        add_leaf_bones=False, bake_anim=False, path_mode='STRIP')
    print("  bahia recortada -> %s (%d polys)" % (destino, len(ob.data.polygons)))
    for o in list(tmp.objects): bpy.data.objects.remove(o, do_unlink=True)
    bpy.data.collections.remove(tmp)


recortar_bahia()

# ---------------------------------------------------------------- 2. hoja suelta
# Origen en la BISAGRA (x = 0 en el eje del muro, y = 0 en el canto de la bisagra):
# Unity la gira sobre su Y local. Crece hacia +y.
ANCHO_HOJA, ALTO_HOJA, GRUESO = 0.96, 2.11, 0.045


def manija(bm, x, y, z, mi, hacia):
    cyl(bm, (x + hacia * 0.022, y, z), 0.028, 0.028, 0.044, mi, segs=12, axis="X")
    box(bm, (x + hacia * 0.05, y - 0.055, z), (0.024, 0.115, 0.022), mi, bev=0.008)


bm = bmesh.new()
box(bm, (0, ANCHO_HOJA / 2, ALTO_HOJA / 2), (GRUESO, ANCHO_HOJA, ALTO_HOJA), 0)
# tablero rehundido, como las puertas de la UTEZ
for s in (-1, 1):
    box(bm, (s * (GRUESO / 2 - 0.004), ANCHO_HOJA / 2, ALTO_HOJA / 2),
        (0.010, ANCHO_HOJA - 0.13, ALTO_HOJA - 0.13), 0)
manija(bm, GRUESO / 2, ANCHO_HOJA - 0.09, 1.02, 1, 1.0)
manija(bm, -GRUESO / 2, ANCHO_HOJA - 0.09, 1.02, 1, -1.0)
commit("BK_HojaPuerta", bm, ["Mat_Aula_Puerta", "Mat_Aula_Metal"], kit)

# ---------------------------------------------------------------- 3. modulo con vano
# Igual que BK_WallPuertaCerrada pero SIN hoja: el hueco queda libre y la hoja la
# pone Unity como objeto aparte para poder girarla.
bm = bmesh.new()
jamba = (MODP - VANO_A) / 2
for s in (-1, 1):
    y = s * (MODP - jamba) / 2
    box(bm, (0, y, H / 2), (TH, jamba, H), 0)
    for sx in (-1, 1):
        box(bm, (sx * (TH / 2 - 0.008), y, 0.06), (0.018, jamba, 0.12), 3)
box(bm, (0, 0, (VANO_H + H) / 2), (TH, VANO_A, H - VANO_H), 0)
# derrame del hueco (jambas y dintel vistos de canto)
for s in (-1, 1):
    box(bm, (0, s * VANO_A / 2, VANO_H / 2), (TH, 0.004, VANO_H), 0)
box(bm, (0, 0, VANO_H), (TH, VANO_A, 0.004), 0)
# marco de aluminio
for s in (-1, 1):
    box(bm, (0, s * (VANO_A / 2 + 0.025), VANO_H / 2), (TH + 0.024, 0.05, VANO_H), 1)
box(bm, (0, 0, VANO_H + 0.025), (TH + 0.024, VANO_A + 0.10, 0.05), 1)
commit("BK_WallVano", bm, [MURO, "Mat_Aula_Marco", "Mat_Aula_Puerta", ZOCLO, "Mat_Aula_Metal"], kit)

for n in ("BK_HojaPuerta", "BK_WallVano"):
    o = bpy.data.objects[n]
    o.location = (40.0, 0.0, 0.0)
    o.hide_render = True
    print("  %-18s %4d polys  %.2f x %.2f x %.2f m"
          % (n, len(o.data.polygons), o.dimensions.x, o.dimensions.y, o.dimensions.z))
print("puertas listas")
bpy.ops.wm.save_mainfile()
