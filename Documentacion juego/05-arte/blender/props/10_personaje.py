import bpy, bmesh, sys, importlib, math, random
from mathutils import Vector, Matrix, noise
p = r"C:\Users\oscar\Documents\Documentacion juego\05-arte\blender\props"
if p not in sys.path: sys.path.insert(0, p)
import proplib; importlib.reload(proplib)
from proplib import *
from tnlib import cyl          # proplib solo reexporta box/commit/coll

# Personaje del jugador (hoja de referencia del usuario: sudadera guinda con el escudo de la
# universidad, mochila, pantalon de carga, botas). El juego es en primera persona: el cuerpo
# se ve en los reflejos y en su sombra, y las manos se ven siempre.
#
# Va por piezas separadas porque NO hay hueso ni animacion: en Unity, CuerpoJugador gira cada
# pieza sobre su articulacion (paso, respiracion, cabeza que sigue a la camara). Por eso el
# origen de cada pieza es su articulacion y no la base:
#
#   BK_Cuerpo     origen en los PIES     (torso, pelvis, cuello, cabeza, capucha, escudo)
#   BK_BrazoDer   origen en el HOMBRO    (manga + mano relajada, cuelga hacia -Z)
#   BK_BrazoIzq   espejo del anterior
#   BK_PiernaDer  origen en la CADERA    (pantalon + bota)
#   BK_PiernaIzq  espejo
#   BK_Mochila    origen donde toca la ESPALDA
#   BK_ManoDer    origen en la MUNECA    (antebrazo + mano de primera persona)
#   BK_ManoIzq    espejo (esta lleva la linterna)
#
# Medidas: 1.75 m de estatura. Blender Z arriba y frente a -Y; en Unity queda +Z (el export
# es el mismo de siempre: unity = (-x, z, -y)).

abrir()
rnd = random.Random(77)
R = math.radians

# ============================================================== materiales

TELA = m_tela("Mat_Pj_Sudadera", (0.255, 0.055, 0.085), escala=38.0, suciedad=0.55)
PANT = m_tela("Mat_Pj_Pantalon", (0.175, 0.170, 0.135), escala=30.0, suciedad=0.7)
NYLON = m_tela("Mat_Pj_Mochila", (0.075, 0.075, 0.085), escala=70.0, suciedad=0.6)
PIEL = m_piel("Mat_Pj_Piel", (0.63, 0.44, 0.34))
PELO = m_color("Mat_Pj_Pelo", (0.055, 0.045, 0.040), rugos=0.72, ruido=0.30, escala=90.0)
OJO = m_color("Mat_Pj_Ojo", (0.085, 0.075, 0.070), rugos=0.25, ruido=0.05, escala=200.0)
CUERO = m_cuero("Mat_Pj_Bota", (0.115, 0.085, 0.065))
SUELA = m_plastico("Mat_Pj_Suela", (0.065, 0.065, 0.068), rugos=0.72, suciedad=0.8, escala=45.0)
ESCUDO = m_color("Mat_Pj_Escudo", (0.845, 0.800, 0.690), rugos=0.55, ruido=0.22, escala=120.0)
LETRA = m_color("Mat_Pj_Letra", (0.215, 0.045, 0.070), rugos=0.6, ruido=0.15, escala=150.0)
CORDON = m_tela("Mat_Pj_Cordon", (0.72, 0.68, 0.58), escala=220.0, suciedad=0.5)
HERRAJE = m_metal("Mat_Pj_Herraje", (0.42, 0.42, 0.43), rugos=0.45, oxido=0.35, escala=140.0)

# ============================================================== geometria de apoyo

N_SUP = 2.35         # exponente de la superelipse: 2 = elipse, mas = mas cuadrado
SEGS = 16


def perfil(w, d, n=N_SUP, segs=SEGS, cx=0.0, cy=0.0):
    """Contorno cerrado (superelipse) de ancho w en X y fondo d en Y."""
    pts = []
    for i in range(segs):
        a = TAU * i / segs
        ca, sa = math.cos(a), math.sin(a)
        x = math.copysign(abs(ca) ** (2.0 / n), ca) * w * 0.5
        y = math.copysign(abs(sa) ** (2.0 / n), sa) * d * 0.5
        pts.append((cx + x, cy + y))
    return pts


def loft(bm, secciones, mi=0, tapa_ini=True, tapa_fin=True, suave=True):
    """secciones = [(z, [(x, y), ...]), ...] con el mismo numero de puntos en todas."""
    anillos = [[bm.verts.new((x, y, z)) for x, y in pts] for z, pts in secciones]
    n = len(anillos[0])
    caras = []
    for k in range(len(anillos) - 1):
        A, B = anillos[k], anillos[k + 1]
        for i in range(n):
            j = (i + 1) % n
            try:
                f = bm.faces.new((A[i], A[j], B[j], B[i]))
            except ValueError:
                continue
            f.material_index = mi
            f.smooth = suave
            caras.append(f)
    for fila, cerrar, inv in ((anillos[0], tapa_ini, True), (anillos[-1], tapa_fin, False)):
        if not cerrar:
            continue
        f = bm.faces.new(list(reversed(fila)) if inv else fila)
        f.material_index = mi
        caras.append(f)
    return caras


def interp(tabla, z):
    """Interpola (ancho, fondo) de una tabla [(z, w, d), ...] ordenada por z."""
    if z <= tabla[0][0]:
        return tabla[0][1], tabla[0][2]
    if z >= tabla[-1][0]:
        return tabla[-1][1], tabla[-1][2]
    for (z0, w0, d0), (z1, w1, d1) in zip(tabla, tabla[1:]):
        if z0 <= z <= z1:
            t = (z - z0) / (z1 - z0)
            return w0 + (w1 - w0) * t, d0 + (d1 - d0) * t
    return tabla[-1][1], tabla[-1][2]


def mirar(bm, verts, sx):
    """Refleja en X lo que se acaba de construir (para el lado opuesto)."""
    if sx > 0:
        return
    for v in verts:
        v.co.x = -v.co.x


# ============================================================== CUERPO

# sudadera suelta: hombros anchos, cintura recogida, ruedo a media cadera
SEC_TORSO = [
    (0.885, 0.404, 0.258), (0.935, 0.394, 0.250), (1.005, 0.372, 0.236),
    (1.080, 0.376, 0.238), (1.170, 0.396, 0.248), (1.260, 0.420, 0.256),
    (1.340, 0.438, 0.252), (1.410, 0.428, 0.240), (1.450, 0.368, 0.222),
    (1.487, 0.248, 0.195), (1.508, 0.166, 0.160),
]
SEC_PELVIS = [(0.760, 0.276, 0.205), (0.820, 0.310, 0.222), (0.880, 0.326, 0.232),
              (0.950, 0.318, 0.226)]
HOMBRO_Z = 1.380
CADERA_Z = 0.860


def piel_torso(x, z, fuera=0.004):
    """Punto de la superficie del torso (lado -Y, el frente) a esa altura."""
    w, d = interp(SEC_TORSO, z)
    t = min(abs(x) / (w * 0.5), 0.998)
    y = -(d * 0.5) * (1.0 - t ** N_SUP) ** (1.0 / N_SUP)
    return y - fuera


bm = bmesh.new()
MT, MP, MPI, MPE, MO, ME, ML, MC = 0, 1, 2, 3, 4, 5, 6, 7   # tela, pantalon, piel, pelo, ojo, escudo, letra, cordon

loft(bm, [(z, perfil(w, d)) for z, w, d in SEC_TORSO], MT)
loft(bm, [(z, perfil(w, d)) for z, w, d in SEC_PELVIS], MP)

# cuello y cabeza (la cabeza es mas honda que ancha: se estira en Y despues)
lathe(bm, [(0.055, 1.450), (0.053, 1.498), (0.051, 1.530), (0.053, 1.562)], segs=14, mi=MPI,
      eje="Z", tapa_ini=True, tapa_fin=False)
antes = set(bm.verts)
PERFIL_CAB = [(0.032, 1.540), (0.052, 1.554), (0.066, 1.574), (0.077, 1.602), (0.0835, 1.636),
              (0.0855, 1.672), (0.0825, 1.706), (0.070, 1.732), (0.048, 1.748)]
lathe(bm, PERFIL_CAB, segs=18, mi=MPI, eje="Z", tapa_ini=True, tapa_fin=True)
cabeza = [v for v in bm.verts if v not in antes]
for v in cabeza:
    v.co.y = v.co.y * 1.14 + 0.006          # craneo mas largo hacia atras

# pelo: casquete completo arriba y un arco que baja por la nuca
lathe(bm, [(0.0895, 1.686), (0.0865, 1.712), (0.074, 1.736), (0.050, 1.754), (0.0, 1.7585)],
      segs=18, mi=MPE, eje="Z", tapa_ini=True, tapa_fin=False)
lathe(bm, [(0.0905, 1.598), (0.0915, 1.634), (0.0925, 1.670), (0.0905, 1.692)],
      segs=14, mi=MPE, eje="Z", arco=(R(14), R(166)), cerrar_arco=True)

# cara: nariz, cejas y ojos sobre la superficie del craneo
def piel_cara(x, z, r_extra=0.0):
    """Superficie de la cabeza (frente, -Y) a esa altura."""
    rs = [r for r, zz in PERFIL_CAB]
    zs = [zz for r, zz in PERFIL_CAB]
    r = rs[0]
    for i in range(len(zs) - 1):
        if zs[i] <= z <= zs[i + 1]:
            t = (z - zs[i]) / (zs[i + 1] - zs[i])
            r = rs[i] + (rs[i + 1] - rs[i]) * t
            break
    else:
        r = rs[-1] if z > zs[-1] else rs[0]
    r += r_extra
    t = min(abs(x) / r, 0.985)
    return (-r * math.sqrt(1.0 - t * t)) * 1.14 + 0.006


caja_rot(bm, (0.0, piel_cara(0.0, 1.638) + 0.007, 1.638), (0.020, 0.028, 0.032), (R(-8), 0, 0),
         MPI, bev=0.004)
for sx in (-1, 1):
    caja_rot(bm, (sx * 0.030, piel_cara(0.030, 1.686) - 0.001, 1.686), (0.032, 0.010, 0.008),
             (0, 0, sx * R(7)), MPE, bev=0.003)
    cyl(bm, (sx * 0.031, piel_cara(0.031, 1.669) - 0.002, 1.669), 0.0115, 0.0115, 0.008,
        MO, segs=12, axis="Y")

# capucha caida: cuello de rollo y el gorro amontonado en la espalda
toro(bm, (0.0, 0.006, 1.494), 0.101, 0.034, 22, 8, MT, eje="Z")
loft(bm, [(z, perfil(w, d, cy=cy)) for z, w, d, cy in
          [(1.270, 0.170, 0.086, 0.132), (1.330, 0.250, 0.130, 0.148),
           (1.410, 0.296, 0.158, 0.158), (1.480, 0.284, 0.150, 0.152),
           (1.535, 0.216, 0.110, 0.134), (1.562, 0.140, 0.072, 0.118)]], MT)

# bolsa canguro: rejilla pegada al frente, con faldon hasta la tela
FX, FZ = 9, 5
rej, borde = [], []
for iz in range(FZ):
    z = 0.955 + (1.075 - 0.955) * iz / (FZ - 1)
    fila = []
    for ix in range(FX):
        x = -0.132 + 0.264 * ix / (FX - 1)
        fuera = 0.020 * math.sin(math.pi * min(1.0, max(0.0, (ix / (FX - 1.0)))) ) ** 0.6
        fuera *= 0.35 + 0.65 * math.sin(math.pi * iz / (FZ - 1.0)) ** 0.5
        fila.append(bm.verts.new((x, piel_torso(x, z, 0.004 + fuera), z)))
    rej.append(fila)
for iz in range(FZ - 1):
    for ix in range(FX - 1):
        f = bm.faces.new((rej[iz][ix], rej[iz][ix + 1], rej[iz + 1][ix + 1], rej[iz + 1][ix]))
        f.material_index = MT
        f.smooth = True
# faldon: une el contorno de la rejilla con la tela del torso
anillo = ([(0, ix) for ix in range(FX)] + [(iz, FX - 1) for iz in range(1, FZ)]
          + [(FZ - 1, ix) for ix in range(FX - 2, -1, -1)] + [(iz, 0) for iz in range(FZ - 2, 0, -1)])
pegados = {}
for iz, ix in anillo:
    v = rej[iz][ix]
    pegados[(iz, ix)] = bm.verts.new((v.co.x, piel_torso(v.co.x, v.co.z, 0.0015), v.co.z))
for k in range(len(anillo)):
    a, b = anillo[k], anillo[(k + 1) % len(anillo)]
    try:
        f = bm.faces.new((rej[a[0]][a[1]], pegados[a], pegados[b], rej[b[0]][b[1]]))
        f.material_index = MT
        f.smooth = True
    except ValueError:
        pass

# cordones de la capucha
for sx in (-1, 1):
    pts = []
    for k in range(7):
        t = k / 6.0
        z = 1.472 - 0.150 * t
        x = sx * (0.028 + 0.010 * t + 0.006 * math.sin(t * 4.0))
        pts.append((x, piel_torso(x, z, 0.008 + 0.004 * math.sin(t * 3.0)), z))
    tubo(bm, pts, 0.0045, segs=6, mi=MC)
    cyl(bm, pts[-1], 0.0055, 0.0055, 0.014, MC, segs=8, axis="Z")

# escudo de la UTEZ en el pecho (plano, se dobla sobre la tela)
def en_pecho(x, z, fuera):
    return (x, piel_torso(x, z, fuera), z)


CX, CZ = 0.072, 1.232        # centro del escudo (pecho izquierdo del personaje)
for mi, esc, fuera in ((ML, 1.0, 0.0055), (ME, 0.86, 0.0075)):
    # contorno de escudo: hombros rectos y punta abajo
    cont = [(-0.048, 0.052), (0.048, 0.052), (0.048, -0.004), (0.036, -0.030),
            (0.0, -0.058), (-0.036, -0.030), (-0.048, -0.004)]
    vs = [bm.verts.new(en_pecho(CX + dx * esc, CZ + dz * esc, fuera)) for dx, dz in cont]
    c = bm.verts.new(en_pecho(CX, CZ + 0.004, fuera))
    for k in range(len(vs)):
        f = bm.faces.new((c, vs[k], vs[(k + 1) % len(vs)]))
        f.material_index = mi
        f.smooth = True
antes_txt = set(bm.verts)
texto(bm, "UTEZ", 0.020, en_cara((CX, 0.0, CZ + 0.008), (1, 0, 0), (0, 0, 1), (0, -1, 0)), ML,
      fuente_ttf="arialbd.ttf", ancho_max=0.070)
texto(bm, "DOCENCIA 4", 0.0062, en_cara((CX, 0.0, CZ - 0.020), (1, 0, 0), (0, 0, 1), (0, -1, 0)),
      ML, fuente_ttf="arial.ttf", ancho_max=0.072)
for v in [v for v in bm.verts if v not in antes_txt]:
    v.co.y = piel_torso(v.co.x, v.co.z, 0.0095)

ob = publicar("Cuerpo", bm, [m.name for m in (TELA, PANT, PIEL, PELO, OJO, ESCUDO, LETRA, CORDON)],
              x=0.0, calcas={ME: radial, ML: radial})
print(resumen(ob))


# ============================================================== BRAZOS (cuerpo)

def brazo(sx):
    """Manga + mano relajada colgando. Origen en el hombro, crece hacia -Z."""
    bm = bmesh.new()
    T, P = 0, 1
    # manga: del hombro al puno, con el codo apenas marcado
    loft(bm, [(z, perfil(w, d, n=2.2, segs=12, cx=cx))
              for z, w, d, cx in [(0.072, 0.086, 0.090, -0.006), (0.052, 0.126, 0.126, -0.002),
                                  (0.024, 0.150, 0.150, 0.001), (-0.020, 0.158, 0.156, 0.004),
                                  (-0.120, 0.140, 0.140, 0.010), (-0.250, 0.122, 0.122, 0.016),
                                  (-0.300, 0.112, 0.112, 0.018), (-0.400, 0.100, 0.100, 0.020),
                                  (-0.455, 0.098, 0.098, 0.020), (-0.470, 0.092, 0.092, 0.020)]],
         T)
    # mano: dedos hacia abajo, palma hacia el muslo y pulgar al frente
    M = en_cara((0.020, 0.004, -0.474), (0, -1, 0), (0, 0, 1), (-1, 0, 0))
    mano(bm, M, P, agarre=(R(16), R(22), R(16)), pulgar=R(18), escala=1.0)
    for v in bm.verts:                      # el brazo cae con un poco de apertura
        t = max(0.0, -v.co.z) / 0.62
        v.co.x += 0.055 * t * t
        v.co.y += 0.012 * t
    mirar(bm, bm.verts, sx)
    if sx < 0:
        bmesh.ops.reverse_faces(bm, faces=bm.faces[:])
    return bm


def mano(bm, M, mi, agarre=(R(35), R(45), R(35)), pulgar=R(35), escala=1.0, mi_manga=None):
    """Mano en su marco local: palma en XY, dedos hacia -Y, palma mirando a +Z, pulgar a +X.

    `agarre` es cuanto dobla cada falange. Devuelve los vertices creados."""
    antes = set(bm.verts)
    s = escala
    box(bm, (0.0, -0.052 * s, 0.0), (0.084 * s, 0.100 * s, 0.030 * s), mi, bev=0.010 * s, segs=2)
    # monticulo del pulgar
    box(bm, (0.030 * s, -0.030 * s, 0.004 * s), (0.030 * s, 0.056 * s, 0.026 * s), mi,
        bev=0.009 * s, segs=2)

    dedos = [(0.030, 0.98), (0.010, 1.0), (-0.011, 0.95), (-0.031, 0.82)]
    for dx, k in dedos:
        largos = [0.040 * k * s, 0.027 * k * s, 0.021 * k * s]
        pts = [Vector((dx * s, -0.100 * s, 0.002 * s))]
        ang = 0.0
        for i, L in enumerate(largos):
            ang += agarre[i]
            pts.append(pts[-1] + Vector((0.0, -math.cos(ang), math.sin(ang))) * L)
        r0 = 0.0092 * s * (0.86 + 0.14 * k)
        tubo(bm, pts, lambda t, r0=r0: r0 * (1.0 - 0.28 * t), segs=7, mi=mi)
    # pulgar: sale del monticulo hacia el frente y se cierra sobre la palma
    pts = [Vector((0.042 * s, -0.052 * s, 0.006 * s))]
    ang = pulgar
    for L in (0.032 * s, 0.024 * s):
        pts.append(pts[-1] + Vector((-math.sin(ang) * 0.55, -math.cos(ang), math.sin(ang) * 0.9)) * L)
        ang += pulgar * 0.8
    tubo(bm, pts, lambda t: 0.0105 * s * (1.0 - 0.25 * t), segs=7, mi=mi)

    if mi_manga is not None:      # puno de la manga tapando la muneca
        lathe(bm, [(0.048 * s, 0.028 * s), (0.050 * s, 0.006 * s), (0.047 * s, -0.016 * s)],
              segs=12, mi=mi_manga, eje="Y", tapa_ini=False, tapa_fin=False)

    creados = [v for v in bm.verts if v not in antes]
    mover(creados, M)
    return creados


for sx, nombre in ((-1, "BrazoDer"), (1, "BrazoIzq")):
    # derecha del personaje = +X de Unity = -X de Blender
    ob = publicar(nombre, brazo(sx), [TELA.name, PIEL.name], x=0.6 * (1 if sx < 0 else -1))
    print(resumen(ob))


# ============================================================== PIERNAS

def pierna(sx):
    """Pantalon de carga + bota. Origen en la cadera, crece hacia -Z."""
    bm = bmesh.new()
    P, C, S = 0, 1, 2
    loft(bm, [(z, perfil(w, d, n=2.4, segs=12, cx=cx))
              for z, w, d, cx in [(0.040, 0.196, 0.200, 0.0), (-0.030, 0.204, 0.212, 0.002),
                                  (-0.140, 0.190, 0.202, 0.006), (-0.270, 0.170, 0.186, 0.008),
                                  (-0.380, 0.154, 0.170, 0.006), (-0.470, 0.146, 0.164, 0.002),
                                  (-0.560, 0.140, 0.160, -0.002), (-0.630, 0.138, 0.164, -0.004),
                                  (-0.672, 0.144, 0.172, -0.004)]], P)
    # bolsa de carga en el muslo, con tapa
    caja_rot(bm, (0.098, 0.004, -0.235), (0.030, 0.104, 0.130), (0, 0, 0), P, bev=0.008)
    caja_rot(bm, (0.100, 0.004, -0.178), (0.034, 0.110, 0.028), (R(4), 0, 0), P, bev=0.006)
    # bota: suela, caña y casquillo
    # la suela llega al piso (-0.860) y la cana arranca justo arriba de ella: sin escalones
    box(bm, (0.0, -0.030, -0.849), (0.100, 0.252, 0.022), S, bev=0.006, segs=2)
    box(bm, (0.0, -0.032, -0.835), (0.104, 0.256, 0.010), C, bev=0.004)
    loft(bm, [(z, perfil(w, d, n=2.5, segs=12, cy=cy))
              for z, w, d, cy in [(-0.838, 0.098, 0.250, -0.030), (-0.812, 0.100, 0.246, -0.031),
                                  (-0.788, 0.100, 0.236, -0.035), (-0.760, 0.100, 0.210, -0.045),
                                  (-0.734, 0.100, 0.182, -0.050), (-0.708, 0.100, 0.162, -0.046),
                                  (-0.678, 0.102, 0.156, -0.036), (-0.640, 0.104, 0.154, -0.028),
                                  (-0.600, 0.106, 0.156, -0.022)]],
         C)
    # cordones cruzados
    for k in range(4):
        z = -0.700 + 0.026 * k
        caja_rot(bm, (0.0, -0.095 + 0.006 * k, z), (0.070, 0.012, 0.007), (R(6), 0, 0), S, bev=0.002)
    mirar(bm, bm.verts, sx)
    if sx < 0:
        bmesh.ops.reverse_faces(bm, faces=bm.faces[:])
    return bm


for sx, nombre in ((-1, "PiernaDer"), (1, "PiernaIzq")):
    ob = publicar(nombre, pierna(sx), [PANT.name, CUERO.name, SUELA.name],
                  x=1.1 * (1 if sx < 0 else -1))
    print(resumen(ob))


# ============================================================== MOCHILA

bm = bmesh.new()
NY, CO, HE = 0, 1, 2
loft(bm, [(z, perfil(w, d, n=2.6, segs=14, cy=cy))
          for z, w, d, cy in [(-0.230, 0.230, 0.150, 0.088), (-0.190, 0.262, 0.176, 0.092),
                              (-0.090, 0.286, 0.196, 0.096), (0.020, 0.290, 0.198, 0.096),
                              (0.110, 0.280, 0.186, 0.092), (0.160, 0.244, 0.156, 0.086),
                              (0.185, 0.180, 0.112, 0.080)]], NY)
# bolsa de enfrente y cierre
loft(bm, [(z, perfil(w, d, n=2.6, segs=12, cy=cy))
          for z, w, d, cy in [(-0.170, 0.180, 0.070, 0.180), (-0.100, 0.208, 0.086, 0.186),
                              (-0.020, 0.212, 0.088, 0.186), (0.030, 0.196, 0.076, 0.180)]], NY)
for z in (-0.030, 0.118):
    caja_rot(bm, (0.0, 0.196 if z < 0 else 0.196, z), (0.196, 0.012, 0.010), (0, 0, 0), CO, bev=0.003)
# tirantes: pasan por encima de los hombros
for sx in (-1, 1):
    pts = [(sx * 0.082, 0.070, 0.150), (sx * 0.090, 0.020, 0.215), (sx * 0.086, -0.060, 0.205),
           (sx * 0.074, -0.110, 0.130), (sx * 0.066, -0.118, 0.020), (sx * 0.070, -0.100, -0.070)]
    tubo(bm, pts, lambda t: 0.020 - 0.006 * t, segs=6, mi=CO)
    caja_rot(bm, (sx * 0.070, -0.104, -0.045), (0.036, 0.020, 0.030), (0, 0, 0), HE, bev=0.004)
# jaladera de arriba
tubo(bm, [(-0.035, 0.120, 0.180), (-0.020, 0.150, 0.205), (0.020, 0.150, 0.205),
          (0.035, 0.120, 0.180)], 0.010, segs=6, mi=CO)
ob = publicar("Mochila", bm, [NYLON.name, CORDON.name, HERRAJE.name], x=1.7)
print(resumen(ob))


# ============================================================== MANOS (primera persona)

def mano_fp(sx):
    """Antebrazo + mano para la camara. Origen en la MUNECA; el antebrazo va hacia +Y
    (en Unity, hacia atras) y los dedos hacia -Y (adelante)."""
    bm = bmesh.new()
    T, P = 0, 1
    # antebrazo con manga: eje a lo largo de Y (del codo, atras, a la muneca en el origen)
    antes = set(bm.verts)
    lathe(bm, [(0.044, 0.010), (0.050, 0.045), (0.057, 0.110), (0.062, 0.190), (0.064, 0.270),
               (0.063, 0.330), (0.052, 0.352)], segs=14, mi=T, eje="Y",
          tapa_ini=True, tapa_fin=True)
    for v in [v for v in bm.verts if v not in antes]:
        v.co.z -= 0.30 * max(0.0, v.co.y)      # el codo queda mas abajo que la muneca
    lathe(bm, [(0.049, 0.048), (0.053, 0.020), (0.049, -0.006)], segs=14, mi=T, eje="Y",
          tapa_ini=False, tapa_fin=False)
    # La mano cierra alrededor de su X local, asi que esa X es el eje de lo que agarra:
    #   derecha (la de los objetos): eje VERTICAL, la lata o el ladrillo van parados dentro
    #     del puno, con el pulgar arriba y los dedos al frente;
    #   izquierda (la de la linterna): eje HACIA ADELANTE, empunada como una antorcha, con
    #     los dedos hacia abajo.
    if sx < 0:
        marco = Matrix.Rotation(R(-12), 4, "Y") @ en_cara((0, 0, 0), (0, 0, 1), (0, 1, 0), (-1, 0, 0))
    else:
        marco = Matrix.Rotation(R(-14), 4, "X") @ en_cara((0, 0, 0), (0, -1, 0), (0, 0, 1), (-1, 0, 0))
    mano(bm, marco, P, agarre=(R(44), R(54), R(40)), pulgar=R(30), escala=1.02)
    mirar(bm, bm.verts, sx)
    if sx < 0:
        bmesh.ops.reverse_faces(bm, faces=bm.faces[:])
    return bm


for sx, nombre in ((-1, "ManoDer"), (1, "ManoIzq")):
    ob = publicar(nombre, mano_fp(sx), [TELA.name, PIEL.name], x=2.3 * (1 if sx < 0 else -1))
    print(resumen(ob))

guardar()
