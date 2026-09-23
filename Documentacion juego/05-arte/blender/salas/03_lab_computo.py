import bpy, bmesh, sys, importlib, math, json
p = r"C:\Users\oscar\Documents\Documentacion juego\05-arte\blender"
if p not in sys.path: sys.path.insert(0, p)
import tnlib; importlib.reload(tnlib)
from tnlib import *

R90, PI = math.radians(90), math.pi
kit = coll("Kit_Piezas"); ens = coll("Aulas_Ensambladas")
K = {o.name: o for o in kit.objects}

MOD, TH, LOSETA = 2.00, 0.14, 0.50
CARA, FONDO, LARGO = 1.8355, 8.00, 14.00
X0, X1 = -(CARA + FONDO), -CARA          # -9.8355 .. -1.8355
Y0, Y1 = -17.50, -3.50

# 2026-09-16 (2a vuelta): el jugador no cabia entre filas. Dos causas:
#  1. las mesas en diagonal de las gradas 2 y 3 salian 52 cm por fuera de la nariz
#     de su grada y tapaban el paso de la fila de abajo en los dos extremos;
#  2. las sillas iban separadas de la mesa y su caja de colision media 0.60.
# Ahora la nariz de cada grada SIGUE a sus mesas (recta, diagonal en las alas y
# recta otra vez hasta el muro), como en 08-laboratorio-computo-gradas.jpeg, y las
# sillas van metidas bajo la mesa (en Unity su colision es una capsula de r 0.22).
# Paso detras de las sillas: ~1.08 m en el tramo recto y ~0.93 en las alas (el
# CharacterController pide 0.82 junto a una grada y 0.86 entre dos obstaculos).
# 2026-09-16 (3a vuelta): el usuario pidio que el hueco entre las 2 mesas en diagonal
# y las 4 en linea sea un PASO para el jugador, y ocupar para eso la franja plana del
# fondo (1.40 m que ademas no dejaba ver las gradas). Las gradas llegan ahora hasta
# el muro del fondo, como en la puerta, y las filas crecen 1.25 m.
PASILLO = 1.70            # aisle del frente
FRENTE  = 0.0             # sin franja plana: las gradas llegan al muro del fondo
YT      = Y1 - FRENTE     # limite de las gradas

XA = X1 - PASILLO         # -3.5355  borde del aisle
B1, B2, B3 = 2.10, 2.10, 2.10
OFF_SILLA = 0.40          # centro de la silla detras del centro de la mesa (mesa de 0.70)
R_SILLA = 0.22            # radio de la capsula de la silla en Unity
XB1, XB2, XB3 = XA - B1, XA - B1 - B2, XA - B1 - B2 - B3
Z1, Z2, Z3 = 0.00, 0.20, 0.40
# la mesa va al borde BAJO de su grada; la silla y el equipo, DETRAS
FILAS = [(XA - 0.40, Z1), (XB1 - 0.40, Z2), (XB2 - 0.40, Z3)]
assert abs(XB3 - X0) < 1e-6, "las gradas no llenan la sala"

# ---- geometria de las filas: 2 en diagonal | hueco A | 4 en linea | hueco B | 2 en diagonal
# Los huecos son PASOS transversales (el usuario los pidio en las dos alas). La esquina
# de la mesa del ala entra 13 cm en cada uno: libres quedan HUECO - 0.13.
# Frente al hueco A va el escritorio del profesor y frente al B, el locker.
# Para que quepan los dos huecos y los dos extremos en los 13.72 m utiles, las mesas
# de las alas son de 1.40 (la de alumno escalada) y el tramo recto va a 0.71.
ANG, LD, PITCH = math.radians(22.0), 1.60, 0.71
HUECO_A, HUECO_B = 1.25, 1.15            # 1.12 / 1.02 m libres
LD_ALA = 1.40                            # largo de las mesas de las alas
NREC = 4                                 # mesas del tramo recto
MEDIA = 0.35                             # medio fondo de la mesa
# BK_Equipo no es simetrico: se sale 0.495 hacia un lado y 0.25 hacia el otro (a lo
# largo de la mesa). Con este corrimiento su huella queda centrada en el puesto.
SESGO_EQUIPO = (0.495 - 0.25) / 2
dyw = LD_ALA * math.cos(ANG)
dxw = LD_ALA * math.sin(ANG)
largo_fila = 2 * dyw + HUECO_A + HUECO_B + NREC * LD
# Las filas NO pueden llegar a los muros: hace falta paso para el jugador en los dos
# extremos (las caras interiores de los muros estan en Y0 + TH y Y1 - TH, los muros
# van por dentro de la sala). Se centran: 1.16 m en cada extremo, 1.03 libres tras la
# esquina del ala (el jugador pide 0.86).
util0, util1 = Y0 + TH, min(YT, Y1 - TH)
EXTREMO = (util1 - util0 - largo_fila) / 2
assert EXTREMO - MEDIA * math.sin(ANG) >= 0.95, "no queda paso en los extremos"
ya = util0 + EXTREMO                                # punta del ala del lado de la puerta
y_rec_0 = ya + dyw + HUECO_A                        # arranque del tramo recto
yb0 = y_rec_0 + NREC * LD + HUECO_B                 # arranque del ala del fondo


def nariz(xd):
    """Polilinea (x, y) de la nariz de la grada cuya fila tiene las mesas en xd.

    Va 5 cm por delante del canto de las mesas: recta en el tramo recto, paralela
    a las alas (que giran ANG hacia el aisle) y recta otra vez hasta los extremos.
    """
    g = MEDIA + 0.05
    ca, sa = math.cos(ANG), math.sin(ANG)
    xs = xd + g                                      # nariz del tramo recto
    # ala de la puerta: punta en (xd + dxw, ya), raiz en (xd, ya + dyw)
    pa_out = (xd + dxw + g * ca, ya + g * sa)
    pa_in = (xd + g * ca, ya + dyw + g * sa)
    t = (xs - pa_in[0]) / (pa_out[0] - pa_in[0])
    ca_y = pa_in[1] + t * (pa_out[1] - pa_in[1])
    # ala del fondo: raiz en (xd, yb0), punta en (xd + dxw, yb0 + dyw)
    pb_in = (xd + g * ca, yb0 - g * sa)
    pb_out = (xd + dxw + g * ca, yb0 + dyw - g * sa)
    t = (xs - pb_in[0]) / (pb_out[0] - pb_in[0])
    cb_y = pb_in[1] + t * (pb_out[1] - pb_in[1])
    return [(pa_out[0], Y0), pa_out, (xs, ca_y), (xs, cb_y), pb_out, (pb_out[0], YT)]


NARIZ2 = nariz(FILAS[1][0])              # frente de la grada 2 (z = 0.20)
NARIZ3 = nariz(FILAS[2][0])              # frente de la grada 3 (z = 0.40)
plano = lambda pts: [round(v, 4) for p_ in pts for v in p_]

nom = "Lab_Computo"
old = bpy.data.collections.get(nom)
if old:
    for o in list(old.objects): bpy.data.objects.remove(o, do_unlink=True)
    bpy.data.collections.remove(old)
c = coll(nom, ens)
n = [0]
def pon(pieza, loc, rot=(0, 0, 0), escala=None):
    n[0] += 1
    ob = place(K[pieza], f"{nom}_{pieza[3:]}_{n[0]:03d}", loc, rot, c)
    if escala is not None:
        ob.scale = escala
    return ob

cx = [X0 + MOD / 2 + MOD * i for i in range(4)]
cy = [Y0 + MOD / 2 + MOD * j for j in range(7)]

# ---- caja
# Las losas BK_Floor / BK_Ceil solo sirven para ver la sala en Blender: Unity arma
# piso y plafon con las piezas del PASILLO a partir de c["losas"].
BAJO_GRADAS = {(i, j) for i in (0, 1) for j in range(7)}
for i, x in enumerate(cx):
    for j, y in enumerate(cy):
        if (i, j) not in BAJO_GRADAS:
            pon("BK_Floor", (x, y, 0))
        pon("BK_Ceil", (x, y, 0))
for y in cy:
    pon("BK_WallWin", (X0 - TH / 2, y, 0))
# Los muros de los extremos van DENTRO de la sala. Si se ponen hacia afuera,
# en el linde que comparten dos aulas (y = -3.50) cada una invade 14 cm a la
# vecina: asi es como el muro trasero de Aula_102 se tragaba el TV del lab.
for i, x in enumerate(cx):
    pon("BK_Wall", (x, Y0 + TH / 2, 0), (0, 0, R90))
    pon("BK_WallVino" if i == 0 else "BK_Wall", (x, Y1 - TH / 2, 0), (0, 0, R90))

# ---- claraboya y losas que Unity arma con las piezas del PASILLO
# centrada en una junta de la reticula del pasillo: su hueco (1.00) son 4 placas
CLARA = (-7.75, Y0 + 5.25)
MEDIA_CLARA = 0.50
c["losas"] = json.dumps([
    # piso de abajo: TODA la sala; bajo las gradas queda tapado
    {"tipo": "piso", "x0": X0, "x1": X1, "y0": Y0, "y1": Y1, "z": Z1},
    # huellas de las gradas: la junta de las losetas arranca en la nariz recta y
    # el frente sigue la polilinea. "macizo": la colision baja hasta el piso.
    {"tipo": "piso", "x0": XB2, "x1": max(p_[0] for p_ in NARIZ2), "y0": Y0, "y1": YT,
     "z": Z2, "anclar": True, "ancla_x": XB1, "frente_x": plano(NARIZ2),
     "macizo": True, "desde": 0.0},
    {"tipo": "piso", "x0": X0, "x1": max(p_[0] for p_ in NARIZ3), "y0": Y0, "y1": YT,
     "z": Z3, "anclar": True, "ancla_x": XB2, "frente_x": plano(NARIZ3),
     "macizo": True, "desde": 0.0},
    # plafon: pasa sobre el muro de ventanas (como el del pasillo sobre sus muros)
    # y deja libre el hueco de la claraboya
    {"tipo": "techo", "x0": X0 - TH, "x1": X1, "y0": Y0, "y1": Y1, "z": 0.0,
     "huecos": [CLARA[0] - MEDIA_CLARA, CLARA[0] + MEDIA_CLARA,
                CLARA[1] - MEDIA_CLARA, CLARA[1] + MEDIA_CLARA]},
])

# ---- gradas: solo los PERALTES que se ven. La huella la ponen en Unity las
# losetas del pasillo (con su propia colision), asi que aqui se arman los dos
# volumenes cerrados (para que las normales salgan bien) y luego se les quitan
# las caras que nunca se ven: tapas, fondos, caras contra el muro y la espalda de
# la grada 2 (queda dentro de la 3). Menos area = mas resolucion en el horneado.
bm = bmesh.new()
slab_z(bm, [(X0, Y0)] + NARIZ3 + [(X0, YT)], 0.0, Z3, 0)
slab_z(bm, NARIZ2 + list(reversed(NARIZ3)), 0.0, Z2, 0)
g = commit("BK_GradasLab", bm, ["Mat_Aula_PisoPasillo"], kit)
bm = bmesh.new()
bm.from_mesh(g.data)
# (sin franja plana, los frentes de +y tambien quedan dentro del muro del fondo)
fuera = [f for f in bm.faces
         if abs(f.normal.z) > 0.9 or f.normal.x < -0.3 or f.normal.y < -0.9
         or (FRENTE < TH and f.normal.y > 0.9)]
bmesh.ops.delete(bm, geom=fuera, context="FACES_ONLY")
# Tramos de 1 m sueltos: un peralte de 13 x 0.40 m en una sola isla de UV se
# lleva todo el ancho del atlas y sale borroso. Sueltos, se acomodan en filas.
for k in range(1, 14):
    bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:],
                           plane_co=(0.0, Y0 + k, 0.0), plane_no=(0.0, 1.0, 0.0))
for k in range(1, 8):
    bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:],
                           plane_co=(X0 + k, 0.0, 0.0), plane_no=(1.0, 0.0, 0.0))
bmesh.ops.split_edges(bm, edges=bm.edges[:])
bm.to_mesh(g.data); bm.free(); g.data.update()
g.location = (40.0, 0.0, 0.0); g.hide_render = True
K["BK_GradasLab"] = g
pon("BK_GradasLab", (0, 0, 0))

# ---- filas
for xd, z in FILAS:
    y_ala_a = ya + dyw / 2                        # ala del lado de la puerta
    y_ala_b = yb0 + dyw / 2                       # ala del lado del fondo

    def puesto(x, y, ang):
        nx, ny = math.sin(ang), -math.cos(ang)    # normal hacia el aisle
        pon("BK_Equipo",       (x, y, z), (0, 0, ang - PI))
        pon("BK_SillaOficina", (x - nx * OFF_SILLA, y - ny * OFF_SILLA, z), (0, 0, ang - PI))

    # tramo recto
    for k in range(NREC):
        pon("BK_Mesa", (xd, y_rec_0 + LD / 2 + LD * k, z), (0, 0, R90))
    yc = y_rec_0 + NREC * LD / 2 + SESGO_EQUIPO
    for k in range(-4, 5):
        puesto(xd, yc + PITCH * k, R90)

    # alas en diagonal, girando hacia el aisle. u = (ux, uy) va a lo largo de la mesa;
    # en las dos alas el lado largo del equipo cae hacia -u, de ahi el mismo sesgo.
    for ang, cyw, ux, uy in ((R90 + ANG, y_ala_a, -math.sin(ANG), math.cos(ANG)),
                             (R90 - ANG, y_ala_b,  math.sin(ANG), math.cos(ANG))):
        cxw = xd + dxw / 2
        pon("BK_Mesa", (cxw, cyw, z), (0, 0, ang), escala=(LD_ALA / LD, 1.0, 1.0))
        for s in (-0.34, 0.34):
            puesto(cxw + ux * (s + SESGO_EQUIPO), cyw + uy * (s + SESGO_EQUIPO), ang)

# ---- TV y escritorio del profesor. Van en el MURO LARGO del lado del pasillo,
# que es al que miran las filas: los alumnos se sientan mirando pendiente abajo,
# hacia el aisle. En los muros cortos no los ve nadie.
# NO al centro de la sala: ahi (y = -10.5) esta el pilar vino del pasillo y la TV
# quedaba atravesada. Van en la crujia de la puerta, frente al paso transversal:
# asi delante del profesor no hay computadoras (antes le quedaban a 1.02 m).
# La mesa va PEGADA al muro bajo la TV y la silla del profesor, en la punta.
YTV = y_rec_0 - HUECO_A / 2
PILAR_Y, PILAR_MEDIO = -10.5, 0.25
assert abs(YTV - PILAR_Y) > 0.79 + PILAR_MEDIO + 0.20, "la TV toca el pilar del pasillo"
# Mesa del profesor de 1.20 x 0.60 (la de alumno escalada), a lo largo del hueco A:
# con la de 1.60 x 0.70 sus esquinas quedaban a 0.94 m de la mesa del ala.
LARGO_PROF, FONDO_PROF = 1.20, 0.60
pon("BK_TV",           (X1, YTV, 0), (0, 0, -R90))
pon("BK_Mesa",         (X1 - 0.03 - FONDO_PROF / 2, YTV, 0), (0, 0, -R90),
    escala=(LARGO_PROF / LD, FONDO_PROF / (2 * MEDIA), 1.0))
pon("BK_Equipo",       (X1 - 0.36, YTV + SESGO_EQUIPO, 0), (0, 0, -R90))
pon("BK_SillaOficina", (X1 - 0.40, YTV + LARGO_PROF / 2 + 0.28, 0), (0, 0, R90))

# ---- plafon: una lampara por plafon de 2 m, como el pasillo (una luz cada ~4 m2).
# En Unity cada una se cambia por la lampara del pasillo, en la placa libre mas
# cercana: si cae sobre la claraboya o un clima, se recorre sola.
apag = {(0, 5), (1, 1), (2, 4), (3, 2)}
for i, x in enumerate(cx):
    for j, y in enumerate(cy):
        pon("BK_LampOff" if (i, j) in apag else "BK_LampOn", (x, y, 0))
for y in (Y0 + 2.6, Y0 + 7.0, Y0 + 11.4):
    pon("BK_Clima", (-6.00, y, 0))
pon("BK_Claraboya", (CLARA[0], CLARA[1], 0))
# locker de espaldas al muro del pasillo, frente al hueco B: ahi no tiene computadoras
# enfrente y el aisle queda libre. Sus puertas estan en -x local (sin giro dan a la
# sala) y su espalda a 0.26. En la esquina del fondo ya no cabia junto al ala.
YLOCK = yb0 - HUECO_B / 2
pon("BK_Locker", (X1 - 0.265, YLOCK, 0), (0, 0, 0))

# ---- holguras (las mismas cuentas que el CharacterController: r 0.35 + skin 0.08)
JUG = 0.43
junto_grada = math.sqrt(JUG ** 2 - (JUG - (Z2 - Z1 + 0.04)) ** 2)   # media esfera al pie
espalda = 0.40 + OFF_SILLA + R_SILLA          # de la nariz a la espalda de la silla
recto = [B1 - espalda, B2 - espalda, B3 - espalda]
diag = [B1 * math.cos(ANG) - espalda, B2 * math.cos(ANG) - espalda]
# frente al profesor: del canto de su mesa a la nariz de la grada 2 (el paso esta vacio)
aisle_prof = (X1 - 0.03 - FONDO_PROF) - XB1
# esquina de la mesa del profesor contra el canto de la mesa del ala (fila 1)
_esq = (X1 - 0.03 - FONDO_PROF, YTV - LARGO_PROF / 2)
_p0 = (FILAS[0][0] + MEDIA * math.cos(ANG), ya + dyw + MEDIA * math.sin(ANG))
_p1 = (FILAS[0][0] + dxw + MEDIA * math.cos(ANG), ya + MEDIA * math.sin(ANG))
_d = (_p1[0] - _p0[0], _p1[1] - _p0[1]); _l = math.hypot(*_d)
_t = max(0.0, min(_l, ((_esq[0] - _p0[0]) * _d[0] + (_esq[1] - _p0[1]) * _d[1]) / _l))
pinza = math.hypot(_esq[0] - (_p0[0] + _d[0] * _t / _l), _esq[1] - (_p0[1] + _d[1] * _t / _l))
# la esquina de la mesa del ala entra en cada hueco
paso_hueco = (HUECO_A - MEDIA * math.sin(ANG), HUECO_B - MEDIA * math.sin(ANG))

polys = sum(len(o.data.polygons) for o in c.objects)
print(f"Lab_Computo: {len(c.objects)} objetos, {polys} polys")
print(f"  gradas {B1:.2f}/{B2:.2f}/{B3:.2f} | aisle {PASILLO:.2f} | fondo plano {FRENTE:.2f} "
      f"| fila {largo_fila:.2f} m | extremos {EXTREMO:.2f} m "
      f"({EXTREMO - MEDIA * math.sin(ANG):.2f} libres)")
print(f"  paso tras las sillas (recto): {recto[0]:.2f} / {recto[1]:.2f} / {recto[2]:.2f} m "
      f"(pide {junto_grada + JUG:.2f} junto a grada, {2*JUG:.2f} contra el muro)")
print(f"  paso tras las sillas (alas):  {diag[0]:.2f} / {diag[1]:.2f} m | frente al profesor "
      f"{aisle_prof:.2f} m libres")
print(f"  pasos transversales: A {paso_hueco[0]:.2f} / B {paso_hueco[1]:.2f} m libres | TV y "
      f"profesor en y = {YTV:.2f} (pilar en {PILAR_Y}) | locker en y = {YLOCK:.2f} | "
      f"esquina del profesor a la mesa del ala: {pinza:.2f} m")
print(f"  nariz grada 2: {[(round(a, 3), round(b, 3)) for a, b in NARIZ2]}")
bpy.ops.wm.save_mainfile()
