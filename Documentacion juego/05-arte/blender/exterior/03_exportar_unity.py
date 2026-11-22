"""
Exporta el exterior de Docencia 4 a Unity (2026-11-21, fase 7.7.1).

Se corre SIN interfaz y NO guarda el .blend (todo lo que hace es sobre la sesion):
    blender -b TN_UTEZ_Docencia4_Exterior.blend --python exterior/03_exportar_unity.py

Por que no es el pipeline de las salas (hornear pieza por pieza): aqui casi todo es unico y
grande (terreno de 104 m, estacionamiento, fachadas de 55 m). Un atlas por objeto quedaria
borroso de cerca. En su lugar:
  - Los materiales lisos (color, rugosidad, metal, emision) se pasan tal cual al JSON y Unity
    arma su material URP.
  - Los 9 procedurales (beige, vino, concreto, pasto, piedra y vegetacion) se hornean UNA vez
    en un mosaico de S x S m (color, normal, suavidad), se vuelven repetibles sin costura y
    los objetos llevan UV de caja en coordenadas de mundo (1 unidad UV = S metros). Asi el
    detalle es el mismo en una banca que en el terreno.

Salidas (en el proyecto de Unity):
    Art/Models/ExteriorUTEZ/D4_Exterior.fbx      todo lo fijo, un objeto por pieza
    Art/Models/ExteriorUTEZ/D4_PortonHoja.fbx    la hoja del porton (Unity la desliza)
    Art/Models/ExteriorUTEZ/D4_Exterior.json     materiales, luces, coches, escondites, porton
    Art/Textures/ExteriorUTEZ/D4T_<mat>_{BaseColor,Normal,MetallicSmoothness}.png
"""
import bpy, bmesh, os, sys, json, math, shutil, importlib
import numpy as np
from mathutils import Vector

CARPETA = os.path.dirname(bpy.data.filepath)
if CARPETA not in sys.path:
    sys.path.insert(0, CARPETA)
import bakelib; importlib.reload(bakelib)

UNITY = r"C:\Users\oscar\Documents\GitHub\TurnoNocturnoUTEZ\TurnoNocturnoUTEZ\Assets\_Project\Art"
MODELOS = os.path.join(UNITY, "Models", "ExteriorUTEZ")
TEXTURAS = os.path.join(UNITY, "Textures", "ExteriorUTEZ")
CORTA = r"C:\Users\oscar\Downloads\TN_Exterior"          # ruta corta para hornear (trampa 3)
for c in (MODELOS, TEXTURAS, CORTA):
    os.makedirs(c, exist_ok=True)

D = bpy.data
sc = bpy.context.scene
TAM = 1024

# metros por mosaico de cada material procedural
MOSAICO = {
    "Mat_D4_Beige": 2.0, "Mat_D4_Maroon": 2.0, "Mat_D4_Concrete": 4.0, "Mat_D4_Grass": 4.0,
    "Mat_D4_Stone": 2.0, "Mat_D4_Foliage": 2.0, "Mat_D4_Bugambilia": 2.0, "Mat_D4_Flor": 2.0,
    "Mat_D4_Frond": 2.0,
}


def a_unity(v):
    return [round(v.x + 10.3255, 4), round(v.z, 4), round(v.y + 20.0, 4)]


# ------------------------------------------------------------------ 1. mosaicos horneados
def repetible(a, lineal_normal=False):
    """Mezcla la imagen con su copia corrida medio cuadro: los bordes quedan continuos."""
    h, w, _ = a.shape
    b = np.roll(np.roll(a, h // 2, axis=0), w // 2, axis=1)
    yy, xx = np.mgrid[0:h, 0:w]
    d = np.minimum(np.minimum(xx, w - 1 - xx), np.minimum(yy, h - 1 - yy)).astype("f")
    k = np.clip(d / (0.22 * w), 0.0, 1.0)
    k = k * k * (3 - 2 * k)
    out = a * k[..., None] + b * (1 - k[..., None])
    if lineal_normal:
        n = out[..., :3] * 2 - 1
        n /= np.maximum(np.linalg.norm(n, axis=2, keepdims=True), 1e-6)
        out[..., :3] = n * 0.5 + 0.5
    return out


bakelib.setup(samples=16)
sc.cycles.device = "CPU"
texturas = {}
for nombre, S in MOSAICO.items():
    m = D.materials.get(nombre)
    if m is None:
        continue
    bpy.ops.mesh.primitive_plane_add(size=S, location=(0, 0, 0))
    pl = bpy.context.active_object
    pl.name = "Mosaico_" + nombre
    pl.data.materials.append(m)
    base = "D4T_" + nombre[7:]
    salida = {}
    # color (metal en 0, trampa 4)
    im = bakelib.img_new(base + "_BaseColor", TAM, lineal=False)
    g = bakelib._metal_cero(pl)
    try:
        bakelib.bake(pl, im, "DIFFUSE", pass_filter={"COLOR"})
    finally:
        bakelib._enchufar(g)
    a = bakelib.px(im).reshape(TAM, TAM, 4)
    a = repetible(a); a[..., 3] = 1
    bakelib.setpx(im, a.ravel())
    bakelib.save(im, os.path.join(CORTA, base + "_BaseColor.png"))
    # normal
    im = bakelib.img_new(base + "_Normal", TAM, lineal=True)
    bakelib.bake(pl, im, "NORMAL")
    a = bakelib.px(im).reshape(TAM, TAM, 4)
    a = repetible(a, lineal_normal=True); a[..., 3] = 1
    bakelib.setpx(im, a.ravel())
    bakelib.save(im, os.path.join(CORTA, base + "_Normal.png"))
    # rugosidad -> suavidad en alfa
    imr = bakelib.img_new(base + "_R", TAM, lineal=True)
    bakelib.bake(pl, imr, "ROUGHNESS")
    r = bakelib.px(imr).reshape(TAM, TAM, 4)
    r = repetible(r)
    ms = np.zeros_like(r)
    ms[..., 3] = 1.0 - r[..., 0]
    ims = bakelib.img_new(base + "_MetallicSmoothness", TAM, lineal=True)
    bakelib.setpx(ims, ms.ravel())
    bakelib.save(ims, os.path.join(CORTA, base + "_MetallicSmoothness.png"))
    for sufijo in ("_BaseColor", "_Normal", "_MetallicSmoothness"):
        shutil.copy2(os.path.join(CORTA, base + sufijo + ".png"), os.path.join(TEXTURAS, base + sufijo + ".png"))
    texturas[nombre] = base
    D.objects.remove(pl, do_unlink=True)
    print("[exportar] mosaico", base, S, "m")

# ------------------------------------------------------------------ 2. que se exporta
colecciones = ["Edificio_Ensamblado", "Entorno", "Nivel3"]
objetos = []
for cn in colecciones:
    for o in D.collections[cn].all_objects:
        if o.type == "MESH" and not o.hide_render and o not in objetos:
            objetos.append(o)
hoja = D.objects["N3_PortonHoja"]
fijos = [o for o in objetos if o != hoja]

# copias de malla propias (las UV de mundo cambian por instancia)
for o in objetos:
    if o.data.users > 1:
        o.data = o.data.copy()


def uv_caja(o):
    me = o.data
    if not me.uv_layers:
        me.uv_layers.new(name="UVMap")
    uv = me.uv_layers.active.data
    M = o.matrix_world
    N = M.to_3x3().inverted().transposed()
    nombres = [s.material.name if s.material else "" for s in o.material_slots]
    for p in me.polygons:
        S = MOSAICO.get(nombres[p.material_index] if p.material_index < len(nombres) else "", 1.0)
        n = (N @ p.normal).normalized()
        ax = max(range(3), key=lambda i: abs(n[i]))
        for li in p.loop_indices:
            w = M @ me.vertices[me.loops[li].vertex_index].co
            if ax == 2:
                u, v = w.x * (1 if n.z > 0 else -1), w.y
            elif ax == 0:
                u, v = w.y * (1 if n.x > 0 else -1), w.z
            else:
                u, v = w.x * (-1 if n.y > 0 else 1), w.z
            uv[li].uv = (u / S, v / S)


for o in objetos:
    uv_caja(o)

# ------------------------------------------------------------------ 3. FBX


def exportar(objs, ruta):
    for o in bpy.context.view_layer.objects:
        o.select_set(False)
    for o in objs:
        o.hide_set(False)
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.export_scene.fbx(
        filepath=ruta, use_selection=True, object_types={"MESH"},
        apply_scale_options="FBX_SCALE_NONE", bake_space_transform=False,
        mesh_smooth_type="FACE", use_tspace=False, use_mesh_modifiers=True,
        add_leaf_bones=False, bake_anim=False, path_mode="STRIP", use_custom_props=False)


exportar(fijos, os.path.join(MODELOS, "D4_Exterior.fbx"))
# la hoja va en su origen: Unity la coloca con el JSON
pos_hoja = hoja.location.copy()
hoja.location = (0, 0, 0)
bpy.context.view_layer.update()
exportar([hoja], os.path.join(MODELOS, "D4_PortonHoja.fbx"))
hoja.location = pos_hoja
bpy.context.view_layer.update()
print("[exportar] FBX:", len(fijos), "piezas fijas + la hoja")

# ------------------------------------------------------------------ 4. JSON


def bsdf(m):
    return next((n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED"), None) if m.use_nodes else None


materiales = {}
for o in objetos:
    for s in o.material_slots:
        m = s.material
        if m is None or m.name in materiales:
            continue
        b = bsdf(m)
        d = {"nombre": m.name, "color": [1, 1, 1], "rugosidad": 0.6, "metal": 0.0, "emision": [0, 0, 0],
             "emisionFuerza": 0.0, "textura": "", "mosaico": 0.0}
        if b is not None:
            bc = b.inputs["Base Color"]
            if not bc.is_linked:
                d["color"] = [round(c, 4) for c in bc.default_value[:3]]
            d["rugosidad"] = round(b.inputs["Roughness"].default_value, 3)
            d["metal"] = round(b.inputs["Metallic"].default_value, 3)
            d["emision"] = [round(c, 4) for c in b.inputs["Emission Color"].default_value[:3]]
            d["emisionFuerza"] = round(b.inputs["Emission Strength"].default_value, 3)
        if m.name in texturas:
            d["textura"] = texturas[m.name]
            d["mosaico"] = MOSAICO[m.name]
        materiales[m.name] = d


def centro_material(o, nombre_mat):
    """Centro (mundo) de las caras de `nombre_mat` en `o` y su normal media."""
    idx = [i for i, s in enumerate(o.material_slots) if s.material and s.material.name == nombre_mat]
    if not idx:
        return None, None
    me, M = o.data, o.matrix_world
    pts, nor = [], Vector()
    for p in me.polygons:
        if p.material_index in idx:
            pts.append(M @ p.center)
            nor += (M.to_3x3() @ p.normal) * p.area
    if not pts:
        return None, None
    c = sum(pts, Vector()) / len(pts)
    return c, nor.normalized() if nor.length > 0 else Vector((0, 0, -1))


luces = []
for o in objetos:
    tipo = None
    if o.name.startswith("FarolaLote"):
        tipo = "farolaLote"
    elif o.name.startswith("Farola"):
        tipo = "farola"
    elif o.name.startswith("Flood_"):
        tipo = "reflector"
    if tipo is None:
        continue
    c, n = centro_material(o, "Mat_D4_LampGlobe" if tipo != "reflector" else "Mat_D4_Glass")
    if c is None:
        continue
    luces.append({"tipo": tipo, "nombre": o.name, "pos": a_unity(c),
                  "dir": [round(n.x, 3), round(n.z, 3), round(n.y, 3)]})


def caja_mundo(o):
    cs = [o.matrix_world @ Vector(c) for c in o.bound_box]
    mn = Vector(map(min, *cs)); mx = Vector(map(max, *cs))
    return mn, mx


def yaw(o):
    return round(90.0 - math.degrees(o.rotation_euler.z), 2)


coches, contenedores = [], []
for o in objetos:
    if o.name.startswith("N3_Auto_"):
        mn, mx = caja_mundo(o)
        coches.append({"nombre": o.name, "pos": a_unity(o.location), "yaw": yaw(o),
                       "dim": [round(v, 3) for v in o.dimensions]})
    elif o.name.startswith("N3_Contenedor_"):
        contenedores.append({"nombre": o.name, "pos": a_unity(o.location), "yaw": yaw(o)})

g = D.objects["Gabinete"]
gmn, gmx = caja_mundo(g)
baliza_c, _ = centro_material(D.objects["N3_Baliza"], "Mat_D4_Ambar")
# listas y vectores sueltos: es lo que entiende JsonUtility de Unity (sin diccionarios)
datos = {
    "nota": "Coordenadas de Unity (x, y, z). Generado por exterior/03_exportar_unity.py",
    "materiales": list(materiales.values()),
    "luces": luces,
    "coches": coches,
    "contenedores": contenedores,
    "porton": {"hoja": a_unity(pos_hoja), "largo": 8.40, "abrir": [8.90, 0.0, 0.0],
               "baliza": a_unity(baliza_c),
               "posteO": a_unity(D.objects["N3_PostePorton"].location),
               "posteE": a_unity(D.objects["N3_PostePorton_E"].location)},
    "gabinete": {"centro": a_unity((gmn + gmx) / 2),
                 "tam": [round(gmx.x - gmn.x, 3), round(gmx.z - gmn.z, 3), round(gmx.y - gmn.y, 3)]},
}
with open(os.path.join(MODELOS, "D4_Exterior.json"), "w", encoding="utf-8") as f:
    json.dump(datos, f, ensure_ascii=False, indent=1)
print(f"[exportar] JSON: {len(materiales)} materiales, {len(luces)} luces, {len(coches)} coches, "
      f"{len(contenedores)} contenedores")
