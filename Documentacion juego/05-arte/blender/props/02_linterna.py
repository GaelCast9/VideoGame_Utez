import bpy, bmesh, sys, importlib, math
p = r"C:\Users\oscar\Documents\Documentacion juego\05-arte\blender\props"
if p not in sys.path: sys.path.insert(0, p)
import proplib; importlib.reload(proplib)
from proplib import *

# Linterna "de trinchera" (ref. del usuario): cuerpo de laton moleteado, bisel de
# acero con 4 tornillos y mica estrellada, interruptor de balancin rojo en su caja,
# dos pilas AA pegadas al costado con cinta gris y cables rojos, tapa trasera con
# argolla y un cordon trenzado.
#
# Es el modelo de PRIMERA PERSONA: el eje de la linterna va a lo largo de Y y la
# mica mira a -Y (en Unity, +Z = hacia donde mira la camara). Origen al centro del
# mango. La mica es pieza aparte (BK_LinternaLente) porque se prende y se apaga.

abrir()

ACERO = m_metal("Mat_Prop_LinternaAcero", (0.34, 0.33, 0.31), rugos=0.4, oxido=0.35, escala=160.0)
LAT_MOL = m_laton("Mat_Prop_LinternaMoleteado", verdin=0.12, escala=160.0,
                  estriado=("Y", 30, 0.0048))
LAT = m_laton("Mat_Prop_LinternaLaton", verdin=0.18, escala=160.0)
ROJO = m_plastico("Mat_Prop_InterruptorRojo", (0.55, 0.05, 0.04), rugos=0.4, suciedad=0.6,
                  escala=200.0)
PILA = m_pila("Mat_Prop_PilaAA", -0.004, 0.046)
CINTA = m_cinta("Mat_Prop_CintaGris", (0.30, 0.30, 0.29))
CABLE = m_plastico("Mat_Prop_CableRojo", (0.45, 0.04, 0.03), rugos=0.35, suciedad=0.3,
                   escala=300.0)
CORDON = m_tela("Mat_Prop_Cordon", (0.36, 0.30, 0.20), escala=400.0)
NEGRO = m_plastico("Mat_Prop_PlasticoNegro", (0.03, 0.03, 0.03), rugos=0.55, escala=200.0)
MATS = [ACERO, LAT_MOL, LAT, ROJO, PILA, CINTA, CABLE, CORDON, NEGRO]
SEG = 36

bm = bmesh.new()
# ---- cuerpo por tramos (cada tramo con su material)
lathe(bm, [(0.0250, -0.118), (0.0262, -0.1235), (0.0272, -0.1255), (0.0335, -0.1255),
           (0.0348, -0.1225), (0.0348, -0.1105), (0.0330, -0.1085)],
      segs=SEG, mi=0, tapa_ini=True)                                   # bisel
lathe(bm, [(0.0322, -0.1085), (0.0326, -0.1040), (0.0326, -0.0815), (0.0322, -0.0790)],
      segs=SEG, mi=1)                                                  # banda moleteada
lathe(bm, [(0.0322, -0.0790), (0.0312, -0.0760), (0.0290, -0.0700), (0.0250, -0.0625),
           (0.0215, -0.0560), (0.0208, -0.0510)], segs=SEG, mi=2)        # cabeza a cuello
lathe(bm, [(0.0208, -0.0510), (0.0222, -0.0495), (0.0222, -0.0455), (0.0208, -0.0440),
           (0.0222, -0.0425), (0.0222, -0.0385), (0.0208, -0.0370), (0.0200, -0.0350)],
      segs=SEG, mi=0)                                                  # anillos
lathe(bm, [(0.0200, -0.0350), (0.0198, -0.0320), (0.0198, 0.0740), (0.0200, 0.0760)],
      segs=SEG, mi=1)                                                  # mango moleteado
lathe(bm, [(0.0200, 0.0760), (0.0212, 0.0780), (0.0212, 0.0830), (0.0200, 0.0850),
           (0.0222, 0.0880), (0.0222, 0.1100), (0.0205, 0.1140), (0.0150, 0.1170),
           (0.0080, 0.1180)], segs=SEG, mi=0, tapa_fin=True)             # tapa trasera
# tornillos del bisel
for k in range(4):
    a = math.radians(45 + 90 * k)
    c = (0.0303 * math.cos(a), -0.1258, 0.0303 * math.sin(a))
    tnlib.cyl(bm, c, 0.0024, 0.0020, 0.0016, 0, segs=10, axis="Y")
    caja_rot(bm, (c[0], -0.1267, c[2]), (0.0036, 0.0004, 0.0006), (0, a, 0), 8)

# ---- caja del interruptor y balancin
box(bm, (0, -0.030, 0.0206), (0.026, 0.040, 0.004), 0, bev=0.0012)       # placa
box(bm, (0, -0.030, 0.0262), (0.019, 0.030, 0.008), 8, bev=0.0015)       # caja
caja_rot(bm, (0, -0.030, 0.0315), (0.0125, 0.021, 0.0055), (math.radians(12), 0, 0), 3, bev=0.001)
for s in (-1, 1):
    tnlib.cyl(bm, (0.0105 * s, -0.030 + 0.016 * s, 0.0232), 0.0012, 0.0012, 0.0016, 0, segs=6)

# ---- pilas pegadas al costado
R_PILA, L_PILA = 0.0071, 0.050
Y_P0 = -0.004
pilas = []
for ang in (-4.0, -36.0):
    a = math.radians(ang)
    d = 0.0200 + R_PILA
    cx, cz = d * math.cos(a), d * math.sin(a)
    pilas.append((cx, cz))
    lathe(bm, [(R_PILA - 0.0006, Y_P0), (R_PILA, Y_P0 + 0.0008), (R_PILA, Y_P0 + L_PILA - 0.0008),
               (R_PILA - 0.0006, Y_P0 + L_PILA)], segs=14, mi=4, tapa_ini=True, tapa_fin=True,
          centro=(cx, 0, cz))
    lathe(bm, [(0.0026, Y_P0 + L_PILA), (0.0026, Y_P0 + L_PILA + 0.0014)], segs=8, mi=0,
          tapa_fin=True, centro=(cx, 0, cz))


def casco(puntos_circ):
    """Casco convexo 2D (x, z) de varios circulos muestreados."""
    pts = []
    for (cx, cz, r) in puntos_circ:
        for k in range(24):
            a = math.tau * k / 24
            pts.append((cx + r * math.cos(a), cz + r * math.sin(a)))
    pts = sorted(set((round(x, 6), round(z, 6)) for x, z in pts))
    def giro(o, a, b):
        return (a[0] - o[0]) * (b[1] - o[1]) - (a[1] - o[1]) * (b[0] - o[0])
    abajo, arriba = [], []
    for p_ in pts:
        while len(abajo) >= 2 and giro(abajo[-2], abajo[-1], p_) <= 0:
            abajo.pop()
        abajo.append(p_)
    for p_ in reversed(pts):
        while len(arriba) >= 2 and giro(arriba[-2], arriba[-1], p_) <= 0:
            arriba.pop()
        arriba.append(p_)
    return abajo[:-1] + arriba[:-1]


# ---- cinta: dos vueltas que abrazan mango y pilas
for yc in (0.004, 0.036):
    poly = casco([(0, 0, 0.0209)] + [(cx, cz, R_PILA + 0.0008) for cx, cz in pilas])
    tnlib.slab_y(bm, poly, yc - 0.0045, yc + 0.0045, 5)
    # un pedazo suelto de la cinta
    caja_rot(bm, (0.012, yc + 0.006, -0.018), (0.009, 0.006, 0.0005), (0.3, 0.2, 0.9), 5)

# ---- cables rojos de las pilas a la caja del interruptor
for i, (cx, cz) in enumerate(pilas):
    y0 = Y_P0 + L_PILA + 0.001
    pts = [(cx, y0, cz), (cx + 0.004, y0 + 0.006, cz + 0.006), (cx + 0.004, y0 - 0.004, cz + 0.020),
           (0.020 + 0.002 * i, -0.004, 0.024), (0.012, -0.020, 0.028), (0.0098, -0.028 - 0.004 * i, 0.027)]
    tubo(bm, pts, 0.0011, 6, 6)

# ---- argolla y cordon trenzado
toro(bm, (0, 0.1215, 0), 0.0055, 0.0012, 14, 6, 0, eje="X")
for s, fase in ((1, 0.0), (-1, 1.3)):
    pts = []
    for k in range(16):
        t = k / 15
        pts.append((0.0015 * s + 0.0012 * math.sin(t * 14 + fase),
                    0.127 + 0.045 * t + 0.004 * math.sin(t * 3),
                    -0.004 - 0.075 * t * t + 0.0012 * math.cos(t * 14 + fase)))
    tubo(bm, pts, lambda t: 0.0017 * (1.0 - 0.3 * t), 6, 7)

ob = publicar("Linterna", bm, [m.name for m in MATS], x=0.0)
print(resumen(ob))

# ---- mica (pieza aparte, emisiva)
LENTE = m_lente("Mat_Prop_LinternaMica")
bm = bmesh.new()
lathe(bm, [(0.0253, -0.1188), (0.0253, -0.1182), (0.018, -0.1195), (0.009, -0.1201),
           (0.001, -0.1203)], segs=SEG, mi=0)
lathe(bm, [(0.0253, -0.1182), (0.0253, -0.1165)], segs=SEG, mi=0, tapa_fin=True)
ob = publicar("LinternaLente", bm, [LENTE.name], x=0.0)
print(resumen(ob))

guardar()
