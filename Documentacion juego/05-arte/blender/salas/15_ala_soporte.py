import bpy, sys, importlib, math, json
p = r"C:\Users\oscar\Documents\Documentacion juego\05-arte\blender"
if p not in sys.path: sys.path.insert(0, p)
import tnlib; importlib.reload(tnlib)
from tnlib import *

# ALA DE SOPORTE Y SISTEMAS (al norte del bloque central) + BANO DE MUJERES.
#
# Ronda 9. El usuario paso fotos y un plano a mano: al cruzar el cancel de
# "Soporte y Sistemas" hay un pasillo corto; a la DERECHA (al entrar) el centro de
# computo, del otro lado la oficina de soporte, y al fondo cuatro puertas: bano de
# mujeres (docentes), dos puertas de la bodega de limpieza y bano de hombres.
# El bano de alumnos de hombres esta junto a la escalera, con su puerta en el muro
# norte del bloque (misma pared que el cancel). El de mujeres esta del otro lado
# del bloque, en el pasillo de aulas, y se come los ultimos 4 m del Aula_103.
#
#   Unity = (-x, z, -y).  Blender +x = Unity -x (lado de la escalera y las aulas).
#
#   x -9.84 .. -1.98   CENTRO DE COMPUTO  (7.86 x 14.00, como el Lab)
#   x -1.84 ..  1.84   pasillo del ala    (3.67 x 11.00)
#   x  1.98 .. 10.16   BANO DE HOMBRES (y -30.00..-25.75) y SOPORTE (y -39.75..-30.14)
#   y -39.75 .. -36.89 cuartos del fondo: bano M | bodega (2 puertas) | bano H
#
# El bano de hombres NO es escena aparte: comparte el muro del pasillo del ala con
# el centro de computo, y dos escenas no pueden traer el mismo muro sin pelearse.
# Va dentro de Ala_Soporte con su propia puerta desde el cruce (puertas_extra).

R90, PI = math.radians(90), math.pi
ens = coll("Aulas_Ensambladas")
K = {o.name: o for o in coll("Kit_Piezas").objects}

MOD, TH, H = 2.00, 0.14, 3.05
CARA, FONDO = 1.8355, 8.00
XF, XB = -9.8355, 10.1645        # caras interiores de las fachadas (como el bloque)
YN, YEND = -25.75, -39.75        # muro norte del bloque / fachada del fondo
XMUR = CARA + TH / 2             # 1.9055  eje de los muros del pasillo del ala
XINT = CARA + TH                 # 1.9755  cara interior de las salas laterales
YBANO = -30.07                   # eje del muro entre el bano de hombres y soporte
YFONDO = -36.82                  # eje del muro de las 4 puertas
PIL = 1.81
MODP = 1.00                      # modulo de puerta
XSUB = 3.671 / 4                 # 0.91775  las 4 puertas del fondo
XPUERTAS = [-1.8355 + XSUB * (k + 0.5) for k in range(4)]   # -1.377 .. 1.377


def limpiar(nombre):
    c = bpy.data.collections.get(nombre)
    if c:
        for o in list(c.objects): bpy.data.objects.remove(o, do_unlink=True)
        bpy.data.collections.remove(c)


def hacer(nombre):
    limpiar(nombre)
    c = coll(nombre, ens)
    n = [0]

    def pon(pieza, loc, rot=(0, 0, 0), escala=None):
        n[0] += 1
        ob = place(K[pieza], f"{nombre[:3]}_{pieza[3:]}_{n[0]:03d}", loc, rot, c)
        if escala is not None:
            ob.scale = escala
        return ob
    return c, pon


def corrida_y(pon, x, ya, yb, n, pieza="BK_Wall"):
    """n modulos a lo largo de Y (el largo de la pieza es su Y local)."""
    largo = (yb - ya) / n
    for k in range(n):
        pon(pieza, (x, ya + largo * (k + 0.5), 0), (0, 0, 0),
            escala=(1.0, largo / MOD, 1.0))


def corrida_x(pon, y, xa, xb, n, pieza="BK_Wall"):
    largo = (xb - xa) / n
    for k in range(n):
        pon(pieza, (xa + largo * (k + 0.5), y, 0), (0, 0, R90),
            escala=(1.0, largo / MOD, 1.0))


def azulejo(pon, muro, a, b, n, z=1.0):
    """Placas de azulejo pegadas a la cara interior de un muro.

    muro = (eje, valor, sentido): 'x'/'y', coordenada de la CARA y hacia donde
    esta la sala (+1 / -1). a..b es el tramo que se forra.
    """
    eje, v, s = muro
    largo = (b - a) / n
    rot = {("x", 1): 0.0, ("x", -1): PI, ("y", 1): R90, ("y", -1): -R90}[(eje, s)]
    for k in range(n):
        t = a + largo * (k + 0.5)
        loc = (v, t, 0) if eje == "x" else (t, v, 0)
        pon("BK_WallAzulejo", loc, (0, 0, rot), escala=(1.0, largo / MOD, z))


def wc(pon, muro, xs, fondo=1.50):
    """Bateria de WC contra un muro: mamparas, puertas e inodoros.

    muro = (eje, valor, sentido) como en azulejo(); xs son los ejes de las
    mamparas (hay un cubiculo entre cada dos).
    """
    eje, v, s = muro
    rot = {("x", 1): 0.0, ("x", -1): PI, ("y", 1): R90, ("y", -1): -R90}[(eje, s)]
    def sitio(t, d):
        return (v + s * d, t, 0) if eje == "x" else (t, v + s * d, 0)
    for t in xs:
        pon("BK_MamparaWC", sitio(t, 0.0), (0, 0, rot))
    for k in range(len(xs) - 1):
        t = (xs[k] + xs[k + 1]) / 2
        pon("BK_MamparaPuerta", sitio(t, fondo), (0, 0, rot))
        pon("BK_Inodoro", sitio(t, 0.0), (0, 0, rot))


# ================================================================ ALA SOPORTE
nom = "Ala_Soporte"
c, pon = hacer(nom)

cx = [XF + MOD / 2 + MOD * i for i in range(10)]        # -8.84 .. 9.16
cy = [YEND + MOD / 2 + MOD * j for j in range(7)]       # -38.75 .. -26.75

# ---- losas de referencia (en Unity las arma Dev_LosasPasilloUTEZ)
for x in cx:
    for y in cy:
        pon("BK_Floor", (x, y, 0))
        pon("BK_Ceil", (x, y, 0))
c["losas"] = json.dumps([
    {"tipo": "piso", "x0": XF, "x1": XB, "y0": YEND, "y1": YN, "z": 0.0},
    {"tipo": "techo", "x0": XF - TH, "x1": XB + TH, "y0": YEND - TH, "y1": YN, "z": 0.0},
])

# ---- fachadas
corrida_y(pon, XF - TH / 2, YEND, YN, 7, "BK_WallWin")           # centro de computo
corrida_y(pon, XB + TH / 2, YEND, YBANO - TH / 2, 5, "BK_WallWin")   # soporte
corrida_y(pon, XB + TH / 2, YBANO - TH / 2, YN, 2, "BK_Wall")        # bano
corrida_x(pon, YEND - TH / 2, XF - TH, -XINT, 4, "BK_WallWin")   # fondo: computo
corrida_x(pon, YEND - TH / 2, -XINT, XINT, 2, "BK_Wall")         # fondo: cuartos
corrida_x(pon, YEND - TH / 2, XINT, XB + TH, 4, "BK_WallWin")    # fondo: soporte

# ---- pasillo del ala: cancel de cristal del centro de computo (foto 08)
# Partido por el pilar rojo de la crujia, como en la foto del cancel.
YPIL = -32.75
for ya, yb, nm, vano in ((YPIL - 0.26, YN, 3, 1), (YFONDO - TH / 2, YPIL + 0.26, 2, -1)):
    largo = (yb - ya) / nm
    for k in range(nm):
        y = ya + largo * (k + 0.5)
        tipo = "BK_CancelVano" if (vano == 1 and k == 1) else "BK_Cancel"
        pon(tipo, (-CARA - 0.06, y, 0), (0, 0, 0), escala=(1.0, largo / MOD, 1.0))
        pon(tipo + "Vidrio", (-CARA - 0.06, y, 0), (0, 0, 0), escala=(1.0, largo / MOD, 1.0))

# ---- pasillo del ala: muro del lado del bano y de soporte, con la puerta de soporte
YPUERTA_SOP = -33.50
corrida_y(pon, XMUR, YBANO - TH / 2, YN, 2)
corrida_y(pon, XMUR, YPUERTA_SOP + MODP / 2, YBANO - TH / 2, 2)
pon("BK_WallPuerta", (XMUR, YPUERTA_SOP, 0))
corrida_y(pon, XMUR, YFONDO - TH / 2, YPUERTA_SOP - MODP / 2, 2)

# ---- muro del fondo con las CUATRO puertas (izquierda = bano de mujeres)
tipos = ["BK_WallPuertaCerrada", "BK_WallPuerta",
         "BK_WallPuertaCerrada", "BK_WallPuertaCerrada"]
for x, t in zip(XPUERTAS, tipos):
    pon(t, (x, YFONDO, 0), (0, 0, -R90), escala=(1.0, XSUB / MODP, 1.0))
for s in (-1, 1):
    corrida_y(pon, s * XSUB, YEND, YFONDO - TH / 2, 2)
# bodega: estantes, cubetas y un bote (es lo que el usuario describio)
pon("BK_Estante", (0.0, YEND + 0.35, 0), (0, 0, R90))
pon("BK_Estante", (-0.62, YEND + 1.60, 0))
pon("BK_Cubeta", (0.55, YEND + 1.05, 0))
pon("BK_Cubeta", (0.72, YEND + 1.55, 0))
pon("BK_Bote", (0.60, YEND + 2.20, 0))

# ---- muro entre el bano de hombres y la oficina de soporte
corrida_x(pon, YBANO, XINT, XB + TH, 4)

# ---- pilares rojos del pasillo del ala
for s in (-1, 1):
    pon("BK_PilarVino", (s * PIL, YPIL, 0))

# ---- BANO DE HOMBRES (alumnos): puerta en el muro norte del bloque, junto a la
# escalera y al cancel (foto del bano al lado de la escalera).
XP_BANO = 2.56                       # eje de la puerta (va en 04_vestibulo.py)
azulejo(pon, ("y", YN, -1), XP_BANO + MODP / 2, XB, 4)
azulejo(pon, ("y", YBANO + TH / 2, 1), XINT, XB, 4)
azulejo(pon, ("x", XB, -1), YBANO + TH / 2, YN, 2)
azulejo(pon, ("x", XINT, 1), YBANO + TH / 2, YN, 2)
wc(pon, ("y", YBANO + TH / 2, 1), [5.0, 6.0, 7.0, 8.0])
for y in (-26.55, -27.35, -28.15):
    pon("BK_Mingitorio", (XB, y, 0), (0, 0, PI))
pon("BK_Lavabo", (4.60, YN, 0), (0, 0, -R90))
pon("BK_Espejo", (4.60, YN, 0), (0, 0, -R90))
pon("BK_Secador", (6.30, YN, 0), (0, 0, -R90))
pon("BK_Bote", (3.45, -26.30, 0))

# ---- CENTRO DE COMPUTO: islas de mesas corridas con mampara, como la foto.
ISLAS = (-28.2, -31.4, -34.6, -37.8)
XMESAS = (-8.325, -6.975, -5.625, -4.275)
LARGO_MESA, MESA_KIT = 1.35, 1.60
for yc in ISLAS:
    for s in (-1, 1):
        for x in XMESAS:
            pon("BK_Mesa", (x, yc + s * 0.35, 0), (0, 0, 0),
                escala=(LARGO_MESA / MESA_KIT, 1.0, 1.0))
            pon("BK_PC", (x, yc + s * 0.35, 0), (0, 0, s * R90))
            pon("BK_SillaOficina", (x, yc + s * 0.87, 0), (0, 0, s * R90))
    for x in XMESAS:
        pon("BK_MamparaMesa", (x, yc, 0), (0, 0, R90), escala=(1.0, LARGO_MESA / 1.20, 1.0))
# puesto del encargado junto al cancel, mirando a la sala
pon("BK_Mesa", (-3.30, -26.70, 0), (0, 0, R90))
pon("BK_PC", (-3.30, -26.70, 0), (0, 0, PI))
pon("BK_SillaOficina", (-3.95, -26.70, 0), (0, 0, PI))
pon("BK_Locker", (XF + 0.28, -26.60, 0), (0, 0, 0))
pon("BK_Bote", (-2.60, -38.90, 0))
for y in (-28.6, -33.0, -37.4):
    pon("BK_Clima", (-6.00, y, 0))

# ---- OFICINA DE SOPORTE TECNICO
for y in (-32.0, -34.0, -36.0):
    pon("BK_Mesa", (9.80, y, 0), (0, 0, R90))
    pon("BK_PC", (9.55, y, 0), (0, 0, PI))
    pon("BK_SillaOficina", (9.00, y, 0), (0, 0, PI))
pon("BK_Mesa", (2.45, -35.20, 0), (0, 0, R90))          # escritorio de la entrada
pon("BK_Equipo", (2.45, -35.20, 0), (0, 0, R90))        # impresora
pon("BK_SillaOficina", (3.10, -35.20, 0), (0, 0, PI))
pon("BK_Mesa", (6.20, -38.60, 0), (0, 0, 0), escala=(1.25, 1.0, 1.0))
pon("BK_Equipo", (5.90, -38.60, 0), (0, 0, 0))
pon("BK_Estante", (3.30, YEND + 0.35, 0), (0, 0, R90))
pon("BK_Estante", (4.40, YEND + 0.35, 0), (0, 0, R90))
pon("BK_Locker", (2.28, -31.10, 0), (0, 0, 0))
pon("BK_Bote", (2.60, -33.90, 0))
pon("BK_Clima", (6.00, -32.20, 0))
pon("BK_Clima", (6.00, -37.60, 0))

# ---- luminarias: una por plafon de 2 m, como en el resto del edificio
apag = {(0, 2), (2, 5), (4, 1), (5, 6), (7, 3), (9, 0), (6, 5)}
for i, x in enumerate(cx):
    for j, y in enumerate(cy):
        pon("BK_LampOff" if (i, j) in apag else "BK_LampOn", (x, y, 0))

polys = sum(len(o.data.polygons) for o in c.objects)
print(f"{nom:14} {len(c.objects):4} objetos  {polys:6} polys  "
      f"{XB - XF:.2f} x {YN - YEND:.2f} m")

# ================================================================ BANO MUJERES
# Ocupa los ultimos 4 m del Aula_103 (el usuario eligio recortar el aula) y hereda
# su puerta del pasillo, la que esta junto al pilar (y = -16.50).
nom = "Bano_Mujeres"
c, pon = hacer(nom)

X0B, X1B = CARA, CARA + FONDO            # 1.8355 .. 9.8355
Y0B, Y1B = -17.50, -13.50
cx = [X0B + MOD / 2 + MOD * i for i in range(4)]
cy = [Y0B + MOD / 2 + MOD * j for j in range(2)]
for x in cx:
    for y in cy:
        pon("BK_Floor", (x, y, 0))
        pon("BK_Ceil", (x, y, 0))
c["losas"] = json.dumps([
    {"tipo": "piso", "x0": X0B, "x1": X1B, "y0": Y0B, "y1": Y1B, "z": 0.0},
    {"tipo": "techo", "x0": X0B, "x1": X1B + TH, "y0": Y0B, "y1": Y1B, "z": 0.0},
])
for y in cy:
    pon("BK_WallWin", (X1B + TH / 2, y, 0))
for x in cx:
    pon("BK_Wall", (x, Y0B + TH / 2, 0), (0, 0, R90))
    pon("BK_Wall", (x, Y1B - TH / 2, 0), (0, 0, R90))

# azulejo (en el muro del pasillo solo el tramo que no es la puerta)
azulejo(pon, ("y", Y0B + TH, 1), X0B, X1B, 4)
azulejo(pon, ("y", Y1B - TH, -1), X0B, X1B, 4)
azulejo(pon, ("x", X1B, -1), Y0B + TH, Y1B - TH, 2, z=0.92)
azulejo(pon, ("x", X0B, 1), -16.00, Y1B - TH, 1)

# cuatro cubiculos contra el muro del bloque y dos lavabos enfrente
wc(pon, ("y", Y0B + TH, 1), [4.2, 5.2, 6.2, 7.2, 8.2])
pon("BK_Lavabo", (4.50, Y1B - TH, 0), (0, 0, -R90))
pon("BK_Espejo", (4.50, Y1B - TH, 0), (0, 0, -R90))
pon("BK_Lavabo", (6.70, Y1B - TH, 0), (0, 0, -R90))
pon("BK_Espejo", (6.70, Y1B - TH, 0), (0, 0, -R90))
pon("BK_Secador", (8.30, Y1B - TH, 0), (0, 0, -R90))
pon("BK_Bote", (2.55, -14.20, 0))

apag = {(1, 1)}
for i, x in enumerate(cx):
    for j, y in enumerate(cy):
        pon("BK_LampOff" if (i, j) in apag else "BK_LampOn", (x, y, 0))

polys = sum(len(o.data.polygons) for o in c.objects)
print(f"{nom:14} {len(c.objects):4} objetos  {polys:6} polys  "
      f"{X1B - X0B:.2f} x {Y1B - Y0B:.2f} m")
bpy.ops.wm.save_mainfile()
