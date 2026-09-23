import bpy, sys, math, os
from mathutils import Vector
# Vista previa en Cycles de las piezas BK_*: python previa.py -- <salida> <pieza,pieza> <az> <el>
argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
salida = argv[0] if argv else r"C:\Users\oscar\AppData\Local\Temp\tn_previas"
piezas = argv[1].split(",") if len(argv) > 1 and argv[1] else [o.name for o in bpy.data.objects if o.name.startswith("BK_")]
az = float(argv[2]) if len(argv) > 2 else -35.0
el = float(argv[3]) if len(argv) > 3 else 15.0
tam = int(argv[4]) if len(argv) > 4 else 700
os.makedirs(salida, exist_ok=True)
sc = bpy.context.scene
sc.render.engine = "CYCLES"
sc.cycles.samples = 48
sc.cycles.use_denoising = True
sc.render.resolution_x = tam
sc.render.resolution_y = tam
sc.render.film_transparent = False
w = bpy.data.worlds.get("Previa") or bpy.data.worlds.new("Previa")
sc.world = w
w.use_nodes = True
w.node_tree.nodes["Background"].inputs[0].default_value = (0.35, 0.36, 0.40, 1)
w.node_tree.nodes["Background"].inputs[1].default_value = 0.6
cam = bpy.data.objects.get("CamPrevia") or bpy.data.objects.new("CamPrevia", bpy.data.cameras.new("CamPrevia"))
if cam.name not in sc.collection.objects: sc.collection.objects.link(cam)
sc.camera = cam
luz = bpy.data.objects.get("LuzPrevia") or bpy.data.objects.new("LuzPrevia", bpy.data.lights.new("LuzPrevia", "AREA"))
if luz.name not in sc.collection.objects: sc.collection.objects.link(luz)
luz.data.energy = 60.0
luz.data.size = 1.5
for nombre in piezas:
    ob = bpy.data.objects[nombre]
    for o in bpy.data.objects:
        if o.type == "MESH": o.hide_render = o is not ob
    pts = [ob.matrix_world @ Vector(c) for c in ob.bound_box]
    centro = sum(pts, Vector()) / 8
    radio = max((p - centro).length for p in pts)
    d = radio * 2.8
    a, e = math.radians(az), math.radians(el)
    dirv = Vector((math.sin(a) * math.cos(e), -math.cos(a) * math.cos(e), math.sin(e)))
    cam.location = centro + dirv * d
    cam.rotation_euler = (centro - cam.location).to_track_quat("-Z", "Y").to_euler()
    cam.data.lens = 50
    cam.data.clip_start = 0.005
    luz.location = centro + Vector((dirv.x + 0.6, dirv.y - 0.3, dirv.z + 0.8)).normalized() * d
    luz.rotation_euler = (centro - luz.location).to_track_quat("-Z", "Y").to_euler()
    luz.data.energy = 60.0 * (d / 3.0) ** 2
    sc.render.filepath = os.path.join(salida, f"{nombre}_{int(az)}_{int(el)}.png")
    bpy.ops.render.render(write_still=True)
    print("previa", sc.render.filepath)
for o in bpy.data.objects:
    if o.type == "MESH": o.hide_render = False
