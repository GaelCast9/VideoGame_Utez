import bpy, sys, importlib
p = r"C:\Users\oscar\Documents\Documentacion juego\05-arte\blender"
if p not in sys.path: sys.path.insert(0, p)
import tnlib; importlib.reload(tnlib)
from tnlib import *

# ACABADOS DEL PASILLO en aulas, lab y bloque central (2026-09-16).
#
# El usuario comparo en Unity: el piso, el plafon y los muros del pasillo se ven
# mucho mas detallados que los de las aulas. Aqui se traen los MISMOS materiales
# procedurales del kit del pasillo (TN_UTEZ_KitModular_Claude.blend) y se ponen
# en las piezas del kit de aulas, sin tocar su geometria (asi no se orfanan
# instancias). Despues hay que HORNEAR otra vez esas piezas, y a mas resolucion:
# la loseta del pasillo esta horneada a ~1000 px/m y BK_Floor lo estaba a 256.
#
# Dos diferencias con el pasillo, a proposito:
#  - el pasillo arma el piso con losetas sueltas de 0.49 y una junta debajo; aqui
#    cada pieza es una losa de 2 x 2 y la junta se dibuja con la misma rejilla
#    procedural de 0.50 (tiles()), con su color, rugosidad y hundido;
#  - la variacion por loseta del pasillo sale de Object Info > Random, que en una
#    losa de 16 losetas da UN valor. Se cambia por ruido blanco sobre la celda de
#    0.50, asi cada loseta tiene su tono (el pasillo la perdio al hornear).

KIT = r"C:\Users\oscar\Documents\Documentacion juego\05-arte\blender\TN_UTEZ_KitModular_Claude.blend"
TRAER = ["Mat_UTEZ_FloorTile", "Mat_UTEZ_Grout", "Mat_UTEZ_CeilingTile",
         "Mat_UTEZ_CeilingGrid", "Mat_UTEZ_WallBeige", "Mat_UTEZ_Baseboard"]
faltan = [n for n in TRAER if n not in bpy.data.materials]
if faltan:
    with bpy.data.libraries.load(KIT, link=False) as (src, dst):
        dst.materials = [n for n in src.materials if n in faltan]
for n in TRAER:
    assert n in bpy.data.materials, f"no se pudo traer {n}"

def sock(nodo, ident, salida=False):
    col = nodo.outputs if salida else nodo.inputs
    for s in col:
        if s.identifier == ident:
            return s
    raise KeyError(f"{nodo.name}: no hay socket {ident}")

def por_celda(m, nodo_destino, entrada, lo, hi, loc=(-1500, -400)):
    """Ruido blanco sobre la celda de 0.50 m -> [lo, hi]. Sustituye a Object Info > Random."""
    nt = m.node_tree
    g = wpos(m, (loc[0] - 400, loc[1]))
    esc = N(m, "ShaderNodeVectorMath", (loc[0] - 220, loc[1]))
    esc.operation = "MULTIPLY"
    esc.inputs[1].default_value = (2.0, 2.0, 2.0)
    L(m, g, "Position", esc, 0)
    fl = N(m, "ShaderNodeVectorMath", (loc[0] - 60, loc[1]))
    fl.operation = "FLOOR"
    L(m, esc, "Vector", fl, 0)
    wn = N(m, "ShaderNodeTexWhiteNoise", (loc[0] + 100, loc[1]))
    wn.noise_dimensions = "3D"
    L(m, fl, "Vector", wn, "Vector")
    mr = N(m, "ShaderNodeMapRange", (loc[0] + 260, loc[1]))
    mr.inputs["To Min"].default_value = lo
    mr.inputs["To Max"].default_value = hi
    nt.links.new(sock(wn, "Value", True), mr.inputs["Value"])
    for l in list(nt.links):
        if l.to_node == nodo_destino and l.to_socket == entrada:
            nt.links.remove(l)
    nt.links.new(mr.outputs["Result"], entrada)
    for n in [n for n in nt.nodes if n.type == "OBJECT_INFO"]:
        nt.nodes.remove(n)
    return mr

def copia(origen, nombre):
    viejo = bpy.data.materials.get(nombre)
    if viejo is not None:
        bpy.data.materials.remove(viejo)
    m = bpy.data.materials[origen].copy()
    m.name = nombre
    return m

# ---------------------------------------------------------------- PISO
m = copia("Mat_UTEZ_FloorTile", "Mat_Aula_PisoPasillo")
nt = m.node_tree
bsdf = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED")
rng = nt.nodes["Map Range"]              # Random -> 0.96..1.035 en el original
por_celda(m, rng, rng.inputs["Value"], 0.0, 1.0)

junta = tiles(m, size=(0.5, 0.5), junta=0.005, loc=(-900, -700))   # 1 = junta (1 cm)
color_loseta = nt.nodes["Vector Math"].outputs["Vector"]
mix = N(m, "ShaderNodeMix", (-150, 250))
mix.data_type = "RGBA"
nt.links.new(junta.outputs["Value"], sock(mix, "Factor_Float"))
nt.links.new(color_loseta, sock(mix, "A_Color"))
sock(mix, "B_Color").default_value = (0.255, 0.245, 0.23, 1.0)   # Mat_UTEZ_Grout
nt.links.new(sock(mix, "Result_Color", True), bsdf.inputs["Base Color"])

rug = N(m, "ShaderNodeMix", (-150, 0))
rug.data_type = "FLOAT"
nt.links.new(junta.outputs["Value"], sock(rug, "Factor_Float"))
nt.links.new(nt.nodes["Map Range.001"].outputs["Result"], sock(rug, "A_Float"))
sock(rug, "B_Float").default_value = 0.88
nt.links.new(sock(rug, "Result_Float", True), bsdf.inputs["Roughness"])

inv = N(m, "ShaderNodeMath", (-150, -250))
inv.operation = "SUBTRACT"
inv.inputs[0].default_value = 1.0
nt.links.new(junta.outputs["Value"], inv.inputs[1])
b2 = N(m, "ShaderNodeBump", (60, -250))
b2.inputs["Strength"].default_value = 0.8
b2.inputs["Distance"].default_value = 0.003
nt.links.new(inv.outputs["Value"], b2.inputs["Height"])
nt.links.new(nt.nodes["Bump"].outputs["Normal"], b2.inputs["Normal"])
nt.links.new(b2.outputs["Normal"], bsdf.inputs["Normal"])

# ---------------------------------------------------------------- PLAFON
m = copia("Mat_UTEZ_CeilingTile", "Mat_Aula_PlafonPasillo")
rng = m.node_tree.nodes["Map Range"]     # Random -> 0.88..1.04
por_celda(m, rng, rng.inputs["Value"], 0.0, 1.0)

# ---------------------------------------------------------------- en las piezas
# Solo se cambian RANURAS (me.materials[i] = ...): la geometria y las instancias
# no se tocan. Nunca materials.clear() sobre una malla asignada.
CAMBIOS = {
    "Mat_Aula_Piso":     "Mat_Aula_PisoPasillo",
    "Mat_Aula_Plafon":   "Mat_Aula_PlafonPasillo",
    "Mat_Aula_RejillaT": "Mat_UTEZ_CeilingGrid",
    "Mat_Aula_Muro":     "Mat_UTEZ_WallBeige",
    "Mat_Aula_Zoclo":    "Mat_UTEZ_Baseboard",
}
# en la escalera y las gradas el zoclo es la NARIZ del escalon: se queda
PIEZAS = {
    "BK_Floor":     None,
    "BK_Ceil":      None,
    "BK_Wall":      None,
    "BK_WallWin":   None,
    "BK_WallVino":  None,
    "BK_Faja":      None,
    "BK_EscaleraU": {"Mat_Aula_Piso"},
    "BK_GradasLab": {"Mat_Aula_Piso"},
}
for nombre, solo_estos in PIEZAS.items():
    ob = bpy.data.objects.get(nombre)
    if ob is None:
        print("  (no existe)", nombre); continue
    me = ob.data
    antes = [s.name if s else None for s in me.materials]
    for i, mt in enumerate(me.materials):
        if mt is None or mt.name not in CAMBIOS:
            continue
        if solo_estos is not None and mt.name not in solo_estos:
            continue
        me.materials[i] = bpy.data.materials[CAMBIOS[mt.name]]
    print(f"  {nombre:14s} {antes} -> {[s.name for s in me.materials]}")

bpy.ops.wm.save_mainfile()
