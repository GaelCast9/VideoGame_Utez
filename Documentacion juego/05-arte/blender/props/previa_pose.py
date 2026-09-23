import bpy, sys, math, os
from mathutils import Vector, Euler
# Prueba de pesos: dobla varios huesos de la armadura y renderiza en 3/4. Si un pedazo de
# malla se queda atrás o se estira raro, los pesos de esa zona están mal.
#   blender -b TN_UTEZ_Personajes.blend --python props/previa_pose.py -- <carpeta> <armadura> <malla>
argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
salida = argv[0] if argv else r"C:\Users\oscar\AppData\Local\Temp\tn_previas"
arm = bpy.data.objects[argv[1] if len(argv) > 1 else "Arm_Monstruo"]
malla = bpy.data.objects[argv[2] if len(argv) > 2 else "BK_Monstruo"]
os.makedirs(salida, exist_ok=True)
R = math.radians

POSE = {  # hueso: (x, y, z) en grados, en su espacio local
    "Brazo.R": (35, 0, 20), "Antebrazo.R": (-40, 0, 0),
    "Muslo.L": (-30, 0, 0), "Pierna.L": (45, 0, 0),
    "Cabeza": (20, 25, 0), "Cuello2": (10, 0, 0),
    "AlaAntebrazo.L": (0, 0, 30), "AlaA1.L": (20, 0, 0),
    "Tent3a": (30, 0, 0), "Tent6b": (-40, 0, 0),
    "Cola2": (0, 0, 25), "Cola4": (0, 0, 30),
    "Oreja.R": (0, 20, 0), "Dedo2.L": (-30, 0, 0),
}
for n, (x, y, z) in POSE.items():
    pb = arm.pose.bones.get(n)
    if pb is None:
        print("no existe", n)
        continue
    pb.rotation_mode = "XYZ"
    pb.rotation_euler = Euler((R(x), R(y), R(z)), "XYZ")

sc = bpy.context.scene
sc.render.engine = "CYCLES"
sc.cycles.samples = 16
sc.cycles.use_denoising = True
sc.view_settings.view_transform = "Standard"
sc.render.resolution_x = 900
sc.render.resolution_y = 900
w = bpy.data.worlds.get("PreviaPose") or bpy.data.worlds.new("PreviaPose")
sc.world = w
w.use_nodes = True
w.node_tree.nodes["Background"].inputs[0].default_value = (0.3, 0.3, 0.32, 1)
for o in bpy.data.objects:
    if o.type == "MESH":
        o.hide_render = o is not malla
luz = bpy.data.lights.new("Pk", "SUN")
luz.energy = 3.0
lo = bpy.data.objects.new("Pk", luz)
sc.collection.objects.link(lo)
lo.rotation_euler = (R(50), R(10), R(-35))
cam = bpy.data.objects.new("CamPose", bpy.data.cameras.new("CamPose"))
sc.collection.objects.link(cam)
sc.camera = cam
for nombre, pos in (("pose_34", (-2.6, -3.6, 1.6)), ("pose_atras", (2.4, 3.2, 1.8))):
    cam.location = pos
    cam.rotation_euler = (Vector((0, 0, 1.1)) - Vector(pos)).to_track_quat("-Z", "Y").to_euler()
    cam.data.lens = 38
    sc.render.filepath = os.path.join(salida, nombre + ".png")
    bpy.ops.render.render(write_still=True)
    print("render", sc.render.filepath)
