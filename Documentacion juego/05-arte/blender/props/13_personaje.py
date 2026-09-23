import bpy, bmesh, sys, importlib, math, os, random
from mathutils import Vector, Matrix, noise
p = r"C:\Users\oscar\Documents\Documentacion juego\05-arte\blender\props"
if p not in sys.path: sys.path.insert(0, p)
import proplib; importlib.reload(proplib)
from proplib import *
import criatura; importlib.reload(criatura)
from criatura import *
import silueta; importlib.reload(silueta)
import manos; importlib.reload(manos)
import numpy as np

# El personaje del jugador, hecho desde la hoja de referencia del usuario
# (05-arte/referencias/personaje_hoja_original.jpg: de frente, de lado y los detalles).
#
# Dos cosas lo hacen igual a la hoja:
#   1. MEDIDAS: cada sección del cuerpo sale de la silueta de la hoja (frente: el ancho;
#      lado: el fondo y dónde queda el centro, porque viene encorvado). 1.76 m = 1450 px:
#          X = (x - 564) * S       Z = (1505 - y) * S       Y = (1506 - x_lado) * S
#      El pelo, además, se infla hasta tocar el contorno de la hoja (ajustar_a_silueta).
#   2. TEXTURA PROYECTADA: la malla alta lleva un material que pinta la propia hoja encima
#      (de frente lo que mira al frente, de lado lo demás) y se hornea a la malla de juego.
#      La sudadera con su escudo, la mugre, la cara y la mochila son las de la referencia.
#      Las manos van con piel procedural: en la hoja una tiene la linterna encima.
#
# La linterna va en la mano DERECHA, como en la hoja (ronda 5: en primera persona solo se ve
# la derecha, que lleva la linterna o lo del acceso rápido). La izquierda cuelga abierta.
#
# Salen: BK_Personaje (juego, con pesos y UV), BK_PersonajeAlto (para hornear), Arm_Personaje.
proplib.ARCHIVO = os.path.join(proplib.RAIZ, "TN_UTEZ_Personajes.blend")
abrir()
R = math.radians
S = 0.001214
HOJA = r"C:\Users\oscar\Documents\Documentacion juego\05-arte\referencias\personaje_hoja_original.jpg"
V = lambda x, y, z: Vector((x, y, z))


def X(x): return (x - 564) * S
def Z(y): return (1505 - y) * S
def Yl(x): return (1506 - x) * S


def mez(a, b, t):
    return a.lerp(b, t)


for n in [o.name for o in bpy.data.objects if o.name.startswith(("BK_Personaje", "Arm_Personaje", "pj_"))]:
    bpy.data.objects.remove(bpy.data.objects[n], do_unlink=True)

# ============================================================== la hoja: silueta y colores
os.makedirs(OUT_BAKE, exist_ok=True)
RUTA_M = os.path.join(OUT_BAKE, "ref_personaje_mascara.npy")
# los colores salen de la hoja con el escudo UTEZ (escudo_utez.py); si no está, de la original
HOJA_COLOR = os.path.join(OUT_BAKE, "ref_personaje_hoja_utez.png")
if not os.path.exists(HOJA_COLOR):
    HOJA_COLOR = HOJA
RUTA_R = os.path.join(OUT_BAKE, "ref_personaje_rellena" + ("_utez" if HOJA_COLOR != HOJA else "") + ".png")
if os.path.exists(RUTA_M) and os.path.exists(RUTA_R):
    MASC = np.load(RUTA_M)
else:
    px = silueta.cargar(HOJA)
    H_, W_, _ = px.shape
    m = np.zeros((H_, W_), bool)
    for x0, x1 in ((60, 1040), (1060, 1900)):
        m[:, x0:x1] = silueta.mascara(px[:, x0:x1], umbral=0.05)
    m[1506:, :] = False              # sombra en el piso
    m[945:, :335] = False            # haz de la linterna (frente)
    m[880:, 1690:1900] = False       # haz de la linterna (lado)
    m = silueta.rellenar_huecos(m)
    MASC = m.copy()
    np.save(RUTA_M, MASC)
    if HOJA_COLOR != HOJA:
        px = silueta.cargar(HOJA_COLOR)
    # De lado, la mano y la linterna tapan la cadera y el muslo: esa franja se cubre con el
    # pantalón de más abajo (si no, el muslo saldría pintado con la linterna).
    px[792:968, 1435:1700] = px[997:1173, 1435:1700]
    m[792:968, 1435:1700] = m[997:1173, 1435:1700]
    # El fondo alrededor de la figura toma el color del borde más cercano: en las orillas de
    # la malla la proyección no debe pintar gris de estudio. (Solo las dos vistas; los
    # recuadros de detalle de la derecha no se usan.)
    A = 1960
    col = px[:, :A] * m[:, :A, None]
    peso = m[:, :A].astype(np.float32)
    for _ in range(48):
        acc = np.zeros_like(col)
        cuenta = np.zeros_like(peso)
        for dy, dx in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            acc += np.roll(np.roll(col, dy, 0), dx, 1)
            cuenta += np.roll(np.roll(peso, dy, 0), dx, 1)
        nuevo = (cuenta > 0) & (peso == 0)
        col[nuevo] = acc[nuevo] / cuenta[nuevo][:, None]
        peso[nuevo] = 1.0
    px[:, :A] = col
    img = bpy.data.images.new("ref_rellena", W_, H_, alpha=False)
    a = np.ones((H_, W_, 4), np.float32)
    a[..., :3] = px
    img.pixels = a[::-1].ravel()
    img.filepath_raw = RUTA_R
    img.file_format = "PNG"
    img.save()
    bpy.data.images.remove(img)
    print("hoja preparada:", RUTA_R)


def proy_frente(co):
    return 564 + co[:, 0] / S, 1505 - co[:, 2] / S


def proy_lado(co):
    return 1506 - co[:, 1] / S, 1505 - co[:, 2] / S


# ============================================================== materiales
def material_proyeccion():
    """La hoja pintada sobre el modelo: de frente (X, Z) y de lado (Y, Z) según la normal."""
    img = bpy.data.images.load(RUTA_R, check_existing=True)
    img.reload()
    W, H = img.size
    mp = bpy.data.materials.get("Mat_Pj_Proyeccion") or bpy.data.materials.new("Mat_Pj_Proyeccion")
    mp.use_nodes = True
    nt = mp.node_tree
    nt.nodes.clear()
    sal = nt.nodes.new("ShaderNodeOutputMaterial")
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    nt.links.new(bsdf.outputs[0], sal.inputs[0])
    tc = nt.nodes.new("ShaderNodeTexCoord")
    sep = nt.nodes.new("ShaderNodeSeparateXYZ")
    nt.links.new(tc.outputs["Object"], sep.inputs[0])

    def lineal(entrada, a, b):
        m1 = nt.nodes.new("ShaderNodeMath")
        m1.operation = "MULTIPLY_ADD"
        nt.links.new(entrada, m1.inputs[0])
        m1.inputs[1].default_value = a
        m1.inputs[2].default_value = b
        return m1.outputs[0]

    def textura(u, v):
        c = nt.nodes.new("ShaderNodeCombineXYZ")
        nt.links.new(u, c.inputs[0])
        nt.links.new(v, c.inputs[1])
        ti = nt.nodes.new("ShaderNodeTexImage")
        ti.image = img
        ti.extension = "EXTEND"
        ti.interpolation = "Cubic"
        nt.links.new(c.outputs[0], ti.inputs[0])
        return ti.outputs["Color"]

    def rango(entrada, a, b):
        """0 en a, 1 en b (lineal, recortado)."""
        n = nt.nodes.new("ShaderNodeMapRange")
        nt.links.new(entrada, n.inputs["Value"])
        n.inputs["From Min"].default_value = a
        n.inputs["From Max"].default_value = b
        return n.outputs["Result"]

    def por(a, b):
        n = nt.nodes.new("ShaderNodeMath")
        n.operation = "MULTIPLY"
        nt.links.new(a, n.inputs[0])
        nt.links.new(b, n.inputs[1])
        return n.outputs[0]

    def mezcla(f, a, b, color=True):
        n = nt.nodes.new("ShaderNodeMix")
        n.data_type = "RGBA" if color else "FLOAT"
        nt.links.new(f, n.inputs["Factor"])
        if color:
            nt.links.new(a, n.inputs[6])
            nt.links.new(b, n.inputs[7])
            return n.outputs[2]
        nt.links.new(a, n.inputs[2])
        nt.links.new(b, n.inputs[3])
        return n.outputs[0]

    # imagen: x_frente = 564 + X/S ; x_lado = 1506 - Y/S ; fila = 1505 - Z/S (v va de abajo)
    v = lineal(sep.outputs["Z"], 1.0 / (S * H), 1.0 - 1505.0 / H)
    c_fr = textura(lineal(sep.outputs["X"], 1.0 / (S * W), 564.0 / W), v)
    c_la = textura(lineal(sep.outputs["Y"], -1.0 / (S * W), 1506.0 / W), v)
    # la espalda de la mochila: el recuadro "Backpack Details" de la hoja (visto desde atrás,
    # por eso la X va al revés); abajo, donde el recuadro se corta, se refleja
    K = 0.00106
    zr = nt.nodes.new("ShaderNodeMath")
    zr.operation = "SUBTRACT"
    nt.links.new(sep.outputs["Z"], zr.inputs[0])
    zr.inputs[1].default_value = 1.13
    ab = nt.nodes.new("ShaderNodeMath")
    ab.operation = "ABSOLUTE"
    nt.links.new(zr.outputs[0], ab.inputs[0])
    v_mo = lineal(ab.outputs[0], 1.0 / (K * H), 1.0 - (800.0 + (1.49 - 1.13) / K) / H)
    c_mo = textura(lineal(sep.outputs["X"], -1.0 / (K * W), 2470.0 / W), v_mo)

    geo = nt.nodes.new("ShaderNodeNewGeometry")
    sn = nt.nodes.new("ShaderNodeSeparateXYZ")
    nt.links.new(geo.outputs["Normal"], sn.inputs[0])
    ny = sn.outputs["Y"]
    # cuánto de frente: normal.y = -0.40 todavía de lado, -0.72 ya de frente. En la cara se
    # usa el frente casi siempre: de lado la nariz y los pómulos quedan en el borde del perfil
    # y salían con parches de luz.
    fw = rango(ny, -0.40, -0.72)
    fw_cara = rango(ny, -0.02, -0.28)
    cara = por(rango(sep.outputs["Z"], 1.462, 1.485), rango(sep.outputs["Y"], -0.120, -0.150))
    fw = mezcla(cara, fw, fw_cara, color=False)
    color = mezcla(fw, c_la, c_fr)
    # lo que mira hacia atrás no está en la hoja: de lado quedaría rayado. Las piernas y la
    # cadera toman la tela del frente; la espalda de la mochila, su recuadro de detalle.
    bw = rango(ny, 0.22, 0.55)
    piernas = rango(sep.outputs["Z"], 1.000, 0.970)
    mochila = por(rango(sep.outputs["Y"], 0.215, 0.250), rango(sep.outputs["Z"], 0.970, 1.000))
    atras = mezcla(piernas, c_la, c_fr)
    atras = mezcla(mochila, atras, c_mo)
    color = mezcla(bw, color, atras)
    nt.links.new(color, bsdf.inputs["Base Color"])
    bsdf.inputs["Roughness"].default_value = 0.82
    return mp


PROY = material_proyeccion()
PIEL = m_piel("Mat_Pj_Piel", (0.17, 0.100, 0.075), mugre=0.7)      # medido en la cara y la mano de la hoja
MATS = [PROY.name, PIEL.name, PROY.name]     # el 3er hueco (la misma proyección) marca la cabeza: se hornea aparte
MC, MPI, MCAB = 0, 1, 2

# ============================================================== huesos
J = {"pelvis": V(0, 0.010, 0.800), "lumbar": V(0, 0.010, 0.930), "pecho": V(0, -0.005, 1.150),
     "hombros": V(0, -0.030, 1.400), "nuca": V(0, -0.095, 1.530), "coronilla": V(0, -0.120, 1.745)}
BRAZO = {  # hombro, codo, muñeca, fin de la mano (frente: X de la hoja; lado: Y)
    "R": (V(-0.195, -0.050, 1.370), V(-0.262, -0.085, 1.085), V(-0.304, -0.036, 0.912), V(-0.304, -0.040, 0.770)),
    "L": (V(0.198, -0.050, 1.370), V(0.270, -0.085, 1.085), V(0.310, -0.036, 0.912), V(0.312, -0.042, 0.800)),
}
PIERNA = {  # cadera, rodilla, tobillo, punta del pie
    "R": (V(-0.100, 0.012, 0.790), V(-0.150, 0.026, 0.405), V(-0.163, 0.075, 0.090), V(-0.180, -0.160, 0.030)),
    "L": (V(0.105, 0.012, 0.790), V(0.165, 0.026, 0.405), V(0.190, 0.075, 0.090), V(0.222, -0.155, 0.030)),
}
HUESOS = [("Cadera", None, J["pelvis"], J["lumbar"]),
          ("Espalda", "Cadera", J["lumbar"], J["pecho"]),
          ("Pecho", "Espalda", J["pecho"], J["hombros"]),
          ("Cuello", "Pecho", J["hombros"], J["nuca"]),
          ("Cabeza", "Cuello", J["nuca"], J["coronilla"]),
          ("Mochila", "Pecho", V(0, 0.215, 1.030), V(0, 0.215, 1.420))]
for L in "RL":
    s = -1 if L == "R" else 1
    h, c, m_, fin = BRAZO[L]
    ca, ro, to, pu = PIERNA[L]
    HUESOS += [(f"Clavicula.{L}", "Pecho", V(s * 0.030, -0.030, 1.385), h),
               (f"Brazo.{L}", f"Clavicula.{L}", h, c),
               (f"Antebrazo.{L}", f"Brazo.{L}", c, m_),
               (f"Mano.{L}", f"Antebrazo.{L}", m_, fin),
               (f"Muslo.{L}", "Cadera", ca, ro),
               (f"Pierna.{L}", f"Muslo.{L}", ro, to),
               (f"Pie.{L}", f"Pierna.{L}", to, pu)]

FUENTES, CUERPO = [], []


def pieza(bm, huesos, nombre="pieza"):
    me = malla_de_bm(nombre, bm)
    FUENTES.append((me, huesos))
    CUERPO.append(me)
    return me


# ============================================================== torso (sudadera y cadera)
# (fila de la hoja, medio ancho de frente [m], x del frente de lado, x de la espalda de lado)
# La espalda, donde la tapa la mochila, se estima siguiendo la que se ve arriba y abajo.
TORSO = [(898, 0.196, 1590, 1404), (870, 0.202, 1590, 1396), (840, 0.193, 1600, 1383),
         (810, 0.193, 1612, 1374), (790, 0.198, 1618, 1370), (770, 0.194, 1613, 1370),
         (750, 0.194, 1608, 1378), (720, 0.188, 1633, 1371), (690, 0.193, 1635, 1368),
         (650, 0.196, 1627, 1385), (610, 0.193, 1621, 1392), (560, 0.192, 1624, 1398),
         (510, 0.192, 1631, 1402), (460, 0.190, 1642, 1404), (420, 0.188, 1638, 1406),
         (380, 0.190, 1640, 1410), (350, 0.180, 1637, 1415), (325, 0.155, 1630, 1425),
         (306, 0.112, 1615, 1440), (293, 0.070, 1600, 1455)]
SECC = []
for y, rx, xf, xb in suavizar_tabla(TORSO, 4):
    yf, yb = Yl(xf), Yl(xb)
    cy = (yf + yb) * 0.5
    SECC.append((Z(y), 0.0, cy, rx, cy - yf, yb - cy, (2.6, 2.2)))
bm = bmesh.new()
loft_asim(bm, SECC, MC, segs=40)
pieza(bm, ["Cadera", "Espalda", "Pecho"], "torso")


def superficie(x, z, frente=True):
    """Y de la superficie del torso (frente o espalda) en (x, z): para asentar los tirantes."""
    for (z0, _, cy0, rx0, rf0, ra0, _), (z1, _, cy1, rx1, rf1, ra1, _) in zip(SECC, SECC[1:]):
        if z0 <= z <= z1:
            t = (z - z0) / (z1 - z0)
            cy, rx = cy0 + (cy1 - cy0) * t, rx0 + (rx1 - rx0) * t
            r = (rf0 + (rf1 - rf0) * t) if frente else (ra0 + (ra1 - ra0) * t)
            n = 2.6 if frente else 2.2
            k = min(0.999, abs(x) / rx)
            prof = (1.0 - k ** n) ** (1.0 / n) * r
            return cy - prof if frente else cy + prof
    return 0.0


# cuello y capucha caída: un rollo grueso alrededor del cuello, amontonado atrás
bm = bmesh.new()
tubo_elip(bm, [V(0, -0.065, 1.380), V(0, -0.085, 1.470), V(0, -0.105, 1.565)],
          [0.056, 0.054, 0.052], [0.060, 0.058, 0.055], segs=20)
pieza(bm, ["Cuello", "Pecho"], "cuello")
bm = bmesh.new()
esfera(bm, V(0, 0.050, 1.505), (0.112, 0.070, 0.074), 28, 16, MC)       # el gorro caído
esfera(bm, V(0, 0.010, 1.470), (0.140, 0.080, 0.060), 28, 16, MC)       # la base, sobre los hombros
ctrl = [V(0.000, -0.150, 1.418), V(-0.048, -0.150, 1.440), V(-0.080, -0.128, 1.478), V(-0.094, -0.088, 1.512),
        V(-0.094, -0.030, 1.545), V(-0.064, 0.022, 1.570), V(0.000, 0.042, 1.582), V(0.064, 0.022, 1.570),
        V(0.094, -0.030, 1.545), V(0.094, -0.088, 1.512), V(0.080, -0.128, 1.478), V(0.048, -0.150, 1.440),
        V(0.000, -0.150, 1.418)]
aro = curva_suave(ctrl, 61)[:-1]
# el borde de la capucha: tela doblada, más ancha que alta y con grosor desparejo (un tubo
# redondo parejo se veía como el cuello de un traje espacial)
centro = sum(aro, Vector()) / len(aro)
anillos = []
for i, p_ in enumerate(aro):
    t = (aro[(i + 1) % len(aro)] - aro[i - 1]).normalized()
    fuera = p_ - centro
    fuera.z = 0.0
    fuera = (fuera - t * fuera.dot(t)).normalized()
    arriba = t.cross(fuera).normalized()
    if arriba.z < 0:
        arriba = -arriba
    atras = math.sin(math.pi * i / len(aro))                    # 0 adelante, 1 atrás
    ruido = noise.noise(p_ * 40.0)
    a = 0.022 + 0.012 * atras + 0.005 * ruido                   # hacia afuera
    b = 0.015 + 0.008 * atras + 0.003 * ruido                   # hacia arriba
    fila = []
    for k in range(12):
        ang = TAU * k / 12
        fila.append(bm.verts.new(p_ + fuera * (math.cos(ang) * a + 0.006) + arriba * math.sin(ang) * b))
    anillos.append(fila)
for i in range(len(anillos)):
    A_, B_ = anillos[i], anillos[(i + 1) % len(anillos)]
    for k in range(12):
        q_ = (k + 1) % 12
        bm.faces.new((A_[k], A_[q_], B_[q_], B_[k])).smooth = True
pieza(bm, ["Cuello", "Pecho"], "capucha")

# ============================================================== brazos (mangas holgadas)
for L in "RL":
    s = -1 if L == "R" else 1
    h, c, m_, fin = BRAZO[L]
    pts = [h, mez(h, c, 0.5), c, mez(c, m_, 0.45), mez(c, m_, 0.78), mez(c, m_, 0.90), m_,
           m_ + (m_ - c).normalized() * 0.004]
    r = [0.058, 0.061, 0.058, 0.055, 0.051, 0.048, 0.034, 0.032]
    bm = bmesh.new()
    tubo_elip(bm, curva_suave(pts, 28), radios_perfil(28, [(i / 7, x) for i, x in enumerate(r)]),
              radios_perfil(28, [(i / 7, x * 0.95) for i, x in enumerate(r)]), segs=20)
    # el hombro redondo (sin esto el tubo de la manga dejaba una hombrera plana)
    esfera(bm, h + V(s * 0.004, 0.0, 0.004), (0.060, 0.064, 0.060), 24, 16, MC)
    pieza(bm, [f"Brazo.{L}", f"Antebrazo.{L}"], "manga")
    # el puño de la manga: un anillo más grueso encima de la muñeca
    bm = bmesh.new()
    eje = (m_ - c).normalized()
    centro = mez(c, m_, 0.93)
    toro(bm, tuple(centro), 0.041, 0.010, 20, 8, MC, eje="Z")
    M = eje.to_track_quat("Z", "Y").to_matrix()
    for v in bm.verts:
        v.co = centro + (M @ (v.co - centro))
    pieza(bm, [f"Antebrazo.{L}"], "puno")

# ============================================================== piernas (pantalón cargo)
for L in "RL":
    s = -1 if L == "R" else 1
    ca, ro, to, pu = PIERNA[L]
    if L == "R":
        eje_x = [(0.790, -0.100), (0.700, -0.118), (0.613, -0.143), (0.490, -0.147), (0.370, -0.150),
                 (0.250, -0.155), (0.152, -0.159), (0.090, -0.163)]
        ancho = [0.108, 0.090, 0.080, 0.075, 0.073, 0.073, 0.069, 0.064]
    else:
        eje_x = [(0.790, 0.105), (0.700, 0.120), (0.613, 0.132), (0.490, 0.150), (0.370, 0.165),
                 (0.250, 0.174), (0.152, 0.186), (0.090, 0.190)]
        ancho = [0.108, 0.092, 0.086, 0.078, 0.076, 0.073, 0.066, 0.064]
    eje_y = [0.012, 0.008, 0.002, -0.010, 0.030, 0.060, 0.078, 0.080]
    fondo = [0.112, 0.100, 0.094, 0.092, 0.088, 0.084, 0.078, 0.070]
    pts = [V(x, y, z) for (z, x), y in zip(eje_x, eje_y)]
    bm = bmesh.new()
    tubo_elip(bm, curva_suave(pts, 36), radios_perfil(36, [(i / 7, x) for i, x in enumerate(ancho)]),
              radios_perfil(36, [(i / 7, x) for i, x in enumerate(fondo)]), segs=24)
    pieza(bm, [f"Muslo.{L}", f"Pierna.{L}"], "pantalon")
    # bolsas de carga a los lados del muslo, con su solapa
    bm = bmesh.new()
    zc = 0.620
    xc = eje_x[2][1] + s * (ancho[2] - 0.004)
    caja_rot(bm, (xc, 0.004, zc), (0.030, 0.140, 0.180), (0, 0, 0), MC, bev=0.012)
    caja_rot(bm, (xc + s * 0.008, 0.004, zc + 0.080), (0.022, 0.150, 0.040), (0, 0, 0), MC, bev=0.008)
    pieza(bm, [f"Muslo.{L}"], "bolsa")
    # bota: sección redondeada del talón a la punta, la caña y la suela
    giro = R(4.0 if L == "R" else 8.0) * s
    d = V(math.sin(giro), -math.cos(giro), 0.0)
    lat = V(-d.y, d.x, 0.0)
    talon = V(to.x, to.y, 0.0) - d * 0.068
    bm = bmesh.new()
    perfil = [(0.00, 0.046, 0.118), (0.08, 0.050, 0.125), (0.26, 0.052, 0.105), (0.46, 0.053, 0.085),
              (0.66, 0.054, 0.072), (0.82, 0.050, 0.064), (0.93, 0.040, 0.054), (1.00, 0.022, 0.040)]
    # el cuerpo de la bota y, debajo, la suela: la misma huella un poco más ancha y plana
    for extra, alto, z0 in ((0.0, 1.0, 0.016), (0.0045, 0.0, 0.0)):
        anillos = []
        for t, a, hh in perfil:
            c0 = talon + d * (0.300 * t)
            hh = hh * alto + 0.024 * (1.0 - alto)
            fila = []
            for k in range(16):
                ang = TAU * k / 16
                ca_, sa_ = math.cos(ang), math.sin(ang)
                e = 2.6 if sa_ >= 0 else 7.0         # arriba redonda, abajo plana (asienta en la suela)
                x = math.copysign(abs(ca_) ** (2 / e), ca_) * (a + extra)
                z = (math.copysign(abs(sa_) ** (2 / e), sa_) * 0.5 + 0.5) * hh
                fila.append(bm.verts.new(c0 - d * (extra * 0.8 if t == 0.0 else 0.0)
                                         + d * (extra * 0.8 if t == 1.0 else 0.0) + lat * x + V(0, 0, z + z0)))
            anillos.append(fila)
        for i in range(len(anillos) - 1):
            A_, B_ = anillos[i], anillos[i + 1]
            for k in range(16):
                q = (k + 1) % 16
                bm.faces.new((A_[k], A_[q], B_[q], B_[k])).smooth = True
        bm.faces.new(list(reversed(anillos[0])))
        bm.faces.new(anillos[-1])
    tubo_elip(bm, [V(to.x, to.y - 0.005, 0.060), V(to.x, to.y, 0.120), V(to.x, to.y + 0.004, 0.175)],
              [0.056, 0.058, 0.060], [0.062, 0.064, 0.066], segs=16)
    pieza(bm, [f"Pie.{L}", f"Pierna.{L}"], "bota")

# ============================================================== mochila y tirantes
# De la hoja (lado): la mochila va de y=0.99 a 1.49, se recarga en la espalda y su bolsa de
# atrás llega a 0.43 m detrás del centro del cuerpo. (z, frente [y], espalda [y], medio ancho)
bm = bmesh.new()
MOCH = [(0.992, 0.150, 0.270, 0.130), (1.020, 0.140, 0.300, 0.150), (1.120, 0.126, 0.330, 0.160),
        (1.260, 0.114, 0.340, 0.160), (1.380, 0.105, 0.335, 0.155), (1.440, 0.110, 0.300, 0.146),
        (1.475, 0.120, 0.262, 0.125), (1.493, 0.135, 0.222, 0.080)]
loft_asim(bm, [(z, 0.0, (f + b) / 2, rx, (b - f) / 2, (b - f) / 2, 3.0) for z, f, b, rx in suavizar_tabla(MOCH, 3)],
          MC, segs=36)
# bolsa de atrás (la grande, con solapa): (z, centro y, medio ancho, al frente, atrás)
BOLSA = [(1.050, 0.330, 0.095, 0.030, 0.028), (1.090, 0.345, 0.118, 0.040, 0.055),
         (1.150, 0.355, 0.125, 0.050, 0.070), (1.220, 0.355, 0.125, 0.050, 0.066),
         (1.280, 0.350, 0.120, 0.050, 0.050), (1.330, 0.335, 0.105, 0.040, 0.032)]
loft_asim(bm, [(z, 0.0, cy, rx, rf, ra, 3.0) for z, cy, rx, rf, ra in suavizar_tabla(BOLSA, 3)], MC, segs=32)
caja_rot(bm, (0, 0.378, 1.300), (0.235, 0.050, 0.070), (R(-30), 0, 0), MC, bev=0.015)
for s in (-1, 1):
    caja_rot(bm, (s * 0.168, 0.241, 1.180), (0.045, 0.152, 0.160), (0, 0, 0), MC, bev=0.016)
# la solapa de arriba, que cae hacia atrás
caja_rot(bm, (0, 0.228, 1.472), (0.285, 0.170, 0.035), (R(-24), 0, 0), MC, bev=0.014)
pieza(bm, ["Mochila"], "mochila")


def afuera(p):
    return (p - V(0, -0.010, 1.250)).normalized()


bm = bmesh.new()
for s in (-1, 1):
    arriba = [V(s * 0.085, 0.150, 1.448), V(s * 0.112, 0.085, 1.478), V(s * 0.140, 0.000, 1.470),
              V(s * 0.160, -0.075, 1.432)]
    frente = []
    for z, x in ((1.380, 0.172), (1.300, 0.180), (1.210, 0.186), (1.120, 0.188), (1.050, 0.190)):
        frente.append(V(s * x, superficie(x, z) - 0.004, z))
    atras = [V(s * 0.198, -0.020, 1.010), V(s * 0.192, 0.080, 1.000), V(s * 0.165, 0.150, 1.005)]
    cinta(bm, curva_suave(arriba + frente, 40), 0.048, 0.010, afuera, MC)
    cinta(bm, curva_suave([frente[-1], V(s * 0.196, -0.090, 1.030)] + atras, 16), 0.028, 0.008, afuera, MC)
    # la argolla D a la altura del pecho
    toro(bm, (s * 0.176, superficie(0.176, 1.352) - 0.010, 1.352), 0.014, 0.004, 12, 6, MC, eje="Y")
pieza(bm, ["Pecho"], "tirantes")

# ============================================================== fundir el cuerpo
me_cuerpo = fundir("pj_cuerpo", CUERPO, voxel=0.0034, suave=4, factor=0.5)
print("cuerpo fundido:", len(me_cuerpo.polygons), "caras")
# pliegues de tela: ruido estirado ALREDEDOR de brazos y piernas (anillos, como se arruga la
# manga y el pantalón), no a lo largo como el músculo del monstruo
SEGS = []
for L in "RL":
    h, c, m_, fin = BRAZO[L]
    ca, ro, to, pu = PIERNA[L]
    SEGS += [(h, c), (c, m_), (ca, ro), (ro, to)]
SEGS += [(J["pelvis"], J["pecho"]), (J["pecho"], J["hombros"])]
SEG_NP = np.array([[tuple(a), tuple(b)] for a, b in SEGS], dtype=np.float64)
co = np.empty(len(me_cuerpo.vertices) * 3)
me_cuerpo.vertices.foreach_get("co", co)
co = co.reshape(-1, 3)
k_seg, _, _ = huesos_cercanos(co, SEG_NP)
tela = (k_seg < 8) & (co[:, 2] > 0.17) & (co[:, 1] < 0.12)      # mangas y pantalón (no botas ni mochila)
# dos pasadas de distinto tamaño: una sola daba anillos parejos (como muñeco de llantas)
fibras(me_cuerpo, SEG_NP, fuerza=0.0030, escala=7.0, largo=2.5, semilla=5.0, mascara=tela)
fibras(me_cuerpo, SEG_NP, fuerza=0.0014, escala=17.0, largo=1.6, semilla=13.0, mascara=tela)

# ============================================================== cabeza
CC = V(0, -0.130, 1.636)        # centro del cráneo
bm = bmesh.new()
esfera(bm, CC, (0.080, 0.106, 0.098), 48, 32)
# la cara, por secciones: (z, medio ancho, frente [y], donde es más ancha [y], atrás [y], n)
CARA = [(1.474, 0.030, -0.196, -0.120, -0.086, 1.8), (1.486, 0.046, -0.214, -0.116, -0.080, 1.9),
        (1.500, 0.057, -0.226, -0.112, -0.078, 2.0), (1.515, 0.063, -0.221, -0.115, -0.075, 2.0),
        (1.527, 0.067, -0.225, -0.118, -0.072, 2.1), (1.540, 0.070, -0.226, -0.122, -0.070, 2.2),
        (1.552, 0.073, -0.227, -0.126, -0.068, 2.3), (1.566, 0.075, -0.223, -0.130, -0.066, 2.4),
        (1.586, 0.077, -0.221, -0.135, -0.064, 2.5), (1.606, 0.078, -0.222, -0.138, -0.062, 2.6),
        (1.622, 0.078, -0.232, -0.140, -0.060, 2.6), (1.642, 0.077, -0.232, -0.140, -0.060, 2.6),
        (1.664, 0.070, -0.226, -0.140, -0.070, 2.6)]
loft_asim(bm, [(z, 0.0, yw, w, yw - yf, yb - yw, (n, 2.0)) for z, w, yf, yw, yb, n in suavizar_tabla(CARA, 3)],
          0, segs=40)
# nariz: el caballete (inclinado 35 grados), la punta y las alas
esfera(bm, V(0, -0.232, 1.587), (0.0085, 0.011, 0.024), 16, 12, 0, M=Matrix.Rotation(R(-35), 3, "X"))
esfera(bm, V(0, -0.249, 1.566), (0.0125, 0.012, 0.011), 16, 12)
for s in (-1, 1):
    esfera(bm, V(s * 0.0155, -0.236, 1.557), (0.0095, 0.010, 0.0075), 12, 10)
# labios
esfera(bm, V(0, -0.228, 1.5405), (0.024, 0.0085, 0.0062), 20, 12)
esfera(bm, V(0, -0.226, 1.5275), (0.022, 0.0085, 0.0072), 20, 12)
# ojos (el globo asoma un poco entre los párpados)
for s in (-1, 1):
    esfera(bm, V(s * 0.037, -0.202, 1.607), (0.0122, 0.0122, 0.0122), 16, 12)
# orejas: óvalo aplanado, inclinado hacia atrás y separado de la cabeza por detrás
for s in (-1, 1):
    M = Matrix.Rotation(R(-14), 3, "X")
    M = Matrix.Rotation(R(18) * -s, 3, "Z") @ M
    esfera(bm, V(s * 0.084, -0.106, 1.591), (0.0085, 0.0165, 0.0335), 20, 14, 0, M=M)
me_cab = fundir("pj_cab0", [malla_de_bm("pj_cab_base", bm)], voxel=0.0021, suave=3, factor=0.5)

# pelo: la parte de arriba y de atrás del cráneo se infla hasta el contorno de la hoja
co = np.empty(len(me_cab.vertices) * 3)
me_cab.vertices.foreach_get("co", co)
co = co.reshape(-1, 3)
q = co - np.array(CC)
theta = np.arctan2(np.abs(q[:, 0]), -q[:, 1])           # 0 = la cara, pi = la nuca
linea = np.interp(theta, [0.0, 0.55, 0.95, 1.20, 1.45, 1.75, math.pi],
                  [0.030, 0.022, -0.020, -0.012, -0.012, -0.075, -0.105])
pelo = np.clip((q[:, 2] - linea) / 0.010, 0.0, 1.0)
PELO = pelo > 0.5
# la nuca queda dentro de la capucha: ahí no se infla (de lado, la capucha se confundiría con pelo)
inflar = PELO & ((co[:, 2] > 1.585) | (theta < 1.5))
# sobre la frente el contorno de lado es el fleco que CUELGA delante: inflar hasta ahí haría
# una visera; ahí se crece poco y el fleco lo ponen los mechones sueltos
alto_ = np.clip((q[:, 2] - 0.050) / 0.035, 0.0, 1.0)
tope = np.interp(theta, [0.0, 0.5, 0.95, math.pi], [0.012, 0.016, 0.050, 0.050])
tope = tope + (0.050 - tope) * alto_
d = ajustar_a_silueta(me_cab, [(MASC, proy_frente), (MASC, proy_lado)], maximo=0.050, paso=0.001,
                      filtro=inflar, suavizar=10, tope=tope)
print("pelo inflado: media", round(float(d[inflar].mean()), 4), "máx", round(float(d.max()), 4))
# textura de mechones: surcos que bajan desde la coronilla
co = np.empty(len(me_cab.vertices) * 3)
me_cab.vertices.foreach_get("co", co)
co = co.reshape(-1, 3)
nor = np.empty(len(me_cab.vertices) * 3)
me_cab.vertices.foreach_get("normal", nor)
nor = nor.reshape(-1, 3)
nuevo = co.copy()
for i in np.where(pelo > 0)[0]:
    a = math.atan2(q[i, 0], -q[i, 1])
    hh = noise.noise(Vector((math.cos(a) * 9.0, math.sin(a) * 9.0, co[i, 2] * 16.0)))
    hh += 0.5 * noise.noise(Vector((math.cos(a) * 22.0, math.sin(a) * 22.0, co[i, 2] * 30.0 + 7.0)))
    nuevo[i] += nor[i] * hh * 0.006 * pelo[i]
me_cab.vertices.foreach_set("co", nuevo.ravel())
me_cab.update()

# mechones sueltos: el fleco sobre la frente y las puntas paradas de arriba y de atrás
random.seed(11)
bm = bmesh.new()
bm.from_mesh(me_cab)
for k in range(12, 40):
    # (el fleco sobre la frente lo pinta la hoja: como mechones sueltos, de cerca parecían listones)
    if k < 24:      # arriba: echados hacia atrás y a los lados, casi pegados (no parados)
        a = random.uniform(-2.4, 2.4)
        base = CC + V(math.sin(a) * 0.050, -math.cos(a) * 0.060, 0.100)
        dirn = V(math.sin(a) * 0.8, -math.cos(a) * 0.5 + 0.5, random.uniform(-0.35, 0.05)).normalized()
        punta = base + dirn * random.uniform(0.050, 0.080)
    else:           # nuca y sobre las orejas, hacia abajo
        a = random.uniform(1.3, math.pi) * random.choice((-1, 1))
        base = CC + V(math.sin(a) * 0.080, -math.cos(a) * 0.095, 0.030)
        punta = base + V(math.sin(a) * 0.03, -math.cos(a) * 0.035 + 0.01, -random.uniform(0.050, 0.075))
    medio = mez(base, punta, 0.5) + V(0, 0, 0.012)
    pts = curva_suave([base, medio, punta], 8)
    tubo_r(bm, pts, [0.009 * (1 - i / 7) ** 0.8 + 0.0008 for i in range(8)], 6, 0)
me_cab = fundir("pj_cabeza", [malla_de_bm("pj_cab_mechones", bm)], voxel=0.0021, suave=2, factor=0.4)

# esculpir la cara (después de fundir, para que no se pierda)
bm = bmesh.new()
bm.from_mesh(me_cab)
bm.normal_update()
G = []
for s in (-1, 1):
    x = s * 0.037
    G += [((x, -0.214, 1.620), (0.017, 0.010, 0.0045), -0.0030),         # pliegue del párpado
          ((x, -0.214, 1.593), (0.015, 0.010, 0.0050), -0.0022),         # ojera
          ((x * 0.95, -0.232, 1.626), (0.021, 0.012, 0.0065), 0.0040),   # arco de la ceja
          ((s * 0.056, -0.200, 1.584), (0.018, 0.020, 0.013), 0.0035),   # pómulo
          ((s * 0.058, -0.188, 1.545), (0.020, 0.025, 0.020), -0.0045),  # mejilla hundida
          ((s * 0.074, -0.170, 1.628), (0.012, 0.030, 0.020), -0.0030),  # sien
          ((s * 0.030, -0.232, 1.534), (0.006, 0.008, 0.006), -0.0025),  # comisura
          ((s * 0.092, -0.104, 1.585), (0.006, 0.010, 0.015), -0.0045)]  # hueco de la oreja
G += [((0, -0.2365, 1.5338), (0.025, 0.008, 0.0022), -0.0030),       # línea de la boca
      ((0, -0.226, 1.5165), (0.018, 0.008, 0.004), -0.0022)]         # surco del mentón
golpes(bm.verts, G)
me_cab = malla_de_bm("pj_cabeza_final", bm)
FUENTES.append((me_cab, ["Cabeza", "Cuello"]))
print("cabeza:", len(me_cab.polygons), "caras")

# ============================================================== manos (manos.py, piel procedural)
# Las mismas manos que las de primera persona (manos.py), en la muñeca de cada brazo:
#   derecha: empuña la linterna como antorcha, con el tubo HORIZONTAL hacia adelante (así la
#   toma Dev_SetupPersonajeUTEZ: el agarre queda en AGARRE_DER). Como en la hoja y como la
#   mano de primera persona desde la ronda 5 (antes iba en la izquierda),
#   izquierda: abierta y colgando (dedos abajo, palma hacia el muslo, pulgar al frente).
def columnas(x, y, z):
    return Matrix((tuple(x), tuple(y), tuple(z))).transposed()


MANOS = []
AGARRE_DER = None
for L in "RL":
    h, c, m_, fin = BRAZO[L]
    if L == "R":
        bmh, unas, pli = manos.mano(manos.POSE_LINTERNA, "R", MPI, MPI)
        M = columnas(V(0, -1, 0), V(0, 0, 1), V(-1, 0, 0))
        AGARRE_DER = m_ + M @ manos.CIL_LINTERNA[0]
    else:
        bmh, unas, pli = manos.mano(manos.POSE_RELAJADA, "L", MPI, MPI)
        M = columnas(V(0, 1, 0), V(0, 0, 1), V(1, 0, 0))
    manos.colocar(bmh, unas, pli, M, m_)
    me_m = fundir(f"pj_mano_{L}", [malla_de_bm("pj_mano_b", bmh)], voxel=0.0012, suave=4, factor=0.5)
    FUENTES.append((me_m, [f"Mano.{L}", f"Antebrazo.{L}"]))
    MANOS.append(me_m)
print("agarre de la linterna (mano derecha, Blender):", tuple(round(x, 4) for x in AGARRE_DER))


# ============================================================== alta y baja
def juntar(nombre, partes):
    """partes = [(malla, material)]: el material va por pieza (el vóxel lo pierde)."""
    bm = bmesh.new()
    for me, mi in partes:
        n0 = len(bm.faces)
        bm.from_mesh(me)
        for f in list(bm.faces)[n0:]:
            f.material_index = mi
            f.smooth = True
    return publicar(nombre, bm, MATS, x=0.0)


ob_alto = juntar("PersonajeAlto", [(me_cuerpo, MC), (me_cab, MCAB)] + [(m, MPI) for m in MANOS])
bajo = [(decimar(me_cuerpo.copy(), 10000), MC), (decimar(me_cab.copy(), 4200), MCAB)]
bajo += [(decimar(m.copy(), 600), MPI) for m in MANOS]
ob = juntar("Personaje", bajo)
print(resumen(ob_alto))
print(resumen(ob))

arm = armadura("Arm_Personaje", HUESOS)
pesos(ob, arm, FUENTES, suavizados=3)
uv_por_huesos(ob, arm, margen=0.003, frente=(0, -1, 0), escalas={"Cabeza": 2.2, "Cuello": 1.3},
              capas=0.006, tapas=True)
print("armadura:", len(arm.data.bones), "huesos")
guardar()
print("listo")
