import bpy, bmesh, sys, importlib, os, time
p = r"C:\Users\oscar\Documents\Documentacion juego\05-arte\blender\props"
if p not in sys.path: sys.path.insert(0, p)
import proplib; importlib.reload(proplib)
from proplib import *
import bakelib; importlib.reload(bakelib)

# Hornea el personaje (la hoja proyectada en la malla alta) a la malla de juego y exporta el
# FBX con su armadura.
#   blender -b TN_UTEZ_Personajes.blend --python props/14_personaje_exportar.py [-- sin-hornear]
# Sale a ~/Downloads/TN_UTEZ_PropsBake (BK_Personaje_*.png) y TN_UTEZ_PropsFBX (SM_Personaje.fbx).
proplib.ARCHIVO = os.path.join(proplib.RAIZ, "TN_UTEZ_Personajes.blend")
abrir()
argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []

bajo = bpy.data.objects["BK_Personaje"]
alto = bpy.data.objects["BK_PersonajeAlto"]
arm = bpy.data.objects["Arm_Personaje"]

def pedazo(ob, indices, nombre):
    """Copia de `ob` solo con las caras de esos materiales (mismas UV, sin modificadores)."""
    me = ob.data.copy()
    bm = bmesh.new()
    bm.from_mesh(me)
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.material_index not in indices], context="FACES")
    bm.to_mesh(me)
    bm.free()
    o = bpy.data.objects.new(nombre, me)
    bpy.context.scene.collection.objects.link(o)
    o.matrix_world = ob.matrix_world.copy()
    return o


if "sin-hornear" not in argv:
    bakelib.setup(samples=12)
    # la cabeza (hueco de material 2) se hornea aparte: su papada queda metida en el cuello
    # de la capucha y, juntas, cada una se pintaba con la otra
    temp = [pedazo(bajo, {0, 1}, "tmp_bajo_cuerpo"), pedazo(alto, {0, 1}, "tmp_alto_cuerpo"),
            pedazo(bajo, {2}, "tmp_bajo_cabeza"), pedazo(alto, {2}, "tmp_alto_cabeza")]
    for o in bpy.data.objects:
        o.hide_render = o not in temp
    t0 = time.time()
    try:
        salidas = bakelib.bake_por_grupos(bajo.name, [(temp[0], temp[1], 0.010, 0.025, 8),
                                                      (temp[2], temp[3], 0.018, 0.045, 2)], OUT_BAKE, size=2048)
    finally:
        for o in temp:
            me = o.data
            bpy.data.objects.remove(o, do_unlink=True)
            bpy.data.meshes.remove(me)
        for o in bpy.data.objects:
            o.hide_render = False
    print(f"horneado en {time.time() - t0:.0f} s:", [os.path.basename(x) for x in salidas])
    guardar()

# ---- FBX: armadura + malla con UN material (el horneado), sin aplicar la armadura
os.makedirs(OUT_FBX, exist_ok=True)
mh = bpy.data.materials.get("Mat_Horneado") or bpy.data.materials.new("Mat_Horneado")
tmp = bajo.copy()
tmp.data = bajo.data.copy()
tmp.name = "Personaje"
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
ruta = os.path.join(OUT_FBX, "SM_Personaje.fbx")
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
