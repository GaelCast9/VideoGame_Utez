import bpy, bmesh, sys, importlib, math
p = r"C:\Users\oscar\Documents\Documentacion juego\05-arte\blender\props"
if p not in sys.path: sys.path.insert(0, p)
import proplib; importlib.reload(proplib)
from proplib import *

# Dos casilleros para el escondite (HideSpot):
#  - BK_LockerNormal: el que el monstruo SI revisa. Lamina azul grisacea, rejillas
#    arriba y abajo, jaladera y placa con numero (ref. del usuario: fila de lockers
#    oscuros con persianas).
#  - BK_LockerSellado: el que el monstruo NO puede abrir. Verde olivo muy oxidado,
#    remaches, "LOCKER 114 / NO ESCONDERSE - RESTRICCION DE EQUIPO" en esténcil,
#    pasador con candado y un trapo atorado en la rejilla (ref. "LOCKER 114").
#
# Medidas del escondite que ya usa el juego (Locker_HideSpot): 0.72 de ancho,
# 2.20 de alto, puerta al frente. En Unity el jugador escondido queda con la camara
# a 1.35 m y 5 cm detras del centro: la rejilla de la puerta a esa altura es de
# lamas inclinadas REALES (se ve hacia afuera entre ellas).
# Frente = -Y de Blender. Origen en el piso, al centro.

abrir()
R90 = math.radians(90)

W, H = 0.72, 2.20
YF, YB = -0.302, 0.31          # cara interior de la puerta / cara exterior del fondo
ESP = 0.012                    # lamina
TP = 0.018                     # grosor de la puerta
ZP0, ZP1 = 0.115, 2.165        # alto de la puerta
VX, VZ0, VZ1 = 0.20, 1.24, 1.50   # hueco de la rejilla de vision (medio ancho, alto)

# interior para asignar el material oscuro a las caras que miran hacia adentro
INT = ((-W / 2 + ESP, W / 2 - ESP), (YF, YB - ESP), (0.10 + ESP, H - 0.02 - ESP))


def dentro(p):
    return all(a < p[i] < b for i, (a, b) in enumerate(INT))


def cuerpo(bm, MI_PINT, MI_MET):
    zc, hz = (0.10 + H - 0.02) / 2, (H - 0.02) - 0.10
    yc, dy = (YF + YB) / 2, YB - YF
    box(bm, (-W / 2 + ESP / 2, yc, zc), (ESP, dy, hz), MI_PINT)
    box(bm, (W / 2 - ESP / 2, yc, zc), (ESP, dy, hz), MI_PINT)
    box(bm, (0, YB - ESP / 2, zc), (W - 2 * ESP, ESP, hz), MI_PINT)
    box(bm, (0, yc, 0.10 + ESP / 2), (W - 2 * ESP, dy, ESP), MI_PINT)
    box(bm, (0, yc, H - 0.02 - ESP / 2), (W - 2 * ESP, dy, ESP), MI_PINT)
    # tapa con vuelo y zoclo
    box(bm, (0, yc - 0.01, H - 0.01), (W + 0.016, dy + 0.035, 0.02), MI_PINT, bev=0.003)
    box(bm, (0, yc, 0.105), (W + 0.004, dy + 0.004, 0.03), MI_PINT)
    # patas
    for sx in (-1, 1):
        for sy in (-1, 1):
            box(bm, (sx * (W / 2 - 0.035), yc + sy * (dy / 2 - 0.04), 0.045), (0.035, 0.035, 0.09),
                MI_MET)
    # entrepano y gancho
    box(bm, (0, yc + 0.02, 1.96), (W - 2 * ESP - 0.004, dy - 0.05, 0.01), MI_PINT)
    tubo(bm, [(0, YB - ESP, 1.78), (0, YB - 0.06, 1.78), (0, YB - 0.075, 1.81)], 0.005, 6, MI_MET)


def persiana(bm, yf, z, ancho, MI_PINT, MI_HUECO):
    """Lama estampada: placa inclinada que sale de la puerta y la ranura oscura detras."""
    caja_rot(bm, (0, yf - 0.004, z), (ancho, 0.016, 0.0035), (math.radians(35), 0, 0), MI_PINT)
    box(bm, (0, yf + 0.0004, z - 0.003), (ancho - 0.004, 0.001, 0.008), MI_HUECO)


def puerta(bm, MI_PINT, MI_MET, MI_HUECO, rejillas=True):
    y = YF - TP / 2
    wx = W - 0.028
    # sin bisel: las tres piezas de la puerta tienen que verse como UNA lamina
    box(bm, (0, y, (ZP0 + VZ0) / 2), (wx, TP, VZ0 - ZP0), MI_PINT)
    box(bm, (0, y, (VZ1 + ZP1) / 2), (wx, TP, ZP1 - VZ1), MI_PINT)
    lado = (wx / 2 - VX)
    for s in (-1, 1):
        box(bm, (s * (VX + lado / 2), y, (VZ0 + VZ1) / 2), (lado, TP, VZ1 - VZ0), MI_PINT)
    # lamas de vision: inclinadas 40 grados, el canto de afuera mas bajo
    for k in range(5):
        caja_rot(bm, (0, y, VZ0 + 0.025 + 0.05 * k), (2 * VX, 0.036, 0.0025),
                 (math.radians(40), 0, 0), MI_PINT)
    # marco del hueco (pestana doblada)
    yf = YF - TP
    for z in (VZ0, VZ1):
        box(bm, (0, yf - 0.002, z), (2 * VX + 0.02, 0.004, 0.012), MI_PINT)
    for s in (-1, 1):
        box(bm, (s * VX, yf - 0.002, (VZ0 + VZ1) / 2), (0.012, 0.004, VZ1 - VZ0 + 0.012), MI_PINT)
    if rejillas:
        # persianas estampadas (no se ve a traves): arriba y abajo
        for z0 in (1.86, 0.26):
            for k in range(6):
                persiana(bm, yf, z0 + 0.038 * k, 0.30, MI_PINT, MI_HUECO)
    # bisagras
    for z in (0.40, 1.14, 1.88):
        tnlib.cyl(bm, (-W / 2 + 0.006, YF - TP - 0.004, z), 0.0075, 0.0075, 0.07, MI_MET, segs=10)
    return yf


def interior(bm, MI_INT):
    bm.normal_update()
    bm.faces.ensure_lookup_table()
    for f in bm.faces:
        c = f.calc_center_median()
        if dentro(c + f.normal * 0.004):
            f.material_index = MI_INT


# ---------------------------------------------------------------- materiales
# (cada uno se crea UNA vez: nuevo_mat borra el anterior del mismo nombre y dejaria
# sin material a la pieza que ya lo usaba)
HUECO = m_color("Mat_Prop_Hueco", (0.012, 0.012, 0.014), rugos=0.95, ruido=0.0)
INTERIOR = m_pintura("Mat_Prop_LockerInterior", (0.035, 0.04, 0.05), oxido=0.25, desgaste=0.0,
                     suciedad=0.8, escala=5.0)

# ---------------------------------------------------------------- normal
MATS_N = [
    m_pintura("Mat_Prop_LockerAzul", (0.125, 0.145, 0.18), oxido=0.30, desgaste=0.6,
              suciedad=0.7, escala=4.0, alto_suciedad=0.55, oxido_abajo=0.55),
    m_metal("Mat_Prop_Herraje", (0.48, 0.48, 0.50), rugos=0.4, oxido=0.35),
    HUECO,
    m_color("Mat_Prop_TextoNegro", (0.03, 0.03, 0.03), rugos=0.7, ruido=0.2),
    INTERIOR,
]
bm = bmesh.new()
cuerpo(bm, 0, 1)
yf = puerta(bm, 0, 1, 2)
# jaladera, cerradura y placa
X_J = 0.25
box(bm, (X_J, yf - 0.002, 1.02), (0.036, 0.004, 0.15), 1, bev=0.0015)
box(bm, (X_J, yf - 0.014, 1.00), (0.02, 0.022, 0.10), 1, bev=0.004)
tnlib.cyl(bm, (X_J, yf - 0.006, 1.115), 0.0085, 0.0085, 0.008, 1, segs=12, axis="Y")
box(bm, (X_J, yf - 0.0102, 1.115), (0.0022, 0.001, 0.009), 2)
box(bm, (0, yf - 0.0015, 2.07), (0.095, 0.003, 0.048), 1, bev=0.001)
texto(bm, "27", 0.024, en_cara((0, yf - 0.0032, 2.058), (1, 0, 0), (0, 0, 1), (0, -1, 0)), 3,
      fuente_ttf="arialbd.ttf")
interior(bm, 4)
ob = publicar("LockerNormal", bm, [m.name for m in MATS_N], x=0.0, calcas={3: (0, -1, 0)})
print(resumen(ob))

# ---------------------------------------------------------------- sellado
MATS_S = [
    m_pintura("Mat_Prop_LockerVerde", (0.21, 0.26, 0.15), oxido=1.0, desgaste=1.0,
              suciedad=0.75, escala=3.2, abolladuras=0.6, alto_suciedad=0.6, oxido_abajo=1.0),
    m_metal("Mat_Prop_HerrajeOxido", (0.40, 0.38, 0.36), rugos=0.55, oxido=0.75),
    HUECO,
    m_color("Mat_Prop_Estencil", (0.66, 0.63, 0.52), rugos=0.8, ruido=0.45, escala=25.0),
    INTERIOR,
    m_tela("Mat_Prop_Trapo", (0.46, 0.41, 0.27)),
]
bm = bmesh.new()
cuerpo(bm, 0, 1)
yf = puerta(bm, 0, 1, 2, rejillas=False)
# remaches alrededor de la puerta y en los costados
for z in [0.16 + 0.25 * k for k in range(9)]:
    for s in (-1, 1):
        remache(bm, (s * 0.328, yf, z), (0, -1, 0), r=0.0065, alto=0.0035, mi=1)
        remache(bm, (s * W / 2, YF + 0.03, z), (s, 0, 0), r=0.006, alto=0.003, mi=1)
for x in [-0.24 + 0.16 * k for k in range(4)]:
    for z in (0.14, 2.14):
        remache(bm, (x, yf, z), (0, -1, 0), r=0.0065, alto=0.0035, mi=1)


def Mf(x, z):
    return en_cara((x, yf - 0.0006, z), (1, 0, 0), (0, 0, 1), (0, -1, 0))


# esténcil
texto(bm, "LOCKER", 0.058, Mf(0, 1.74), 3, fuente_ttf="STENCIL.TTF", ancho_max=0.42)
texto(bm, "114", 0.10, Mf(0, 1.58), 3, fuente_ttf="STENCIL.TTF")
texto(bm, "NO ESCONDERSE", 0.034, Mf(-0.03, 0.98), 3, fuente_ttf="STENCIL.TTF", ancho_max=0.50)
texto(bm, "- RESTRICCIÓN", 0.028, Mf(-0.05, 0.925), 3, fuente_ttf="STENCIL.TTF", ancho_max=0.40)
texto(bm, "DE EQUIPO", 0.028, Mf(-0.05, 0.875), 3, fuente_ttf="STENCIL.TTF", ancho_max=0.30)
# pasador con candado (lado derecho) y jaladera de barra
XH, ZH = 0.21, 1.20
box(bm, (XH, yf - 0.002, ZH), (0.05, 0.004, 0.07), 1, bev=0.0015)          # placa en la puerta
box(bm, (XH + 0.085, yf - 0.009, ZH), (0.19, 0.008, 0.034), 1, bev=0.002)    # pasador
tnlib.cyl(bm, (XH, yf - 0.009, ZH), 0.009, 0.009, 0.05, 1, segs=10)          # bisagra del pasador
box(bm, (W / 2 + 0.002, YF - 0.035, ZH), (0.004, 0.05, 0.07), 1)             # placa en el costado
toro(bm, (W / 2 - 0.018, yf - 0.02, ZH), 0.013, 0.0035, 12, 6, 1, eje="Y")    # grapa
# candado: cuerpo + arco pasando por la grapa
cz = ZH - 0.052
box(bm, (W / 2 - 0.018, yf - 0.024, cz), (0.05, 0.022, 0.055), 1, bev=0.006)
toro(bm, (W / 2 - 0.018, yf - 0.024, cz + 0.03), 0.016, 0.0038, 14, 6, 1, eje="Y",
     arco=(0.0, math.pi))
tnlib.cyl(bm, (W / 2 - 0.018, yf - 0.0355, cz - 0.01), 0.004, 0.004, 0.002, 2, segs=8, axis="Y")
box(bm, (-0.25, yf - 0.012, 1.02), (0.02, 0.02, 0.16), 1, bev=0.004)         # jaladera
for z in (0.95, 1.09):
    box(bm, (-0.25, yf - 0.004, z), (0.03, 0.008, 0.02), 1)
# rejilla alta estampada
for k in range(5):
    persiana(bm, yf, 1.97 + 0.036 * k, 0.28, 0, 2)
# trapo: la tela se arma en XY (baja hacia -Y); Rx(90) la cuelga hacia -Z y su
# arruga (Z local) sale hacia -Y, afuera de la puerta. A la izquierda, para no tapar
# el centro de la vista desde adentro.
Mt = (Matrix.Translation((-0.13, yf - 0.012, VZ1 - 0.004))
      @ Matrix.Rotation(math.radians(-8), 4, "Y") @ Matrix.Rotation(R90, 4, "X"))
tela(bm, 0.11, 0.17, Mt, nx=6, ny=8, arruga=0.008, caida=0.0, mi=5)
interior(bm, 4)
ob = publicar("LockerSellado", bm, [m.name for m in MATS_S], x=1.2, calcas={3: (0, -1, 0)})
print(resumen(ob))

guardar()
