import bpy, bmesh, sys, importlib, math, random
from mathutils import Vector, Matrix, noise
p = r"C:\Users\oscar\Documents\Documentacion juego\05-arte\blender\props"
if p not in sys.path: sys.path.insert(0, p)
import proplib; importlib.reload(proplib)
from proplib import *

# Fusible ceramico industrial (ref. "RELIC #014": casquillos corroidos, cuerpo de
# ceramica sucia y cinta negra deshilachada) y el punto de guardado: una grabadora de
# carrete vieja con cinta de ducto, vumetros encendidos (luz calida) sobre una mesita
# de madera con papeles. Los carretes van en pieza aparte para que giren al guardar, y
# las caratulas en otra (BK_GrabadoraLuz) porque llevan emision.

abrir()
rnd = random.Random(73)
R = math.radians


def nuevos(bm, antes):
    return [v for v in bm.verts if v not in antes]


def eje_x(c):
    """Hacia afuera del eje X (el fusible esta acostado a lo largo de X, a la altura RF)."""
    return (0.0, c.y, c.z - RF)


# =============================================================== FUSIBLE
CASQ = m_corroido("Mat_Prop_FusibleCasquillo", (0.28, 0.27, 0.25), escala=70.0, oxido=0.50, verdin=0.75)
CERAM_F = m_ceramica("Mat_Prop_FusibleCeramica", (0.70, 0.67, 0.58), manchas=1.0, escala=35.0)
CINTA_F = m_cinta("Mat_Prop_CintaFusible", (0.035, 0.035, 0.035), escala=220.0)
TINTA_F = m_color("Mat_Prop_FusibleTinta", (0.16, 0.15, 0.13), rugos=0.7, ruido=0.45, escala=260.0)
GRIETA_F = m_color("Mat_Prop_FusibleGrieta", (0.07, 0.05, 0.03), rugos=0.9, ruido=0.1)

RF = 0.0262          # radio de los casquillos: el fusible se apoya en ellos
RC_F = 0.0221        # radio de la ceramica
bm = bmesh.new()
lathe(bm, [(0.0212, -0.052), (RC_F, -0.050), (RC_F, 0.050), (0.0212, 0.052)], segs=36, mi=1, eje="X",
      tapa_ini=True, tapa_fin=True)
for s in (-1, 1):
    perfil = [(0.0185, s * 0.0851), (0.0240, s * 0.0853), (0.0258, s * 0.0843), (RF, s * 0.0826),
              (RF, s * 0.0535), (0.0255, s * 0.0512), (0.0228, s * 0.0502), (0.0224, s * 0.0480)]
    antes = set(bm.verts)
    lathe(bm, perfil, segs=36, mi=0, eje="X", tapa_ini=True, tapa_fin=True)
    # golpes en el casquillo
    for v in nuevos(bm, antes):
        d = noise.noise(v.co * 160.0 + Vector((s * 3.0, 0, 0)))
        if d > 0.35 and abs(v.co.x) > 0.055:
            k = 1.0 - 0.06 * (d - 0.35)
            v.co.y *= k
            v.co.z *= k
    # remache al centro de la tapa y el borde de la tapa
    tnlib.cyl(bm, (s * 0.0858, 0.0, 0.0), 0.0065, 0.0055, 0.0016, 0, segs=16, axis="X")
    toro(bm, (s * 0.0536, 0.0, 0.0), RF - 0.0006, 0.0009, 36, 5, 0, eje="X")

# cinta negra: una vuelta completa y otra encimada que termina en una punta suelta
XC_T, AN_T = 0.004, 0.044
antes = set(bm.verts)
lathe(bm, [(0.02225, XC_T - AN_T / 2), (0.0231, XC_T - AN_T / 2 + 0.0006),
           (0.0232, XC_T + AN_T / 2 - 0.0006), (0.02225, XC_T + AN_T / 2)], segs=56, mi=2, eje="X")
A1 = R(300)
lathe(bm, [(0.0232, XC_T - 0.0170), (0.0237, XC_T - 0.0165), (0.0238, XC_T + 0.0175), (0.0232, XC_T + 0.0180)],
      segs=40, mi=2, eje="X", arco=(R(40), A1))
cinta = nuevos(bm, antes)
for v in cinta:
    a = math.atan2(v.co.z, v.co.y)
    dx = v.co.x - XC_T
    if abs(dx) > 0.0150:
        lado = 1.0 if dx > 0 else -1.0
        v.co.x += lado * 0.0020 * noise.noise(Vector((math.cos(a) * 4.0, math.sin(a) * 4.0, lado * 5.0)))
    arr = 1.0 + 0.018 * noise.noise(Vector((v.co.x * 260.0, a * 3.0, 1.0)))
    v.co.y *= arr
    v.co.z *= arr
# punta suelta: sigue la tangente al final de la segunda vuelta y se enrosca hacia afuera
filas = []
for k in range(7):
    t = k / 6
    d = 0.026 * t
    rr = 0.0238 + d * 0.25 + 0.012 * t * t
    a = A1 + d / 0.0238 * 0.55
    fila = []
    for x in (XC_T - 0.0165 + 0.002 * t, XC_T + 0.0170 - 0.004 * t):
        fila.append(bm.verts.new((x + 0.001 * math.sin(k * 1.7), rr * math.cos(a), rr * math.sin(a))))
    filas.append(fila)
for k in range(6):
    f = bm.faces.new((filas[k][0], filas[k][1], filas[k + 1][1], filas[k + 1][0]))
    f.material_index = 2
    f.smooth = True
# hilos deshilachados en los bordes
for k in range(7):
    a = rnd.uniform(0, TAU)
    lado = rnd.choice((-1, 1))
    x0 = XC_T + lado * (AN_T / 2 - 0.0005)
    r0 = 0.0232
    pts = [(x0 + lado * 0.0012 * j + rnd.uniform(-0.0004, 0.0004),
            (r0 + 0.0006 * j * j) * math.cos(a + 0.05 * j), (r0 + 0.0006 * j * j) * math.sin(a + 0.05 * j))
           for j in range(4)]
    tubo(bm, pts, 0.00022, 4, 2, tapas=True)

# letras en la ceramica (del lado izquierdo, fuera de la cinta) y grietas
antes = set(bm.verts)
texto(bm, "600 V", 0.0042, Matrix.Translation((-0.034, 0.0028, 0.0)), 3, fuente_ttf="arialbd.ttf")
texto(bm, "100 A", 0.0042, Matrix.Translation((-0.034, -0.0040, 0.0)), 3, fuente_ttf="arialbd.ttf")
texto(bm, "USO INDUSTRIAL", 0.0018, Matrix.Translation((-0.034, -0.0090, 0.0)), 3, fuente_ttf="arial.ttf")
for v in nuevos(bm, antes):
    x, y, z = v.co
    rr = RC_F + 0.00035 + z
    a = y / RC_F
    v.co = Vector((x, rr * math.sin(a), rr * math.cos(a)))
for a0, x0, x1 in ((R(-50), 0.028, 0.047), (R(-70), -0.047, -0.030)):
    pts = []
    for j in range(7):
        t = j / 6
        a = a0 + 0.35 * math.sin(t * 7.0) * 0.4
        pts.append((x0 + (x1 - x0) * t, (RC_F + 0.0002) * math.sin(a), (RC_F + 0.0002) * math.cos(a)))
    tubo(bm, pts, 0.00035, 4, 4, tapas=True)

for v in bm.verts:
    v.co.z += RF
ob = publicar("Fusible", bm, [m.name for m in (CASQ, CERAM_F, CINTA_F, TINTA_F, GRIETA_F)], x=4.0,
             calcas={2: eje_x, 3: eje_x})
print(resumen(ob))

# =============================================================== GRABADORA
CAJA = m_pintura("Mat_Prop_GrabadoraCaja", (0.34, 0.35, 0.34), oxido=0.75, desgaste=0.9, suciedad=1.0,
                 escala=10.0, rugos=0.45, alto_suciedad=0.08, abolladuras=0.4, oxido_abajo=0.3)
PANEL = m_metal("Mat_Prop_GrabadoraPanel", (0.30, 0.30, 0.30), rugos=0.45, oxido=0.55, escala=60.0,
                suciedad=0.8, variacion=0.5)
CROMO_G = m_metal("Mat_Prop_GrabadoraCromo", (0.70, 0.70, 0.69), rugos=0.25, oxido=0.3, escala=150.0,
                  suciedad=0.6, variacion=0.3)
NEGRO = m_plastico("Mat_Prop_GrabadoraNegro", (0.04, 0.04, 0.04), rugos=0.5, suciedad=0.6, escala=120.0)
CINTA_G = m_cinta("Mat_Prop_CintaGris", (0.46, 0.46, 0.44), escala=200.0)
LETRA = m_color("Mat_Prop_LetraBlanca", (0.86, 0.85, 0.80), rugos=0.5, ruido=0.3, escala=250.0)
BANDA = m_color("Mat_Prop_CintaMagnetica", (0.16, 0.09, 0.05), rugos=0.25, ruido=0.2, escala=300.0)
ROJO = m_plastico("Mat_Prop_TeclaRoja", (0.45, 0.05, 0.04), rugos=0.45, suciedad=0.5, escala=120.0)
MI_CAJA, MI_PANEL, MI_CROMO, MI_NEGRO, MI_CINTA, MI_LETRA, MI_BANDA, MI_ROJO = range(8)

W, D, H = 0.34, 0.15, 0.40
YF = -D / 2
PF = YF - 0.0027                 # cara del panel frontal
XR, ZR = 0.078, 0.292            # ejes de los carretes (en Unity: carretes en x = -+0.078)
YR = PF - 0.012                  # plano medio de los carretes y de la cinta
bm = bmesh.new()
box(bm, (0, 0, 0.208), (W, D, 0.384), MI_CAJA, bev=0.012, segs=3)
for x in (-W / 2 + 0.03, W / 2 - 0.03):
    for y in (-D / 2 + 0.025, D / 2 - 0.025):
        tnlib.cyl(bm, (x, y, 0.008), 0.009, 0.010, 0.016, MI_NEGRO, segs=12)
box(bm, (0, YF - 0.0012, 0.2075), (0.31, 0.003, 0.355), MI_PANEL, bev=0.002)
# ejes de los carretes y postes guia
for s in (-1, 1):
    tnlib.cyl(bm, (s * XR, PF - 0.010, ZR), 0.004, 0.004, 0.020, MI_CROMO, segs=12, axis="Y")
    tnlib.cyl(bm, (s * XR, PF - 0.001, ZR), 0.012, 0.012, 0.002, MI_NEGRO, segs=20, axis="Y")
    tnlib.cyl(bm, (s * 0.052, PF - 0.009, 0.205), 0.0045, 0.0045, 0.018, MI_CROMO, segs=12, axis="Y")
# cinta magnetica: de cada carrete al poste y por debajo de la cabeza
Y_T = YR
for s in (-1, 1):
    p1 = Vector((s * (XR - 0.030), 0.0, ZR - 0.034))
    p2 = Vector((s * 0.0565, 0.0, 0.205))
    m = (p1 + p2) / 2
    d = p2 - p1
    ang = math.atan2(d.z, d.x)
    caja_rot(bm, (m.x, Y_T, m.z), (d.length, 0.0064, 0.0006), (0, -ang, 0), MI_BANDA)
caja_rot(bm, (0.0, Y_T, 0.2005), (0.104, 0.0064, 0.0006), (0, 0, 0), MI_BANDA)
# cabeza, tapa cromada, rodillo y etiqueta de la marca
box(bm, (0, PF - 0.011, 0.215), (0.075, 0.022, 0.032), MI_NEGRO, bev=0.002)
box(bm, (0, PF - 0.0225, 0.212), (0.050, 0.003, 0.020), MI_CROMO, bev=0.001)
box(bm, (0, PF - 0.0012, 0.240), (0.074, 0.002, 0.015), MI_NEGRO)
frente = lambda x, z, dy=0.0024: en_cara((x, PF - dy, z), (1, 0, 0), (0, 0, 1), (0, -1, 0))
texto(bm, "SONORAMA", 0.0070, frente(0.0, 0.2365), MI_LETRA, fuente_ttf="arialbd.ttf", ancho_max=0.064)
texto(bm, "MOD. 707  ·  4 PISTAS", 0.0022, frente(0.0, 0.2105, 0.0243), MI_LETRA, fuente_ttf="arial.ttf",
      ancho_max=0.046)
# contador, teclas de piano y rotulos
box(bm, (-0.100, PF - 0.001, 0.165), (0.046, 0.004, 0.018), MI_NEGRO, bev=0.001)
texto(bm, "0 4 7", 0.0080, frente(-0.100, 0.1612, 0.0034), MI_LETRA, fuente_ttf="consolab.ttf")
tnlib.cyl(bm, (-0.068, PF - 0.003, 0.165), 0.0035, 0.0035, 0.006, MI_CROMO, segs=10, axis="Y")
rotulos = ("REC", "<<", ">", ">>", "ALTO")
for k, rot in enumerate(rotulos):
    x = -0.030 + k * 0.024
    box(bm, (x, PF - 0.006, 0.158), (0.019, 0.012, 0.014), MI_ROJO if k == 0 else MI_NEGRO, bev=0.0015)
    texto(bm, rot, 0.0028, frente(x, 0.1705, 0.0008), MI_LETRA, fuente_ttf="arialbd.ttf", ancho_max=0.018)
toro(bm, (0.130, PF - 0.0015, 0.165), 0.0058, 0.0012, 20, 6, MI_CROMO, eje="Y")
texto(bm, "ENCENDIDO", 0.0022, frente(0.130, 0.1745, 0.0008), MI_LETRA, fuente_ttf="arial.ttf")
# vumetros: marco, escala, aguja (la caratula iluminada va en BK_GrabadoraLuz)
YV = PF - 0.0036
for s in (-1, 1):
    xv = s * 0.052
    box(bm, (xv, PF - 0.001, 0.090), (0.072, 0.004, 0.050), MI_NEGRO, bev=0.0015)
    for k in range(11):
        a = R(130 - k * 8)
        cx_, cz_ = xv + 0.026 * math.cos(a), 0.070 + 0.026 * math.sin(a)
        caja_rot(bm, (cx_, YV, cz_), (0.0007, 0.0003, 0.0045 if k % 2 == 0 else 0.0028),
                 (0, -(a - R(90)), 0), MI_ROJO if k >= 8 else MI_NEGRO)
    texto(bm, "VU", 0.0045, frente(xv, 0.078, 0.0036), MI_NEGRO, fuente_ttf="arialbd.ttf")
    ang = R(108 + s * 6)
    caja_rot(bm, (xv + 0.014 * math.cos(ang), YV - 0.0002, 0.072 + 0.014 * math.sin(ang)),
             (0.028, 0.0003, 0.0007), (0, -ang, 0), MI_NEGRO)
    tnlib.cyl(bm, (xv, YV - 0.0004, 0.072), 0.0028, 0.0028, 0.0012, MI_NEGRO, segs=10, axis="Y")
    texto(bm, "IZQ" if s < 0 else "DER", 0.0026, frente(xv, 0.0575), MI_LETRA, fuente_ttf="arialbd.ttf")
# entradas de audio
for s in (-1, 1):
    toro(bm, (s * 0.134, PF - 0.0012, 0.090), 0.0048, 0.0012, 16, 6, MI_CROMO, eje="Y")
    tnlib.cyl(bm, (s * 0.134, PF - 0.0006, 0.090), 0.0036, 0.0036, 0.0008, MI_NEGRO, segs=12, axis="Y")
    texto(bm, "MIC" if s < 0 else "LINEA", 0.0022, frente(s * 0.134, 0.0985), MI_LETRA, fuente_ttf="arial.ttf")
# perillas, interruptores y rotulos
for x, rot in ((-0.120, "VOLUMEN"), (-0.060, "TONO"), (0.060, "BALANCE"), (0.120, "NIVEL")):
    tnlib.cyl(bm, (x, PF - 0.002, 0.040), 0.013, 0.013, 0.004, MI_CROMO, segs=24, axis="Y")
    tnlib.cyl(bm, (x, PF - 0.011, 0.040), 0.0105, 0.0095, 0.014, MI_NEGRO, segs=20, axis="Y")
    caja_rot(bm, (x + 0.005, PF - 0.0183, 0.043), (0.0012, 0.0006, 0.007), (0, R(-35), 0), MI_LETRA)
    texto(bm, rot, 0.0024, frente(x, 0.0205), MI_LETRA, fuente_ttf="arialbd.ttf", ancho_max=0.030)
for x in (-0.014, 0.014):
    tnlib.cyl(bm, (x, PF - 0.002, 0.040), 0.0045, 0.0045, 0.004, MI_CROMO, segs=12, axis="Y")
    caja_rot(bm, (x, PF - 0.009, 0.043), (0.0022, 0.013, 0.0022), (R(-25), 0, 0), MI_CROMO)
# rejillas del bocina a los lados
for s in (-1, 1):
    for k in range(7):
        box(bm, (s * (W / 2 + 0.0004), 0.0, 0.11 + k * 0.028), (0.002, 0.085, 0.006), MI_NEGRO, bev=0.0008)
# asa: soportes, barra cromada con empunadura y cinta gris
for s in (-1, 1):
    box(bm, (s * 0.125, 0.0, 0.414), (0.018, 0.024, 0.030), MI_CROMO, bev=0.003)
    tnlib.cyl(bm, (s * 0.125, 0.0, 0.428), 0.007, 0.007, 0.024, MI_CROMO, segs=12, axis="X")
tnlib.cyl(bm, (0.0, 0.0, 0.430), 0.0085, 0.0085, 0.245, MI_CROMO, segs=16, axis="X")
tnlib.cyl(bm, (0.0, 0.0, 0.430), 0.0112, 0.0112, 0.130, MI_NEGRO, segs=16, axis="X")
antes = set(bm.verts)
lathe(bm, [(0.0114, -0.036), (0.0121, -0.0355), (0.0121, 0.0145), (0.0114, 0.015)], segs=24, mi=MI_CINTA,
      eje="X", centro=(0.0, 0.0, 0.430))
for v in nuevos(bm, antes):
    if abs(v.co.x + 0.0105) > 0.024:
        v.co.x += 0.0025 * noise.noise(Vector((v.co.y * 200.0, v.co.z * 200.0, v.co.x * 20.0)))


def tira(p0, p1, ancho, mi, arruga=0.001, pasos=6, sem=0.0):
    """Tira de cinta plana de p0 a p1 (ancho a lo largo de X), con arrugas y bordes rotos."""
    p0, p1 = Vector(p0), Vector(p1)
    filas = []
    for k in range(pasos + 1):
        t = k / pasos
        c = p0.lerp(p1, t)
        fila = []
        for sx in (-1, 1):
            q = c + Vector((sx * ancho / 2 + 0.0015 * noise.noise(Vector((t * 9.0, sx, sem))), 0.0, 0.0))
            q += Vector((0, 0, 1)) * arruga * noise.noise(Vector((t * 13.0, sx * 2.0, sem + 3.0)))
            fila.append(bm.verts.new(q))
        filas.append(fila)
    for k in range(pasos):
        f = bm.faces.new((filas[k][0], filas[k][1], filas[k + 1][1], filas[k + 1][0]))
        f.material_index = mi
        f.smooth = True


# tiras de cinta: del asa bajan por el frente y una en la esquina de arriba
tira((-0.030, 0.0, 0.4012), (-0.030, YF - 0.0012, 0.4012), 0.040, MI_CINTA, sem=1.0)
tira((-0.030, YF - 0.0012, 0.4000), (-0.024, YF - 0.0015, 0.352), 0.040, MI_CINTA, sem=2.0)
tira((0.150, YF - 0.0010, 0.392), (0.170, YF - 0.0010, 0.352), 0.030, MI_CINTA, sem=5.0)
# placa lateral
lado = en_cara((W / 2 + 0.0010, 0.035, 0.060), (0, 1, 0), (0, 0, 1), (1, 0, 0))
box(bm, (W / 2 + 0.0005, 0.035, 0.064), (0.001, 0.048, 0.020), MI_NEGRO)
texto(bm, "PROPIEDAD UTEZ", 0.0030, lado, MI_LETRA, fuente_ttf="arialbd.ttf", ancho_max=0.042)
texto(bm, "INV. 04-117", 0.0026, en_cara((W / 2 + 0.0010, 0.035, 0.0545), (0, 1, 0), (0, 0, 1), (1, 0, 0)),
      MI_LETRA, fuente_ttf="consolab.ttf")


def normal_calca(c):
    if c.x > W / 2 - 0.001:
        return (1, 0, 0)
    if c.z > 0.399 and c.y > YF + 0.002:
        return (0, 0, 1)
    if abs(c.z - 0.430) < 0.02 and abs(c.x) < 0.05 and c.y > -0.02:
        return (0.0, c.y, c.z - 0.430)
    return (0, -1, 0)


ob = publicar("Grabadora", bm, [m.name for m in (CAJA, PANEL, CROMO_G, NEGRO, CINTA_G, LETRA, BANDA, ROJO)],
             x=4.6, calcas={MI_CINTA: normal_calca, MI_LETRA: normal_calca, MI_NEGRO: normal_calca})
print(resumen(ob))

# --- caratulas iluminadas y piloto (con emision)
LUZ = m_emisor("Mat_Prop_GrabadoraLuz", (0.95, 0.86, 0.62), (1.0, 0.72, 0.36))
bm = bmesh.new()
for s in (-1, 1):
    box(bm, (s * 0.052, PF - 0.0030, 0.090), (0.062, 0.0004, 0.040), 0)
lathe(bm, [(0.0046, 0.0), (0.0040, -0.0022), (0.0020, -0.0034), (0.0002, -0.0038)], segs=16, mi=0, eje="Y",
      centro=(0.130, PF - 0.0005, 0.165), tapa_ini=True)
ob = publicar("GrabadoraLuz", bm, [LUZ.name], x=4.6)
print(resumen(ob))

# --- carrete (origen en su eje, que corre a lo largo de Y)
ALU_C = m_metal("Mat_Prop_CarreteAluminio", (0.74, 0.74, 0.73), rugos=0.3, oxido=0.2, escala=140.0,
                suciedad=0.7, variacion=0.4)
PACK = nuevo_mat("Mat_Prop_CarreteCinta")[0]
nt = PACK.node_tree
nd = Nodos(nt)
anillos = nd.n("ShaderNodeTexWave", wave_type="RINGS", rings_direction="Y")
nd.link(nd.coord(), anillos.inputs["Vector"])
anillos.inputs["Scale"].default_value = 180.0
anillos.inputs["Distortion"].default_value = 0.6
c_pack = nd.mezcla(anillos.outputs["Fac"], (0.13, 0.07, 0.035), (0.22, 0.13, 0.07))
b_pack = [n for n in nt.nodes if n.type == "BSDF_PRINCIPLED"][0]
salida(nd, b_pack, c_pack, 0.3, 0.0)
OSC_C = m_color("Mat_Prop_CarreteOscuro", (0.04, 0.04, 0.04), rugos=0.6, ruido=0.1)

RR = 0.064
bm = bmesh.new()
for y in (-0.0062, 0.0062):
    e = 0.0006
    lathe(bm, [(RR - 0.009, y - e), (RR, y - e), (RR, y + e), (RR - 0.009, y + e), (RR - 0.009, y - e)],
          segs=48, mi=0, eje="Y")
    lathe(bm, [(0.004, y - e), (0.020, y - e), (0.020, y + e), (0.004, y + e), (0.004, y - e)],
          segs=24, mi=0, eje="Y")
    for k in range(3):
        a = R(90) + k * TAU / 3
        lathe(bm, [(0.019, y - e), (RR - 0.008, y - e), (RR - 0.008, y + e), (0.019, y + e), (0.019, y - e)],
              segs=6, mi=0, eje="Y", arco=(a - R(24), a + R(24)), cerrar_arco=True)
lathe(bm, [(0.020, -0.0056), (0.043, -0.0056), (0.043, 0.0056), (0.020, 0.0056), (0.020, -0.0056)], segs=48,
      mi=1, eje="Y")
lathe(bm, [(0.0045, -0.0075), (0.0045, 0.0075)], segs=12, mi=2, eje="Y", tapa_ini=True, tapa_fin=True)
for k in range(3):
    a = R(30) + k * TAU / 3
    box(bm, (0.0042 * math.cos(a), -0.0070, 0.0042 * math.sin(a)), (0.0016, 0.0010, 0.0016), 0)
ob = publicar("Carrete", bm, [ALU_C.name, PACK.name, OSC_C.name], x=5.0)
print(resumen(ob))

# =============================================================== MESITA
MADERA_X = m_madera("Mat_Prop_MaderaMesa", (0.24, 0.13, 0.07), escala=5.0, eje="X", desgaste=0.45, manchas=0.6)
MADERA_Z = m_madera("Mat_Prop_MaderaPatas", (0.22, 0.12, 0.065), escala=5.0, eje="Z", desgaste=0.45, manchas=0.5)
JALADERA = m_metal("Mat_Prop_Jaladera", (0.55, 0.48, 0.34), rugos=0.35, oxido=0.5, escala=150.0, suciedad=0.7)

TX, TY, TZ = 0.72, 0.46, 0.74
bm = bmesh.new()
box(bm, (0, 0, TZ - 0.014), (TX, TY, 0.028), 0, bev=0.004, segs=2)
for sx in (-1, 1):
    for sy in (-1, 1):
        x, y = sx * (TX / 2 - 0.045), sy * (TY / 2 - 0.045)
        antes = set(bm.verts)
        box(bm, (x, y, (TZ - 0.028) / 2), (0.042, 0.042, TZ - 0.028), 1, bev=0.003)
        for v in nuevos(bm, antes):
            if v.co.z < 0.3:
                k = 0.72 + 0.28 * (v.co.z / 0.3)
                v.co.x = x + (v.co.x - x) * k
                v.co.y = y + (v.co.y - y) * k
# faldon y cajon
for sy in (-1, 1):
    box(bm, (0, sy * (TY / 2 - 0.035), TZ - 0.073), (TX - 0.11, 0.020, 0.090), 0, bev=0.002)
for sx in (-1, 1):
    box(bm, (sx * (TX / 2 - 0.035), 0, TZ - 0.073), (0.020, TY - 0.11, 0.090), 0, bev=0.002)
box(bm, (0.0, -(TY / 2 - 0.028), TZ - 0.073), (0.300, 0.008, 0.072), 0, bev=0.002)
for x in (-0.05, 0.05):
    tnlib.cyl(bm, (x, -(TY / 2 - 0.020), TZ - 0.073), 0.004, 0.004, 0.010, 2, segs=10, axis="Y")
tnlib.cyl(bm, (0.0, -(TY / 2 - 0.013), TZ - 0.073), 0.0045, 0.0045, 0.110, 2, segs=12, axis="X")
# travesanos abajo
for sx in (-1, 1):
    box(bm, (sx * (TX / 2 - 0.045), 0, 0.14), (0.022, TY - 0.10, 0.030), 1, bev=0.002)
box(bm, (0, 0, 0.14), (TX - 0.10, 0.022, 0.030), 0, bev=0.002)
ob = publicar("Mesita", bm, [MADERA_X.name, MADERA_Z.name, JALADERA.name], x=5.6)
print(resumen(ob))

# =============================================================== PAPELES
HOJA = m_papel("Mat_Prop_Hoja", (0.82, 0.79, 0.68), manchas=0.9, escala=35.0)
TINTA_P = m_color("Mat_Prop_TintaMaquina", (0.10, 0.10, 0.12), rugos=0.8, ruido=0.45, escala=300.0)
PASTA = m_papel("Mat_Prop_PastaLibreta", (0.30, 0.38, 0.34), manchas=0.8, escala=25.0)
CANTO = m_papel("Mat_Prop_CantoLibreta", (0.80, 0.76, 0.62), manchas=0.5, escala=60.0, rayado=("Z", 0.0006))
MI_HOJA, MI_TINTA, MI_PASTA, MI_CANTO = range(4)

bm = bmesh.new()


def hoja(M, rizo=0.0, lineas=(), sem=0.0):
    """Hoja carta con renglones; `rizo` levanta la esquina de +X+Y.

    lineas = [(texto, alto)]: con texto va letra de verdad (solo lo que se tiene que poder
    leer); con None van trazos, que desde lejos se leen igual y cuestan 2 triangulos."""
    AX, AY = 0.216, 0.279
    nx, ny = 6, 8
    antes = set(bm.verts)
    filas = []
    for j in range(ny + 1):
        fila = []
        for i in range(nx + 1):
            fila.append(bm.verts.new(((i / nx - 0.5) * AX, (j / ny - 0.5) * AY, 0.0)))
        filas.append(fila)
    for j in range(ny):
        for i in range(nx):
            f = bm.faces.new((filas[j][i], filas[j][i + 1], filas[j + 1][i + 1], filas[j + 1][i]))
            f.material_index = MI_HOJA
            f.smooth = True
    y = AY / 2 - 0.030
    for txt, alto in lineas:
        if txt:
            texto(bm, txt, alto, Matrix.Translation((-AX / 2 + 0.020, y, 0.00025)), MI_TINTA,
                  fuente_ttf="arialbd.ttf", alinear="LEFT", ancho_max=AX - 0.04, resol=1)
        else:
            x = -AX / 2 + 0.020
            fin = AX / 2 - 0.020 - rnd.uniform(0.0, 0.06)
            while x < fin:
                w = rnd.uniform(0.008, 0.030)
                q = [bm.verts.new((x, y, 0.00025)), bm.verts.new((min(x + w, fin), y, 0.00025)),
                     bm.verts.new((min(x + w, fin), y + alto * 0.55, 0.00025)),
                     bm.verts.new((x, y + alto * 0.55, 0.00025))]
                bm.faces.new(q).material_index = MI_TINTA
                x += w + rnd.uniform(0.003, 0.006)
        y -= max(0.010, alto * 2.6)
    for v in nuevos(bm, antes):
        u = max(0.0, (v.co.x + v.co.y) / (AX / 2 + AY / 2) - 0.45) / 0.55
        v.co.z += rizo * u * u + 0.0006 * noise.noise(Vector((v.co.x * 30.0, v.co.y * 30.0, sem)))
    mover(nuevos(bm, antes), M)


REPORTE = [("REPORTE DE MANTENIMIENTO", 0.0042), ("Docencia 4 - Subestación B", 0.0032),
           (None, 0.0030), (None, 0.0030), ("Falla: fusible principal quemado.", 0.0030),
           (None, 0.0030), (None, 0.0030), (None, 0.0030), (None, 0.0030), (None, 0.0030),
           (None, 0.0030), (None, 0.0030), (None, 0.0030)]
NOTA = [("CINTA 3 - NO BORRAR", 0.0045), ("Si escuchas esto, graba tu", 0.0034),
        ("nombre y la hora. Aquí no", 0.0034), ("entra... creo.", 0.0034)]
hoja(Matrix.Translation((-0.06, 0.02, 0.0004)) @ Matrix.Rotation(R(8), 4, "Z"), rizo=0.004,
     lineas=REPORTE, sem=1.0)
hoja(Matrix.Translation((0.10, -0.03, 0.0009)) @ Matrix.Rotation(R(-17), 4, "Z"), rizo=0.012,
     lineas=NOTA, sem=2.0)
hoja(Matrix.Translation((0.01, 0.10, 0.0002)) @ Matrix.Rotation(R(31), 4, "Z"), rizo=0.002,
     lineas=[(None, 0.0030)] * 16, sem=3.0)
# libreta cerrada encima
LX2, LY2, LZ2 = 0.150, 0.210, 0.012
M_L = Matrix.Translation((-0.10, -0.06, 0.0012)) @ Matrix.Rotation(R(-6), 4, "Z")
antes = set(bm.verts)
box(bm, (0, 0, 0.0008), (LX2, LY2, 0.0016), MI_PASTA, bev=0.0005)
box(bm, (0, 0, LZ2 - 0.0008), (LX2, LY2, 0.0016), MI_PASTA, bev=0.0005)
box(bm, (0.002, 0, LZ2 / 2), (LX2 - 0.006, LY2 - 0.006, LZ2 - 0.003), MI_CANTO)
tnlib.cyl(bm, (-LX2 / 2 + 0.001, 0, LZ2 / 2), LZ2 / 2, LZ2 / 2, LY2, MI_PASTA, segs=10, axis="Y")
box(bm, (0.010, 0.030, LZ2 + 0.0002), (0.090, 0.040, 0.0004), MI_HOJA)
texto(bm, "BITÁCORA", 0.0070, Matrix.Translation((0.010, 0.032, LZ2 + 0.0006)), MI_TINTA,
      fuente_ttf="arialbd.ttf", resol=1)
texto(bm, "VIGILANCIA - 2019", 0.0034, Matrix.Translation((0.010, 0.020, LZ2 + 0.0006)), MI_TINTA,
      fuente_ttf="arialbd.ttf", resol=1)
mover(nuevos(bm, antes), M_L)
ob = publicar("Papeles", bm, [m.name for m in (HOJA, TINTA_P, PASTA, CANTO)], x=6.4,
             calcas={MI_HOJA: (0, 0, 1), MI_TINTA: (0, 0, 1)})
print(resumen(ob))

guardar()
