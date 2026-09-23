import bpy, sys, importlib, math, json
p = r"C:\Users\oscar\Documents\Documentacion juego\05-arte\blender"
if p not in sys.path: sys.path.insert(0, p)
import tnlib; importlib.reload(tnlib)
from tnlib import *

# BLOQUE CENTRAL de Docencia 4: acceso principal + lobby + cruce + escalera.
# (La coleccion y la escena siguen llamandose "Vestibulo".)
#
# Rehecho el 2026-09-16. Antes era una caja de 16 x 8 m PEGADA al final del
# pasillo, con el acceso mirando en el eje del pasillo: por fuera la entrada
# quedaba en la fachada corta. En el edificio real (fotos 04-acceso-*) la entrada
# esta en la fachada LARGA, la escalera al fondo y el pasillo de las aulas sale a
# la izquierda del cruce. El bloque ahora ocupa todo el fondo del edificio, en
# linea con el ala:
#
#   x -9.84 .. -3.84   LOBBY      (en linea con el Lab)       acceso en x = -9.84
#   x -3.84 ..  4.16   CRUCE      (el pasillo lo atraviesa)   cancel en x = -3.84
#   x  4.16 .. 10.16   ESCALERA   (en linea con las aulas de atras)
#   y -17.75 = boca del pasillo de las aulas  ·  y -25.75 = ala norte (cerrada)
#
# Unity = (-x, z, -y): el acceso mira a +X de Unity, la escalera queda en -X y el
# pasillo en -Z. Desde el lobby mirando al fondo, el pasillo sale a la IZQUIERDA.

R90, PI = math.radians(90), math.pi
ens = coll("Aulas_Ensambladas")
K = {o.name: o for o in coll("Kit_Piezas").objects}

MOD, TH, H2 = 2.00, 0.14, 3.50
XF, XB = -9.8355, 10.1645        # caras interiores de las fachadas
YW, YN = -17.75, -25.75          # lado del ala (pasillo) / lado norte
XL = -3.8355                     # cancel del lobby
XS = 4.1645                      # arranque de la escalera = borde del hueco
YV = -23.75                      # borde norte del hueco
PIL = 1.81                       # eje del pilar rojo del pasillo

nom = "Vestibulo"
old = bpy.data.collections.get(nom)
if old:
    for o in list(old.objects): bpy.data.objects.remove(o, do_unlink=True)
    bpy.data.collections.remove(old)
c = coll(nom, ens)

n = [0]
def pon(pieza, loc, rot=(0, 0, 0), escala=None):
    n[0] += 1
    ob = place(K[pieza], f"V_{pieza[3:]}_{n[0]:03d}", loc, rot, c)
    if escala is not None:
        ob.scale = escala
    return ob

VANO = 2.06                      # canto exterior del pilar del pasillo

def muro_con_vano(y, z, puerta=None):
    """Muro de lado a lado del bloque con el vano del pasillo, en modulos BK_Wall.
    Cada tramo se reparte en 4 modulos escalados a lo largo (1-3 %): una pieza de
    20 m en una sola textura se veia borrosa junto al pasillo.

    puerta = (x0, x1) mete ahi un modulo BK_WallPuertaCerrada (modulo de 1.00 m):
    es la puerta del bano de hombres, pegada al pilar del cancel y a la escalera,
    como en la foto del bano junto a la escalera."""
    tramos = [(XF - TH, -VANO), (VANO, XB + TH)]
    if puerta is not None:
        x0, x1 = puerta
        # BK_WallVano: hueco de verdad. La hoja la pone Unity aparte para poder
        # abrirla (ronda 10). Antes era BK_WallPuertaCerrada, maciza.
        pon("BK_WallVano", ((x0 + x1) / 2, y, z), (0, 0, R90),
            escala=(1.0, (x1 - x0) / 1.00, 1.0))
        tramos = [t for t in [(XF - TH, -VANO), (VANO, x0), (x1, XB + TH)]
                  if t[1] - t[0] > 0.05]
    for xa, xb in tramos:
        largo = (xb - xa) / 4
        for k in range(4):
            pon("BK_Wall", (xa + largo * (k + 0.5), y, z), (0, 0, R90),
                escala=(1.0, largo / MOD, 1.0))

cx = [XF + MOD / 2 + MOD * i for i in range(10)]     # -8.84 .. 9.16
cy = [YN + MOD / 2 + MOD * j for j in range(4)]      # -24.75 .. -18.75
LOBBY = (0, 1, 2)
# el hueco va contra el lado del ala: el tramo de vuelta llega junto al muro y
# del lado norte queda una franja de 2 m (04-escaleras-descanso-superior.jpeg)
HUECO = {(i, j) for i in (7, 8, 9) for j in (1, 2, 3)}

# ---------------------------------------------------------------- losas
for i, x in enumerate(cx):
    for j, y in enumerate(cy):
        pon("BK_Floor", (x, y, 0))
        if (i, j) not in HUECO:
            pon("BK_Ceil", (x, y, 0))
            pon("BK_Floor", (x, y, H2))
        pon("BK_Ceil", (x, y, H2))

# losas que Unity arma con las piezas del PASILLO, en la MISMA reticula que el
# pasillo (juntas en multiplos impares de 0.25): en la boca las juntas siguen de
# largo. Los plafones pasan sobre los muros de fachada, como el del pasillo sobre
# los suyos. Donde esta el hueco de la escalera no hay plafon abajo ni piso arriba.
losas = [{"tipo": "piso",  "x0": XF, "x1": XB, "y0": YN, "y1": YW, "z": 0.0},
         {"tipo": "techo", "x0": XF - TH, "x1": XB + TH, "y0": YN, "y1": YW, "z": H2}]
for xa, xb, ya, yb in [(XF, XS, YN, YW), (XS, XB, YN, YV)]:
    losas.append({"tipo": "techo", "x0": XF - TH if xa == XF else xa,
                  "x1": XB + TH if xb == XB else xb, "y0": ya, "y1": yb, "z": 0.0})
    losas.append({"tipo": "piso", "x0": xa, "x1": xb, "y0": ya, "y1": yb, "z": H2})
c["losas"] = json.dumps(losas)

# ---------------------------------------------------------------- escalera
# BK_EscaleraU sube en su +Y local. Girada -90: sube hacia +X (el fondo), el
# tramo de subida cae del lado norte y el de vuelta del lado del ala. Asi, mirando
# al fondo, la media vuelta es a la IZQUIERDA — la escalera NO se espeja.
LOC_Y = YW - 0.545               # 0.40 de holgura contra el muro del ala
pon("BK_EscaleraU", (XS, LOC_Y, 0.0), (0, 0, -R90))
pon("BK_BarandalHueco", (0.0, 0.0, 0.0))

# ---------------------------------------------------------------- muros
PUERTA_BANO = (VANO, VANO + 1.00)                    # 2.06 .. 3.06, eje en 2.56
for z in (0.0, H2):
    muro_con_vano(YW + TH / 2, z)                    # boca del pasillo de aulas (fuera del bloque)
    # el bano de hombres (dentro de Ala_Soporte) se entra por aqui, no por el ala
    muro_con_vano(YN + TH / 2, z, PUERTA_BANO if z == 0.0 else None)
    # Ala norte: el cancel de "Soporte y Sistemas" con las puertas ABIERTAS, como en
    # la foto. Se entra caminando (BK_CancelVano lleva collider de malla en Unity).
    # Arriba sigue cerrado: la planta alta del ala todavia no existe y por ahi se
    # saldria al vacio.
    for x in (-1.0, 1.0):
        if z == 0.0:
            pon("BK_CancelVano", (x, YN + TH / 2, z), (0, 0, R90))
            pon("BK_CancelVanoVidrio", (x, YN + TH / 2, z), (0, 0, R90))
        else:
            pon("BK_CancelPuerta", (x, YN + TH / 2, z), (0, 0, R90))
    for x in (-PIL, PIL):
        pon("BK_PilarVino", (x, YN + 0.25, z))

    # fachada de acceso: puerta de 4 m al centro del lobby; arriba, ventana
    for j, y in enumerate(cy):
        if z == 0.0 and j in (1, 2):
            continue
        pon("BK_Wall" if z == 0.0 else "BK_WallWin", (XF - TH / 2, y, z))
    # fachada trasera: doble altura de vidrio sobre la escalera
    for j, y in enumerate(cy):
        pon("BK_Wall" if j == 0 else "BK_MuroCortina", (XB + TH / 2, y, z))
pon("BK_AccesoPrincipal", (XF - TH / 2, (cy[1] + cy[2]) / 2, 0.0))

# cancel del lobby (planta baja); arriba, muro que cierra el cuarto sobre el lobby
for j, y in enumerate(cy):
    tipo = "BK_CancelVano" if j in (1, 2) else "BK_Cancel"
    pon(tipo, (XL, y, 0.0))
    pon(tipo + "Vidrio", (XL, y, 0.0))
    pon("BK_Wall", (XL, y, H2))

# canto de losa: perimetro y bordes del hueco (5 mm abajo para no pelear con la losa)
for y in cy:
    pon("BK_Faja", (XF - TH / 2, y, 3.05))
    pon("BK_Faja", (XB + TH / 2, y, 3.05))
for x in cx:
    pon("BK_Faja", (x, YW + TH / 2, 3.05), (0, 0, R90))
    pon("BK_Faja", (x, YN + TH / 2, 3.05), (0, 0, R90))
for y in cy[1:]:
    pon("BK_Faja", (XS - TH / 2, y, 3.045))
for x in cx[7:]:
    pon("BK_Faja", (x, YV - TH / 2, 3.045), (0, 0, R90))

# ---------------------------------------------------------------- luminarias
# Una por plafon, como el pasillo (una luz cada ~3.5 m2). En damero el vestibulo
# quedaba 3 veces mas oscuro que el pasillo y el usuario lo leyo como "peor hecho".
# El renderer es Forward+: el limite de luces por objeto no aplica.
apagadas = {(1, 0), (5, 2), (8, 3)}
for i, x in enumerate(cx):
    for j, y in enumerate(cy):
        if (i, j) not in HUECO:
            pon("BK_LampOff" if (i, j) in apagadas else "BK_LampOn", (x, y, 0.0))
        # arriba: el cuarto sobre el lobby esta cerrado y a oscuras
        pon("BK_LampOff" if i in LOBBY else "BK_LampOn", (x, y, H2))
pon("BK_Clima", (cx[4], cy[1], 0.0))
pon("BK_Clima", (cx[5], cy[2], 0.0))
pon("BK_Clima", (cx[5], cy[0], H2))

# ---------------------------------------------------------------- lobby
# Mostrador del vigilante a la izquierda al entrar (04-acceso-principal-frontal.jpeg)
pon("BK_Mostrador", (-6.80, -19.10, 0.0))

polys = sum(len(o.data.polygons) for o in c.objects)
print(f"Vestibulo: {len(c.objects)} objetos, {polys} polys | "
      f"{XB - XF:.2f} x {YW - YN:.2f} m")
bpy.ops.wm.save_mainfile()
