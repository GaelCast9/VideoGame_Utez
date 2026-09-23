import bpy, sys, importlib, math, json
p = r"C:\Users\oscar\Documents\Documentacion juego\05-arte\blender"
if p not in sys.path: sys.path.insert(0, p)
import tnlib; importlib.reload(tnlib)
from tnlib import *

R90, PI = math.radians(90), math.pi
ens = coll("Aulas_Ensambladas")
K = {o.name: o for o in coll("Kit_Piezas").objects}
# Mismo grid que el lab: un aula abarca 2 crujias de pilar.
CARA, FONDO, LARGO, MOD, TH = 1.8355, 8.00, 14.00, 2.00, 0.14

def limpiar(nombre):
    c = bpy.data.collections.get(nombre)
    if c:
        for o in list(c.objects): bpy.data.objects.remove(o, do_unlink=True)
        bpy.data.collections.remove(c)

def aula(nombre, lado, y0, semilla, largo=LARGO):
    limpiar(nombre)
    c = coll(nombre, ens)
    S, y1 = lado, y0 + largo
    xi, xf = CARA, CARA + FONDO
    n = [0]
    def pon(pieza, loc, rot=(0, 0, 0)):
        n[0] += 1
        return place(K[pieza], f"{nombre}_{pieza[3:]}_{n[0]:03d}",
                     (S * loc[0], loc[1], loc[2]), rot, c)

    cx = [xi + MOD / 2 + MOD * i for i in range(4)]
    cy = [y0 + MOD / 2 + MOD * j for j in range(int(round(largo / MOD)))]
    for x in cx:
        for y in cy:
            pon("BK_Floor", (x, y, 0))
            pon("BK_Ceil",  (x, y, 0))
    for y in cy:
        pon("BK_WallWin", (xf + TH / 2, y, 0))
    # muros de los extremos DENTRO de la sala: en el linde compartido entre dos
    # aulas, ponerlos hacia afuera hace que cada una invada 14 cm a la vecina
    for x in cx:
        pon("BK_Wall",     (x, y0 + TH / 2, 0), (0, 0, R90))
        pon("BK_WallVino", (x, y1 - TH / 2, 0), (0, 0, R90))

    # una lampara por plafon de 2 m, como el pasillo; en Unity se cambian por las
    # redondas del pasillo (placa +x+y del plafon)
    apag = {(0, (semilla + 1) % 7), (2, (semilla + 4) % 7), (3, (semilla + 2) % 7)}
    for i, x in enumerate(cx):
        for j, y in enumerate(cy):
            pon("BK_LampOff" if (i, j) in apag else "BK_LampOn", (x, y, 0))

    # losas que Unity arma con las piezas del PASILLO. El plafon pasa sobre el
    # muro de ventanas (el muro llega a 3.05 y el plafon del pasillo esta a 3.0775:
    # sin esto quedaba una rendija de 2.75 cm hacia afuera).
    xa, xb = sorted((S * xi, S * xf))
    ta, tb = sorted((S * xi, S * (xf + TH)))
    c["losas"] = json.dumps([
        {"tipo": "piso",  "x0": xa, "x1": xb, "y0": y0, "y1": y1, "z": 0.0},
        {"tipo": "techo", "x0": ta, "x1": tb, "y0": y0, "y1": y1, "z": 0.0},
    ])
    for y in (y0 + 3.2, y0 + 7.0, y0 + 10.8):
        pon("BK_Clima", (xi + FONDO / 2, y, 0))

    pon("BK_Pizarron",  (xi + FONDO / 2, y1 - TH, 0))
    pon("BK_Proyector", (xi + FONDO / 2, y1 - 3.6, 0))
    # en la esquina del muro de ventanas: junto al pasillo, en Aula_103 tapaba la puerta
    pon("BK_Bote",      (xf - 0.55, y0 + 0.80, 0))
    pon("BK_Locker",    (xi + 0.45, y1 - 1.10, 0), (0, 0, R90))
    pon("BK_Mesa",         (xi + FONDO / 2, y1 - 1.30, 0), (0, 0, PI))
    pon("BK_SillaOficina", (xi + FONDO / 2, y1 - 0.70, 0), (0, 0, PI))

    # las filas no pueden alcanzar el escritorio del profesor (y1 - 1.30)
    filas = min(6 if semilla % 2 == 0 else 5, int((largo - 4.9) / 1.45))
    for j in range(filas):
        for i in range(6):
            pon("BK_SillaPaleta", (xi + 1.40 + i * 1.05, y0 + 2.6 + j * 1.45, 0))
    return c

# Puertas del pasillo: y=-16.5 (junto al pilar -17.5) y y=+2.5 (crujia -3.5..+3.5)
a1 = aula("Aula_101", +1,  -3.50, 0)     # puerta x=+1.768, y=+2.5
a2 = aula("Aula_102", -1,  -3.50, 1)     # puerta x=-1.768, y=+2.5
# 2026-09-23 (ronda 9): el aula cede sus ultimos 4 m al bano de mujeres, que
# hereda su puerta del pasillo (y = -16.50). Hasta que se rediseñe el aula
# (siguiente ronda) se queda sin puerta propia: no hay otra bahia libre en el
# pasillo y abrir una es tocar el kit del pasillo.
a3 = aula("Aula_103", +1, -13.50, 2, largo=10.00)   # sin puerta por ahora
for c in (a1, a2, a3):
    polys = sum(len(o.data.polygons) for o in c.objects)
    ys = [o.location.y for o in c.objects]
    print(f"{c.name:14} {len(c.objects):4} objetos  {polys:6} polys  "
          f"{FONDO:.2f} x {max(ys) - min(ys) + MOD:.2f} m")
bpy.ops.wm.save_mainfile()
