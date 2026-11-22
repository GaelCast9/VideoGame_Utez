"""
Piezas del nivel 3 (estacionamiento -> porton) en el exterior de Docencia 4 (2026-11-21).

Se corre SIN interfaz sobre TN_UTEZ_Docencia4_Exterior.blend:
    blender -b TN_UTEZ_Docencia4_Exterior.blend --python exterior/02_nivel3_piezas.py

Arreglos del modelo (se aplican una sola vez, con marca en la escena):
  - La malla del estacionamiento (Malla_0..17) estaba girada 90 grados: cada tramo quedaba
    de canto, como peine, en vez de seguir la linea de la cerca.
  - El apron del acceso quedaba 2 mm sobre el andador y en Unity parpadeaba (z-fighting).
  - La vialidad y el terreno bajo acababan en z = 70/76 (Unity): al norte del porton no
    habia nada. Se alargan hasta z = 130 para la huida.

Piezas nuevas (coleccion `Nivel3`; se borran y se rehacen en cada corrida):
  - Porton corredizo sobre la vialidad, en la linea de la cerca norte (z = 65.6), con sus
    postes, riel, motor y baliza. La hoja (`N3_PortonHoja`) es pieza aparte: Unity la mueve.
  - Cerca perimetral: lado este del estacionamiento, lado oeste de la vialidad y dos tramos
    que cierran el anden (hacia atras del edificio) y la franja al norte del edificio gemelo.
  - Barreras de concreto donde la vialidad choca con el talud del jardin.
  - Coches (sedan, camioneta, pick-up) en los cajones y en el pasillo del estacionamiento:
    son la cobertura del nivel.
  - Dos contenedores de basura con la tapa entreabierta: escondites.
  - Letrero de peligro electrico en el gabinete (el tablero que pide el fusible).

Coordenadas: se escriben en las de Unity con U(x, y, z), que deshace
    unity = (bx + 10.3255, bz, by + 20)
(ver exterior/LEEME.md: el exterior es el interior girado 180 grados y desplazado).
"""
import bpy, bmesh, math, os, sys, shutil, importlib, random
from mathutils import Vector, Matrix

CARPETA = os.path.dirname(bpy.data.filepath)
if CARPETA not in sys.path:
    sys.path.insert(0, CARPETA)
import tnlib; importlib.reload(tnlib)
from tnlib import coll, box, cyl, slab_x, slab_y, _slab, commit, mat, link

D = bpy.data
sc = bpy.context.scene
ENV = D.collections["Entorno"]

# ------------------------------------------------------------------ respaldo
resp = os.path.join(CARPETA, "_respaldos", "TN_UTEZ_Docencia4_Exterior_2026-11-21_antes-nivel3.blend")
if not os.path.exists(resp):
    shutil.copy2(bpy.data.filepath, resp)
    print("[nivel3] respaldo:", resp)


def U(x, y, z):
    """Unity -> Blender del exterior."""
    return Vector((x - 10.3255, z - 20.0, y))


def giro(psi):
    """Rotacion Z de Blender para que el +X local de la pieza mire al yaw `psi` de Unity."""
    return math.radians(90.0 - psi)


# ------------------------------------------------------------------ arreglos (una vez)
if not sc.get("d4_malla_girada"):
    for o in ENV.objects:
        if o.name.startswith("Malla_"):
            o.rotation_euler.z += math.pi / 2      # el origen esta al centro del tramo
    sc["d4_malla_girada"] = True
    print("[nivel3] malla girada 90 grados")

if not sc.get("d4_apron_alzado"):
    D.objects["Apron_Acceso"].location.z += 0.013   # 0.032 -> 0.045, sobre el andador (0.03)
    sc["d4_apron_alzado"] = True

if not sc.get("d4_norte_extendido"):
    for nombre, desde in (("Vialidad", 49.0), ("Terreno_Bajo", 54.0)):
        o = D.objects[nombre]
        for v in o.data.vertices:
            w = o.matrix_world @ v.co
            if w.y > desde:
                w.y = 110.0                          # z = 130 en Unity
                v.co = o.matrix_world.inverted() @ w
    sc["d4_norte_extendido"] = True
    print("[nivel3] vialidad y terreno alargados al norte")

# Paso del andador al estacionamiento (2026-11-21, probado con el jugador en Unity): el andador
# acababa en el muro de contencion (0.75 m arriba del estacionamiento) detras de tres topiarios,
# y el muro de piedra del lado del edificio llegaba hasta el muro: no se podia ni bajar ni ir al
# anden. Se abre una escalera en lugar del topiario de en medio (corte en el muro de contencion y
# en el terreno) y se acorta el muro de piedra para que el andador tambien llegue al anden.
ESC_X0, ESC_X1 = 13.35, 17.05          # ancho libre de la escalera (Unity)
ESC_Z0 = 37.40                         # donde acaba el andador


def recortar_x(o, x_corte, quedar):
    """Lleva los vertices al otro lado de x_corte (Unity) hasta el corte: deja una caja mas corta."""
    M = o.matrix_world
    Mi = M.inverted()
    for v in o.data.vertices:
        w = M @ v.co
        xu = w.x + 10.3255
        if (quedar == "oeste" and xu > x_corte) or (quedar == "este" and xu < x_corte):
            w.x = x_corte - 10.3255
            v.co = Mi @ w


if not sc.get("d4_paso_lote"):
    for n in ("MuroCont_A", "MuroCont_B"):
        o = D.objects[n]
        o.data = o.data.copy()                     # la malla del muro la comparten 6 muros
        e = o.copy()
        e.data = o.data.copy()
        e.name = n + "_E"
        for c in o.users_collection:
            c.objects.link(e)
        recortar_x(o, ESC_X0 - 0.05, "oeste")
        recortar_x(e, ESC_X1 + 0.05, "este")
    a1 = D.objects["MuroPiedra_A1"]
    a1.data = a1.data.copy()
    M, Mi = a1.matrix_world, a1.matrix_world.inverted()
    for v in a1.data.vertices:
        w = M @ v.co
        if w.y > 37.3 - 20.0:
            w.y = 37.3 - 20.0
            v.co = Mi @ w
    for n in ("Topiario_Lote_4", "Topiario_Lote_5"):
        D.objects[n].hide_render = True
        D.objects[n].hide_viewport = True
    # el terreno es un solo cuadro: se rehace con una muesca en su borde norte sobre la escalera
    t = D.objects["Terreno"]
    t.data = t.data.copy()
    M = t.matrix_world
    ws = [M @ v.co for v in t.data.vertices]
    x0, x1 = min(w.x for w in ws), max(w.x for w in ws)
    y0, y1 = min(w.y for w in ws), max(w.y for w in ws)
    z = ws[0].z
    ex0, ex1, ey = ESC_X0 - 0.2 - 10.3255, ESC_X1 + 0.2 - 10.3255, ESC_Z0 + 0.55 - 20.0
    anillo = [(x0, y0), (x1, y0), (x1, y1), (ex1, y1), (ex1, ey), (ex0, ey), (ex0, y1), (x0, y1)]
    bm = bmesh.new()
    vs = [bm.verts.new(M.inverted() @ Vector((x, y, z))) for x, y in anillo]
    f = bm.faces.new(vs)
    bmesh.ops.triangulate(bm, faces=[f], quad_method="BEAUTY", ngon_method="BEAUTY")
    mi = t.data.polygons[0].material_index if t.data.polygons else 0
    bm.to_mesh(t.data)
    for p in t.data.polygons:
        p.material_index = mi
    bm.free()
    sc["d4_paso_lote"] = True
    print("[nivel3] paso al estacionamiento: muro de contencion cortado, muro de piedra acortado, terreno con muesca")

if not sc.get("d4_paso_lote2"):
    # el paso andador -> anden quedaba de 0.7 m entre el muro de piedra y la escalera: a 1.2 m
    a1 = D.objects["MuroPiedra_A1"]
    M, Mi = a1.matrix_world, a1.matrix_world.inverted()
    for v in a1.data.vertices:
        w = M @ v.co
        if w.y > 36.8 - 20.0:
            w.y = 36.8 - 20.0
            v.co = Mi @ w
    sc["d4_paso_lote2"] = True

if not sc.get("d4_paso_rampa"):
    # los topiarios del anden (1.8 m, igual que el anden) lo tapaban entero; el 3 estaba encima
    # de la entrada de la rampa. Se quitan los dos de la rampa: del andador a la rampa ya se pasa
    for n in ("Topiario_Lote_2", "Topiario_Lote_3"):
        D.objects[n].hide_render = True
        D.objects[n].hide_viewport = True
    sc["d4_paso_rampa"] = True

# ------------------------------------------------------------------ coleccion nueva
NIV = coll("Nivel3")
for o in list(NIV.objects):
    D.objects.remove(o, do_unlink=True)
for me in list(D.meshes):
    if me.name.startswith("N3_") and me.users == 0:
        D.meshes.remove(me)

# materiales nuevos (los de D4 se reusan)
mat("Mat_D4_Llanta", (0.018, 0.018, 0.02), rough=0.9)
mat("Mat_D4_Plastico", (0.025, 0.025, 0.028), rough=0.65)
mat("Mat_D4_FaroDel", (0.80, 0.82, 0.85), rough=0.15)
mat("Mat_D4_FaroTras", (0.45, 0.02, 0.02), rough=0.25)
mat("Mat_D4_Ambar", (0.90, 0.45, 0.02), rough=0.3, emit=(1.0, 0.5, 0.05), emit_str=0.0)
mat("Mat_D4_Contenedor", (0.04, 0.14, 0.07), rough=0.55, metal=0.3)
PINTURAS = {
    "Blanco": ((0.78, 0.78, 0.76), 0.35, 0.2),
    "Plata": ((0.42, 0.43, 0.44), 0.3, 0.7),
    "Gris": ((0.12, 0.125, 0.13), 0.35, 0.5),
    "Negro": ((0.012, 0.012, 0.014), 0.3, 0.4),
    "Azul": ((0.03, 0.06, 0.17), 0.3, 0.5),
    "Rojo": ((0.30, 0.02, 0.02), 0.3, 0.4),
    "Arena": ((0.45, 0.36, 0.24), 0.4, 0.3),
}
for n, (c, r, m) in PINTURAS.items():
    mat("Mat_D4_Auto_" + n, c, rough=r, metal=m)


def tri(bm):
    """Triangula los n-gonos concavos (perfiles con salpicaderas) antes de exportar."""
    ng = [f for f in bm.faces if len(f.verts) > 4]
    if ng:
        bmesh.ops.triangulate(bm, faces=ng, quad_method="BEAUTY", ngon_method="BEAUTY")


def biselar(o, ancho=0.025):
    m = o.modifiers.new("Bisel", "BEVEL")
    m.width = ancho
    m.segments = 2
    m.limit_method = "ANGLE"
    m.angle_limit = math.radians(35)
    m.harden_normals = False


# ------------------------------------------------------------------ cerca
M0 = D.objects["Malla_0"]


def tramo(nombre, ux, uz, a_lo_largo_de, piso):
    """Un tramo de malla de 2.6 m: `a_lo_largo_de` = 'x' o 'z' (ejes de Unity)."""
    o = D.objects.new(nombre, M0.data)
    NIV.objects.link(o)
    o.location = U(ux, piso, uz)
    o.rotation_euler = (0.0, 0.0, math.pi / 2 if a_lo_largo_de == "x" else 0.0)
    return o


def linea_z(prefijo, ux, z0, z1, piso, n):
    paso = (z1 - z0 - 2.6) / (n - 1)
    for k in range(n):
        tramo(f"{prefijo}_{k:02d}", ux, z0 + 1.3 + k * paso, "z", piso)


linea_z("N3_Malla_Este", 23.0, 39.6, 65.6, -0.7, 11)
linea_z("N3_Malla_Oeste", -32.3, 39.6, 65.6, -0.7, 11)
tramo("N3_Malla_EsteEsquina", 21.75, 65.6, "x", -0.7)
tramo("N3_Malla_Anden", -11.15, 38.3, "z", 0.0)       # cierra el anden hacia atras del edificio
tramo("N3_Malla_Gemelo", 20.95, 38.4, "z", 0.0)       # en la esquina del edificio gemelo: cierra
                                                       # su franja norte y el pasto junto al andador

# ------------------------------------------------------------------ porton
PISO = -0.7
POSTE_O, POSTE_E, LINEA = -32.3, -23.6, 65.6
Z_HOJA = 65.30                     # la hoja corre por dentro de la linea de postes
LARGO_HOJA = 8.40
X_HOJA = (POSTE_O + 0.15 + POSTE_E - 0.15) / 2.0     # -27.95

bm = bmesh.new()
box(bm, (0, 0, 1.35), (0.45, 0.45, 2.70), mi=0)                  # concreto vino
box(bm, (0, 0, 2.74), (0.55, 0.55, 0.08), mi=1)                  # remate
poste = commit("N3_PostePorton", bm, ["Mat_D4_Maroon", "Mat_D4_ConcCap"], NIV)
poste.location = U(POSTE_O, PISO, LINEA)
p2 = D.objects.new("N3_PostePorton_E", poste.data)
NIV.objects.link(p2)
p2.location = U(POSTE_E, PISO, LINEA)

# hoja: origen al centro, a ras de piso; su +X local es el +X de Unity
bm = bmesh.new()
h = LARGO_HOJA / 2
box(bm, (0, 0, 0.15), (LARGO_HOJA, 0.08, 0.10))                   # larguero bajo
box(bm, (0, 0, 1.08), (LARGO_HOJA, 0.05, 0.05))                   # larguero medio
box(bm, (0, 0, 2.16), (LARGO_HOJA, 0.06, 0.06))                   # larguero alto
for sx in (-1, 1):
    box(bm, (sx * (h - 0.04), 0, 1.14), (0.08, 0.08, 2.08))        # montantes
n_barras = int((LARGO_HOJA - 0.30) / 0.13)
for i in range(n_barras + 1):
    x = -h + 0.15 + i * (LARGO_HOJA - 0.30) / n_barras
    box(bm, (x, 0, 1.25), (0.025, 0.025, 2.10))                    # barrotes con punta arriba
for sx in (-1, 1):
    cyl(bm, (sx * 3.4, 0, 0.08), 0.08, 0.08, 0.05, mi=1, segs=12, axis="Y")
hoja = commit("N3_PortonHoja", bm, ["Mat_D4_Galv", "Mat_D4_Metal"], NIV)
hoja.location = U(X_HOJA, PISO, Z_HOJA)

bm = bmesh.new()
x0, x1 = POSTE_O, POSTE_E + LARGO_HOJA + 1.0                       # riel para la hoja abierta
box(bm, ((x0 + x1) / 2 - 10.3255, Z_HOJA - 20.0, PISO + 0.012), (x1 - x0, 0.05, 0.025))
box(bm, (POSTE_E + 0.65 - 10.3255, 64.95 - 20.0, PISO + 0.25), (0.45, 0.35, 0.50), mi=1)   # motor
box(bm, (POSTE_E + 0.65 - 10.3255, 64.95 - 20.0, PISO + 0.52), (0.50, 0.40, 0.04), mi=1)
commit("N3_PortonRielMotor", bm, ["Mat_D4_Galv", "Mat_D4_Metal"], NIV)

bm = bmesh.new()
cyl(bm, (POSTE_E - 10.3255, LINEA - 20.0, PISO + 2.78 + 0.03), 0.10, 0.10, 0.06, mi=1, segs=16)
cyl(bm, (POSTE_E - 10.3255, LINEA - 20.0, PISO + 2.78 + 0.15), 0.085, 0.07, 0.18, mi=0, segs=16)
commit("N3_Baliza", bm, ["Mat_D4_Ambar", "Mat_D4_Plastico"], NIV)

# ------------------------------------------------------------------ escalera del andador al estacionamiento
bm = bmesh.new()
CON, NAR, PIE, BAR = 0, 1, 2, 3
cx = (ESC_X0 + ESC_X1) / 2 - 10.3255
ancho = ESC_X1 - ESC_X0
peldanos = [  # (z inicio, z fin, altura de la huella) en Unity
    (ESC_Z0, 38.00, 0.030), (38.00, 38.80, -0.153), (38.80, 39.60, -0.335), (39.60, 40.40, -0.518)]
for z0, z1, h in peldanos:
    box(bm, (cx, (z0 + z1) / 2 - 20.0, (h - 0.75) / 2), (ancho, z1 - z0, h + 0.75), mi=CON)
    if h < 0.0:
        box(bm, (cx, z0 + 0.03 - 20.0, h + 0.003), (ancho, 0.06, 0.008), mi=NAR)     # nariz amarilla
# alfardas de piedra. La del oeste empieza en el primer peldaño: por el descanso se pasa del
# andador al andén (probado: con la alfarda desde el descanso quedaban 10 cm de paso)
for sx, zc, hc in ((ESC_X0 - 0.10, 38.00, -0.153), (ESC_X1 + 0.10, ESC_Z0, 0.03)):
    box(bm, (sx - 10.3255, (zc + 40.40) / 2 - 20.0, (0.12 - 0.75) / 2), (0.20, 40.40 - zc, 0.87), mi=PIE)
    # pasamanos: postes y una barra inclinada a 0.90 m sobre las huellas
    for zp, hp in ((zc + 0.25, hc), (39.0, -0.335), (40.2, -0.518)):
        box(bm, (sx - 10.3255, zp - 20.0, (0.12 + hp + 0.90) / 2), (0.05, 0.05, hp + 0.90 - 0.12), mi=BAR)
    ya, yb = zc + 0.25 - 20.0, 40.2 - 20.0
    za, zb = hc + 0.90, -0.518 + 0.90
    xa, xb = sx - 0.025 - 10.3255, sx + 0.025 - 10.3255
    _slab(bm, [(xa, ya, za - 0.025), (xa, yb, zb - 0.025), (xa, yb, zb + 0.025), (xa, ya, za + 0.025)],
          [(xb, ya, za - 0.025), (xb, yb, zb - 0.025), (xb, yb, zb + 0.025), (xb, ya, za + 0.025)], BAR)
commit("N3_EscaleraLote", bm, ["Mat_D4_ConcCap", "Mat_D4_Amarillo", "Mat_D4_Stone", "Mat_D4_LampPole"], NIV)

# ------------------------------------------------------------------ barreras de concreto
perfil_jersey = [(-0.30, 0.0), (0.30, 0.0), (0.30, 0.08), (0.12, 0.25), (0.075, 0.81),
                 (-0.075, 0.81), (-0.12, 0.25), (-0.30, 0.08)]
bm = bmesh.new()
# el perfil va en el plano (y, z) de Blender: se extruye a lo largo de X
from tnlib import slab_x
slab_x(bm, perfil_jersey, -1.35, 1.35, mi=0)
jersey = commit("N3_Barrera_0", bm, ["Mat_D4_ConcCap"], NIV)
for i, ux in enumerate((-29.9, -27.1, -24.3)):
    o = jersey if i == 0 else D.objects.new(f"N3_Barrera_{i}", jersey.data)
    if i:
        NIV.objects.link(o)
    o.location = U(ux, PISO, 40.15)
    o.rotation_euler = (0, 0, math.radians((-1.5, 2.0, -3.0)[i]))

# ------------------------------------------------------------------ letrero del gabinete
g = D.objects["Gabinete"]
cs = [g.matrix_world @ Vector(c) for c in g.bound_box]
gx = sum(v.x for v in cs) / 8
gy = min(v.y for v in cs)                   # cara sur (Unity -z): mira al estacionamiento
bm = bmesh.new()
t = [(gx - 0.17, PISO + 1.28), (gx + 0.17, PISO + 1.28), (gx, PISO + 1.58)]
from tnlib import _slab
_slab(bm, [(x, gy - 0.004, z) for x, z in t], [(x, gy - 0.012, z) for x, z in t], 0)
rayo = [(gx + 0.03, PISO + 1.53), (gx - 0.05, PISO + 1.41), (gx, PISO + 1.41),
        (gx - 0.03, PISO + 1.31), (gx + 0.05, PISO + 1.44), (gx, PISO + 1.44)]
_slab(bm, [(x, gy - 0.012, z) for x, z in rayo], [(x, gy - 0.016, z) for x, z in rayo], 1)
tri(bm)
commit("N3_LetreroPeligro", bm, ["Mat_D4_Amarillo", "Mat_D4_Plastico"], NIV)

# ------------------------------------------------------------------ coches
TIPOS = {
    # L, W, distancia entre ejes, radio de llanta, piso de carroceria
    "Sedan": dict(L=4.50, W=1.78, wb=2.66, r=0.31, zb=0.30),
    "Camioneta": dict(L=4.65, W=1.86, wb=2.75, r=0.36, zb=0.38),
    "Pickup": dict(L=5.25, W=1.88, wb=3.10, r=0.37, zb=0.40),
}


def perfil_bajo(L, wb, r, zb, arriba):
    """Silueta lateral (x, z) con las dos salpicaderas, en sentido antihorario."""
    ra = r + 0.07
    pts = [(-L / 2, zb)]
    for cx in (-wb / 2, wb / 2):
        for k in range(9):
            a = math.pi - k * math.pi / 8
            pts.append((cx + ra * math.cos(a), max(zb, r + ra * math.sin(a))))
    pts.append((L / 2, zb))
    return pts + arriba


def auto(nombre, tipo, pintura):
    p = TIPOS[tipo]
    L, W, wb, r, zb = p["L"], p["W"], p["wb"], p["r"], p["zb"]
    bm = bmesh.new()
    PIN, VID, LLA, RIN, PLA, FD, FT = range(7)
    if tipo == "Sedan":
        arriba = [(L / 2 + 0.02, 0.50), (L / 2 - 0.12, 0.70), (1.05, 0.80), (-1.25, 0.84),
                  (-L / 2 + 0.15, 0.82), (-L / 2, 0.60)]
        cab = [(-1.30, 0.83), (1.00, 0.81), (0.30, 1.38), (-0.80, 1.40)]
        techo = [(-0.84, 1.38), (0.33, 1.36), (0.31, 1.43), (-0.82, 1.45)]
        pil_a = [(0.96, 0.81), (1.06, 0.80), (0.36, 1.38), (0.27, 1.38)]
        pil_c = [(-1.32, 0.84), (-1.20, 0.83), (-0.74, 1.40), (-0.84, 1.40)]
        pil_b = [-0.22]
        faro_z, cola_z, esp = 0.60, 0.55, (0.85, 0.92)
    elif tipo == "Camioneta":
        arriba = [(L / 2 + 0.02, 0.62), (L / 2 - 0.10, 0.95), (1.10, 1.05), (-L / 2 + 0.05, 1.07),
                  (-L / 2, 0.75)]
        cab = [(-2.24, 1.06), (1.10, 1.04), (0.45, 1.66), (-2.17, 1.70)]
        techo = [(-2.22, 1.68), (0.48, 1.64), (0.46, 1.73), (-2.20, 1.77)]
        pil_a = [(1.05, 1.04), (1.16, 1.04), (0.52, 1.66), (0.42, 1.66)]
        pil_c = [(-2.30, 1.06), (-2.18, 1.06), (-2.10, 1.70), (-2.22, 1.70)]
        pil_b = [-0.40, -1.45]
        faro_z, cola_z, esp = 0.82, 0.92, (0.95, 1.15)
    else:  # Pickup
        arriba = [(L / 2 + 0.02, 0.70), (L / 2 - 0.12, 1.02), (1.35, 1.10), (-0.15, 1.12),
                  (-0.15, 0.85), (-L / 2, 0.85)]
        cab = [(-0.12, 1.10), (1.35, 1.09), (0.75, 1.66), (-0.05, 1.68)]
        techo = [(-0.08, 1.66), (0.78, 1.64), (0.76, 1.72), (-0.06, 1.74)]
        pil_a = [(1.30, 1.09), (1.40, 1.09), (0.80, 1.66), (0.71, 1.66)]
        pil_c = [(-0.16, 1.11), (-0.04, 1.11), (0.03, 1.68), (-0.09, 1.68)]
        pil_b = []
        faro_z, cola_z, esp = 0.88, 0.92, (1.20, 1.18)
        largo_caja = L / 2 - 0.15
        for sy in (-1, 1):
            box(bm, (-L / 2 + largo_caja / 2, sy * (W / 2 - 0.035), 0.985), (largo_caja, 0.07, 0.27), mi=PIN)
        box(bm, (-L / 2 + 0.035, 0, 0.985), (0.07, W, 0.27), mi=PIN)
        box(bm, (-L / 2 + largo_caja / 2, 0, 0.86), (largo_caja, W - 0.14, 0.02), mi=PLA)
    slab_y(bm, perfil_bajo(L, wb, r, zb, arriba), -W / 2, W / 2, mi=PIN)
    yv = W / 2 - 0.17
    slab_y(bm, cab, -yv, yv, mi=VID)
    slab_y(bm, techo, -(yv + 0.02), yv + 0.02, mi=PIN)
    for sy in (-1, 1):
        y0, y1 = sorted((sy * (yv - 0.02), sy * (yv + 0.03)))
        slab_y(bm, pil_a, y0, y1, mi=PIN)
        slab_y(bm, pil_c, y0, y1, mi=PIN)
        for xb in pil_b:
            zt = cab[3][1] - 0.02 if tipo != "Camioneta" else 1.67
            z0 = cab[0][1]
            box(bm, (xb, sy * (yv + 0.005), (z0 + zt) / 2), (0.09, 0.05, zt - z0), mi=PIN)
    for cx in (-wb / 2, wb / 2):
        box(bm, (cx, 0, zb + 0.22), (2 * (r + 0.07) + 0.02, W - 0.36, 0.44), mi=PLA)   # pasos de rueda
        for sy in (-1, 1):
            cyl(bm, (cx, sy * (W / 2 - 0.13), r), r, r, 0.21, mi=LLA, segs=16, axis="Y")
            cyl(bm, (cx, sy * (W / 2 - 0.02), r), r * 0.64, r * 0.64, 0.02, mi=RIN, segs=16, axis="Y")
    box(bm, (L / 2 + 0.01, 0, zb + 0.09), (0.14, W + 0.02, 0.17), mi=PLA)
    box(bm, (-L / 2 - 0.01, 0, zb + 0.09), (0.14, W + 0.02, 0.17), mi=PLA)
    box(bm, (L / 2 + 0.015, 0, faro_z - 0.06), (0.03, 0.70, 0.12), mi=PLA)
    for sy in (-1, 1):
        box(bm, (L / 2 - 0.05, sy * (W / 2 - 0.30), faro_z), (0.10, 0.34, 0.08), mi=FD)
        box(bm, (-L / 2, sy * (W / 2 - 0.30), cola_z), (0.04, 0.34, 0.10), mi=FT)
        box(bm, (esp[0], sy * (W / 2 + 0.07), esp[1]), (0.12, 0.16, 0.10), mi=PIN)
    tri(bm)
    o = commit(nombre, bm, ["Mat_D4_Auto_" + pintura, "Mat_D4_Glass", "Mat_D4_Llanta", "Mat_D4_Galv",
                            "Mat_D4_Plastico", "Mat_D4_FaroDel", "Mat_D4_FaroTras"], NIV)
    biselar(o, 0.02)
    return o


rnd = random.Random(7)
CAJON_X0, CAJON_PASO, CAJON_Z = -19.37, 2.60, 47.5          # 15 cajones, de oeste a este
COCHES = [
    # (tipo, pintura, posicion Unity (x, z) o cajon, yaw)
    ("Sedan", "Blanco", 1, 180),
    ("Camioneta", "Plata", 2, 180),
    ("Sedan", "Azul", 5, 0),
    ("Sedan", "Gris", 7, 180),
    ("Camioneta", "Negro", 12, 180),
    ("Sedan", "Arena", 14, 0),
    ("Sedan", "Rojo", (-7.5, 57.0), 62),          # abandonado en el pasillo
    ("Camioneta", "Gris", (11.0, 61.8), 90),      # junto a los arboles del norte
    ("Pickup", "Blanco", (-27.3, 55.5), 4),       # parado en la vialidad, cerca del porton
    ("Sedan", "Plata", (-25.2, 46.0), 182),       # en la vialidad, rumbo al sur
]
for i, (tipo, pintura, donde, psi) in enumerate(COCHES):
    o = auto(f"N3_Auto_{i:02d}_{tipo}", tipo, pintura)
    if isinstance(donde, int):
        x, z = CAJON_X0 + donde * CAJON_PASO + rnd.uniform(-0.12, 0.12), CAJON_Z + rnd.uniform(-0.15, 0.15)
        psi += rnd.uniform(-2.5, 2.5)
    else:
        x, z = donde
    o.location = U(x, PISO, z)
    o.rotation_euler = (0, 0, giro(psi))

# ------------------------------------------------------------------ contenedores (escondites)
bm = bmesh.new()
PINT, TAPA, MET = 0, 1, 2
box(bm, (0, 0, 0.16), (1.20, 2.00, 0.04), mi=PINT)
box(bm, (-0.58, 0, 0.67), (0.04, 2.00, 1.06), mi=PINT)
box(bm, (0.58, 0, 0.67), (0.04, 2.00, 1.06), mi=PINT)
for sy in (-1, 1):
    box(bm, (0, sy * 0.98, 0.67), (1.20, 0.04, 1.06), mi=PINT)
    box(bm, (0, sy * 1.01, 1.19), (1.28, 0.07, 0.05), mi=PINT)
    box(bm, (0.0, sy * 1.05, 1.00), (0.70, 0.04, 0.04), mi=MET)                 # agarradera
    for sx in (-1, 1):
        box(bm, (sx * 0.33, sy * 1.02, 1.00), (0.04, 0.06, 0.04), mi=MET)
        cyl(bm, (sx * 0.45, sy * 0.85, 0.07), 0.07, 0.07, 0.05, mi=TAPA, segs=10, axis="Y")
        box(bm, (sx * 0.45, sy * 0.85, 0.13), (0.07, 0.07, 0.05), mi=MET)
box(bm, (0.61, 0, 1.19), (0.07, 2.08, 0.05), mi=PINT)
box(bm, (-0.61, 0, 1.19), (0.07, 2.08, 0.05), mi=PINT)
tapa = box(bm, (0.0, 0, 1.24), (1.26, 2.06, 0.04), mi=TAPA)
vs = {v for f in tapa for v in f.verts}
bisagra = Vector((-0.63, 0, 1.22))
R = Matrix.Rotation(math.radians(-15), 3, "Y")                  # el frente de la tapa sube
for v in vs:
    v.co = bisagra + R @ (v.co - bisagra)
contenedor = commit("N3_Contenedor_0", bm, ["Mat_D4_Contenedor", "Mat_D4_Plastico", "Mat_D4_Galv"], NIV)
CONTENEDORES = [((-20.3, 42.3), 0), ((21.6, 52.5), -90)]        # +X local = el frente (yaw)
for i, ((x, z), psi) in enumerate(CONTENEDORES):
    o = contenedor if i == 0 else D.objects.new(f"N3_Contenedor_{i}", contenedor.data)
    if i:
        NIV.objects.link(o)
    o.location = U(x, PISO, z)
    o.rotation_euler = (0, 0, giro(psi))

print(f"[nivel3] piezas: {len(NIV.objects)} objetos en Nivel3")
bpy.ops.wm.save_mainfile()
print("[nivel3] guardado")
