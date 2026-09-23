import bpy, sys, math, os
from mathutils import Vector, Matrix
# Vista de primera persona: las manos como las vera el jugador, con la linterna en la
# izquierda y un objeto en la derecha. Uso:
#   blender -b TN_UTEZ_Props.blend --python props/previa_manos.py -- <carpeta> [objeto]
# Unity -> Blender: (x, y, z)_unity = (-x, -z, y)_blender
argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
salida = argv[0] if argv else r"C:\Users\oscar\AppData\Local\Temp\tn_previas"
objeto = argv[1] if len(argv) > 1 else "BK_Lata"
os.makedirs(salida, exist_ok=True)
R = math.radians

sc = bpy.context.scene
sc.render.engine = "CYCLES"
sc.cycles.samples = 48
sc.cycles.use_denoising = True
sc.view_settings.view_transform = "Standard"
sc.render.resolution_x = 1280
sc.render.resolution_y = 720
w = bpy.data.worlds.get("PreviaNoche") or bpy.data.worlds.new("PreviaNoche")
sc.world = w
w.use_nodes = True
w.node_tree.nodes["Background"].inputs[0].default_value = (0.015, 0.018, 0.026, 1)

BASE = Vector((40.0, 0.0, 1.62))       # el ojo del jugador
temporales = []


def u2b(x, y, z):
    """Posicion de Unity (relativa a la camara) en coordenadas de Blender."""
    return Vector((-x, -z, y))


def copia(nombre, M):
    src = bpy.data.objects[nombre]
    ob = bpy.data.objects.new(nombre + "_prev", src.data)
    sc.collection.objects.link(ob)
    ob.matrix_world = M
    temporales.append(ob)
    return ob


# mano derecha con el objeto y mano izquierda con la linterna
T_der = Matrix.Translation(BASE + u2b(0.190, -0.215, 0.330)) @ Matrix.Rotation(R(-8), 4, "Z")
copia("BK_ManoDer", T_der)
T_izq = Matrix.Translation(BASE + u2b(-0.185, -0.190, 0.290)) @ Matrix.Rotation(R(10), 4, "Z")
copia("BK_ManoIzq", T_izq)
# el objeto va dentro del puno: la muneca esta 5 cm atras y 5 cm arriba de su base
if objeto in bpy.data.objects:
    copia(objeto, Matrix.Translation(BASE + u2b(0.190, -0.268, 0.395)))
copia("BK_Linterna", Matrix.Translation(BASE + u2b(-0.185, -0.245, 0.355)))

# piso y pared para ubicarse
me = bpy.data.meshes.new("PisoPrev")
me.from_pydata([(BASE.x - 2, -3.2, 0), (BASE.x + 2, -3.2, 0), (BASE.x + 2, 1, 0), (BASE.x - 2, 1, 0)],
               [], [(0, 1, 2, 3)])
piso = bpy.data.objects.new("PisoPrev", me)
sc.collection.objects.link(piso)
temporales.append(piso)

for o in bpy.data.objects:
    if o.type == "MESH":
        o.hide_render = o not in temporales

luces = []
for nombre, pos, energia, color, tam in (
        ("PrevLinterna", BASE + u2b(-0.185, -0.130, 0.42), 45.0, (1.0, 0.93, 0.80), 0.04),
        ("PrevAmbiente", BASE + Vector((0.8, -1.2, 0.9)), 45.0, (0.55, 0.62, 0.9), 0.5),
        ("PrevFrente", BASE + Vector((0.0, -0.9, -0.1)), 30.0, (0.9, 0.9, 0.95), 0.3)):
    ld = bpy.data.lights.new(nombre, "POINT")
    ld.energy = energia
    ld.color = color
    ld.shadow_soft_size = tam
    lo = bpy.data.objects.new(nombre, ld)
    sc.collection.objects.link(lo)
    lo.location = pos
    luces.append(lo)

cam = bpy.data.objects.get("CamPrevia") or bpy.data.objects.new("CamPrevia", bpy.data.cameras.new("CamPrevia"))
if cam.name not in sc.collection.objects:
    sc.collection.objects.link(cam)
sc.camera = cam
cam.location = BASE
cam.rotation_euler = Vector((0, -1, 0)).to_track_quat("-Z", "Y").to_euler()   # mira a -Y
cam.data.sensor_fit = "VERTICAL"        # el FOV del juego es vertical (80 grados)
cam.data.lens = 12.0 / math.tan(math.radians(40.0)) * math.tan(math.radians(40.0))
cam.data.lens = 12.0                    # 24/2 / tan(40) ~ 14; 12 deja un poco de aire
cam.data.clip_start = 0.02
sc.render.filepath = os.path.join(salida, "manos_fp.png")
bpy.ops.render.render(write_still=True)
print("previa", sc.render.filepath)

for o in temporales + luces:
    bpy.data.objects.remove(o)
for o in bpy.data.objects:
    if o.type == "MESH":
        o.hide_render = False
