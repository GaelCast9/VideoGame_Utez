import bpy, sys, math, os
from mathutils import Vector, Matrix
# Vista del punto de guardado armado como en Unity: mesita + grabadora con sus carretes
# y la caratula encendida + papeles. Uso:
#   blender -b TN_UTEZ_Props.blend --python props/previa_guardado.py -- <carpeta> [azimut] [elevacion]
argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
salida = argv[0] if argv else r"C:\Users\oscar\AppData\Local\Temp\tn_previas"
az = float(argv[1]) if len(argv) > 1 else -30.0
el = float(argv[2]) if len(argv) > 2 else 18.0
os.makedirs(salida, exist_ok=True)
R = math.radians

sc = bpy.context.scene
sc.render.engine = "CYCLES"
sc.cycles.samples = 64
sc.cycles.use_denoising = True
sc.render.resolution_x = 1100
sc.render.resolution_y = 800
w = bpy.data.worlds.get("PreviaNoche") or bpy.data.worlds.new("PreviaNoche")
sc.world = w
w.use_nodes = True
w.node_tree.nodes["Background"].inputs[0].default_value = (0.02, 0.025, 0.035, 1)
w.node_tree.nodes["Background"].inputs[1].default_value = 1.0

BASE = Vector((20.0, 0.0, 0.0))
temporales = []


def copia(nombre, M):
    src = bpy.data.objects[nombre]
    ob = bpy.data.objects.new(nombre + "_prev", src.data)
    sc.collection.objects.link(ob)
    ob.matrix_world = M
    temporales.append(ob)
    return ob


T_mesa = Matrix.Translation(BASE)
copia("BK_Mesita", T_mesa)
T_grab = Matrix.Translation(BASE + Vector((0.08, 0.03, 0.74))) @ Matrix.Rotation(R(-8), 4, "Z")
copia("BK_Grabadora", T_grab)
copia("BK_GrabadoraLuz", T_grab)
PF = -0.075 - 0.0027
for s, giro in ((-1, 25), (1, 70)):
    copia("BK_Carrete", T_grab @ Matrix.Translation((s * 0.078, PF - 0.012, 0.292)) @ Matrix.Rotation(R(giro), 4, "Y"))
copia("BK_Papeles", Matrix.Translation(BASE + Vector((-0.18, -0.02, 0.74))) @ Matrix.Rotation(R(14), 4, "Z"))

for o in bpy.data.objects:
    if o.type == "MESH":
        o.hide_render = o not in temporales

luces = []
for nombre, tipo, pos, energia, color, tam in (
        ("PrevCalida", "POINT", BASE + Vector((0.08, -0.25, 0.95)), 25.0, (1.0, 0.70, 0.40), 0.05),
        ("PrevFria", "AREA", BASE + Vector((-1.2, -1.4, 2.2)), 120.0, (0.55, 0.65, 1.0), 1.0)):
    ld = bpy.data.lights.new(nombre, tipo)
    ld.energy = energia
    ld.color = color
    if tipo == "AREA":
        ld.size = tam
    else:
        ld.shadow_soft_size = tam
    lo = bpy.data.objects.new(nombre, ld)
    sc.collection.objects.link(lo)
    lo.location = pos
    if tipo == "AREA":
        lo.rotation_euler = (BASE + Vector((0, 0, 0.8)) - pos).to_track_quat("-Z", "Y").to_euler()
    luces.append(lo)

cam = bpy.data.objects.get("CamPrevia") or bpy.data.objects.new("CamPrevia", bpy.data.cameras.new("CamPrevia"))
if cam.name not in sc.collection.objects:
    sc.collection.objects.link(cam)
sc.camera = cam
centro = BASE + Vector((0.0, 0.0, 0.88))
a, e = R(az), R(el)
d = 1.55
cam.location = centro + Vector((math.sin(a) * math.cos(e), -math.cos(a) * math.cos(e), math.sin(e))) * d
cam.rotation_euler = (centro - cam.location).to_track_quat("-Z", "Y").to_euler()
cam.data.lens = 40
cam.data.clip_start = 0.01
sc.render.filepath = os.path.join(salida, f"guardado_{int(az)}_{int(el)}.png")
bpy.ops.render.render(write_still=True)
print("previa", sc.render.filepath)

for o in temporales + luces:
    bpy.data.objects.remove(o)
for o in bpy.data.objects:
    if o.type == "MESH":
        o.hide_render = False
