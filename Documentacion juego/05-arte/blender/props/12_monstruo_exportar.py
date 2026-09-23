import bpy, sys, importlib, os, time
p = r"C:\Users\oscar\Documents\Documentacion juego\05-arte\blender\props"
if p not in sys.path: sys.path.insert(0, p)
import proplib; importlib.reload(proplib)
from proplib import *
import bakelib; importlib.reload(bakelib)

# Hornea el monstruo de la malla alta a la de juego y exporta el FBX con su armadura.
#   blender -b TN_UTEZ_Personajes.blend --python props/12_monstruo_exportar.py [-- sin-hornear]
# Sale a ~/Downloads/TN_UTEZ_PropsBake (BK_Monstruo_*.png) y TN_UTEZ_PropsFBX (SM_Monstruo.fbx).
proplib.ARCHIVO = os.path.join(proplib.RAIZ, "TN_UTEZ_Personajes.blend")
abrir()
argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []

bajo = bpy.data.objects["BK_Monstruo"]
alto = bpy.data.objects["BK_MonstruoAlto"]
arm = bpy.data.objects["Arm_Monstruo"]

if "sin-hornear" not in argv:
    bakelib.setup(samples=12)
    for o in bpy.data.objects:
        o.hide_render = o not in (bajo, alto)
    t0 = time.time()
    salidas = bakelib.bake_alto_bajo(bajo, alto, OUT_BAKE, size=2048)
    for o in bpy.data.objects:
        o.hide_render = False
    print(f"horneado en {time.time() - t0:.0f} s:", [os.path.basename(x) for x in salidas])
    guardar()

# ---- FBX: armadura + malla con UN material (el horneado), sin aplicar la armadura
os.makedirs(OUT_FBX, exist_ok=True)
mh = bpy.data.materials.get("Mat_Horneado") or bpy.data.materials.new("Mat_Horneado")
tmp = bajo.copy()
tmp.data = bajo.data.copy()
tmp.name = "Monstruo"
bpy.context.scene.collection.objects.link(tmp)
tmp.data.materials.clear()
tmp.data.materials.append(mh)
tmp.parent = arm
for m in tmp.modifiers:
    if m.type == "ARMATURE":
        m.object = arm
for o in bpy.context.view_layer.objects:
    o.select_set(o in (tmp, arm))
bpy.context.view_layer.objects.active = arm
ruta = os.path.join(OUT_FBX, "SM_Monstruo.fbx")
bpy.ops.export_scene.fbx(
    filepath=ruta, use_selection=True, object_types={"ARMATURE", "MESH"},
    apply_scale_options="FBX_SCALE_NONE", bake_space_transform=False,
    mesh_smooth_type="FACE", use_tspace=True, use_mesh_modifiers=False,
    add_leaf_bones=False, bake_anim=False, use_armature_deform_only=True,
    armature_nodetype="NULL", path_mode="STRIP")
me = tmp.data
bpy.data.objects.remove(tmp, do_unlink=True)
bpy.data.meshes.remove(me)
print("exportado", ruta, os.path.getsize(ruta) // 1024, "KB")
