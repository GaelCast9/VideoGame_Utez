import bpy, bmesh, sys, importlib, math, random
p = r"C:\Users\oscar\Documents\Documentacion juego\05-arte\blender\props"
if p not in sys.path: sys.path.insert(0, p)
import proplib; importlib.reload(proplib)
from proplib import *

# Objetos que el jugador lanza para distraer (ref. del usuario): libro de texto
# pesado, matraz de laboratorio, engrapadora vieja de metal, teclado viejo y taza de
# ceramica despostillada. El matraz y la taza tienen ademas su version ROTA (se
# queda en el piso cuando se estrellan).
# Todas con el origen en el piso: en Unity el pickup y el proyectil se apoyan ahi.

abrir()
rnd = random.Random(27)
R = math.radians


def nuevos(bm, antes):
    return [v for v in bm.verts if v not in antes]


# =============================================================== LIBRO
TAPA = m_papel("Mat_Prop_LibroTapa", (0.60, 0.61, 0.58), manchas=0.8, escala=45.0)
HOJAS = m_papel("Mat_Prop_LibroHojas", (0.80, 0.76, 0.62), manchas=0.6, escala=60.0,
                rayado=("Z", 0.0007))
TITULO = m_color("Mat_Prop_TintaAzul", (0.08, 0.16, 0.38), rugos=0.5, ruido=0.35, escala=200.0)
SELLO = m_color("Mat_Prop_SelloAzul", (0.20, 0.30, 0.55), rugos=0.8, ruido=0.5, escala=300.0)

bm = bmesh.new()
XL0, XL1, YL, ZL = -0.068, 0.095, 0.125, 0.056
RS = ZL / 2
box(bm, ((XL0 + XL1) / 2, 0, 0.0015), (XL1 - XL0, 2 * YL, 0.003), 0, bev=0.0008)
box(bm, ((XL0 + XL1) / 2, 0, ZL - 0.0015), (XL1 - XL0, 2 * YL, 0.003), 0, bev=0.0008)
lomo = [(XL0 + RS * math.cos(R(a)), RS + RS * math.sin(R(a))) for a in range(90, 271, 12)]
tnlib.slab_y(bm, lomo, -YL, YL, 0)
box(bm, ((XL0 + 0.002 + XL1 - 0.004) / 2, 0, RS), (XL1 - 0.004 - XL0 - 0.002, 2 * YL - 0.008, ZL - 0.006), 1)
# portada
up = lambda x, y: en_cara((x, y, ZL + 0.0004), (1, 0, 0), (0, 1, 0), (0, 0, 1))
XC = (XL0 + XL1) / 2 + 0.004
texto(bm, "BIOLOGÍA", 0.019, up(XC, 0.070), 2, fuente_ttf="arialbd.ttf", ancho_max=0.140)
texto(bm, "MOLECULAR", 0.0155, up(XC, 0.046), 2, fuente_ttf="arialbd.ttf", ancho_max=0.140)
box(bm, (XC, 0.038, ZL + 0.0003), (0.13, 0.0012, 0.0004), 2)
texto(bm, "UN ENFOQUE CELULAR  ·  4a EDICION", 0.0042, up(XC, 0.030), 2, fuente_ttf="arial.ttf",
      ancho_max=0.130)
texto(bm, "MARTÍNEZ  ·  RIVERA  ·  SOTO", 0.0048, up(XC, 0.100), 2, fuente_ttf="arial.ttf",
      ancho_max=0.12)
# sello de la biblioteca
SX, SY = XC + 0.02, -0.055
antes = set(bm.verts)
lathe(bm, [(0.0205, 0.0), (0.0228, 0.0)], segs=28, mi=3, eje="Z", centro=(SX, SY, ZL + 0.00045))
lathe(bm, [(0.0150, 0.0), (0.0158, 0.0)], segs=28, mi=3, eje="Z", centro=(SX, SY, ZL + 0.00045))
texto(bm, "BIBLIOTECA", 0.0038, up(SX, SY + 0.0015), 3, fuente_ttf="arialbd.ttf", ancho_max=0.026)
texto(bm, "UNIVERSITARIA", 0.0026, up(SX, SY - 0.0045), 3, fuente_ttf="arialbd.ttf", ancho_max=0.026)
# lomo
M = en_cara((XL0 - RS - 0.0006, 0, RS - 0.004), (0, -1, 0), (0, 0, 1), (-1, 0, 0))
texto(bm, "BIOLOGÍA MOLECULAR", 0.0085, M, 2, fuente_ttf="arialbd.ttf", ancho_max=0.17)
ob = publicar("Libro", bm, [m.name for m in (TAPA, HOJAS, TITULO, SELLO)], x=0.0,
             calcas={2: lambda c: (0, 0, 1) if c.z > ZL - 0.004 else (-1, 0, 0), 3: (0, 0, 1)})
print(resumen(ob))

# =============================================================== MATRAZ
VIDRIO = m_vidrio("Mat_Prop_Vidrio", (0.80, 0.86, 0.82), suciedad=0.3, escala=60.0)
LIQ = m_liquido("Mat_Prop_LiquidoTurbio", (0.58, 0.63, 0.50))
MARCA = m_color("Mat_Prop_MarcaBlanca", (0.85, 0.85, 0.82), rugos=0.6, ruido=0.2)

EXT = [(0.036, 0.0), (0.0415, 0.0022), (0.0438, 0.0065), (0.0438, 0.011), (0.0400, 0.030),
       (0.0340, 0.050), (0.0275, 0.070), (0.0205, 0.090), (0.0158, 0.102), (0.0148, 0.110),
       (0.0148, 0.134), (0.0170, 0.1365), (0.0170, 0.1405), (0.0150, 0.1420)]
INTE = [(0.0132, 0.1420), (0.0132, 0.110), (0.0142, 0.102), (0.0190, 0.090), (0.0260, 0.070),
        (0.0325, 0.050), (0.0385, 0.030), (0.0423, 0.011), (0.0422, 0.0072), (0.0395, 0.0040),
        (0.0020, 0.0030)]
bm = bmesh.new()
lathe(bm, EXT + INTE, segs=32, mi=0, eje="Z", tapa_ini=True, tapa_fin=True)
# graduacion: rayitas y "250 ml" armados planos (x = arco, y = altura) y enrollados
# sobre el cono, metiendolos 0.3 por cada metro que suben (la pendiente del cono)
def r_cono(z):
    return 0.0400 - (z - 0.030) * 0.3


antes = set(bm.verts)
for k, z in enumerate((0.030, 0.035, 0.040, 0.045, 0.050, 0.055)):
    ancho = 0.012 if k % 2 == 0 else 0.006
    box(bm, (-0.004 + ancho / 2, z, 0.0), (ancho, 0.0007, 0.0002), 2)
texto(bm, "250 ml", 0.0036, Matrix.Translation((0.010, 0.0405, 0.0)), 2, fuente_ttf="arial.ttf")
vs = nuevos(bm, antes)
for v in vs:
    v.co.z = 0.0004 + v.co.z - (v.co.y - 0.030) * 0.3
envolver_z(vs, r_cono(0.030), ang0=-math.pi / 2)
ob = publicar("Matraz", bm, [VIDRIO.name, LIQ.name, MARCA.name], x=0.3, calcas={2: radial})
print(resumen(ob))

bm = bmesh.new()
lathe(bm, [(0.0020, 0.0033), (0.0390, 0.0043), (0.0418, 0.0075), (0.0419, 0.011), (0.0381, 0.030),
           (0.0343, 0.042)], segs=32, mi=0, eje="Z", tapa_ini=True, tapa_fin=True)
ob = publicar("MatrazLiquido", bm, [LIQ.name], x=0.3)
print(resumen(ob))

# ---- matraz roto: el fondo con borde astillado y esquirlas en el piso
bm = bmesh.new()
alto_roto = [0.022, 0.034, 0.041, 0.028, 0.019, 0.031, 0.045, 0.037, 0.024, 0.018, 0.029, 0.039]
perfil_bajo = [(r, z) for r, z in EXT if z <= 0.0115] + [(0.0400, 0.030), (0.0395, 0.032)]
perfil_bajo += [(0.0381, 0.032), (0.0385, 0.030)] + [(r, z) for r, z in INTE if z <= 0.0115]
antes = set(bm.verts)
lathe(bm, perfil_bajo, segs=24, mi=0, eje="Z", tapa_ini=True, tapa_fin=True)
for v in nuevos(bm, antes):
    if v.co.z > 0.0295:
        a = math.atan2(v.co.y, v.co.x) % math.tau
        i = int(a / math.tau * len(alto_roto)) % len(alto_roto)
        j = (i + 1) % len(alto_roto)
        f = a / math.tau * len(alto_roto) - int(a / math.tau * len(alto_roto))
        zt = alto_roto[i] * (1 - f) + alto_roto[j] * f
        r0 = math.hypot(v.co.x, v.co.y)
        # el cono sigue subiendo: radio segun la altura nueva
        r1 = r0 - (zt - 0.030) * 0.3
        v.co.x *= r1 / r0
        v.co.y *= r1 / r0
        v.co.z = zt + (v.co.z - 0.031)
for k in range(6):
    a0 = rnd.uniform(0, math.tau)
    antes = set(bm.verts)
    z0 = rnd.uniform(0.03, 0.07)
    r_ = 0.040 - (z0 - 0.030) * 0.3
    h_ = rnd.uniform(0.012, 0.022)
    lathe(bm, [(r_, 0.0), (r_ - 0.0012, 0.0), (r_ - 0.0052, h_), (r_ - 0.0040, h_), (r_, 0.00002)],
          segs=3, mi=0, eje="Z", arco=(a0, a0 + rnd.uniform(0.25, 0.45)), cerrar_arco=True)
    vs = nuevos(bm, antes)
    ang = rnd.uniform(0, math.tau)
    dist = rnd.uniform(0.06, 0.12)
    cx = sum(v.co.x for v in vs) / len(vs)
    cy = sum(v.co.y for v in vs) / len(vs)
    M = (Matrix.Translation((dist * math.cos(ang), dist * math.sin(ang), 0.002))
         @ Matrix.Rotation(rnd.uniform(0, 6.28), 4, "Z") @ Matrix.Rotation(R(90), 4, "X")
         @ Matrix.Translation((-cx, -cy, 0)))
    mover(vs, M)
ob = publicar("MatrazRoto", bm, [VIDRIO.name], x=0.3)
print(resumen(ob))

# =============================================================== GRAPADORA
CROMO = m_metal("Mat_Prop_GrapadoraMetal", (0.62, 0.62, 0.60), rugos=0.25, oxido=0.45, escala=150.0,
                variacion=0.3)
BASE = m_pintura("Mat_Prop_GrapadoraBase", (0.10, 0.10, 0.11), oxido=0.35, desgaste=0.8,
                 suciedad=0.5, escala=40.0, alto_suciedad=0.02, oxido_abajo=0.2)
CINTA_N = m_cinta("Mat_Prop_CintaNegra", (0.07, 0.07, 0.07))
GOMA = m_plastico("Mat_Prop_Goma", (0.05, 0.05, 0.05), rugos=0.9, escala=300.0)

bm = bmesh.new()
planta = [(-0.085, -0.020), (0.065, -0.020)]
planta += [(0.065 + 0.020 * math.cos(R(a)), 0.020 * math.sin(R(a))) for a in range(-75, 76, 15)]
planta += [(0.065, 0.020), (-0.085, 0.020)]
tnlib.slab_z(bm, planta, 0.002, 0.009, 1)
for x in (-0.075, 0.060):
    for y in (-0.013, 0.013):
        tnlib.cyl(bm, (x, y, 0.001), 0.004, 0.004, 0.002, 3, segs=8)
box(bm, (0.062, 0, 0.0098), (0.030, 0.018, 0.0016), 0)                          # yunque
box(bm, (-0.072, 0, 0.018), (0.020, 0.030, 0.018), 0, bev=0.002)               # poste
tnlib.cyl(bm, (-0.072, 0, 0.024), 0.0045, 0.0045, 0.038, 0, segs=10, axis="Y")  # perno
brazo = [(-0.082, 0.021), (-0.081, 0.036), (-0.072, 0.044), (-0.045, 0.048), (0.000, 0.049),
         (0.040, 0.047), (0.068, 0.043), (0.084, 0.038), (0.089, 0.032), (0.086, 0.026),
         (0.074, 0.024), (0.040, 0.026), (0.000, 0.027), (-0.040, 0.027), (-0.066, 0.025)]
antes = set(bm.verts)
tnlib.slab_y(bm, brazo, -0.0135, 0.0135, 0)
# cantos redondeados: se biselan las aristas de la silueta (entre las tapas y el lomo)
bm.normal_update()
aristas = [e for v in nuevos(bm, antes) for e in v.link_edges
           if len(e.link_faces) == 2 and e.link_faces[0].normal.dot(e.link_faces[1].normal) < 0.5]
bmesh.ops.bevel(bm, geom=list(set(aristas)), offset=0.0035, segments=2, profile=0.5,
                affect="EDGES", clamp_overlap=True)
box(bm, (0.008, 0, 0.019), (0.125, 0.020, 0.010), 1)                            # cargador
# cinta alrededor del brazo, con la punta suelta
box(bm, (0.010, 0, 0.0375), (0.017, 0.0305, 0.0275), 2, bev=0.001)
caja_rot(bm, (0.019, 0.0158, 0.029), (0.012, 0.0006, 0.010), (R(8), R(-20), R(12)), 2)
ob = publicar("Grapadora", bm, [m.name for m in (CROMO, BASE, CINTA_N, GOMA)], x=0.6)
print(resumen(ob))

# =============================================================== TECLADO
CARCASA = m_plastico("Mat_Prop_TecladoCarcasa", (0.70, 0.66, 0.56), rugos=0.55, suciedad=0.75,
                     escala=40.0, amarilleo=0.9)
TECLA = m_plastico("Mat_Prop_TecladoTecla", (0.78, 0.75, 0.66), rugos=0.5, suciedad=0.6,
                   escala=120.0, amarilleo=0.6)
OSCURO = m_plastico("Mat_Prop_PlasticoOscuro", (0.05, 0.05, 0.05), rugos=0.6, escala=200.0)
GRIS = m_plastico("Mat_Prop_TeclaGris", (0.42, 0.42, 0.40), rugos=0.5, suciedad=0.6, escala=120.0,
                  amarilleo=0.3)
CABLE_G = m_plastico("Mat_Prop_CableGris", (0.30, 0.30, 0.29), rugos=0.45, escala=300.0)

XT, YT_, ZF, ZB = 0.205, 0.075, 0.018, 0.030
bm = bmesh.new()
tnlib.slab_x(bm, [(-YT_, 0.0), (YT_, 0.0), (YT_, ZB), (YT_ - 0.006, ZB + 0.002), (-YT_ + 0.004, ZF + 0.001),
                  (-YT_, ZF)], -XT, XT, 0)
PEND = math.atan((ZB - ZF) / (2 * YT_))
ztop = lambda y: ZF + (y + YT_) / (2 * YT_) * (ZB - ZF)
U = 0.0192
filas = [
    [1] * 13 + [2],
    [1.5] + [1] * 12 + [1.5],
    [1.75] + [1] * 11 + [2.25],
    [2.25] + [1] * 10 + [2.75],
    [1.25] * 3 + [6.25] + [1.25] * 4,
]
grises = {(0, 13), (1, 0), (2, 0), (2, 12), (3, 0), (3, 11), (4, 0), (4, 1), (4, 2), (4, 4), (4, 5),
          (4, 6), (4, 7)}
faltan = {(0, 4), (1, 7), (2, 3), (3, 8), (1, 11)}
X_INI = -XT + 0.010
for fi, fila in enumerate(filas):
    y = 0.030 - fi * U
    x = X_INI
    for ki, w in enumerate(fila):
        cx_ = x + w * U / 2
        zc = ztop(y) + 0.0045
        if (fi, ki) in faltan:
            box(bm, (cx_, y, ztop(y) + 0.0022), (0.0012, 0.004, 0.004), 2)
            box(bm, (cx_, y, ztop(y) + 0.0022), (0.004, 0.0012, 0.004), 2)
        else:
            caja_rot(bm, (cx_, y, zc), (w * U - 0.0032, U - 0.0032, 0.0085), (PEND, 0, 0),
                     3 if (fi, ki) in grises else 1)
        x += w * U
# fila de funciones
for k in range(13):
    gap = 0.006 if k in (1, 5, 9) else 0.0
    cx_ = X_INI + U / 2 + k * U + (0.006 if k >= 1 else 0) + (0.006 if k >= 5 else 0) + (0.006 if k >= 9 else 0)
    caja_rot(bm, (cx_, 0.054, ztop(0.054) + 0.0035), (U - 0.004, 0.012, 0.006), (PEND, 0, 0),
             3 if k == 0 else 1)
# bloque de flechas e insertar
XN = X_INI + 15 * U + 0.012
for r_, c_ in [(0, 0), (0, 1), (0, 2), (1, 0), (1, 1), (1, 2), (3, 1), (4, 0), (4, 1), (4, 2)]:
    y = 0.030 - r_ * U
    caja_rot(bm, (XN + c_ * U + U / 2, y, ztop(y) + 0.0045), (U - 0.0032, U - 0.0032, 0.0085),
             (PEND, 0, 0), 1 if r_ < 3 else 3)
# luces y marca
for k in range(3):
    box(bm, (XN + 0.070 + k * 0.012, 0.050, ztop(0.05) + 0.0004), (0.004, 0.002, 0.001), 2)
M = en_cara((XN + 0.078, 0.030, ztop(0.03) + 0.0003), (1, 0, 0), (0, math.cos(PEND), math.sin(PEND)),
            (0, -math.sin(PEND), math.cos(PEND)))
texto(bm, "TEKNOVA", 0.0042, M, 2, fuente_ttf="arialbd.ttf", ancho_max=0.030)
tubo(bm, [(0.02, YT_, 0.022), (0.02, YT_ + 0.015, 0.018), (0.035, YT_ + 0.035, 0.012),
          (0.06, YT_ + 0.045, 0.008), (0.08, YT_ + 0.048, 0.006)], 0.0022, 8, 4)
ob = publicar("Teclado", bm, [m.name for m in (CARCASA, TECLA, OSCURO, GRIS, CABLE_G)], x=1.0,
             calcas={2: (0, 0, 1)})
print(resumen(ob))

# =============================================================== TAZA
CERAM = m_ceramica("Mat_Prop_Ceramica", (0.86, 0.84, 0.78), manchas=0.7, escala=30.0, cafe=True)
LOGO = m_color("Mat_Prop_LogoTaza", (0.12, 0.20, 0.36), rugos=0.3, ruido=0.4, escala=300.0)
GRIETA = m_color("Mat_Prop_Grieta", (0.10, 0.07, 0.04), rugos=0.9, ruido=0.1)
CAFE = m_ceramica("Mat_Prop_CafeSeco", (0.20, 0.11, 0.05), manchas=0.4, escala=60.0)

PERFIL_T = [(0.034, 0.0), (0.0392, 0.0018), (0.041, 0.008), (0.041, 0.089), (0.0415, 0.0930),
            (0.0408, 0.096), (0.0372, 0.096), (0.0366, 0.093), (0.0366, 0.012), (0.033, 0.0085),
            (0.002, 0.0085)]


def taza(bm, mi_ceram, mi_logo, mi_grieta, mi_cafe, despostillada=True):
    antes = set(bm.verts)
    lathe(bm, PERFIL_T, segs=36, mi=mi_ceram, eje="Z", tapa_ini=True, tapa_fin=True)
    vs = nuevos(bm, antes)
    if despostillada:
        for v in vs:
            if v.co.z > 0.090:
                a = math.degrees(math.atan2(v.co.y, v.co.x))
                d = abs(a - (-40.0))
                if d < 14:
                    v.co.z -= 0.0095 * (1 - d / 14)
    # asa
    antes = set(bm.verts)
    toro(bm, (0.049, 0, 0.050), 0.020, 0.0056, 20, 8, mi_ceram, eje="Y", arco=(R(-104), R(104)))
    for v in nuevos(bm, antes):
        v.co.y *= 0.72
    # logo: aro + UTEZ, hecho plano y enrollado sobre la taza (mira a -Y)
    antes = set(bm.verts)
    lathe(bm, [(0.0100, 0.0), (0.0112, 0.0)], segs=28, mi=mi_logo, eje="Z", centro=(0, 0.052, 0.0))
    texto(bm, "UTEZ", 0.0058, Matrix.Translation((0, 0.049, 0)), mi_logo, fuente_ttf="arialbd.ttf")
    texto(bm, "UNIVERSIDAD", 0.0017, Matrix.Translation((0, 0.0445, 0)), mi_logo,
          fuente_ttf="arialbd.ttf")
    texto(bm, "TECNOLÓGICA", 0.0017, Matrix.Translation((0, 0.0590, 0)), mi_logo,
          fuente_ttf="arialbd.ttf")
    vs = nuevos(bm, antes)
    for v in vs:
        v.co.z += 0.0004
    # armado en XY: x = arco, y = altura, z = salida (x crece hacia la derecha de quien
    # mira desde -Y, igual que el angulo al enrollar)
    envolver_z(vs, 0.041, ang0=-math.pi / 2)
    if despostillada:
        pts = []
        for a, z in ((-40, 0.0865), (-38, 0.080), (-42, 0.072), (-37.5, 0.063), (-40.5, 0.055),
                     (-39, 0.049)):
            pts.append((0.0411 * math.cos(R(a)), 0.0411 * math.sin(R(a)), z))
        tubo(bm, pts, 0.00045, 4, mi_grieta, tapas=False)


bm = bmesh.new()
taza(bm, 0, 1, 2, 3)
ob = publicar("Taza", bm, [m.name for m in (CERAM, LOGO, GRIETA, CAFE)], x=1.5, calcas={1: radial})
print(resumen(ob))

# ---- taza rota: el fondo, tres pedazos de pared y el asa, tirados en el piso
bm = bmesh.new()
antes = set(bm.verts)
bajo = [(r, z) for r, z in PERFIL_T if z < 0.02 and r > 0.035] + [(0.041, 0.030), (0.0366, 0.030)] + \
       [(r, z) for r, z in PERFIL_T if z < 0.02 and r < 0.037]
lathe(bm, bajo, segs=24, mi=0, eje="Z", tapa_ini=True, tapa_fin=True)
dientes = [0.030, 0.041, 0.024, 0.036, 0.047, 0.028, 0.022, 0.039, 0.033, 0.026]
for v in nuevos(bm, antes):
    if v.co.z > 0.029:
        a = math.atan2(v.co.y, v.co.x) % math.tau
        f = a / math.tau * len(dientes)
        i = int(f) % len(dientes)
        v.co.z = dientes[i] * (1 - (f - int(f))) + dientes[(i + 1) % len(dientes)] * (f - int(f))
for k, (a0, a1, z0, z1) in enumerate(((0.3, 1.5, 0.035, 0.092), (2.2, 3.0, 0.040, 0.080),
                                     (3.6, 4.9, 0.030, 0.094))):
    antes = set(bm.verts)
    lathe(bm, [(0.041, z0), (0.041, z1), (0.0366, z1), (0.0366, z0), (0.041, z0 + 0.0001)],
          segs=6, mi=0, eje="Z", arco=(a0, a1), cerrar_arco=True)
    vs = nuevos(bm, antes)
    cx = sum(v.co.x for v in vs) / len(vs)
    cy = sum(v.co.y for v in vs) / len(vs)
    cz = sum(v.co.z for v in vs) / len(vs)
    am = (a0 + a1) / 2
    ang = am + rnd.uniform(-0.4, 0.4)
    dist = rnd.uniform(0.09, 0.14)
    # tirado de lado: la cara de afuera hacia arriba
    M = (Matrix.Translation((dist * math.cos(ang), dist * math.sin(ang), 0.004))
         @ Matrix.Rotation(rnd.uniform(0, 6.28), 4, "Z")
         @ Matrix.Rotation(-math.pi / 2, 4, "Y") @ Matrix.Rotation(-am, 4, "Z")
         @ Matrix.Translation((-cx, -cy, -cz)))
    mover(vs, M)
antes = set(bm.verts)
toro(bm, (0.0, 0, 0.0), 0.020, 0.0056, 20, 8, 0, eje="Y", arco=(R(-104), R(104)))
vs = nuevos(bm, antes)
for v in vs:
    v.co.y *= 0.72
mover(vs, Matrix.Translation((-0.06, 0.09, 0.004)) @ Matrix.Rotation(R(90), 4, "X")
      @ Matrix.Rotation(R(35), 4, "Y"))
ob = publicar("TazaRota", bm, [CERAM.name], x=1.5)
print(resumen(ob))

guardar()
