"""
tnlib — utilidades de modelado para el kit de Turno Nocturno: UTEZ.

Se usa desde scripts que corren DENTRO de Blender:

    import sys, importlib
    p = r"C:\\Users\\oscar\\Documents\\Documentacion juego\\05-arte\\blender"
    if p not in sys.path: sys.path.insert(0, p)
    import tnlib; importlib.reload(tnlib)
    from tnlib import *

Convenciones del proyecto:
  - Metros, escala 1:1. Z arriba (Blender).
  - El pasillo corre a lo largo de Y. Piso z=0, plafon z=3.05.
  - Una pieza = un objeto = una malla. Los materiales se colapsan al hornear.
"""

import bpy
import bmesh
from mathutils import Vector

# ---------------------------------------------------------------- colecciones


def coll(name, parent=None):
    """Devuelve (creando si hace falta) una coleccion enlazada a parent o a la escena."""
    c = bpy.data.collections.get(name)
    if c is None:
        c = bpy.data.collections.new(name)
    target = parent if parent is not None else bpy.context.scene.collection
    if c.name not in [ch.name for ch in target.children]:
        try:
            target.children.link(c)
        except RuntimeError:
            pass
    return c


def purge(name):
    """Borra un objeto por nombre si existe."""
    o = bpy.data.objects.get(name)
    if o is not None:
        bpy.data.objects.remove(o, do_unlink=True)


def link(obj, c):
    for old in list(obj.users_collection):
        old.objects.unlink(obj)
    c.objects.link(obj)


# ---------------------------------------------------------------- primitivas


def box(bm, center, size, mi=0, bev=0.0, segs=1, only=None):
    """Caja centrada. `only` filtra que aristas biselar: callable(edge, center)->bool."""
    cx, cy, cz = center
    sx, sy, sz = size
    res = bmesh.ops.create_cube(bm, size=1.0)
    verts = res["verts"]
    for v in verts:
        v.co.x = v.co.x * sx + cx
        v.co.y = v.co.y * sy + cy
        v.co.z = v.co.z * sz + cz
    faces = set()
    for v in verts:
        for f in v.link_faces:
            faces.add(f)
    faces = [f for f in faces if all(vv in verts for vv in f.verts)]
    for f in faces:
        f.material_index = mi
    if bev > 0.0:
        edges = set()
        for f in faces:
            for e in f.edges:
                edges.add(e)
        edges = list(edges)
        if only is not None:
            edges = [e for e in edges if only(e, Vector(center))]
        if edges:
            bmesh.ops.bevel(bm, geom=edges, offset=bev, segments=segs,
                            profile=0.5, affect="EDGES", clamp_overlap=True)
    return faces


def top_edges(e, c):
    return e.verts[0].co.z > c.z and e.verts[1].co.z > c.z


def bot_edges(e, c):
    return e.verts[0].co.z < c.z and e.verts[1].co.z < c.z


def vert_edges(e, c):
    return abs(e.verts[0].co.z - e.verts[1].co.z) > 1e-5


def cyl(bm, center, r1, r2, depth, mi=0, segs=16, smooth=True, caps=True, axis="Z"):
    res = bmesh.ops.create_cone(bm, cap_ends=caps, cap_tris=False, segments=segs,
                                radius1=r1, radius2=r2, depth=depth)
    verts = res["verts"]
    for v in verts:
        x, y, z = v.co.x, v.co.y, v.co.z
        if axis == "X":
            v.co = Vector((z, y, x))
        elif axis == "Y":
            v.co = Vector((x, z, y))
        v.co.x += center[0]
        v.co.y += center[1]
        v.co.z += center[2]
    faces = set()
    for v in verts:
        for f in v.link_faces:
            faces.add(f)
    faces = [f for f in faces if all(vv in verts for vv in f.verts)]
    for f in faces:
        f.material_index = mi
        if smooth:
            f.smooth = True
    return faces


def slab_x(bm, poly_yz, x0, x1, mi=0):
    """Poligono en el plano YZ (lista de (y, z)) extruido a lo largo de X."""
    return _slab(bm, [(x0, p[0], p[1]) for p in poly_yz],
                 [(x1, p[0], p[1]) for p in poly_yz], mi)


def slab_y(bm, poly_xz, y0, y1, mi=0):
    """Poligono en el plano XZ (lista de (x, z)) extruido a lo largo de Y."""
    return _slab(bm, [(p[0], y0, p[1]) for p in poly_xz],
                 [(p[0], y1, p[1]) for p in poly_xz], mi)


def slab_z(bm, poly_xy, z0, z1, mi=0):
    """Poligono en el plano XY (lista de (x, y)) extruido a lo largo de Z."""
    return _slab(bm, [(p[0], p[1], z0) for p in poly_xy],
                 [(p[0], p[1], z1) for p in poly_xy], mi)


def _slab(bm, ring_a, ring_b, mi):
    va = [bm.verts.new(p) for p in ring_a]
    vb = [bm.verts.new(p) for p in ring_b]
    bm.verts.ensure_lookup_table()
    faces = [bm.faces.new(va), bm.faces.new(list(reversed(vb)))]
    n = len(va)
    for i in range(n):
        j = (i + 1) % n
        faces.append(bm.faces.new([va[i], va[j], vb[j], vb[i]]))
    for f in faces:
        f.material_index = mi
    return faces


def grid_bars(bm, x0, x1, y0, y1, z, paso, ancho, alto, mi=0):
    """Rejilla de barras (plafon): barras en X y en Y a la altura z."""
    faces = []
    n = int(round((x1 - x0) / paso))
    for i in range(n + 1):
        x = x0 + i * paso
        faces += box(bm, (x, (y0 + y1) / 2, z), (ancho, y1 - y0, alto), mi)
    m = int(round((y1 - y0) / paso))
    for j in range(m + 1):
        y = y0 + j * paso
        faces += box(bm, ((x0 + x1) / 2, y, z), (x1 - x0, ancho, alto), mi)
    return faces


# ---------------------------------------------------------------- cierre


def fixnormals(bm):
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])


def weld(bm, dist=0.0002):
    bmesh.ops.remove_doubles(bm, verts=bm.verts[:], dist=dist)


def commit(name, bm, mat_names, c=None, smooth_all=False):
    """Convierte el bmesh en objeto con la lista de materiales dada."""
    purge(name)
    me = bpy.data.meshes.get(name)
    if me is not None:
        bpy.data.meshes.remove(me)
    me = bpy.data.meshes.new(name)
    fixnormals(bm)
    bm.to_mesh(me)
    bm.free()
    # OJO: nunca hacer materials.clear() sobre una malla ya asignada:
    # Blender reajusta a 0 el material_index de todos los poligonos.
    for mn in mat_names:
        me.materials.append(bpy.data.materials.get(mn))
    if smooth_all:
        for p in me.polygons:
            p.use_smooth = True
    ob = bpy.data.objects.new(name, me)
    link(ob, c if c is not None else bpy.context.scene.collection)
    return ob


def place(src, name, loc, rot=(0, 0, 0), c=None):
    """Instancia (linked duplicate) de una pieza maestra."""
    purge(name)
    ob = bpy.data.objects.new(name, src.data)
    ob.location = loc
    ob.rotation_euler = rot
    link(ob, c if c is not None else bpy.context.scene.collection)
    return ob


# ---------------------------------------------------------------- materiales


def mat(name, base=(0.5, 0.5, 0.5), rough=0.6, metal=0.0, spec=0.5,
        emit=None, emit_str=0.0, alpha=1.0):
    """Principled simple. Si existe, lo reusa y actualiza."""
    m = bpy.data.materials.get(name)
    if m is None:
        m = bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    bsdf = nt.nodes.get("Principled BSDF")
    if bsdf is None:
        for n in nt.nodes:
            if n.type == "BSDF_PRINCIPLED":
                bsdf = n
                break
    b = bsdf.inputs
    b["Base Color"].default_value = (base[0], base[1], base[2], 1.0)
    b["Roughness"].default_value = rough
    b["Metallic"].default_value = metal
    if "Specular IOR Level" in b:
        b["Specular IOR Level"].default_value = spec
    if "Alpha" in b:
        b["Alpha"].default_value = alpha
    if emit is not None:
        b["Emission Color"].default_value = (emit[0], emit[1], emit[2], 1.0)
        b["Emission Strength"].default_value = emit_str
    return m


def N(m, tipo, loc=(0, 0)):
    n = m.node_tree.nodes.new(tipo)
    n.location = loc
    return n


def L(m, a, sa, b, sb):
    m.node_tree.links.new(a.outputs[sa], b.inputs[sb])


def bsdf_of(m):
    for n in m.node_tree.nodes:
        if n.type == "BSDF_PRINCIPLED":
            return n
    return None


def wpos(m, loc=(-1400, 0)):
    """Geometry->Position: coordenadas de MUNDO, para que la textura sea continua
    entre piezas contiguas en vez de repetirse igual en cada una."""
    return N(m, "ShaderNodeNewGeometry", loc)


def noise(m, scale=8.0, detail=4.0, rough=0.5, loc=(-1150, 0)):
    n = N(m, "ShaderNodeTexNoise", loc)
    n.inputs["Scale"].default_value = scale
    n.inputs["Detail"].default_value = detail
    n.inputs["Roughness"].default_value = rough
    return n


def ramp(m, stops, loc=(-900, 0)):
    """stops = [(pos, (r,g,b)), ...]"""
    n = N(m, "ShaderNodeValToRGB", loc)
    el = n.color_ramp.elements
    while len(el) > 1:
        el.remove(el[-1])
    el[0].position = stops[0][0]
    el[0].color = (*stops[0][1], 1.0)
    for pos, col in stops[1:]:
        e = el.new(pos)
        e.color = (*col, 1.0)
    return n


def maprange(m, fmin, fmax, tmin, tmax, loc=(-700, 0)):
    n = N(m, "ShaderNodeMapRange", loc)
    n.inputs["From Min"].default_value = fmin
    n.inputs["From Max"].default_value = fmax
    n.inputs["To Min"].default_value = tmin
    n.inputs["To Max"].default_value = tmax
    return n


def bump(m, strength=0.15, distance=0.02, loc=(-450, -350)):
    n = N(m, "ShaderNodeBump", loc)
    n.inputs["Strength"].default_value = strength
    n.inputs["Distance"].default_value = distance
    return n


def tiles(m, size=(0.45, 0.45), junta=0.02, loc=(-1150, 300)):
    """Rejilla de loseta en coordenadas de mundo XY -> factor 0..1 (1 = junta)."""
    g = wpos(m, (loc[0] - 250, loc[1]))
    sep = N(m, "ShaderNodeSeparateXYZ", (loc[0] - 80, loc[1]))
    L(m, g, "Position", sep, "Vector")
    out = []
    for eje, s in (("X", size[0]), ("Y", size[1])):
        d = N(m, "ShaderNodeMath", (loc[0] + 100, loc[1] - 200 * len(out)))
        d.operation = "MULTIPLY"
        d.inputs[1].default_value = 1.0 / s
        L(m, sep, eje, d, 0)
        fr = N(m, "ShaderNodeMath", (loc[0] + 260, loc[1] - 200 * len(out)))
        fr.operation = "FRACT"
        L(m, d, "Value", fr, 0)
        # distancia al borde de la celda
        pp = N(m, "ShaderNodeMath", (loc[0] + 420, loc[1] - 200 * len(out)))
        pp.operation = "PINGPONG"
        pp.inputs[1].default_value = 0.5
        L(m, fr, "Value", pp, 0)
        th = N(m, "ShaderNodeMath", (loc[0] + 580, loc[1] - 200 * len(out)))
        th.operation = "LESS_THAN"
        th.inputs[1].default_value = junta / s
        L(m, pp, "Value", th, 0)
        out.append(th)
    mx = N(m, "ShaderNodeMath", (loc[0] + 740, loc[1]))
    mx.operation = "MAXIMUM"
    L(m, out[0], "Value", mx, 0)
    L(m, out[1], "Value", mx, 1)
    return mx
