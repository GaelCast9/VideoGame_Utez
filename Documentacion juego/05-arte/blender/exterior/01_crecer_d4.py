"""
Crece el exterior de Docencia 4 para que le quepa el interior (2026-09-16).

Se corre SIN interfaz sobre TN_UTEZ_Docencia4_Exterior.blend:
    blender -b TN_UTEZ_Docencia4_Exterior.blend --python 01_crecer_d4.py

Por que: el interior (TN_UTEZ_Aulas.blend) mide 20 m de fondo y su ala de aulas
35.5 m, con el bloque de acceso a un lado. El exterior media 14 m de fondo y solo
5 crujias (17.5 m) del lado del letrero. El usuario eligio CRECER el exterior.

    fondo      14 m -> 21 m     (la fachada trasera se va 7 m hacia -X)
    lado sur   5 -> 11 crujias  (el testero sur pasa de y = -17.5 a y = -38.5)

Todo lo que habia al sur del testero (andador, jardin en terrazas, muros de piedra,
rampa, escaleras, palmas, punto de reunion, cajones) se RECORRE 21 m al sur, asi que
el edificio sigue dando al mismo jardin. Lo que cruza la linea de corte (terreno,
pasto y andador del frente, muros de piedra del frente) se ESTIRA. La franja del
frente (setos, topiarios, arboles, farolas) se continua copiando su propio patron.

Encaje con el interior (para la 7.7.2): ext = giro 180 (int) + (-10.3255, -20.0).
  - cara exterior del muro de fachada del interior -> x = -0.35 (cara interior de la
    bahia del frente)
  - fondo del bloque central (x = 10.3045 int) -> x = -20.63; cara interior de la
    bahia trasera en x = -21.0 + 0.35 = -20.65
  - remate del pasillo (y = 17.78 int) -> y = -37.78; cara interior del testero sur
    en y = -38.5 + 0.42 = -38.08
  - acceso principal (y = -21.75 int) -> y = 1.75, el centro de la bahia de acceso
  - eje del pasillo (x = 0 int) -> x = -10.33: ahi va el acceso lateral
"""
import bpy, math
from mathutils import Vector

D = bpy.data
sc = bpy.context.scene
if sc.get("d4_crecido"):
    raise SystemExit("[crecer] este archivo ya esta crecido; no se vuelve a aplicar")

EDI = D.collections["Edificio_Ensamblado"]
ENV = D.collections["Entorno"]

MOD = 3.5
FONDO_VIEJO, FONDO = 14.0, 21.0
SUR_VIEJO, SUR = -17.5, -38.5
DX = -(FONDO - FONDO_VIEJO)       # -7.0
DY = SUR - SUR_VIEJO              # -21.0
YCUT = -17.9                      # linea de corte, justo al sur del testero viejo
X_PASILLO = -10.3255              # eje del pasillo interior en coordenadas del exterior

def bb(o):
    pts = [o.matrix_world @ Vector(c) for c in o.bound_box]
    return (min(p.x for p in pts), max(p.x for p in pts),
            min(p.y for p in pts), max(p.y for p in pts))

def nuevo(nombre, malla, loc, rotz, col):
    o = D.objects.new(nombre, malla)
    o.location = loc
    o.rotation_euler = (0.0, 0.0, rotz)
    col.objects.link(o)
    return o

def estirar(o, eje, corte, delta, menor=True):
    """Mueve delta los vertices (en mundo) que quedan del lado 'menor' del corte."""
    mw, inv = o.matrix_world, o.matrix_world.inverted()
    n = 0
    for v in o.data.vertices:
        w = mw @ v.co
        val = w.x if eje == "x" else w.y
        if (val < corte) if menor else (val > corte):
            if eje == "x": w.x += delta
            else:          w.y += delta
            v.co = inv @ w
            n += 1
    o.data.update()
    return n

# =============================================================== EDIFICIO
# fachada trasera y sus reflectores, 7 m atras
for o in EDI.objects:
    if o.name.startswith(("Fach_B_", "Flood_B_")):
        o.location.x += DX

# 6 crujias nuevas al sur, frente (A) y trasera (B)
BAY = D.meshes["Mesh_D4_Bay"]
BLIND = D.meshes["Mesh_D4_BayBlind"]
FLOOD = D.meshes["Mesh_D4_Floodlight"]
nuevas_y = [SUR_VIEJO - MOD / 2 - MOD * k for k in range(6)]        # -19.25 .. -36.75
for k, y in enumerate(nuevas_y):
    nuevo(f"Fach_A_S{k}", BAY, (0.0, y, 0.0), 0.0, EDI)
    # la trasera sigue su ritmo ciega, abierta, abierta (B_09 en -15.75 es ciega)
    nuevo(f"Fach_B_S{k}", BLIND if k % 3 == 2 else BAY, (-FONDO, y, 0.0), math.pi, EDI)
    nuevo(f"Flood_A_S{k}", FLOOD, (0.12, SUR_VIEJO - MOD * (k + 1), 7.30), 0.0, EDI)
    nuevo(f"Flood_B_S{k}", FLOOD, (-FONDO - 0.12, y, 7.30), math.pi, EDI)

# testeros y azotea: son cajas que abarcan todo el ancho -> se ensanchan moviendo
# sus vertices extremos (la parte central del testero norte no se toca)
for nombre in ("Mesh_D4_EndWall", "Mesh_D4_RearWall"):
    me = D.meshes[nombre]
    for v in me.vertices:
        if abs(v.co.x) > 6.9:
            v.co.x += math.copysign(-DX / 2, v.co.x)
    me.update()
D.objects["Testero_S"].location = (-FONDO / 2, SUR, 0.0)
D.objects["Testero_N"].location.x = -FONDO / 2
techo = D.meshes["Mesh_D4_Roof"]
for v in techo.vertices:
    if v.co.x < -1.0: v.co.x += DX
    if v.co.y < -1.0: v.co.y += DY
techo.update()

# acceso lateral al eje del pasillo; 0.30 m hacia afuera para no meterse en el remate
D.objects["AccesoLateral"].location = (X_PASILLO, SUR - 0.30, 0.0)
D.objects["Letrero_Docencia4"].location.y += DY

# =============================================================== ENTORNO
LARGOS = {"Terreno", "Pasto_A", "Andador", "Pasto_B", "MuroPiedra_A0", "MuroPiedra_B"}
movidos, estirados, cruzan = [], [], []
cajas = {o.name: bb(o) for o in ENV.objects if o.type == "MESH"}

# 1) franja del frente: se copia su patron ANTES de mover nada
ventana = []
for o in ENV.objects:
    if o.type != "MESH" or o.name in LARGOS or o.name == "Apron_Acceso":
        continue
    x0, x1, y0, y1 = cajas[o.name]
    cx, cy = (x0 + x1) / 2, (y0 + y1) / 2
    if cx > 0.2 and YCUT <= cy < YCUT - DY and (y1 - y0) < 6.0:
        ventana.append(o)
for o in ventana:
    c = o.copy()                       # comparte la malla
    c.name = o.name + "_S"
    c.location.y += DY
    ENV.objects.link(c)

# 2) todo lo que queda al sur del corte se recorre; lo largo que lo cruza se estira
for o in list(ENV.objects):
    if o.type != "MESH" or o.name.endswith("_S"):
        continue
    x0, x1, y0, y1 = cajas[o.name]
    if o.name in LARGOS:
        estirar(o, "y", YCUT, DY); estirados.append(o.name)
    elif y1 < YCUT:
        o.location.y += DY; movidos.append(o.name)
    elif y0 < YCUT:
        cruzan.append(o.name)

bpy.context.view_layer.update()       # matrix_world al dia antes de estirar en X

# 3) el andador del testero y los muros de las terrazas llegan hasta la nueva esquina
for nombre, corte in (("Andador_Frente", -15.9), ("MuroJ_A_0", -20.9), ("MuroJ_B_0", -20.9)):
    estirar(D.objects[nombre], "x", corte, DX); estirados.append(nombre)

# 4) atras: la palma que ya se metia en el edificio se va detras de la fachada nueva
D.objects["PalmaX_4"].location.x = -FONDO - 3.5
# 5) andador del estacionamiento (norte) hasta la esquina nueva, con sus topiarios
estirar(D.objects["Anden_Lote"], "x", -13.9, DX); estirados.append("Anden_Lote")
base = D.objects["Topiario_Lote_0"]
for k, x in enumerate((-15.4, -18.5)):
    t = base.copy(); t.name = f"Topiario_Lote_N{k}"
    t.location.x = x
    ENV.objects.link(t)

sc["d4_crecido"] = True
print(f"[crecer] fondo {FONDO_VIEJO} -> {FONDO} m, testero sur {SUR_VIEJO} -> {SUR}")
print(f"[crecer] entorno: {len(movidos)} recorridos, {len(estirados)} estirados, "
      f"{len(ventana)} copiados al frente")
print(f"[crecer] cruzan el corte y se dejaron: {cruzan}")
bpy.ops.wm.save_mainfile()
