import bpy, bmesh, sys, importlib, math, os, random
from mathutils import Vector, Matrix, noise
p = r"C:\Users\oscar\Documents\Documentacion juego\05-arte\blender\props"
if p not in sys.path: sys.path.insert(0, p)
import proplib; importlib.reload(proplib)
from proplib import *
import criatura; importlib.reload(criatura)
from criatura import *
import numpy as np

# El monstruo de la hoja de referencia del usuario (05-arte/referencias/mounstro.jpg):
# cráneo con orejas enormes y tentáculos en la boca, costillar hundido, dos brazos largos que
# reptan con manos de garra, dos "alas" de hueso que suben por encima de la cabeza, piernas
# flexionadas con rodillas enormes y una cola de vértebras.
#
# TODAS las posiciones salen de medir la hoja con una rejilla (frontal: ancho y alto; perfil:
# profundidad) y se revisan con previa_monstruo.py, que pone el modelo en rojo sobre la hoja.
#     X = (xf - 718) * S      Z = (1450 - yf) * S      Y = (xp - 2115) * S      S = 0.0016
# El lado izquierdo de la imagen es el lado DERECHO del monstruo (.R, X negativa).
#
# Salen tres cosas (en TN_UTEZ_Personajes.blend, aparte de los props para no engordarlos):
#   BK_Monstruo       la malla de juego (~60k triángulos) con sus pesos de piel
#   BK_MonstruoAlto   la misma con la carne a resolución completa: solo sirve para hornear
#                     el detalle de músculo en el mapa de normales (alto -> bajo)
#   Arm_Monstruo      la armadura (73 huesos): la anima CriaturaProcedural en Unity

proplib.ARCHIVO = os.path.join(proplib.RAIZ, "TN_UTEZ_Personajes.blend")
abrir()
R = math.radians
S = 0.0016

# ============================================================== materiales
# (ronda 5: carne viva con sangre, ver proplib.materiales_monstruo; 17_monstruo_pintar.py los
# cambia sin volver a modelar)
CARNE_M, GARRA, DIENTE, OREJA, BOCA, OJO = materiales_monstruo()
MC, MG, MD, MO, MB, MOJ = range(6)
MATS = [m.name for m in (CARNE_M, GARRA, DIENTE, OREJA, BOCA, OJO)]

V = lambda x, y, z: Vector((x, y, z))
BAJA = 0.023


def espejo(v):
    return Vector((-v.x, v.y, v.z))


def lado(v, s):
    return v if s < 0 else espejo(v)


def mez(a, b, t):
    return a.lerp(b, t)


# ============================================================== articulaciones
J = {"sacro": V(0, 0.088, 0.808), "pelvis": V(0, 0.070, 0.905), "lumbar": V(0, 0.085, 1.045),
     "torax1": V(0, 0.072, 1.140), "torax2": V(0, 0.050, 1.265), "torax3": V(0, 0.010, 1.390),
     "cuello1": V(0, -0.112, 1.488), "cuello2": V(0, -0.262, 1.560), "nuca": V(0, -0.345, 1.612),
     "coronilla": V(0, -0.50, 1.80 - BAJA)}
COLA = [V(0, 0.088, 0.808), V(0.011, 0.152, 0.752), V(0.035, 0.232, 0.592),
        V(0.067, 0.344, 0.448), V(0.107, 0.488, 0.352), V(0.131, 0.688, 0.296)]
JR = {"hombro": V(-0.295, -0.135, 1.405), "codo": V(-0.470, -0.420, 0.910),
      "muneca": V(-0.653, -0.840, 0.300),
      "cadera": V(-0.110, 0.000, 0.880), "rodilla": V(-0.300, -0.128, 0.500),
      "tobillo": V(-0.280, 0.072, 0.255), "empeine": V(-0.310, -0.030, 0.085),
      "escapula": V(-0.200, 0.030, 1.470), "ala_codo": V(-0.460, 0.300, 1.360),
      "ala_muneca": V(-0.520, 0.300, 2.130), "espolon": V(-0.500, 0.290, 2.300)}
DEDOS_MANO = [
    (V(-0.725, -0.935, 0.185), V(-0.933, -0.985, 0.012)),
    (V(-0.685, -0.950, 0.180), V(-0.845, -1.030, 0.008)),
    (V(-0.645, -0.950, 0.180), V(-0.741, -1.045, 0.008)),
    (V(-0.607, -0.935, 0.185), V(-0.621, -1.015, 0.012)),
    (V(-0.600, -0.880, 0.225), V(-0.530, -0.925, 0.070)),   # pulgar
]
DEDOS_PIE = [
    (V(-0.338, -0.050, 0.080), V(-0.405, -0.170, 0.010)),
    (V(-0.310, -0.062, 0.082), V(-0.320, -0.215, 0.008)),
    (V(-0.282, -0.050, 0.080), V(-0.210, -0.170, 0.010)),
    (V(-0.300, 0.020, 0.090), V(-0.305, 0.115, 0.028)),
]
ALA_A = [V(-1.020, 0.740, 1.550), V(-1.053, 0.760, 0.832), V(-0.909, 0.700, 0.456)]
ALA_B = [V(-0.877, 0.580, 1.536), V(-0.925, 0.500, 0.960), V(-0.805, 0.420, 0.624)]
pts_cola = curva_suave(COLA, 14)
rc = radios_perfil(14, [(0, 0.036), (0.3, 0.028), (0.7, 0.017), (1.0, 0.009)])

# ============================================================== registro de piezas
FUENTES = []        # (malla, [huesos]): de dónde sale cada vértice, para los pesos
CARNE = []          # se funde con vóxeles
DETALLE = []        # va tal cual (delgado)
SEGMENTOS = []      # huesos del esqueleto Skin: guían las fibras


class Parte:
    def __init__(self, huesos, carne=True):
        self.bm = bmesh.new()
        self.huesos = huesos
        self.carne = carne

    def fin(self, nombre="parte"):
        me = malla_de_bm(nombre, self.bm)
        FUENTES.append((me, self.huesos))
        (CARNE if self.carne else DETALLE).append(me)
        return me


def skin(lista, huesos, subdiv=2):
    """Cadena de articulaciones con radio -> malla (modificador Skin)."""
    e = Esqueleto()
    for n, pp, r in lista:
        e.j(n, pp, r)
    e.e(*[n for n, _, _ in lista])
    me = evaluar(e.objeto("skin", subdiv))
    FUENTES.append((me, huesos))
    CARNE.append(me)
    for (a, pa, _), (b, pb, _) in zip(lista, lista[1:]):
        SEGMENTOS.append((tuple(pa), tuple(pb)))
    return me


# ============================================================== huesos (armadura)
HUESOS = []


def hueso(n, padre, a, b):
    HUESOS.append((n, padre, Vector(a), Vector(b)))


hueso("Cadera", None, J["pelvis"], J["lumbar"])
hueso("Espalda1", "Cadera", J["lumbar"], J["torax1"])
hueso("Espalda2", "Espalda1", J["torax1"], J["torax2"])
hueso("Pecho", "Espalda2", J["torax2"], J["torax3"])
hueso("Cuello1", "Pecho", J["torax3"], J["cuello1"])
hueso("Cuello2", "Cuello1", J["cuello1"], J["cuello2"])
hueso("Cuello3", "Cuello2", J["cuello2"], J["nuca"])
hueso("Cabeza", "Cuello3", J["nuca"], J["coronilla"])
IC = [0, 3, 6, 9, 11, 13]
for k in range(5):
    hueso(f"Cola{k + 1}", "Cadera" if k == 0 else f"Cola{k}", pts_cola[IC[k]], pts_cola[IC[k + 1]])
for s, L in ((-1, "R"), (1, "L")):
    g = lambda k: lado(JR[k], s)
    kn = sum((lado(n0, s) for n0, _ in DEDOS_MANO[:4]), Vector()) / 4
    hueso(f"Clavicula.{L}", "Pecho", V(s * 0.03, -0.25, 1.43), g("hombro"))
    hueso(f"Brazo.{L}", f"Clavicula.{L}", g("hombro"), g("codo"))
    hueso(f"Antebrazo.{L}", f"Brazo.{L}", g("codo"), g("muneca"))
    hueso(f"Mano.{L}", f"Antebrazo.{L}", g("muneca"), kn)
    for i, (n0, t0) in enumerate(DEDOS_MANO):
        hueso(f"Dedo{i + 1}.{L}", f"Mano.{L}", lado(n0, s), lado(t0, s))
    hueso(f"Muslo.{L}", "Cadera", g("cadera"), g("rodilla"))
    hueso(f"Pierna.{L}", f"Muslo.{L}", g("rodilla"), g("tobillo"))
    hueso(f"Pie.{L}", f"Pierna.{L}", g("tobillo"), g("empeine"))
    tp = sum((lado(t0, s) for _, t0 in DEDOS_PIE[:3]), Vector()) / 3
    hueso(f"Dedos.{L}", f"Pie.{L}", g("empeine"), tp)
    hueso(f"AlaHumero.{L}", "Pecho", g("escapula"), g("ala_codo"))
    hueso(f"AlaAntebrazo.{L}", f"AlaHumero.{L}", g("ala_codo"), g("ala_muneca"))
    for nombre, hs in (("A", ALA_A), ("B", ALA_B)):
        k1, k2, pt = (lado(x, s) for x in hs)
        hueso(f"Ala{nombre}1.{L}", f"AlaAntebrazo.{L}", g("ala_muneca"), k1)
        hueso(f"Ala{nombre}2.{L}", f"Ala{nombre}1.{L}", k1, k2)
        hueso(f"Ala{nombre}3.{L}", f"Ala{nombre}2.{L}", k2, pt)

# ============================================================== esqueleto Skin (por cadenas)
skin([("c_sacro", J["sacro"], 0.034), ("c_pelvis", J["pelvis"], 0.040),
      ("c_lumbar", J["lumbar"], 0.033), ("c_torax1", J["torax1"], 0.045),
      ("c_torax2", J["torax2"], 0.055), ("c_torax3", J["torax3"], 0.060),
      ("c_cuello1", J["cuello1"], 0.048), ("c_cuello15", mez(J["cuello1"], J["cuello2"], 0.5), 0.040),
      ("c_cuello2", J["cuello2"], 0.037), ("c_nuca", J["nuca"], 0.042)],
     ["Cadera", "Espalda1", "Espalda2", "Pecho", "Cuello1", "Cuello2", "Cuello3"])
skin([(f"cola_{i}", pts_cola[i], rc[i]) for i in range(14)], ["Cola1", "Cola2", "Cola3", "Cola4", "Cola5"])

for s, L in ((-1, "R"), (1, "L")):
    h, c, m = (lado(JR[k], s) for k in ("hombro", "codo", "muneca"))
    kn = sum((lado(n0, s) for n0, _ in DEDOS_MANO[:4]), Vector()) / 4
    skin([("b1", h, 0.052), ("b2", mez(h, c, 0.25), 0.043), ("b3", mez(h, c, 0.62), 0.032),
          ("b4", mez(h, c, 0.9), 0.028), ("b5", c, 0.034), ("b6", mez(c, m, 0.12), 0.031),
          ("b7", mez(c, m, 0.5), 0.026), ("b8", mez(c, m, 0.85), 0.022), ("b9", m, 0.028),
          ("b10", mez(m, kn, 0.5), 0.034), ("b11", kn, 0.030)],
         [f"Brazo.{L}", f"Antebrazo.{L}", f"Mano.{L}"])
    for i, (n0, t0) in enumerate(DEDOS_MANO):
        n0, t0 = lado(n0, s), lado(t0, s)
        d = t0 - n0
        pip = n0 + d * 0.36 + V(0, 0, 0.055)
        dip = n0 + d * 0.68 + V(0, 0, 0.035)
        base = n0 + d * 0.90 + V(0, 0, 0.012)
        k = 0.82 if i == 4 else 1.0
        skin([("a", mez(m, n0, 0.7), 0.020 * k), ("b", n0, 0.023 * k), ("c", mez(n0, pip, 0.5), 0.016 * k),
              ("d", pip, 0.019 * k), ("e", mez(pip, dip, 0.5), 0.014 * k), ("f", dip, 0.016 * k),
              ("g", base, 0.011 * k)], [f"Dedo{i + 1}.{L}", f"Mano.{L}"])
    ca, ro, to, em = (lado(JR[k], s) for k in ("cadera", "rodilla", "tobillo", "empeine"))
    skin([("p1", ca, 0.056), ("p2", mez(ca, ro, 0.3), 0.052), ("p3", mez(ca, ro, 0.72), 0.041),
          ("p4", mez(ca, ro, 0.93), 0.050), ("p5", ro, 0.058), ("p6", mez(ro, to, 0.18), 0.037),
          ("p7", mez(ro, to, 0.55), 0.027), ("p8", to, 0.034), ("p9", mez(to, em, 0.5), 0.026),
          ("p10", em, 0.030)], [f"Muslo.{L}", f"Pierna.{L}", f"Pie.{L}"])
    for i, (n0, t0) in enumerate(DEDOS_PIE):
        n0, t0 = lado(n0, s), lado(t0, s)
        d = t0 - n0
        skin([("a", n0, 0.020), ("b", n0 + d * 0.5 + V(0, 0, 0.028), 0.015),
              ("c", n0 + d * 0.86 + V(0, 0, 0.010), 0.012)], [f"Dedos.{L}", f"Pie.{L}"])
    es, ac, am = (lado(JR[k], s) for k in ("escapula", "ala_codo", "ala_muneca"))
    skin([("a1", es, 0.048), ("a2", mez(es, ac, 0.5), 0.040), ("a3", ac, 0.052),
          ("a4", mez(ac, am, 0.2), 0.044), ("a5", mez(ac, am, 0.55), 0.036), ("a6", mez(ac, am, 0.85), 0.040),
          ("a7", am, 0.050), ("a8", lado(JR["espolon"], s) - V(0, 0, 0.05), 0.024)],
         [f"AlaHumero.{L}", f"AlaAntebrazo.{L}"])
    for nombre, hs in (("A", ALA_A), ("B", ALA_B)):
        k1, k2, pt = (lado(x, s) for x in hs)
        br = 0.034 if nombre == "A" else 0.030
        skin([("0", mez(am, k1, 0.05), br), ("1", mez(am, k1, 0.5), br * 0.70), ("2", mez(am, k1, 0.93), br * 0.62),
              ("3", k1, br * 0.82), ("4", mez(k1, k2, 0.08), br * 0.58), ("5", mez(k1, k2, 0.55), br * 0.46),
              ("6", mez(k1, k2, 0.93), br * 0.52), ("7", k2, br * 0.70), ("8", mez(k2, pt, 0.3), br * 0.42),
              ("9", mez(k2, pt, 0.8), br * 0.30)],
             [f"Ala{nombre}1.{L}", f"Ala{nombre}2.{L}", f"Ala{nombre}3.{L}"])

# ============================================================== músculos y huesos
COST = []
for i in range(8):
    t = i / 7.0
    COST.append(dict(z=1.395 - 0.290 * t, rx=0.130 + 0.070 * math.sin(math.pi * (0.25 + 0.75 * t)) - 0.02 * t,
                     ry=0.188 - 0.02 * abs(t - 0.4), caida=0.085 + 0.050 * t, t=t))
yc = -0.138
pt_ = Parte(["Pecho", "Espalda2", "Espalda1"])
secc = [(1.445, 0, -0.10, 0.105, 0.105, 2.2)]
for c in COST:
    secc.append((c["z"] - c["caida"] * 0.35, 0, yc, c["rx"] - 0.013, c["ry"] - 0.013, 2.3))
secc += [(1.070, 0, -0.03, 0.060, 0.090, 2.2), (1.030, 0, 0.0, 0.034, 0.075, 2.2)]
loft_z(pt_.bm, secc)
for c in COST:
    for s in (-1, 1):
        pts = [V(s * c["rx"] * math.sin(a), yc + c["ry"] * math.cos(a), c["z"] - c["caida"] * (1 - math.cos(a)) * 0.5)
               for a in (0.12 + (2.72 - 0.25 * c["t"]) * k / 17 for k in range(18))]
        tubo_r(pt_.bm, pts, radios_perfil(18, [(0, 0.0125), (0.3, 0.0115), (1.0, 0.009)]), 8)
for s in (-1, 1):
    fr = []
    for c in COST[4:]:
        a = 0.12 + (2.72 - 0.25 * c["t"])
        fr.append(V(s * c["rx"] * math.sin(a), yc + c["ry"] * math.cos(a), c["z"] - c["caida"] * (1 - math.cos(a)) * 0.5))
    tubo_r(pt_.bm, curva_suave([V(0, -0.300, 1.175)] + fr[::-1], 14), [0.010] * 14, 8)
esfera(pt_.bm, (0, -0.314, 1.290), (0.024, 0.013, 0.115), 12, 16)
esfera(pt_.bm, (0, -0.010, 1.060), (0.034, 0.085, 0.075), 20, 14)
pt_.fin("costillar")

pt_ = Parte(["Pecho", "Clavicula.R", "Clavicula.L", "Cuello1"])
esfera(pt_.bm, (0, -0.110, 1.400), (0.150, 0.118, 0.066), 32, 16)           # cintura escapular (más angosta)
pt_.fin("cintura")

for s, L in ((-1, "R"), (1, "L")):
    hs = lado(JR["hombro"], s)
    c_, m_ = lado(JR["codo"], s), lado(JR["muneca"], s)
    pt_ = Parte([f"Brazo.{L}", f"Clavicula.{L}", "Pecho"])
    musculo(pt_.bm, hs + V(s * 0.02, 0.01, 0.06), c_, 0.10, 0.062, 0.14, aplanar=0.72)   # deltoides
    pt_.fin("deltoides")
    pt_ = Parte(["Pecho", "Cuello1", f"Clavicula.{L}"])
    musculo(pt_.bm, V(s * 0.03, -0.09, 1.50), V(s * 0.30, -0.11, 1.43), 0.5, 0.044, 0.15, aplanar=0.55)
    musculo(pt_.bm, V(s * 0.02, -0.30, 1.35), V(s * 0.29, -0.17, 1.40), 0.5, 0.050, 0.15, aplanar=0.45)
    tubo_r(pt_.bm, curva_suave([(s * 0.03, -0.300, 1.432), (s * 0.15, -0.26, 1.455), (s * 0.28, -0.16, 1.432)], 10),
           radios_perfil(10, [(0, 0.015), (0.5, 0.013), (1, 0.017)]), 10)
    pt_.fin("trapecio")
    pt_ = Parte(["Espalda2", "Pecho", f"AlaHumero.{L}"])
    musculo(pt_.bm, V(s * 0.12, 0.02, 1.18), V(s * 0.27, -0.08, 1.38), 0.5, 0.045, 0.14, aplanar=0.5)
    esfera(pt_.bm, (s * 0.160, 0.052, 1.380), (0.070, 0.018, 0.090), 20, 14, M=Matrix.Rotation(R(-s * 12), 3, "Y"))
    pt_.fin("espalda")
    pt_ = Parte([f"Brazo.{L}"])
    musculo(pt_.bm, hs, c_, 0.27, 0.054, 0.18)
    musculo(pt_.bm, hs, c_, 0.50, 0.040, 0.14, giro=0.6)
    pt_.fin("biceps")
    pt_ = Parte([f"Antebrazo.{L}"])
    musculo(pt_.bm, c_, m_, 0.17, 0.040, 0.16)
    eje = (m_ - c_).normalized()
    orto = eje.orthogonal().normalized()
    for k in range(3):
        off = Matrix.Rotation(TAU * k / 3 + 0.4, 3, eje) @ orto * 0.026
        tubo_r(pt_.bm, curva_suave([c_.lerp(m_, 0.12) + off * 0.8, c_.lerp(m_, 0.55) + off, m_ + off * 0.55], 14),
               radios_perfil(14, [(0, 0.008), (0.5, 0.006), (1, 0.005)]), 6)
    pt_.fin("antebrazo")
    kn = sum((lado(n0, s) for n0, _ in DEDOS_MANO[:4]), Vector()) / 4
    pt_ = Parte([f"Mano.{L}"])
    musculo(pt_.bm, m_, kn, 0.45, 0.052, 0.075, aplanar=0.5)
    pt_.fin("dorso")
    ca, ro, to = lado(JR["cadera"], s), lado(JR["rodilla"], s), lado(JR["tobillo"], s)
    pt_ = Parte([f"Muslo.{L}"])
    musculo(pt_.bm, ca, ro, 0.36, 0.060, 0.20)
    musculo(pt_.bm, ca, ro, 0.55, 0.045, 0.15, giro=1.2)
    pt_.fin("muslo")
    pt_ = Parte([f"Pierna.{L}", f"Muslo.{L}"])
    esfera(pt_.bm, ro + V(s * 0.012, -0.038, 0.004), (0.044, 0.040, 0.046), 16, 12)
    pt_.fin("rotula")
    pt_ = Parte([f"Pierna.{L}"])
    musculo(pt_.bm, ro, to, 0.28, 0.036, 0.10)
    pt_.fin("pantorrilla")
    es, ac, am = (lado(JR[k], s) for k in ("escapula", "ala_codo", "ala_muneca"))
    pt_ = Parte([f"AlaHumero.{L}"])
    musculo(pt_.bm, es, ac, 0.5, 0.046, 0.15)
    pt_.fin("ala_hum")
    pt_ = Parte([f"AlaAntebrazo.{L}"])
    musculo(pt_.bm, ac, am, 0.26, 0.050, 0.22)
    pt_.fin("ala_ante")
    pt_ = Parte(["Cadera"])
    esfera(pt_.bm, (s * 0.150, 0.010, 0.990), (0.110, 0.020, 0.062), 24, 12,
           M=Matrix.Rotation(R(s * 14), 3, "Z") @ Matrix.Rotation(R(-s * 22), 3, "Y") @ Matrix.Rotation(R(12), 3, "X"))
    tubo_r(pt_.bm, curva_suave([(s * 0.06, 0.03, 1.02), (s * 0.16, 0.00, 1.05), (s * 0.245, -0.02, 1.00)], 12),
           radios_perfil(12, [(0, 0.012), (0.5, 0.016), (1, 0.013)]), 8)
    tubo_r(pt_.bm, curva_suave([(s * 0.20, 0.03, 0.960), (s * 0.13, -0.035, 0.885), (s * 0.03, -0.07, 0.858)], 10),
           radios_perfil(10, [(0, 0.021), (0.5, 0.017), (1, 0.019)]), 10)
    tubo_r(pt_.bm, curva_suave([(s * 0.11, 0.05, 0.90), (s * 0.08, 0.02, 0.84), (s * 0.02, -0.05, 0.845)], 8),
           [0.017] * 8, 8)
    pt_.fin("pelvis")
    pt_ = Parte(["Cuello1", "Cuello2", "Cuello3", "Cabeza"])
    tubo_r(pt_.bm, curva_suave([(s * 0.052, -0.392, 1.600), (s * 0.046, -0.34, 1.51), (s * 0.034, -0.295, 1.438)], 10),
           radios_perfil(10, [(0, 0.014), (0.5, 0.011), (1, 0.013)]), 10)
    pt_.fin("cuello")
pt_ = Parte(["Cadera", "Espalda1"])
esfera(pt_.bm, (0, 0.080, 0.905), (0.050, 0.035, 0.072), 16, 12)
for k in range(5):
    z = 0.985 + k * 0.030
    esfera(pt_.bm, (0, 0.020, z), (0.037, 0.040, 0.013), 16, 8)
    for s in (-1, 1):
        esfera(pt_.bm, (s * 0.049, 0.030, z), (0.025, 0.011, 0.009), 10, 6)
pt_.fin("lumbares")
pt_ = Parte(["Espalda1", "Espalda2", "Pecho", "Cuello1"])
for k in range(14):
    esfera(pt_.bm, J["lumbar"].lerp(J["cuello1"], k / 13.0) + V(0, 0.044, 0), (0.014, 0.021, 0.012), 10, 6)
pt_.fin("apofisis")
pt_ = Parte(["Cola1", "Cola2", "Cola3", "Cola4", "Cola5"])
for k in range(1, 13):
    esfera(pt_.bm, pts_cola[k], (rc[k] * 1.3, rc[k] * 1.3, rc[k] * 0.6), 12, 6)
pt_.fin("cola_vert")

# ============================================================== cráneo esculpido
bm = bmesh.new()
esfera(bm, (0, -0.462, 1.712), (0.106, 0.128, 0.120), 48, 32)
esfera(bm, (0, -0.525, 1.605), (0.081, 0.072, 0.085), 32, 24)
tubo_r(bm, curva_suave([(-0.070, -0.50, 1.582), (-0.052, -0.565, 1.533), (0, -0.592, 1.522),
                         (0.052, -0.565, 1.533), (0.070, -0.50, 1.582)], 20), [0.013] * 20, 10)
me_c = fundir("mon_craneo", [malla_de_bm("tmp", bm)], voxel=0.0028, suave=4, factor=0.5)
bm = bmesh.new()
bm.from_mesh(me_c)
bm.normal_update()
z0 = -BAJA
golpes(bm.verts, [
    ((-0.037, -0.585, 1.704 + z0), 0.031, -0.056), ((0.037, -0.585, 1.704 + z0), 0.031, -0.056),
    ((-0.046, -0.586, 1.746 + z0), (0.030, 0.02, 0.010), 0.012), ((0.046, -0.586, 1.746 + z0), (0.030, 0.02, 0.010), 0.012),
    ((-0.018, -0.595, 1.732 + z0), (0.018, 0.02, 0.010), 0.009), ((0.018, -0.595, 1.732 + z0), (0.018, 0.02, 0.010), 0.009),
    ((0, -0.594, 1.722 + z0), 0.012, -0.004),
    ((0, -0.598, 1.666 + z0), (0.015, 0.02, 0.021), -0.026),
    ((-0.076, -0.538, 1.672 + z0), (0.024, 0.03, 0.016), 0.014), ((0.076, -0.538, 1.672 + z0), (0.024, 0.03, 0.016), 0.014),
    ((-0.062, -0.552, 1.630 + z0), 0.022, -0.012), ((0.062, -0.552, 1.630 + z0), 0.022, -0.012),
    ((-0.101, -0.490, 1.726 + z0), 0.036, -0.010), ((0.101, -0.490, 1.726 + z0), 0.036, -0.010),
    ((0, -0.588, 1.614 + z0), (0.048, 0.02, 0.012), 0.008),
    ((0, -0.600, 1.583 + z0), (0.040, 0.03, 0.022), -0.034),
    ((0, -0.400, 1.800 + z0), 0.090, 0.013),
    ((0, -0.470, 1.852 + z0), (0.012, 0.09, 0.02), 0.004),
    ((-0.060, -0.44, 1.80 + z0), (0.02, 0.06, 0.01), 0.004), ((0.060, -0.44, 1.80 + z0), (0.02, 0.06, 0.01), 0.004)])
me_craneo = malla_de_bm("mon_craneo2", bm)
FUENTES.append((me_craneo, ["Cabeza"]))
CARNE.append(me_craneo)

# ============================================================== detalles (fuera del vóxel)
azar = random.Random(314)
pt_ = Parte(["Cabeza"], carne=False)
for s in (-1, 1):
    esfera(pt_.bm, (s * 0.036, -0.556, 1.703 + z0), (0.0085, 0.0085, 0.0085), 14, 10, mi=MOJ)
for k in range(9):
    x = -0.038 + 0.0095 * k
    y = -0.593 + 0.028 * (x / 0.04) ** 2
    largo = 0.026 + 0.020 * (1 if k in (2, 6) else 0) + 0.006 * math.sin(k * 1.7)
    cono(pt_.bm, (x, y, 1.604 + z0), (x * 1.05, y - 0.004, 1.604 + z0 - largo), 0.0045, 6, MD, curva=0.12, lado=(0, -1, 0))
for k in range(7):
    x = -0.032 + 0.0107 * k
    y = -0.588 + 0.03 * (x / 0.04) ** 2
    cono(pt_.bm, (x, y, 1.552 + z0), (x, y - 0.003, 1.552 + z0 + 0.018 + 0.006 * (k % 2)), 0.0038, 6, MD)
pt_.fin("dientes")
for k in range(8):
    x0 = -0.052 + 0.0149 * k + azar.uniform(-0.004, 0.004)
    t0 = V(x0, -0.575 + 0.02 * (x0 / 0.05) ** 2, 1.548 + azar.uniform(-0.006, 0.006))
    largo = 0.22 + 0.13 * math.exp(-((x0 / 0.03) ** 2)) + azar.uniform(-0.04, 0.05)
    abre = x0 * 2.6 + azar.uniform(-0.03, 0.03)
    ola = azar.uniform(0.012, 0.03) * (1 if azar.random() < 0.5 else -1)
    ctrl = [t0, t0 + V(abre * 0.30 + ola * 0.4, -0.030, -largo * 0.25),
            t0 + V(abre * 0.80 - ola, -0.045 - azar.uniform(0, 0.02), -largo * 0.55),
            t0 + V(abre * 1.20 + ola * 1.3, -0.035, -largo * 0.84)]
    pts = curva_suave(ctrl, 24)
    fin = pts[-1]
    giro = 1 if k % 2 else -1
    for j in range(1, 10):
        a = j * 0.55
        pts.append(fin + V(giro * 0.020 * (1 - math.cos(a)) * (1 - j / 13), -0.007 * math.sin(a),
                           0.018 * math.sin(a) * (1 - j / 13) - 0.0045 * j))
    hueso(f"Tent{k + 1}a", "Cabeza", pts[0], pts[12])
    hueso(f"Tent{k + 1}b", f"Tent{k + 1}a", pts[12], pts[-1])
    pt_ = Parte([f"Tent{k + 1}a", f"Tent{k + 1}b"], carne=False)
    tubo_r(pt_.bm, pts, radios_perfil(len(pts), [(0, 0.0160), (0.2, 0.0130), (0.65, 0.0075), (1.0, 0.0018)]), 8, MC)
    pt_.fin("tentaculo")

for s, L in ((-1, "R"), (1, "L")):
    ancla = V(s * 0.085, -0.415, 1.595)
    u = V(s * 1.0, 0.30, 0.0).normalized()
    v = V(s * 0.15, 0.05, 1.0).normalized()
    w = u.cross(v)
    if w.y > 0:
        w = -w
    cu, cv, ru, rv = 0.080, 0.105, 0.100, 0.140
    hueso(f"Oreja.{L}", "Cabeza", ancla, ancla + u * cu + v * (cv + 0.10))
    bo = bmesh.new()
    ANILLOS, SEG = 7, 32
    centro = bo.verts.new(ancla + u * cu + v * cv + w * (-0.046))
    filas = []
    for i in range(1, ANILLOS + 1):
        rho = i / ANILLOS
        fila = []
        for k in range(SEG):
            a = TAU * k / SEG
            forma = 1.0 - 0.34 * max(0.0, -math.sin(a)) ** 1.5 * max(0.0, -math.cos(a) * 0.6 + 0.4)
            du = math.cos(a) * ru * rho * forma
            dv = math.sin(a) * rv * rho * forma
            muesca = 0.22 * math.exp(-((a - 4.4) / 0.18) ** 2)          # abajo, junto a la cara
            du *= 1.0 - muesca * rho
            dv *= 1.0 - muesca * rho
            hondo = -0.050 * (1 - rho * rho) + (0.020 if i == ANILLOS else 0.006 if i == ANILLOS - 1 else 0.0)
            plie = 0.010 * math.exp(-((math.cos(a) + 0.2) / 0.35) ** 2) * math.sin(math.pi * rho) * (1 if math.sin(a) > -0.3 else 0.3)
            plie += 0.006 * max(0.0, math.cos(a * 3 + 0.8)) ** 4 * math.sin(math.pi * rho) ** 2      # pliegues
            fila.append(bo.verts.new(ancla + u * (cu + du) + v * (cv + dv) + w * (hondo + plie)))
        filas.append(fila)
    derecho = u.cross(v).dot(w) > 0
    for k in range(SEG):
        q = (k + 1) % SEG
        tri = (centro, filas[0][k], filas[0][q])
        bo.faces.new(tri if derecho else tri[::-1]).material_index = MO
        for i in range(ANILLOS - 1):
            quad = (filas[i][k], filas[i + 1][k], filas[i + 1][q], filas[i][q])
            bo.faces.new(quad if derecho else quad[::-1]).material_index = MO
    me_o = malla_de_bm("oreja_tmp", bo)
    for n in MATS:
        me_o.materials.append(bpy.data.materials[n])
    ob_o = bpy.data.objects.new("oreja_tmp", me_o)
    bpy.context.scene.collection.objects.link(ob_o)
    so = ob_o.modifiers.new("Grueso", "SOLIDIFY")
    so.thickness, so.offset, so.use_even_offset = 0.009, -1.0, True
    so.material_offset = so.material_offset_rim = MC - MO
    ob_o.modifiers.new("Sub", "SUBSURF").levels = 1
    me_o = evaluar(ob_o)
    FUENTES.append((me_o, [f"Oreja.{L}"]))
    DETALLE.append(me_o)

    # membranas del ala: tela con agujeros y tendones en los bordes
    ac, am = lado(JR["ala_codo"], s), lado(JR["ala_muneca"], s)
    borde_a = [ac.lerp(am, 0.04), ac.lerp(am, 0.22), ac.lerp(am, 0.42)]
    borde_b = [V(s * 0.37, -0.10, 1.44), V(s * 0.33, -0.05, 1.52), V(s * 0.27, 0.00, 1.585)]
    AGUJEROS = [(0.30, 0.42, 0.15, 0.20), (0.66, 0.58, 0.12, 0.16), (0.52, 0.16, 0.07, 0.09)]
    bmm = bmesh.new()
    membrana(bmm, borde_a, borde_b, n=24, agujeros=AGUJEROS, mi=MC, comba=0.03)
    me_m = malla_de_bm("mem_tmp", bmm)
    ob_m = bpy.data.objects.new("mem_tmp", me_m)
    bpy.context.scene.collection.objects.link(ob_m)
    sm = ob_m.modifiers.new("Grueso", "SOLIDIFY")
    sm.thickness, sm.offset = 0.005, 0.0
    me_m = evaluar(ob_m)
    FUENTES.append((me_m, [f"AlaAntebrazo.{L}", "Pecho"]))
    DETALLE.append(me_m)
    A = curva_suave(borde_a, 24)
    B = curva_suave(borde_b, 24)

    def punto(uu, vv):
        i = min(22, int(uu * 23))
        k = uu * 23 - i
        return A[i].lerp(A[i + 1], k).lerp(B[i].lerp(B[i + 1], k), vv) + V(0, 0, -0.03 * math.sin(math.pi * vv))

    pt_ = Parte([f"AlaAntebrazo.{L}", "Pecho"], carne=False)
    for uu in (0.0, 1.0):
        tubo_r(pt_.bm, [punto(uu, j / 20) for j in range(21)], radios_perfil(21, [(0, 0.009), (0.5, 0.006), (1, 0.009)]), 6, MC)
    for hu, hv, hru, hrv in AGUJEROS:
        tubo_r(pt_.bm, [punto(hu + hru * math.cos(TAU * j / 24), hv + hrv * math.sin(TAU * j / 24)) for j in range(25)],
               [0.0045] * 25, 6, MC)
    for k in range(3):
        a = ac.lerp(am, 0.50 + 0.10 * k)
        b = V(s * (0.22 + 0.03 * k), -0.01 - 0.03 * k, 1.50 + 0.02 * k)
        tubo_r(pt_.bm, curva_suave([a, a.lerp(b, 0.5) + V(0, 0, -0.04 - 0.012 * k), b], 12),
               radios_perfil(12, [(0, 0.009), (0.5, 0.006), (1, 0.010)]), 6, MC)
    pt_.fin("tendones_ala")

    # garras
    for i, (n0, t0) in enumerate(DEDOS_MANO):
        n0, t0 = lado(n0, s), lado(t0, s)
        d = t0 - n0
        k = 0.82 if i == 4 else 1.0
        pt_ = Parte([f"Dedo{i + 1}.{L}"], carne=False)
        cono(pt_.bm, n0 + d * 0.90 + V(0, 0, 0.012), t0 + d.normalized() * 0.035 * k + V(0, 0, -0.004),
             0.0105 * k, 8, MG, curva=0.35, lado=V(0, 0, 1))
        pt_.fin("garra")
    pt_ = Parte([f"Dedos.{L}"], carne=False)
    for i, (n0, t0) in enumerate(DEDOS_PIE):
        n0, t0 = lado(n0, s), lado(t0, s)
        d = t0 - n0
        cono(pt_.bm, n0 + d * 0.86 + V(0, 0, 0.010), t0 + d.normalized() * 0.025, 0.011, 8, MG, curva=0.35,
             lado=V(0, 0, 1))
    pt_.fin("garras_pie")
    for nombre, hs in (("A", ALA_A), ("B", ALA_B)):
        k2, pt = lado(hs[1], s), lado(hs[2], s)
        pt_ = Parte([f"Ala{nombre}3.{L}"], carne=False)
        cono(pt_.bm, k2.lerp(pt, 0.8), pt + (pt - k2).normalized() * 0.10, 0.010, 8, MG, curva=0.18, lado=V(-s, 0, 0))
        pt_.fin("garra_ala")
    pt_ = Parte([f"AlaAntebrazo.{L}"], carne=False)
    cono(pt_.bm, am + V(0, 0, 0.02), lado(JR["espolon"], s) + V(0, 0, 0.04), 0.024, 10, MG, curva=0.25,
         lado=V(s * 0.3, 0, 0))
    pt_.fin("espolon")

pt_ = Parte(["Pecho", "Cuello1", "Espalda2"], carne=False)
for k in range(8):
    t = k / 7.0
    pp = J["torax2"].lerp(J["cuello1"], t) + V(0, 0.052, 0)
    largo = 0.032 + 0.022 * math.sin(math.pi * t)
    cono(pt_.bm, pp, pp + V(0, largo * 0.8, largo * 0.6), 0.011, 8, MG, curva=0.2, lado=V(0, 1, 0))
pt_.fin("espinas")
pt_ = Parte(["Cola2", "Cola3", "Cola4", "Cola5"], carne=False)
for k in range(2, 13, 2):
    pp = pts_cola[k]
    d = (pts_cola[min(13, k + 1)] - pts_cola[k - 1]).normalized()
    arriba = d.cross(V(1, 0, 0)).normalized()
    if arriba.z < 0:
        arriba = -arriba
    cono(pt_.bm, pp, pp + arriba * (0.030 - k * 0.0015) + d * 0.012, rc[k] * 0.5, 6, MG, curva=0.2)
cono(pt_.bm, pts_cola[-1], pts_cola[-1] + (pts_cola[-1] - pts_cola[-2]).normalized() * 0.07, 0.010, 8, MG)
pt_.fin("espinas_cola")

# ============================================================== fundir la carne
me_alto = fundir("mon_carne", CARNE, voxel=0.0042, suave=5, factor=0.45)
print("carne fundida:", len(me_alto.polygons), "caras")
SEG_NP = np.array(SEGMENTOS, dtype=np.float64)
co = np.empty(len(me_alto.vertices) * 3)
me_alto.vertices.foreach_get("co", co)
co = co.reshape(-1, 3)
cabeza_c = np.array([0.0, -0.49, 1.66])
fuera_craneo = np.linalg.norm((co - cabeza_c) / np.array([0.12, 0.16, 0.16]), axis=1) > 1.0
fibras(me_alto, SEG_NP, fuerza=0.0042, escala=30.0, largo=0.08, semilla=1.0, mascara=fuera_craneo)
fibras(me_alto, SEG_NP, fuerza=0.0016, escala=85.0, largo=0.12, semilla=7.0, mascara=fuera_craneo)
me_bajo = decimar(me_alto.copy(), 17500)
print("carne decimada:", len(me_bajo.polygons), "caras")


def armar(me_carne, nombre):
    bm = bmesh.new()
    bm.from_mesh(me_carne)
    for f in bm.faces:
        c = f.calc_center_median()
        q = (c.x / 0.042) ** 2 + ((c.y + 0.575) / 0.038) ** 2 + ((c.z - 1.583 - z0) / 0.026) ** 2
        if q < 1.0:
            f.material_index = MB
            continue
        for sx in (-1, 1):
            q = ((c.x - sx * 0.037) / 0.025) ** 2 + ((c.y + 0.552) / 0.036) ** 2 + ((c.z - 1.704 - z0) / 0.025) ** 2
            if q < 1.0:
                f.material_index = MB
    for me in DETALLE:
        bm.from_mesh(me)
    return publicar(nombre, bm, MATS, x=0.0)


ob_alto = armar(me_alto, "MonstruoAlto")
ob = armar(me_bajo, "Monstruo")
print(resumen(ob))
print(resumen(ob_alto))
# la curvatura de cada fibra y de los surcos grandes, para la pintura con sangre
curvatura(ob_alto.data, "curv_f", escala=0.0007, anillos=1, quitar_forma=8)
curvatura(ob_alto.data, "curv_g", escala=0.0045, anillos=10, suavizar=2)

# ============================================================== armadura y pesos
o = bpy.data.objects.get("Arm_Monstruo")
if o is not None:
    bpy.data.objects.remove(o, do_unlink=True)
arm = armadura("Arm_Monstruo", [(n, pa, a, b) for n, pa, a, b in HUESOS])
pesos(ob, arm, FUENTES, suavizados=3)
print("armadura:", len(arm.data.bones), "huesos | grupos:", len(ob.vertex_groups))
uv_por_huesos(ob, arm)
print("uv por huesos listas")
guardar()
