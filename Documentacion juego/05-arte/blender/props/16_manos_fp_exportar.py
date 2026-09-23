import bpy, sys, importlib, os, time
p = r"C:\Users\oscar\Documents\Documentacion juego\05-arte\blender\props"
if p not in sys.path: sys.path.insert(0, p)
import proplib; importlib.reload(proplib)
from proplib import *
import bakelib; importlib.reload(bakelib)

# Hornea las manos de primera persona (15_manos_fp.py) de la malla alta a la de juego y exporta
# cada una CON SU ARMADURA (17 huesos: la anima ManosPrimeraPersona en Unity):
#   SM_ManoFP_Der.fbx / SM_ManoFP_Izq.fbx  ->  Assets/_Project/Art/Models/Personajes/
#   BK_ManoFP_Der_*.png / BK_ManoFP_Izq_*.png  ->  Assets/_Project/Art/Textures/Personajes/
#   blender -b TN_UTEZ_Personajes.blend --python props/16_manos_fp_exportar.py [-- sin-hornear]
proplib.ARCHIVO = os.path.join(proplib.RAIZ, "TN_UTEZ_Personajes.blend")
abrir()
argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
MANOS = ("ManoFP_Der",)            # ronda 5: solo la derecha

if "sin-hornear" not in argv:
    bakelib.setup(samples=16)
    t0 = time.time()
    for nombre in MANOS:
        bajo = bpy.data.objects["BK_" + nombre]
        alto = bpy.data.objects["BK_" + nombre + "Alto"]
        for o in bpy.data.objects:
            o.hide_render = o not in (bajo, alto)
        # los dedos son finos: jaula y rayo cortos (si no, un dedo se pinta con el de al lado)
        salidas = bakelib.bake_alto_bajo(bajo, alto, OUT_BAKE, size=2048, extrusion=0.0025,
                                         distancia=0.006, rehacer_uv=True)
        print(nombre, f"{time.time() - t0:.0f} s", [os.path.basename(x) for x in salidas])
    for o in bpy.data.objects:
        o.hide_render = False
    guardar()

os.makedirs(OUT_FBX, exist_ok=True)
mh = bpy.data.materials.get("Mat_Horneado") or bpy.data.materials.new("Mat_Horneado")
for nombre in MANOS:
    bajo = bpy.data.objects["BK_" + nombre]
    arm = bpy.data.objects["Arm_" + nombre]
    tmp = bajo.copy()
    tmp.data = bajo.data.copy()
    tmp.name = nombre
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
    ruta = os.path.join(OUT_FBX, "SM_" + nombre + ".fbx")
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
