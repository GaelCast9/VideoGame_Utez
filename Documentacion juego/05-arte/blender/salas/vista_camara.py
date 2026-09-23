import bpy, math, os
from mathutils import Vector

# Vista en perspectiva desde un punto a otro, para revisar interiores sin abrir
# Blender. Se le pasan POS, MIRA y SALIDA antes de ejecutarlo (execute_code).
POS = globals().get("POS", (0.0, -26.3, 1.65))
MIRA = globals().get("MIRA", (0.0, -36.8, 1.55))
SALIDA = globals().get("SALIDA", r"C:\Users\oscar\AppData\Local\Temp\claude\C--Users-oscar-Documents-GitHub-TurnoNocturnoUTEZ\8711dc34-6a42-4c83-b9f0-25c37ad3f0d2\scratchpad\vista.png")
LENTE = globals().get("LENTE", 24.0)
ANCHO, ALTO = globals().get("ANCHO", 1280), globals().get("ALTO", 720)

sc = bpy.context.scene
cd = bpy.data.cameras.get("CamVista") or bpy.data.cameras.new("CamVista")
cd.type = "PERSP"
cd.lens = LENTE
cam = bpy.data.objects.get("CamVista")
if cam is None:
    cam = bpy.data.objects.new("CamVista", cd)
    sc.collection.objects.link(cam)
cam.data = cd
cam.location = POS
d = Vector(MIRA) - Vector(POS)
cam.rotation_euler = d.to_track_quat("-Z", "Y").to_euler()

ref = bpy.data.collections.get("Referencia_Pasillo")
ocultos = []
if ref:
    for o in ref.objects:
        if not o.hide_render:
            o.hide_render = True
            ocultos.append(o)

prev = (sc.camera, sc.render.engine, sc.render.resolution_x, sc.render.resolution_y,
        sc.render.filepath)
sc.camera = cam
sc.render.engine = "BLENDER_WORKBENCH"
sc.display.shading.light = "STUDIO"
sc.display.shading.color_type = "MATERIAL"
sc.display.shading.show_shadows = True
sc.display.shading.show_cavity = True
sc.render.resolution_x, sc.render.resolution_y = ANCHO, ALTO
sc.render.resolution_percentage = 100
sc.render.filepath = SALIDA
bpy.ops.render.render(write_still=True)

sc.camera, sc.render.engine = prev[0], prev[1]
sc.render.resolution_x, sc.render.resolution_y = prev[2], prev[3]
sc.render.filepath = prev[4]
for o in ocultos:
    o.hide_render = False
print("vista:", SALIDA, os.path.exists(SALIDA))
