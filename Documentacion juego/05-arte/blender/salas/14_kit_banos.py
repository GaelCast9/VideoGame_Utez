import bpy, bmesh, sys, importlib, math
p = r"C:\Users\oscar\Documents\Documentacion juego\05-arte\blender"
if p not in sys.path: sys.path.insert(0, p)
import tnlib; importlib.reload(tnlib)
from tnlib import *

# Piezas nuevas de la ronda 9: banos de alumnos, banos de docentes, bodega de
# limpieza, oficina de soporte y centro de computo del ala norte.
#
# Referencias del usuario (fotos de la UTEZ, 2026-09-23):
#   bano de alumnos desde el pasillo: puerta beige en marco negro, junto al pilar
#   cancel "Soporte y Sistemas" y las 4 puertas del fondo del ala
#   la puerta del bano, al lado de la escalera
#   centro de computo: mesas corridas con mamparas beige, monitores y sillas
#
# Mismo modulo que el resto del kit (2.00 m) salvo las puertas, que van en modulos
# de 1.00 m: asi caben las CUATRO del fondo del pasillo de soporte (3.62 m libres).

kit = coll("Kit_Piezas")
MOD, TILE, H, TH = 2.00, 0.50, 3.05, 0.14
MODP = 1.00                       # modulo de puerta
VANO_A, VANO_H = 0.86, 2.12       # hueco de la puerta (ancho, alto)
MURO, ZOCLO = "Mat_UTEZ_WallBeige", "Mat_UTEZ_Baseboard"

# ---------------------------------------------------------------- materiales

def azulejo_grid(m, sz=(0.20, 0.20), junta=0.004, loc=(-1500, 300)):
    """Rejilla de azulejo en el plano VERTICAL (mundo Y-Z) -> 1 en la junta."""
    g = wpos(m, (loc[0] - 250, loc[1]))
    sep = N(m, "ShaderNodeSeparateXYZ", (loc[0] - 80, loc[1]))
    L(m, g, "Position", sep, "Vector")
    out = []
    for i, (eje, s) in enumerate((("Y", sz[0]), ("Z", sz[1]))):
        d = N(m, "ShaderNodeMath", (loc[0] + 100, loc[1] - 200 * i)); d.operation = "MULTIPLY"
        d.inputs[1].default_value = 1.0 / s
        L(m, sep, eje, d, 0)
        fr = N(m, "ShaderNodeMath", (loc[0] + 250, loc[1] - 200 * i)); fr.operation = "FRACT"
        L(m, d, "Value", fr, 0)
        pp = N(m, "ShaderNodeMath", (loc[0] + 400, loc[1] - 200 * i)); pp.operation = "PINGPONG"
        pp.inputs[1].default_value = 0.5
        L(m, fr, "Value", pp, 0)
        th = N(m, "ShaderNodeMath", (loc[0] + 550, loc[1] - 200 * i)); th.operation = "LESS_THAN"
        th.inputs[1].default_value = junta / s
        L(m, pp, "Value", th, 0)
        out.append(th)
    mx = N(m, "ShaderNodeMath", (loc[0] + 700, loc[1])); mx.operation = "MAXIMUM"
    L(m, out[0], "Value", mx, 0)
    L(m, out[1], "Value", mx, 1)
    return mx


# azulejo blanco de 20 x 20 con junta gris clara (como el de las fotos)
m = mat("Mat_Aula_Azulejo", (0.80, 0.81, 0.80), rough=0.14, spec=0.62)
bsdf = m.node_tree.nodes["Principled BSDF"]
j = azulejo_grid(m)
# variacion pieza a pieza: cada azulejo tira un poco distinto
nz = noise(m, scale=26.0, detail=2.0, loc=(-1150, -250))
col = ramp(m, [(0.35, (0.735, 0.745, 0.735)), (0.65, (0.845, 0.85, 0.84))], (-950, -250))
L(m, nz, "Fac", col, "Fac")
mixc = N(m, "ShaderNodeMix", (-700, 0)); mixc.data_type = "RGBA"
mixc.inputs[7].default_value = (0.58, 0.585, 0.575, 1.0)     # junta
L(m, j, "Value", mixc, 0)
L(m, col, "Color", mixc, 6)
L(m, mixc, "Result", bsdf, "Base Color")
mixr = N(m, "ShaderNodeMix", (-700, -200)); mixr.data_type = "FLOAT"
mixr.inputs[2].default_value = 0.12                          # azulejo brillante
mixr.inputs[3].default_value = 0.72                          # junta mate
L(m, j, "Value", mixr, 0)
L(m, mixr, "Result", bsdf, "Roughness")
bp = bump(m, strength=0.28, distance=0.004, loc=(-450, -400))
inv = N(m, "ShaderNodeMath", (-620, -420)); inv.operation = "SUBTRACT"
inv.inputs[0].default_value = 1.0
L(m, j, "Value", inv, 1)
L(m, inv, "Value", bp, "Height")
L(m, bp, "Normal", bsdf, "Normal")

mat("Mat_Aula_Porcelana", (0.86, 0.865, 0.86), rough=0.08, spec=0.7)
mat("Mat_Aula_Cromo", (0.78, 0.79, 0.80), rough=0.13, metal=1.0)
mat("Mat_Aula_Espejo", (0.88, 0.90, 0.91), rough=0.02, metal=1.0)
# mampara y mampara de mesa: laminado beige/arena de las fotos
mm = mat("Mat_Aula_Mampara", (0.50, 0.45, 0.365), rough=0.52)
nz = noise(mm, scale=180.0, detail=3.0, loc=(-900, -300))
bpm = bump(mm, strength=0.10, distance=0.002, loc=(-600, -300))
L(mm, nz, "Fac", bpm, "Height")
L(mm, bpm, "Normal", mm.node_tree.nodes["Principled BSDF"], "Normal")

# ---------------------------------------------------------------- utilidades

def girar(faces, pivot, ang):
    """Gira las caras dadas alrededor del eje Z que pasa por pivot (x, y)."""
    ca, sa = math.cos(ang), math.sin(ang)
    for v in {v for f in faces for v in f.verts}:
        dx, dy = v.co.x - pivot[0], v.co.y - pivot[1]
        v.co.x = pivot[0] + dx * ca - dy * sa
        v.co.y = pivot[1] + dx * sa + dy * ca


def estirar(faces, centro, s):
    for v in {v for f in faces for v in f.verts}:
        v.co.x = centro[0] + (v.co.x - centro[0]) * s[0]
        v.co.y = centro[1] + (v.co.y - centro[1]) * s[1]
        v.co.z = centro[2] + (v.co.z - centro[2]) * s[2]


def manija(bm, x, y, z, mi, hacia=1.0):
    """Manija de palanca: roseta + palanca hacia -y."""
    cyl(bm, (x + hacia * 0.022, y, z), 0.028, 0.028, 0.044, mi, segs=12, axis="X")
    box(bm, (x + hacia * 0.048, y - 0.055, z), (0.024, 0.115, 0.022), mi, bev=0.008)


# ---------------------------------------------------------------- muros con puerta
# Modulo de 1.00 m con puerta de 0.86 x 2.12 en marco de aluminio negro y hoja
# beige (fotos del bano y del ala). Dos versiones: con la hoja abierta contra el
# muro (se puede pasar) y cerrada (las que solo se ven).

def muro_puerta(nombre, abierta):
    bm = bmesh.new()
    jamba = (MODP - VANO_A) / 2
    for s in (-1, 1):
        y = s * (MODP - jamba) / 2
        box(bm, (0, y, H / 2), (TH, jamba, H), 0)
        for sx in (-1, 1):
            box(bm, (sx * (TH / 2 - 0.008), y, 0.06), (0.018, jamba, 0.12), 3)
    box(bm, (0, 0, (VANO_H + H) / 2), (TH, VANO_A, H - VANO_H), 0)
    # marco
    for s in (-1, 1):
        box(bm, (0, s * (VANO_A / 2 + 0.025), VANO_H / 2), (TH + 0.024, 0.05, VANO_H), 1)
    box(bm, (0, 0, VANO_H + 0.025), (TH + 0.024, VANO_A + 0.10, 0.05), 1)
    # hoja
    hoja = box(bm, (0, 0, (VANO_H - 0.03) / 2), (0.045, VANO_A - 0.02, VANO_H - 0.03), 2)
    if abierta:
        # bisagra en -y; abre hacia +x (dentro de la sala) y queda casi contra el muro
        girar(hoja, (0.0, -(VANO_A - 0.02) / 2), math.radians(-96.0))
    else:
        manija(bm, 0.022, (VANO_A - 0.02) / 2 - 0.09, 1.02, 4)
        manija(bm, -0.022, (VANO_A - 0.02) / 2 - 0.09, 1.02, 4, hacia=-1.0)
    commit(nombre, bm, [MURO, "Mat_Aula_Marco", "Mat_Aula_Puerta", ZOCLO, "Mat_Aula_Metal"], kit)


muro_puerta("BK_WallPuerta", True)
muro_puerta("BK_WallPuertaCerrada", False)

# ---------------------------------------------------------------- azulejo
# Placa de azulejo de 2.00 x 1.85 que se pega a la cara de un muro (el zoclo de
# BK_Wall sobresale 1 cm y queda dentro). Origen en la cara: crece hacia +x.
bm = bmesh.new()
box(bm, (0.0125, 0, 0.925), (0.025, MOD, 1.85), 0)
box(bm, (0.0155, 0, 1.8625), (0.031, MOD, 0.025), 0)     # remate superior
commit("BK_WallAzulejo", bm, ["Mat_Aula_Azulejo"], kit)

# ---------------------------------------------------------------- inodoro
# Espalda en x = 0 (cara del muro), crece hacia +x, centrado en y.
bm = bmesh.new()
box(bm, (0.115, 0, 0.60), (0.23, 0.44, 0.36), 0, bev=0.02, segs=2)      # tanque
box(bm, (0.12, 0, 0.795), (0.25, 0.46, 0.03), 0, bev=0.008)             # tapa del tanque
cyl(bm, (0.10, 0.11, 0.813), 0.026, 0.026, 0.014, 1, segs=12)           # boton
box(bm, (0.28, 0, 0.16), (0.40, 0.20, 0.32), 0, bev=0.04, segs=2)       # pedestal
taza = cyl(bm, (0.42, 0, 0.345), 0.185, 0.155, 0.17, 0, segs=20)
estirar(taza, (0.42, 0, 0.345), (1.22, 1.0, 1.0))
borde = cyl(bm, (0.42, 0, 0.435), 0.195, 0.185, 0.025, 0, segs=20)
estirar(borde, (0.42, 0, 0.435), (1.22, 1.0, 1.0))
asiento = cyl(bm, (0.425, 0, 0.465), 0.19, 0.185, 0.035, 2, segs=20)    # tapa bajada
estirar(asiento, (0.425, 0, 0.465), (1.22, 1.0, 1.0))
commit("BK_Inodoro", bm, ["Mat_Aula_Porcelana", "Mat_Aula_Cromo", "Mat_Aula_Monitor"], kit)

# ---------------------------------------------------------------- mingitorio
bm = bmesh.new()
box(bm, (0.17, 0, 0.90), (0.34, 0.34, 0.56), 0, bev=0.06, segs=3)
box(bm, (0.21, 0, 1.165), (0.26, 0.30, 0.03), 0, bev=0.012)             # borde
box(bm, (0.14, 0, 1.05), (0.20, 0.24, 0.20), 2)                         # fondo en sombra
cyl(bm, (0.17, 0, 0.645), 0.045, 0.045, 0.012, 1, segs=12)              # coladera
cyl(bm, (0.06, 0, 1.30), 0.018, 0.018, 0.24, 1, segs=10)                # bajante
box(bm, (0.06, 0, 1.44), (0.075, 0.075, 0.10), 1, bev=0.012)            # fluxometro
commit("BK_Mingitorio", bm, ["Mat_Aula_Porcelana", "Mat_Aula_Cromo", "Mat_Aula_Monitor"], kit)

# ---------------------------------------------------------------- lavabo
# Cubierta de 2.00 m con dos ovalines empotrados. La cubierta se arma por tramos
# para dejar los dos huecos (no hay booleanas en el kit).
bm = bmesh.new()
X0C, X1C = 0.0, 0.55
ZC = 0.845                                        # centro de la losa (top 0.87)
HUECO = [(-0.70, -0.30), (0.30, 0.70)]
cortes = [(-MOD / 2, HUECO[0][0]), (HUECO[0][1], HUECO[1][0]), (HUECO[1][1], MOD / 2)]
for ya, yb in cortes:
    box(bm, ((X0C + X1C) / 2, (ya + yb) / 2, ZC), (X1C - X0C, yb - ya, 0.05), 0)
for ya, yb in HUECO:
    box(bm, (0.06, (ya + yb) / 2, ZC), (0.12, yb - ya, 0.05), 0)        # tira de atras
    box(bm, (0.50, (ya + yb) / 2, ZC), (0.10, yb - ya, 0.05), 0)        # tira de adelante
box(bm, (0.535, 0, 0.775), (0.03, MOD, 0.09), 0)                        # faldon
for y in (-0.85, 0.0, 0.85):
    box(bm, (0.26, y, 0.755), (0.44, 0.05, 0.10), 2)                    # mensulas
for y in (-0.5, 0.5):
    tazon = cyl(bm, (0.285, y, 0.795), 0.20, 0.155, 0.15, 1, segs=20)
    estirar(tazon, (0.285, y, 0.795), (1.0, 0.92, 1.0))
    cyl(bm, (0.285, y, 0.724), 0.035, 0.035, 0.012, 2, segs=12)         # coladera
    cyl(bm, (0.085, y, 0.945), 0.024, 0.022, 0.15, 2, segs=12)          # llave
    cyl(bm, (0.16, y, 1.005), 0.016, 0.016, 0.16, 2, segs=10, axis="X")
    box(bm, (0.085, y - 0.045, 1.02), (0.05, 0.09, 0.02), 2, bev=0.006)  # palanca
commit("BK_Lavabo", bm, ["Mat_Aula_Mostrador", "Mat_Aula_Porcelana", "Mat_Aula_Cromo"], kit)

# ---------------------------------------------------------------- espejo
# Pieza aparte (como los vidrios del cancel): en Unity lleva material espejo sin
# hornear, para que el reflection probe haga su trabajo.
bm = bmesh.new()
box(bm, (0.010, 0, 1.55), (0.020, 1.90, 1.00), 0)
for y in (-0.955, 0.955):
    box(bm, (0.012, y, 1.55), (0.028, 0.03, 1.06), 1)
for z in (1.035, 2.065):
    box(bm, (0.012, 0, z), (0.028, 1.96, 0.03), 1)
commit("BK_Espejo", bm, ["Mat_Aula_Espejo", "Mat_Aula_Marco"], kit)

# ---------------------------------------------------------------- mamparas de WC
# Panel lateral: origen en el muro del fondo, crece hacia +x, 1.50 de fondo.
bm = bmesh.new()
box(bm, (0.75, 0, 1.13), (1.50, 0.03, 1.90), 0)
box(bm, (1.505, 0, 1.13), (0.02, 0.045, 1.90), 1)
box(bm, (0.75, 0, 2.087), (1.50, 0.045, 0.02), 1)
for x in (0.28, 1.30):
    cyl(bm, (x, 0, 0.09), 0.018, 0.018, 0.18, 1, segs=8)
commit("BK_MamparaWC", bm, ["Mat_Aula_Mampara", "Mat_Aula_Cromo"], kit)

# Frente con puerta: plano en x = 0, 1.00 m de ancho. La hoja abre hacia +x.
bm = bmesh.new()
box(bm, (0.015, -0.31, 1.13), (0.03, 0.35, 1.90), 0)                    # tira fija
box(bm, (0.015, -0.31, 2.087), (0.045, 0.35, 0.02), 1)
hoja = box(bm, (0.015, 0.175, 1.155), (0.03, 0.62, 1.75), 0)
tope = box(bm, (0.015, 0.175, 2.045), (0.045, 0.62, 0.02), 1)
# OJO: nada de bisel en las piezas que se van a girar. bmesh.ops.bevel BORRA las
# caras originales y la lista que devuelve box() se queda con referencias muertas.
cerr = box(bm, (0.02, 0.455, 1.02), (0.05, 0.10, 0.03), 1)
girar(hoja + tope + cerr, (0.0, -0.135), math.radians(-42.0))
commit("BK_MamparaPuerta", bm, ["Mat_Aula_Mampara", "Mat_Aula_Cromo"], kit)

# ---------------------------------------------------------------- mampara de mesa
# Divisoria de los puestos del centro de computo. Origen en el PISO: el panel
# arranca en la cubierta de BK_Mesa (0.75).
bm = bmesh.new()
# 0.80 sobre la cubierta: en la foto las mamparas tapan el monitor del puesto de
# enfrente y lo que se ve desde la puerta es una fila de paneles beige.
box(bm, (0, 0, 1.15), (0.03, 1.20, 0.80), 0)
box(bm, (0, 0, 1.558), (0.045, 1.20, 0.02), 1)
commit("BK_MamparaMesa", bm, ["Mat_Aula_Mampara", "Mat_Aula_Cromo"], kit)

# ---------------------------------------------------------------- computadora
# Monitor + teclado + raton + gabinete. La pantalla mira a +x (el usuario esta
# en +x). Origen en el piso; la cubierta de la mesa esta a 0.75.
bm = bmesh.new()
box(bm, (-0.03, 0, 0.765), (0.20, 0.23, 0.028), 0, bev=0.006)           # base
box(bm, (-0.04, 0, 0.845), (0.05, 0.07, 0.16), 0)                       # cuello
box(bm, (-0.035, 0, 1.075), (0.045, 0.52, 0.31), 0, bev=0.006)          # monitor
box(bm, (-0.009, 0, 1.078), (0.006, 0.478, 0.272), 1)                   # pantalla
box(bm, (0.19, 0, 0.766), (0.155, 0.44, 0.024), 0, bev=0.005)           # teclado
box(bm, (0.19, 0.30, 0.772), (0.105, 0.062, 0.034), 0, bev=0.014, segs=2)
box(bm, (-0.24, 0.20, 0.205), (0.42, 0.185, 0.41), 2, bev=0.008)        # gabinete
box(bm, (-0.035, 0.20, 0.30), (0.012, 0.13, 0.10), 1)                   # frente
commit("BK_PC", bm, ["Mat_Aula_Monitor", "Mat_Aula_Pantalla", "Mat_Aula_Metal"], kit)

# ---------------------------------------------------------------- estante y cubeta
bm = bmesh.new()
for sx in (-1, 1):
    for sy in (-1, 1):
        box(bm, (sx * 0.185, sy * 0.435, 0.90), (0.03, 0.03, 1.80), 0)
for z in (0.14, 0.62, 1.10, 1.58):
    box(bm, (0, 0, z), (0.40, 0.90, 0.022), 0)
commit("BK_Estante", bm, ["Mat_Aula_Metal"], kit)

bm = bmesh.new()
cyl(bm, (0, 0, 0.16), 0.155, 0.125, 0.32, 0, segs=16)
cyl(bm, (0, 0, 0.322), 0.163, 0.158, 0.02, 0, segs=16)
box(bm, (0, 0, 0.34), (0.02, 0.30, 0.02), 1)                            # asa
commit("BK_Cubeta", bm, ["Mat_Aula_Bote", "Mat_Aula_Metal"], kit)

# ---------------------------------------------------------------- secador de manos
bm = bmesh.new()
box(bm, (0.085, 0, 1.18), (0.17, 0.26, 0.30), 0, bev=0.035, segs=3)
box(bm, (0.16, 0, 1.055), (0.05, 0.10, 0.03), 0, bev=0.01)
commit("BK_Secador", bm, ["Mat_Aula_Metal"], kit)

NUEVAS = ["BK_WallPuerta", "BK_WallPuertaCerrada", "BK_WallAzulejo", "BK_Inodoro",
          "BK_Mingitorio", "BK_Lavabo", "BK_Espejo", "BK_MamparaWC", "BK_MamparaPuerta",
          "BK_MamparaMesa", "BK_PC", "BK_Estante", "BK_Cubeta", "BK_Secador"]
for n in NUEVAS:
    o = bpy.data.objects[n]
    o.location = (40.0, 0.0, 0.0)
    o.hide_render = True
    print("  %-22s %5d polys  %.2f x %.2f x %.2f m"
          % (n, len(o.data.polygons), o.dimensions.x, o.dimensions.y, o.dimensions.z))
print("kit de banos y soporte: %d piezas nuevas" % len(NUEVAS))
bpy.ops.wm.save_mainfile()
