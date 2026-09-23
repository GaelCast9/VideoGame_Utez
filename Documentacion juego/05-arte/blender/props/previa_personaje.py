import bpy, sys, math, os
from mathutils import Vector, Matrix
# Vista del personaje armado como en Unity (de pie, brazos colgando, mochila puesta). Uso:
#   blender -b TN_UTEZ_Props.blend --python props/previa_personaje.py -- <carpeta> [azimut] [elevacion] [zoom]
argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
salida = argv[0] if argv else r"C:\Users\oscar\AppData\Local\Temp\tn_previas"
az = float(argv[1]) if len(argv) > 1 else 22.0
el = float(argv[2]) if len(argv) > 2 else 6.0
zoom = float(argv[3]) if len(argv) > 3 else 1.0
mira = float(argv[4]) if len(argv) > 4 else 1.02      # altura a la que apunta la camara
os.makedirs(salida, exist_ok=True)
R = math.radians

sc = bpy.context.scene
sc.render.engine = "CYCLES"
sc.cycles.samples = 48
sc.cycles.use_denoising = True
sc.view_settings.view_transform = "Standard"   # para juzgar el color real, sin AgX
sc.render.resolution_x = 900
sc.render.resolution_y = 1200
w = bpy.data.worlds.get("PreviaNoche") or bpy.data.worlds.new("PreviaNoche")
sc.world = w
w.use_nodes = True
w.node_tree.nodes["Background"].inputs[0].default_value = (0.03, 0.035, 0.045, 1)
w.node_tree.nodes["Background"].inputs[1].default_value = 1.0

BASE = Vector((30.0, 0.0, 0.0))
HOMBRO = 1.380
CADERA = 0.860
temporales = []


def copia(nombre, M):
    src = bpy.data.objects[nombre]
    ob = bpy.data.objects.new(nombre + "_prev", src.data)
    sc.collection.objects.link(ob)
    ob.matrix_world = M
    temporales.append(ob)
    return ob


# igual que CuerpoJugador en Unity: cada pieza en su articulacion
copia("BK_Cuerpo", Matrix.Translation(BASE))
for nombre, sx, giro in (("BK_BrazoDer", -1, 4), ("BK_BrazoIzq", 1, -6)):
    copia(nombre, Matrix.Translation(BASE + Vector((sx * 0.168, 0.0, HOMBRO)))
          @ Matrix.Rotation(R(giro), 4, "X"))
for nombre, sx, giro in (("BK_PiernaDer", -1, -3), ("BK_PiernaIzq", 1, 5)):
    copia(nombre, Matrix.Translation(BASE + Vector((sx * 0.084, 0.0, CADERA)))
          @ Matrix.Rotation(R(giro), 4, "X"))
copia("BK_Mochila", Matrix.Translation(BASE + Vector((0.0, 0.108, 1.230))))

for o in bpy.data.objects:
    if o.type == "MESH":
        o.hide_render = o not in temporales

# piso para que no flote
me = bpy.data.meshes.new("PisoPrev")
me.from_pydata([(BASE.x - 2, -2, 0), (BASE.x + 2, -2, 0), (BASE.x + 2, 2, 0), (BASE.x - 2, 2, 0)],
               [], [(0, 1, 2, 3)])
piso = bpy.data.objects.new("PisoPrev", me)
sc.collection.objects.link(piso)
temporales.append(piso)

luces = []
for nombre, tipo, pos, energia, color, tam in (
        ("PrevLlave", "AREA", BASE + Vector((-1.5, -1.9, 2.4)), 90.0, (1.0, 0.90, 0.78), 1.6),
        ("PrevRelleno", "AREA", BASE + Vector((1.8, -1.2, 1.4)), 26.0, (0.58, 0.68, 1.0), 1.4),
        ("PrevContra", "AREA", BASE + Vector((0.6, 2.2, 2.0)), 40.0, (0.74, 0.80, 1.0), 1.2)):
    ld = bpy.data.lights.new(nombre, tipo)
    ld.energy = energia
    ld.color = color
    ld.size = tam
    lo = bpy.data.objects.new(nombre, ld)
    sc.collection.objects.link(lo)
    lo.location = pos
    lo.rotation_euler = (BASE + Vector((0, 0, 1.1)) - pos).to_track_quat("-Z", "Y").to_euler()
    luces.append(lo)

cam = bpy.data.objects.get("CamPrevia") or bpy.data.objects.new("CamPrevia", bpy.data.cameras.new("CamPrevia"))
if cam.name not in sc.collection.objects:
    sc.collection.objects.link(cam)
sc.camera = cam
centro = BASE + Vector((0.0, 0.0, mira))
a, e = R(az), R(el)
d = 3.4 / zoom
cam.location = centro + Vector((math.sin(a) * math.cos(e), -math.cos(a) * math.cos(e), math.sin(e))) * d
cam.rotation_euler = (centro - cam.location).to_track_quat("-Z", "Y").to_euler()
cam.data.lens = 55
cam.data.clip_start = 0.01
sc.render.filepath = os.path.join(salida, f"personaje_{int(az)}_{int(el)}_{int(zoom * 10)}_{int(mira * 100)}.png")
bpy.ops.render.render(write_still=True)
print("previa", sc.render.filepath)

for o in temporales + luces:
    bpy.data.objects.remove(o)
for o in bpy.data.objects:
    if o.type == "MESH":
        o.hide_render = False
