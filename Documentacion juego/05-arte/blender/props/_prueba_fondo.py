import bpy, sys, os, time
p = r"C:\Users\oscar\Documents\Documentacion juego\05-arte\blender"
if p not in sys.path: sys.path.insert(0, p)
import bakelib
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.mesh.primitive_cube_add(size=0.1)
o = bpy.context.active_object
o.name = "BK_Prueba"
m = bpy.data.materials.new("Mat_Prueba"); m.use_nodes = True
o.data.materials.append(m)
bakelib.setup(samples=8)
t = time.time()
try:
    out = bakelib.bake_piece(o, r"C:\Users\oscar\AppData\Local\Temp\tn_prueba_bake", size=64)
    print("BAKE OK", out, round(time.time() - t, 1), "s", "device", bpy.context.scene.cycles.device)
except Exception as e:
    import traceback; traceback.print_exc()
    print("BAKE FALLO", e)
