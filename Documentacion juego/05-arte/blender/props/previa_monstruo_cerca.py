import bpy, sys, math, os
from mathutils import Vector
# El monstruo de cerca, con luz de película de terror (una luz cálida dura de lado, contraluz y
# casi nada de relleno): para juzgar la pintura como se vería en el juego y no en estudio.
#   blender -b TN_UTEZ_Personajes.blend --python props/previa_monstruo_cerca.py -- <carpeta> [pieza] [muestras]
argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
salida = argv[0] if argv else r"C:\Users\oscar\AppData\Local\Temp\tn_previas"
pieza = argv[1] if len(argv) > 1 else "BK_MonstruoAlto"
muestras = int(argv[2]) if len(argv) > 2 else 24
horneado = len(argv) > 3 and argv[3] == "horneado"
os.makedirs(salida, exist_ok=True)

sc = bpy.context.scene
sc.render.engine = "CYCLES"
sc.cycles.samples = muestras
sc.cycles.use_denoising = True
sc.view_settings.view_transform = "Standard"
w = bpy.data.worlds.get("PreviaCerca") or bpy.data.worlds.new("PreviaCerca")
sc.world = w
w.use_nodes = True
w.node_tree.nodes["Background"].inputs[0].default_value = (0.010, 0.012, 0.008, 1)
w.node_tree.nodes["Background"].inputs[1].default_value = 1.0

src = bpy.data.objects[pieza]
datos = src.data.copy() if horneado else src.data
ob = bpy.data.objects.new(pieza + "_cerca", datos)
sc.collection.objects.link(ob)
ob.matrix_world = src.matrix_world.copy()
ob.location = (0, 0, 0)
if horneado:
    base = os.path.join(os.path.expanduser("~"), "Downloads", "TN_UTEZ_PropsBake", pieza)
    m = bpy.data.materials.new("PrevCerca")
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
    ts = nt.nodes.new("ShaderNodeTexImage")
    ts.image = bpy.data.images.load(base + "_MetallicSmoothness.png")
    ts.image.colorspace_settings.name = "Non-Color"
    inv = nt.nodes.new("ShaderNodeMath")
    inv.operation = "SUBTRACT"
    inv.inputs[0].default_value = 1.0
    nt.links.new(ts.outputs["Alpha"], inv.inputs[1])
    nt.links.new(inv.outputs[0], b.inputs["Roughness"])
    datos.materials.clear()
    datos.materials.append(m)
for o in bpy.data.objects:
    if o.type == "MESH":
        o.hide_render = o is not ob

luces = []
for nombre, pos, energia, tam, color in (("Clave", (-2.0, -1.6, 2.4), 260.0, 0.35, (1.0, 0.78, 0.52)),
                                          ("Contra", (1.2, 2.2, 2.6), 180.0, 0.6, (1.0, 0.55, 0.30)),
                                          ("Relleno", (2.5, -2.5, 1.2), 12.0, 2.0, (0.55, 0.65, 0.5))):
    ld = bpy.data.lights.new(nombre, "AREA")
    ld.energy = energia
    ld.size = tam
    ld.color = color
    lo = bpy.data.objects.new(nombre, ld)
    sc.collection.objects.link(lo)
    lo.location = pos
    lo.rotation_euler = (Vector((0, -0.3, 1.5)) - Vector(pos)).to_track_quat("-Z", "Y").to_euler()
    luces.append(lo)

cam = bpy.data.objects.get("CamCerca") or bpy.data.objects.new("CamCerca", bpy.data.cameras.new("CamCerca"))
if cam.name not in sc.collection.objects:
    sc.collection.objects.link(cam)
sc.camera = cam
cam.data.lens = 50
sc.render.resolution_x = 1000
sc.render.resolution_y = 1000
for nombre, pos, mira in (("torso", (-1.3, -2.4, 1.75), (0, -0.25, 1.35)),
                          ("cabeza", (-0.55, -1.45, 1.80), (0, -0.50, 1.62)),
                          ("cuerpo", (-2.4, -3.8, 1.3), (0, -0.2, 1.0))):
    cam.location = pos
    cam.rotation_euler = (Vector(mira) - Vector(pos)).to_track_quat("-Z", "Y").to_euler()
    sc.render.filepath = os.path.join(salida, f"mon_cerca_{nombre}{'_h' if horneado else ''}.png")
    bpy.ops.render.render(write_still=True)
bpy.data.objects.remove(ob)
for l in luces:
    bpy.data.objects.remove(l)
for o in bpy.data.objects:
    if o.type == "MESH":
        o.hide_render = False
print("listo")
