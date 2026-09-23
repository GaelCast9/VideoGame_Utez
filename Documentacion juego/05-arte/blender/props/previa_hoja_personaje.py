import bpy, sys, math, os
import numpy as np
from mathutils import Vector
# Compara el personaje con su hoja de referencia: render ortográfico de frente y de lado con
# el MISMO encuadre y escala que la hoja (0.001214 m/px) al lado de la referencia, más una
# vista de 3/4 y una de espaldas.
#   blender -b TN_UTEZ_Personajes.blend --python props/previa_hoja_personaje.py --
#           <carpeta> [pieza] [modo: arcilla | material | horneado] [muestras]
argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
salida = argv[0] if argv else r"C:\Users\oscar\AppData\Local\Temp\tn_previas"
pieza = argv[1] if len(argv) > 1 else "BK_PersonajeAlto"
modo = argv[2] if len(argv) > 2 else "arcilla"
muestras = int(argv[3]) if len(argv) > 3 else 16
os.makedirs(salida, exist_ok=True)
REF = r"C:\Users\oscar\Documents\Documentacion juego\05-arte\referencias\personaje_hoja_original.jpg"
S = 0.001214
MEDIO = 2

sc = bpy.context.scene
sc.render.engine = "CYCLES"
sc.cycles.samples = muestras
sc.cycles.use_denoising = True
sc.view_settings.view_transform = "Standard"
sc.render.film_transparent = True
w = bpy.data.worlds.get("PreviaHoja") or bpy.data.worlds.new("PreviaHoja")
sc.world = w
w.use_nodes = True
fondo = w.node_tree.nodes["Background"]

src = bpy.data.objects[pieza]
datos = src.data.copy()
ob = bpy.data.objects.new(pieza + "_prev", datos)
sc.collection.objects.link(ob)
ob.matrix_world = src.matrix_world.copy()
ob.location = (0, 0, 0)
luces = []
if modo == "arcilla":
    m = bpy.data.materials.get("PrevArcilla") or bpy.data.materials.new("PrevArcilla")
    m.use_nodes = True
    b = m.node_tree.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = (0.62, 0.60, 0.58, 1)
    b.inputs["Roughness"].default_value = 0.6
    datos.materials.clear()
    datos.materials.append(m)
    fondo.inputs[0].default_value = (0.5, 0.5, 0.5, 1)
    fondo.inputs[1].default_value = 0.25
    for nombre, pos, energia, tam in (("L1", (-3.0, -4.0, 4.5), 380.0, 2.5), ("L2", (3.5, -3.0, 1.5), 60.0, 3.0),
                                      ("L3", (0.5, 4.0, 3.5), 160.0, 2.0)):
        ld = bpy.data.lights.new(nombre, "AREA")
        ld.energy = energia
        ld.size = tam
        lo = bpy.data.objects.new(nombre, ld)
        sc.collection.objects.link(lo)
        lo.location = pos
        lo.rotation_euler = (Vector((0, 0, 1.0)) - Vector(pos)).to_track_quat("-Z", "Y").to_euler()
        luces.append(lo)
else:
    if modo == "horneado":
        base = os.path.join(os.path.expanduser("~"), "Downloads", "TN_UTEZ_PropsBake", pieza)
        m = bpy.data.materials.new("PrevHorneado")
        m.use_nodes = True
        nt = m.node_tree
        b = nt.nodes["Principled BSDF"]
        tc = nt.nodes.new("ShaderNodeTexImage")
        tc.image = bpy.data.images.load(base + "_BaseColor.png")
        nt.links.new(tc.outputs["Color"], b.inputs["Base Color"])
        tn = nt.nodes.new("ShaderNodeTexImage")
        tn.image = bpy.data.images.load(base + "_Normal.png")
        tn.image.colorspace_settings.name = "Non-Color"
        nm = nt.nodes.new("ShaderNodeNormalMap")
        nt.links.new(tn.outputs["Color"], nm.inputs["Color"])
        nt.links.new(nm.outputs["Normal"], b.inputs["Normal"])
        b.inputs["Roughness"].default_value = 0.8
        datos.materials.clear()
        datos.materials.append(m)
    # la textura ya trae la luz de la hoja: luz pareja para ver el color tal cual
    fondo.inputs[0].default_value = (1, 1, 1, 1)
    fondo.inputs[1].default_value = 1.0
for o in bpy.data.objects:
    if o.type == "MESH":
        o.hide_render = o is not ob

cam = bpy.data.objects.get("CamHoja") or bpy.data.objects.new("CamHoja", bpy.data.cameras.new("CamHoja"))
if cam.name not in sc.collection.objects:
    sc.collection.objects.link(cam)
sc.camera = cam
cam.data.clip_start = 0.01
cam.data.clip_end = 50


def render(nombre):
    ruta = os.path.join(salida, f"pj_{nombre}.png")
    sc.render.filepath = ruta
    bpy.ops.render.render(write_still=True)
    return ruta


def vista(nombre, x0, ancho, frente):
    cam.data.type = "ORTHO"
    sc.render.resolution_x = ancho // MEDIO
    sc.render.resolution_y = 1536 // MEDIO
    cam.data.ortho_scale = 1536 * S
    zc = (1505 - 768) * S
    if frente:
        cam.location = ((x0 + ancho / 2 - 564) * S, -10.0, zc)
        cam.rotation_euler = (math.radians(90), 0, 0)
    else:
        # de lado se ve el costado DERECHO (mira a la derecha de la imagen): cámara en -X
        cam.location = (-10.0, (1506 - (x0 + ancho / 2)) * S, zc)
        cam.rotation_euler = Vector((1, 0, 0)).to_track_quat("-Z", "Y").to_euler()
    return render(nombre)


def pixeles(img):
    w_, h_ = img.size
    return np.array(img.pixels[:], dtype=np.float32).reshape(h_, w_, 4)


ref = bpy.data.images.load(REF)
Rf = pixeles(ref)
filas = []
for nombre, x0, ancho, frente in (("frente", 60, 980, True), ("lado", 1060, 840, False)):
    ruta = vista(nombre, x0, ancho, frente)
    r = bpy.data.images.load(ruta)
    P = pixeles(r)
    h2, w2 = P.shape[0], P.shape[1]
    recorte = Rf[:, x0:x0 + ancho, :][:h2 * MEDIO, :w2 * MEDIO].reshape(h2, MEDIO, w2, MEDIO, 4).mean((1, 3))
    a = P[..., 3:4]
    gris = np.array([0.22, 0.22, 0.22, 1.0], np.float32)
    modelo = P * a + gris * (1 - a)
    modelo[..., 3] = 1.0
    rojo = np.array([0.9, 0.08, 0.05, 1.0], np.float32)
    sobre = recorte * (1 - 0.5 * a) + rojo * 0.5 * a
    sobre[..., 3] = 1.0
    sep = np.ones((h2, 6, 4), np.float32)
    filas.append(np.concatenate([recorte, sep, modelo, sep, sobre], axis=1))
    bpy.data.images.remove(r)
ancho_max = max(f.shape[1] for f in filas)
lienzo = np.concatenate([np.pad(f, ((0, 0), (0, ancho_max - f.shape[1]), (0, 0)), constant_values=1.0)
                         for f in filas[::-1]], axis=0)
img = bpy.data.images.new("comparacion", lienzo.shape[1], lienzo.shape[0], alpha=True)
img.pixels = lienzo.ravel()
img.filepath_raw = os.path.join(salida, f"pj_comparacion_{modo}.png")
img.file_format = "PNG"
img.save()
print("comparacion", img.filepath_raw)

# 3/4 de frente y de espaldas, en perspectiva (como se vería en el juego)
cam.data.type = "PERSP"
cam.data.lens = 50
sc.render.resolution_x = 700
sc.render.resolution_y = 1000
for nombre, pos in (("34", (-2.1, -3.0, 1.35)), ("espalda", (1.6, 3.3, 1.45)), ("cara", (-0.25, -1.0, 1.62))):
    cam.location = pos
    objetivo = Vector((0, -0.05, 0.9)) if nombre != "cara" else Vector((0, -0.14, 1.60))
    cam.rotation_euler = (objetivo - Vector(pos)).to_track_quat("-Z", "Y").to_euler()
    if nombre == "cara":
        sc.render.resolution_x = 700
        sc.render.resolution_y = 700
    render(f"{nombre}_{modo}")

bpy.data.objects.remove(ob)
for o in luces:
    bpy.data.objects.remove(o)
for o in bpy.data.objects:
    if o.type == "MESH":
        o.hide_render = False
