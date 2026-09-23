import bpy, os, math

# Render cenital de todo lo ensamblado, para revisar la planta sin abrir Blender.
# Esconde plafones, lamparas y climas (si no, solo se ve el techo).
OUT = r"C:\Users\oscar\AppData\Local\Temp\claude\C--Users-oscar-Documents-GitHub-TurnoNocturnoUTEZ\8711dc34-6a42-4c83-b9f0-25c37ad3f0d2\scratchpad\planta.png"
TAPA = ("BK_Ceil", "BK_LampOn", "BK_LampOff", "BK_Clima", "BK_Claraboya", "BK_Faja")

sc = bpy.context.scene
ocultos = []
for o in bpy.data.objects:
    if o.data and getattr(o.data, "name", "").startswith(TAPA) and not o.hide_render:
        o.hide_render = True
        ocultos.append(o)
ref = bpy.data.collections.get("Referencia_Pasillo")
if ref:
    for o in ref.objects:
        if not o.hide_render:
            o.hide_render = True
            ocultos.append(o)

cam_data = bpy.data.cameras.get("CamPlanta") or bpy.data.cameras.new("CamPlanta")
cam_data.type = "ORTHO"
cam_data.ortho_scale = 56.0
cam = bpy.data.objects.get("CamPlanta")
if cam is None:
    cam = bpy.data.objects.new("CamPlanta", cam_data)
    sc.collection.objects.link(cam)
cam.data = cam_data
cam.location = (0.0, -14.6, 30.0)
cam.rotation_euler = (0.0, 0.0, 0.0)

prev = (sc.camera, sc.render.engine, sc.render.resolution_x, sc.render.resolution_y,
        sc.render.filepath, sc.render.film_transparent)
sc.camera = cam
sc.render.engine = "BLENDER_WORKBENCH"
sc.display.shading.light = "FLAT"
sc.display.shading.color_type = "MATERIAL"
sc.render.resolution_x = 1000
sc.render.resolution_y = 1500
sc.render.resolution_percentage = 100
sc.render.film_transparent = False
sc.render.filepath = OUT
bpy.ops.render.render(write_still=True)

sc.camera, sc.render.engine = prev[0], prev[1]
sc.render.resolution_x, sc.render.resolution_y = prev[2], prev[3]
sc.render.filepath, sc.render.film_transparent = prev[4], prev[5]
for o in ocultos:
    o.hide_render = False
print("planta:", OUT, os.path.exists(OUT))
