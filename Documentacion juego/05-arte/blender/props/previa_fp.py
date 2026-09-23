import bpy, sys, math, os, json
import numpy as np
from mathutils import Vector, Matrix
# La vista de primera persona como en el juego: cámara en el ojo (FOV 80), las dos manos donde
# sujetan (el mismo cálculo que hace Dev_SetupPersonajeUTEZ) y la linterna del juego.
#   blender -b TN_UTEZ_Personajes.blend --python props/previa_fp.py -- <carpeta> [modo] [muestras]
#   modo: material (malla alta) | horneado (malla baja con sus texturas)
argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
salida = argv[0] if argv else r"C:\Users\oscar\AppData\Local\Temp\tn_previas"
modo = argv[1] if len(argv) > 1 else "material"
muestras = int(argv[2]) if len(argv) > 2 else 24
os.makedirs(salida, exist_ok=True)
BAKE = os.path.join(os.path.expanduser("~"), "Downloads", "TN_UTEZ_PropsBake")
AGARRE = json.load(open(os.path.join(BAKE, "manos_fp_agarre.json")))

# --- de Unity a Blender: puntos de la cámara (x der, y arriba, z adelante) -> Blender
C = Matrix(((-1, 0, 0), (0, 0, -1), (0, 1, 0)))        # cámara Unity -> mundo Blender de la vista
D = Matrix(((-1, 0, 0), (0, 0, 1), (0, -1, 0)))         # modelo Blender -> modelo Unity (el FBX)


def euler_unity(x, y, z):
    """Quaternion.Euler(x, y, z) de Unity como matriz: primero Z, luego X, luego Y."""
    x, y, z = math.radians(x), math.radians(y), math.radians(z)
    Rx = Matrix(((1, 0, 0), (0, math.cos(x), -math.sin(x)), (0, math.sin(x), math.cos(x))))
    Ry = Matrix(((math.cos(y), 0, math.sin(y)), (0, 1, 0), (-math.sin(y), 0, math.cos(y))))
    Rz = Matrix(((math.cos(z), -math.sin(z), 0), (math.sin(z), math.cos(z), 0), (0, 0, 1)))
    return Ry @ Rx @ Rz


def a_unity(v):
    return D @ Vector(v)


def marco(e, f):
    e = e.normalized()
    f = (f - e * f.dot(e)).normalized()
    return Matrix((tuple(e), tuple(f), tuple(e.cross(f)))).transposed()


def colocar_mano(datos, G, E, rot_usuario):
    """Giro y posición (en la cámara, Unity) para que el agarre del modelo caiga en G con su
    eje en E, y el antebrazo vaya hacia donde lo tenía el jugador."""
    g, e, f = a_unity(datos["punto"]), a_unity(datos["eje"]), a_unity(datos["antebrazo"])
    F = rot_usuario @ f
    Q = marco(E, F) @ marco(e, f).transposed()
    return Q, G - Q @ g


# --- objetivos (los mismos números que el Player)
LIN_POS = Vector((-0.175, -0.165, 0.380))
LIN_ROT = euler_unity(358.0, 6.0, 0.0)
E_izq = LIN_ROT @ Vector((0, 0, 1))
G_izq = LIN_POS + E_izq * (-0.055)
E_der = euler_unity(12.0, -32.0, 0.0) @ Vector((0, 1, 0))
G_der = Vector((0.19, -0.20, 0.34))
Q_der, P_der = colocar_mano(AGARRE["ManoDer"], G_der, E_der, euler_unity(0, -8, 0))
Q_izq, P_izq = colocar_mano(AGARRE["ManoIzq"], G_izq, E_izq, euler_unity(0, 10, 0))
print("ManoDer pos", tuple(round(x, 4) for x in P_der), "rot", Q_der.to_euler())
print("ManoIzq pos", tuple(round(x, 4) for x in P_izq), "rot", Q_izq.to_euler())

sc = bpy.context.scene
sc.render.engine = "CYCLES"
sc.cycles.samples = muestras
sc.cycles.use_denoising = True
sc.view_settings.view_transform = "Standard"
w = bpy.data.worlds.get("PreviaFP") or bpy.data.worlds.new("PreviaFP")
sc.world = w
w.use_nodes = True
w.node_tree.nodes["Background"].inputs[0].default_value = (0.012, 0.013, 0.016, 1)
w.node_tree.nodes["Background"].inputs[1].default_value = 1.0
for o in bpy.data.objects:
    if o.type == "MESH":
        o.hide_render = True

temporales = []
OBJ = {"ManoDer": "ManoFP_Der", "ManoIzq": "ManoFP_Izq"}


def poner(src, Q, P, nombre):
    ob = bpy.data.objects.new(nombre, src.data.copy() if modo == "horneado" else src.data)
    sc.collection.objects.link(ob)
    R3 = C @ Q @ D                 # modelo Blender -> modelo Unity -> cámara -> vista Blender
    ob.matrix_world = Matrix.Translation(C @ P) @ R3.to_4x4()
    ob.hide_render = False
    temporales.append(ob)
    return ob


for lado, Q, P in (("ManoDer", Q_der, P_der), ("ManoIzq", Q_izq, P_izq)):
    src = bpy.data.objects["BK_" + OBJ[lado] + ("" if modo == "horneado" else "Alto")]
    ob = poner(src, Q, P, lado + "_fp")
    if modo == "horneado":
        base = os.path.join(BAKE, "BK_" + OBJ[lado])
        m = bpy.data.materials.new("PrevFP_" + lado)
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
        b.inputs["Roughness"].default_value = 0.75
        for i in range(len(ob.data.materials)):
            ob.data.materials[i] = m

# la linterna del juego (de TN_UTEZ_Props.blend)
props = os.path.join(os.path.dirname(bpy.data.filepath), "TN_UTEZ_Props.blend")
with bpy.data.libraries.load(props, link=False) as (desde, hacia):
    hacia.objects = [n for n in ("BK_Linterna", "BK_LinternaLente") if n in desde.objects]
for src in hacia.objects:
    if src is None:
        continue
    poner(src, LIN_ROT, LIN_POS, src.name + "_fp")

# la luz de la linterna (spot 55 grados, desde su lente) y una luz de pasillo lejana
ld = bpy.data.lights.new("LuzLinterna", "SPOT")
ld.energy = 4.0
ld.spot_size = math.radians(55)
ld.shadow_soft_size = 0.01
ld.color = (1.0, 0.93, 0.82)
lo = bpy.data.objects.new("LuzLinterna", ld)
sc.collection.objects.link(lo)
lo.location = C @ (LIN_POS + E_izq * 0.13)
lo.rotation_euler = (C @ E_izq).to_track_quat("-Z", "Y").to_euler()
temporales.append(lo)
la = bpy.data.lights.new("Pasillo", "AREA")
la.energy = 25.0
la.size = 2.0
la.color = (0.75, 0.82, 1.0)
lp = bpy.data.objects.new("Pasillo", la)
sc.collection.objects.link(lp)
lp.location = (0.8, -3.0, 2.5)
lp.rotation_euler = (Vector((0, 0, 0)) - lp.location).to_track_quat("-Z", "Y").to_euler()
temporales.append(lp)
# relleno: lo que en el juego pone el ambiente del pasillo sobre las manos
lr = bpy.data.lights.new("Relleno", "AREA")
lr.energy = 3.0
lr.size = 0.8
lr.color = (0.85, 0.88, 1.0)
lf = bpy.data.objects.new("Relleno", lr)
sc.collection.objects.link(lf)
lf.location = (0.0, -0.1, 0.6)
lf.rotation_euler = (Vector((0, -0.3, -0.2)) - lf.location).to_track_quat("-Z", "Y").to_euler()
temporales.append(lf)
# una pared delante, para ver la luz de la linterna
bpy.ops.mesh.primitive_plane_add(size=8, location=(0, -2.2, 0), rotation=(math.radians(90), 0, 0))
pared = bpy.context.active_object
temporales.append(pared)

cam = bpy.data.objects.get("CamFP") or bpy.data.objects.new("CamFP", bpy.data.cameras.new("CamFP"))
if cam.name not in sc.collection.objects:
    sc.collection.objects.link(cam)
sc.camera = cam
cam.location = (0, 0, 0)
cam.rotation_euler = (math.radians(90), 0, math.radians(180))
cam.data.sensor_fit = "VERTICAL"
cam.data.angle = math.radians(80)
cam.data.clip_start = 0.05
sc.render.resolution_x = 1280
sc.render.resolution_y = 720
sc.render.filepath = os.path.join(salida, f"fp_{modo}.png")
bpy.ops.render.render(write_still=True)
for o in temporales:
    bpy.data.objects.remove(o, do_unlink=True)
print("listo")
