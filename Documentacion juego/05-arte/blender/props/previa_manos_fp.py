import bpy, sys, math, os
from mathutils import Vector
# Renders de cerca de las manos de primera persona (15_manos_fp.py), para revisarlas:
#   blender -b TN_UTEZ_Personajes.blend --python props/previa_manos_fp.py -- <carpeta> [modo] [muestras]
#   modo: material (lo procedural de la malla alta) | arcilla | horneado (la baja con sus texturas)
argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
salida = argv[0] if argv else r"C:\Users\oscar\AppData\Local\Temp\tn_previas"
modo = argv[1] if len(argv) > 1 else "material"
muestras = int(argv[2]) if len(argv) > 2 else 24
os.makedirs(salida, exist_ok=True)

sc = bpy.context.scene
sc.render.engine = "CYCLES"
sc.cycles.samples = muestras
sc.cycles.use_denoising = True
sc.view_settings.view_transform = "AgX"   # con Standard la luz de cerca quemaba la piel a blanco
sc.render.film_transparent = False
w = bpy.data.worlds.get("PreviaManos") or bpy.data.worlds.new("PreviaManos")
sc.world = w
w.use_nodes = True
w.node_tree.nodes["Background"].inputs[0].default_value = (0.02, 0.02, 0.022, 1)
w.node_tree.nodes["Background"].inputs[1].default_value = 1.0

piezas = {}
OBJ = {"ManoDer": "ManoFP_Der", "ManoIzq": "ManoFP_Izq"}   # (las del intento 2 eran BK_ManoDer/Izq)
for nombre in ("ManoDer", "ManoIzq"):
    src = bpy.data.objects["BK_" + OBJ[nombre] + ("" if modo == "horneado" else "Alto")]
    datos = src.data.copy()
    ob = bpy.data.objects.new(nombre + "_prev", datos)
    sc.collection.objects.link(ob)
    piezas[nombre] = ob
    if modo == "arcilla":
        m = bpy.data.materials.get("PrevArcilla") or bpy.data.materials.new("PrevArcilla")
        m.use_nodes = True
        b = m.node_tree.nodes["Principled BSDF"]
        b.inputs["Base Color"].default_value = (0.55, 0.53, 0.5, 1)
        b.inputs["Roughness"].default_value = 0.55
        for i in range(len(datos.materials)):
            datos.materials[i] = m
    elif modo == "horneado":
        base = os.path.join(os.path.expanduser("~"), "Downloads", "TN_UTEZ_PropsBake", "BK_" + OBJ[nombre])
        m = bpy.data.materials.new("PrevH_" + nombre)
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
        b.inputs["Roughness"].default_value = 0.7
        for i in range(len(datos.materials)):
            datos.materials[i] = m
for o in bpy.data.objects:
    if o.type == "MESH":
        o.hide_render = o not in piezas.values()

# luz de linterna (cálida, dura, desde cerca de la cámara) y un relleno frío muy débil
luces = []
for nombre, tipo, pos, energia, tam, color in (("Lint", "SPOT", (0.0, 0.25, 0.10), 1.6, 0.10, (1.0, 0.86, 0.68)),
                                               ("Rel", "AREA", (0.6, -0.4, 0.8), 3.0, 1.0, (0.7, 0.8, 1.0)),
                                               ("Con", "AREA", (-0.5, -0.8, 0.3), 2.0, 0.6, (0.9, 0.9, 1.0))):
    ld = bpy.data.lights.new(nombre, tipo)
    ld.energy = energia
    ld.color = color
    if tipo == "SPOT":
        ld.spot_size = math.radians(150)   # ancho y suave: con 70 el borde del cono parecía un corte en la muñeca
        ld.spot_blend = 1.0
        ld.shadow_soft_size = tam
    else:
        ld.size = tam
    lo = bpy.data.objects.new(nombre, ld)
    sc.collection.objects.link(lo)
    luces.append(lo)

cam = bpy.data.objects.get("CamManos") or bpy.data.objects.new("CamManos", bpy.data.cameras.new("CamManos"))
if cam.name not in sc.collection.objects:
    sc.collection.objects.link(cam)
sc.camera = cam
cam.data.lens = 50
cam.data.clip_start = 0.005
sc.render.resolution_x = 900
sc.render.resolution_y = 900

vistas = [("dorso", Vector((0.0, 0.10, 0.34))), ("lado", Vector((0.34, 0.0, 0.05))),
          ("frente", Vector((0.02, -0.34, 0.06))), ("palma", Vector((-0.30, -0.10, -0.10)))]
for nombre, ob in piezas.items():
    for o in piezas.values():
        o.hide_render = o is not ob
    for v, pos in vistas:
        if nombre == "ManoIzq":
            pos = Vector((-pos.x, pos.y, pos.z))
        objetivo = Vector((0.0, -0.06, -0.01)) if nombre == "ManoDer" else Vector((0.0, -0.01, 0.06))
        cam.location = objetivo + pos
        cam.rotation_euler = (objetivo - cam.location).to_track_quat("-Z", "Y").to_euler()
        luces[0].location = cam.location + Vector((0.05, 0.05, 0.12))
        luces[0].rotation_euler = (objetivo - luces[0].location).to_track_quat("-Z", "Y").to_euler()
        for l in luces[1:]:
            l.rotation_euler = (objetivo - l.location).to_track_quat("-Z", "Y").to_euler()
        sc.render.filepath = os.path.join(salida, f"mano_{nombre}_{v}_{modo}.png")
        bpy.ops.render.render(write_still=True)
print("listo")
