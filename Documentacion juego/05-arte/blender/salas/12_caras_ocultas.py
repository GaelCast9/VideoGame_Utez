import bpy, bmesh

# Caras que NUNCA se ven, fuera: el horneado reparte la textura por area, y la cara
# de abajo del piso (o la de arriba del plafon) se llevaba la MITAD del atlas.
# Con esto la loseta sube de ~480 a ~950 px/m, que es lo que tiene el pasillo.
# Se edita la malla en su sitio (from_mesh/to_mesh): las instancias no se orfanan.
# Despues hay que hornear otra vez BK_Floor y BK_Ceil.
REGLAS = {
    "BK_Floor": lambda n: n.z < -0.9,   # cara inferior de la losa
    "BK_Ceil":  lambda n: n.z > 0.9,    # cara superior de la losa y de las T
}
for nombre, fuera in REGLAS.items():
    me = bpy.data.objects[nombre].data
    bm = bmesh.new()
    bm.from_mesh(me)
    antes = len(bm.faces)
    borrar = [f for f in bm.faces if fuera(f.normal)]
    bmesh.ops.delete(bm, geom=borrar, context="FACES_ONLY")
    bm.to_mesh(me)
    bm.free()
    me.update()
    print(f"{nombre}: {antes} -> {len(me.polygons)} caras")
bpy.ops.wm.save_mainfile()
