import bpy, sys, math, os
import numpy as np
from mathutils import Vector
# Compara el monstruo con la hoja de referencia: render ortográfico de frente y de perfil con
# el MISMO encuadre y escala que la hoja (0.0016 m/px) y lo pone al lado de la referencia.
#   blender -b TN_UTEZ_Props.blend --python props/previa_monstruo.py -- <carpeta> [pieza] [muestras]
argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
salida = argv[0] if argv else r"C:\Users\oscar\AppData\Local\Temp\tn_previas"
pieza = argv[1] if len(argv) > 1 else "BK_Monstruo"
muestras = int(argv[2]) if len(argv) > 2 else 24
os.makedirs(salida, exist_ok=True)
REF = r"C:\Users\oscar\Documents\Documentacion juego\05-arte\referencias\mounstro.jpg"
S = 0.0016
MEDIO = 2                     # se renderiza a la mitad de la resolución de la hoja

sc = bpy.context.scene
sc.render.engine = "CYCLES"
sc.cycles.samples = muestras
sc.cycles.use_denoising = True
sc.view_settings.view_transform = "Standard"
sc.render.film_transparent = True
w = bpy.data.worlds.get("PreviaHoja") or bpy.data.worlds.new("PreviaHoja")
sc.world = w
w.use_nodes = True
w.node_tree.nodes["Background"].inputs[0].default_value = (0.49, 0.488, 0.49, 1)
w.node_tree.nodes["Background"].inputs[1].default_value = 0.18

src = bpy.data.objects[pieza]
horneado = len(argv) > 3 and argv[3] == "horneado"
datos = src.data.copy() if horneado else src.data
ob = bpy.data.objects.new(pieza + "_prev", datos)
sc.collection.objects.link(ob)
ob.matrix_world = src.matrix_world.copy()
ob.location = (0, 0, 0)
if horneado:
    # lo que se verá en Unity: las texturas horneadas en un material simple
    base = os.path.join(os.path.expanduser("~"), "Downloads", "TN_UTEZ_PropsBake", pieza)
    m = bpy.data.materials.new("PrevHorneado")
    m.use_nodes = True
    nt = m.node_tree
    bsdf = nt.nodes["Principled BSDF"]
    tc = nt.nodes.new("ShaderNodeTexImage")
    tc.image = bpy.data.images.load(base + "_BaseColor.png")
    nt.links.new(tc.outputs["Color"], bsdf.inputs["Base Color"])
    tn = nt.nodes.new("ShaderNodeTexImage")
    tn.image = bpy.data.images.load(base + "_Normal.png")
    tn.image.colorspace_settings.name = "Non-Color"
    nm = nt.nodes.new("ShaderNodeNormalMap")
    nt.links.new(tn.outputs["Color"], nm.inputs["Color"])
    nt.links.new(nm.outputs["Normal"], bsdf.inputs["Normal"])
    bsdf.inputs["Roughness"].default_value = 0.55
    datos.materials.clear()
    datos.materials.append(m)
    for pol in datos.polygons:
        pol.material_index = 0
for o in bpy.data.objects:
    if o.type == "MESH":
        o.hide_render = o is not ob

luces = []
# luz como la de la hoja: una principal arriba a la izquierda, relleno débil y un contraluz
for nombre, pos, energia, tam in (("L1", (-3.0, -4.0, 5.0), 420.0, 2.5), ("L2", (3.5, -3.0, 1.5), 45.0, 3.0),
                                  ("L3", (0.5, 4.0, 3.5), 140.0, 2.0), ("L4", (4.0, 1.0, 3.0), 60.0, 3.0)):
    ld = bpy.data.lights.new(nombre, "AREA")
    ld.energy = energia
    ld.size = tam
    lo = bpy.data.objects.new(nombre, ld)
    sc.collection.objects.link(lo)
    lo.location = pos
    lo.rotation_euler = (Vector((0, 0, 1.0)) - Vector(pos)).to_track_quat("-Z", "Y").to_euler()
    luces.append(lo)

cam = bpy.data.objects.get("CamHoja") or bpy.data.objects.new("CamHoja", bpy.data.cameras.new("CamHoja"))
if cam.name not in sc.collection.objects:
    sc.collection.objects.link(cam)
sc.camera = cam
cam.data.type = "ORTHO"
cam.data.clip_start = 0.01
cam.data.clip_end = 50


def vista(nombre, x0, ancho, frente):
    sc.render.resolution_x = ancho // MEDIO
    sc.render.resolution_y = 1536 // MEDIO
    cam.data.ortho_scale = 1536 * S
    zc = (1450 - 768) * S
    if frente:
        xc = (x0 + ancho / 2 - 718) * S
        cam.location = (xc, -10.0, zc)
        cam.rotation_euler = (math.radians(90), 0, 0)
    else:
        yc = (x0 + ancho / 2 - 2115) * S
        cam.location = (10.0, yc, zc)
        cam.rotation_euler = (Vector((-1, 0, 0))).to_track_quat("-Z", "Y").to_euler()
    ruta = os.path.join(salida, f"mon_{nombre}.png")
    sc.render.filepath = ruta
    bpy.ops.render.render(write_still=True)
    return ruta


def pixeles(img):
    w_, h_ = img.size
    return np.array(img.pixels[:], dtype=np.float32).reshape(h_, w_, 4)


ref = bpy.data.images.load(REF)
R = pixeles(ref)                     # fila 0 = abajo
H = R.shape[0]
filas = []
for nombre, x0, ancho, frente in (("frente", 0, 1400, True), ("perfil", 1450, 1282, False)):
    ruta = vista(nombre, x0, ancho, frente)
    r = bpy.data.images.load(ruta)
    P = pixeles(r)
    recorte = R[:, x0:x0 + ancho, :]
    h2, w2 = P.shape[0], P.shape[1]
    recorte = recorte[:h2 * MEDIO, :w2 * MEDIO].reshape(h2, MEDIO, w2, MEDIO, 4).mean((1, 3))
    a = P[..., 3:4]
    gris = np.array([0.49, 0.488, 0.49, 1.0], np.float32)
    modelo = P * a + gris * (1 - a)
    modelo[..., 3] = 1.0
    # superposición: la hoja en gris y el modelo encima en rojo translúcido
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
img.filepath_raw = os.path.join(salida, "mon_comparacion.png")
img.file_format = "PNG"
img.save()
print("comparacion", img.filepath_raw)

bpy.data.objects.remove(ob)
for o in luces:
    bpy.data.objects.remove(o)
for o in bpy.data.objects:
    if o.type == "MESH":
        o.hide_render = False
