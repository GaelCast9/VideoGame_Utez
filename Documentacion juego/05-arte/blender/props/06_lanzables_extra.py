import bpy, bmesh, sys, importlib, math, random
from mathutils import Vector, Matrix, noise
p = r"C:\Users\oscar\Documents\Documentacion juego\05-arte\blender\props"
if p not in sys.path: sys.path.insert(0, p)
import proplib; importlib.reload(proplib)
from proplib import *

# Mas lanzables (hoja de referencia del usuario): lata aplastada, ladrillo, llave
# inglesa oxidada, engrane y piedra. Igual que en el 05: origen en el piso, frente a -Y.

abrir()
rnd = random.Random(61)
R = math.radians


def nuevos(bm, antes):
    return [v for v in bm.verts if v not in antes]


def astillar(bm, punto, normal):
    """Corta una esquina con un plano y tapa el hueco: una astilla limpia."""
    geom = bm.verts[:] + bm.edges[:] + bm.faces[:]
    res = bmesh.ops.bisect_plane(bm, geom=geom, dist=1e-6, plane_co=Vector(punto),
                                 plane_no=Vector(normal).normalized(), clear_outer=True)
    borde = [e for e in res["geom_cut"] if isinstance(e, bmesh.types.BMEdge)]
    if borde:
        bmesh.ops.holes_fill(bm, edges=borde, sides=0)


def plasta(bm, M, radio, alto, mi, semilla=0.0, anillos=5, segs=20):
    """Pegote irregular (mortero): disco de anillos con borde ondulado y relieve suave.
    Se arma en XY con Z hacia afuera y M lo pone sobre la cara."""
    def lim(a):
        return radio * (0.70 + 0.30 * noise.noise(Vector((math.cos(a) * 1.3, math.sin(a) * 1.3, semilla))))
    centro = bm.verts.new((0.0, 0.0, alto))
    filas = []
    for i in range(1, anillos + 1):
        t = i / anillos
        fila = []
        for j in range(segs):
            a = TAU * j / segs
            r = lim(a) * t
            x, y = r * math.cos(a), r * math.sin(a)
            h = alto * (1.0 - t * t) * (0.6 + 0.4 * noise.noise(Vector((x * 70.0, y * 70.0, semilla + 7.0))))
            fila.append(bm.verts.new((x, y, h if i < anillos else -0.0004)))
        filas.append(fila)
    caras = []
    for j in range(segs):
        q = (j + 1) % segs
        caras.append(bm.faces.new((centro, filas[0][j], filas[0][q])))
        for i in range(anillos - 1):
            caras.append(bm.faces.new((filas[i][j], filas[i + 1][j], filas[i + 1][q], filas[i][q])))
    for f in caras:
        f.material_index = mi
        f.smooth = True
    mover([centro] + [v for fila in filas for v in fila], M)


def biselar_silueta(bm, verts, offset, segs=2):
    bm.normal_update()
    aristas = {e for v in verts for e in v.link_edges
               if len(e.link_faces) == 2 and e.link_faces[0].normal.dot(e.link_faces[1].normal) < 0.5}
    if aristas:
        bmesh.ops.bevel(bm, geom=list(aristas), offset=offset, segments=segs, profile=0.5,
                        affect="EDGES", clamp_overlap=True)


# =============================================================== LATA
PINT = m_pintura("Mat_Prop_LataPintura", (0.42, 0.05, 0.04), oxido=0.22, desgaste=1.0, suciedad=0.8,
                 escala=40.0, rugos=0.35, alto_suciedad=0.025, abolladuras=0.6, oxido_abajo=0.0,
                 color_oxido=((0.30, 0.30, 0.29), (0.50, 0.50, 0.48), (0.66, 0.66, 0.63)))
ALU = m_metal("Mat_Prop_Aluminio", (0.72, 0.72, 0.71), rugos=0.3, oxido=0.15, escala=200.0,
              suciedad=0.6, variacion=0.4)
BLANCO = m_color("Mat_Prop_PinturaBlanca", (0.84, 0.82, 0.76), rugos=0.4, ruido=0.35, escala=150.0)

RL = 0.0331
PERFIL_L = [(0.004, 0.0090), (0.012, 0.0086), (0.020, 0.0076), (0.0245, 0.0045), (0.0262, 0.0),
            (0.0290, 0.0012), (0.0322, 0.0065), (RL, 0.0120)]
PERFIL_L += [(RL, 0.0120 + 0.0045 * k) for k in range(1, 21)]              # cuerpo hasta 0.102
PERFIL_L += [(0.0318, 0.1080), (0.0290, 0.1140), (0.0272, 0.1185), (0.0276, 0.1215), (0.0272, 0.1226),
             (0.0262, 0.1222), (0.0250, 0.1176), (0.0200, 0.1170), (0.0100, 0.1170), (0.0030, 0.1170)]

bm = bmesh.new()
cuerpo = lathe(bm, PERFIL_L, segs=36, mi=0, eje="Z", tapa_ini=True, tapa_fin=True)
for f in cuerpo:
    zc = f.calc_center_median().z
    if zc < 0.0118 or zc > 0.1150:
        f.material_index = 1
# fondo y tapa sin pintura; la anilla sobre la tapa
toro(bm, (0.010, 0.0, 0.1178), 0.0065, 0.0009, 16, 5, 1, eje="Z")
box(bm, (0.002, 0.0, 0.1176), (0.012, 0.007, 0.0008), 1)
# franjas y marca: planas, enrolladas y luego aplastadas con el resto
antes = set(bm.verts)
for z0, z1 in ((0.030, 0.034), (0.086, 0.090)):
    lathe(bm, [(RL + 0.0003, z0), (RL + 0.0003, z1)], segs=36, mi=2, eje="Z")
antes_txt = set(bm.verts)
texto(bm, "FRESKA", 0.020, Matrix.Translation((0.0, 0.050, 0.0)), 2, fuente_ttf="arialbd.ttf",
      ancho_max=0.085)
texto(bm, "sabor cola", 0.0045, Matrix.Translation((0.0, 0.042, 0.0)), 2, fuente_ttf="arial.ttf")
texto(bm, "355 ml", 0.0040, Matrix.Translation((0.0, 0.024, 0.0)), 2, fuente_ttf="arial.ttf")
vs = nuevos(bm, antes_txt)
for v in vs:
    v.co.z += 0.0004
envolver_z(vs, RL, ang0=-math.pi / 2)


def aplastar(co):
    x, y, z = co
    r = math.hypot(x, y)
    a = math.atan2(y, x)
    if 0.010 < z < 0.112:
        t = (z - 0.010) / 0.102
        pl = math.sin(t * 5.5 * math.pi + 1.8 * math.sin(a) + 0.7 * math.cos(2 * a))
        env = math.sin(t * math.pi)
        r *= 1.0 + 0.11 * pl * env
        z = 0.010 + 0.102 * (0.52 * t + 0.035 * pl * env)
        # abollon lateral: la lata se dobla hacia +X a media altura
        x2, y2 = r * math.cos(a), r * math.sin(a)
        x2 *= 1.0 - 0.28 * env
        x2 += 0.006 * env
        co = Vector((x2, y2, z))
    elif z >= 0.112:
        # la tapa baja lo que se comprimio el cuerpo y queda ladeada
        z = z - 0.102 * 0.48
        co = Vector((x, y, z))
        pivote = Vector((0.0, 0.0, 0.010 + 0.102 * 0.52))
        co = pivote + Matrix.Rotation(R(14), 3, "Y") @ (co - pivote)
    else:
        co = Vector((x, y, z))
    return co


for v in bm.verts:
    v.co = aplastar(v.co)
    if 0.012 < v.co.z < 0.06:
        v.co += noise.noise_vector(v.co * 140.0) * 0.0009
ob = publicar("Lata", bm, [m.name for m in (PINT, ALU, BLANCO)], x=2.0, calcas={2: radial})
print(resumen(ob))

# =============================================================== LADRILLO
BARRO = m_ladrillo("Mat_Prop_Ladrillo", (0.52, 0.23, 0.12), escala=34.0)
MORTERO = m_piedra("Mat_Prop_Mortero", (0.56, 0.53, 0.47), escala=55.0, musgo=0.0, relieve=0.25)

LX, LY, LZ = 0.215, 0.105, 0.060
bm = bmesh.new()
box(bm, (0, 0, LZ / 2), (LX, LY, LZ), 0, bev=0.006, segs=2)
bmesh.ops.subdivide_edges(bm, edges=bm.edges[:], cuts=3, use_grid_fill=True)
# esquinas y aristas desportilladas
for punto, normal in (((LX / 2 - 0.018, LY / 2, LZ), (0.55, 0.45, 0.70)),
                      ((-LX / 2, -LY / 2 + 0.012, 0.010), (-0.60, -0.55, -0.45)),
                      ((-LX / 2 + 0.030, LY / 2, LZ - 0.004), (-0.25, 0.85, 0.45)),
                      ((0.040, -LY / 2 + 0.004, LZ - 0.002), (0.10, -0.70, 0.70)),
                      ((LX / 2 - 0.004, -0.020, 0.004), (0.75, -0.10, -0.65))):
    astillar(bm, punto, normal)
bm.normal_update()
for v in bm.verts:
    n = noise.fractal(v.co * 60.0, 0.6, 2.0, 4)
    hoyo = max(0.0, noise.noise(v.co * 180.0) - 0.45) * 2.0
    v.co += v.normal * (n * 0.0018 - hoyo * 0.0015)
    # el ladrillo viejo no es recto: un poco de alabeo
    v.co.z += 0.0015 * math.sin(v.co.x / LX * math.pi) * (1 if v.co.y > 0 else 0.6)
# restos de mortero arriba y en un costado
plasta(bm, Matrix.Translation((0.050, 0.004, LZ - 0.0005)), 0.040, 0.005, 1, semilla=0.5)
plasta(bm, Matrix.Translation((-0.072, -0.022, LZ - 0.0005)), 0.016, 0.0025, 1, semilla=2.5, anillos=3,
       segs=12)
plasta(bm, Matrix.Translation((-0.020, -LY / 2 - 0.0005, 0.032)) @ Matrix.Rotation(R(90), 4, "X"),
       0.026, 0.0035, 1, semilla=4.0)
ob = publicar("Ladrillo", bm, [BARRO.name, MORTERO.name], x=2.4)
print(resumen(ob))

# =============================================================== LLAVE INGLESA
ACERO = m_metal("Mat_Prop_LlaveInglesa", (0.50, 0.50, 0.52), rugos=0.35, oxido=0.95, escala=110.0,
                suciedad=0.9, variacion=0.7)
HUECO = m_color("Mat_Prop_HuecoOscuro", (0.03, 0.03, 0.03), rugos=0.8, ruido=0.1)
GRAB2 = m_color("Mat_Prop_GrabadoAcero", (0.10, 0.09, 0.08), rugos=0.7, ruido=0.2, escala=300.0)

bm = bmesh.new()
RC = 0.0115
# mango: canto de abajo, cuello, canto de arriba y la punta redonda por la izquierda
mango = [(-0.098, -RC), (0.020, -0.0100), (0.040, -0.0120), (0.040, 0.0120), (0.020, 0.0100),
         (-0.098, RC)] + [(-0.098 + RC * math.cos(R(a)), RC * math.sin(R(a))) for a in range(105, 256, 15)]
antes = set(bm.verts)
# alma delgada con dos costillas (canal al centro, como las forjadas) y el ojo redondo
tnlib.slab_z(bm, mango, 0.0032, 0.0083, 0)
for sy in (-1, 1):
    caja_rot(bm, (-0.033, sy * 0.0091, 0.00575), (0.120, 0.0030, 0.0076), (0, 0, sy * R(0.55)), 0)
tnlib.cyl(bm, (-0.098, 0.0, 0.00575), RC, RC, 0.0080, 0, segs=24)
cabeza = [(0.030, -0.0105), (0.038, -0.0140), (0.052, -0.0230), (0.070, -0.0260), (0.086, -0.0235),
          (0.097, -0.0170), (0.100, -0.0080), (0.078, -0.0060), (0.076, 0.0100), (0.104, 0.0120),
          (0.106, 0.0200), (0.094, 0.0270), (0.070, 0.0290), (0.052, 0.0240), (0.040, 0.0150),
          (0.030, 0.0105)]
tnlib.slab_z(bm, cabeza, 0.0, 0.0115, 0)
biselar_silueta(bm, nuevos(bm, antes), 0.0012)
# ranura de la quijada movil y ventana del gusano (en las dos caras)
for z in (0.0116, -0.0001):
    box(bm, (0.078, -0.0082, z), (0.038, 0.0010, 0.0004), 1)
    box(bm, (0.066, -0.0165, z), (0.020, 0.0070, 0.0004), 1)
# gusano moleteado que asoma por la ventana
tnlib.cyl(bm, (0.066, -0.0165, 0.00575), 0.0063, 0.0063, 0.017, 0, segs=16, axis="X")
# agujero para colgar (calcas oscuras en las dos caras)
lathe(bm, [(0.0048, 0.0)], segs=16, mi=1, eje="Z", centro=(-0.098, 0.0, 0.0098), tapa_fin=True)
lathe(bm, [(0.0048, 0.0)], segs=16, mi=1, eje="Z", centro=(-0.098, 0.0, 0.0017), tapa_ini=True)
M = en_cara((-0.040, -0.0018, 0.0084), (1, 0, 0), (0, 1, 0), (0, 0, 1))
texto(bm, "FORJA  300 mm", 0.0042, M, 2, fuente_ttf="arialbd.ttf", ancho_max=0.058)
M = en_cara((0.004, -0.0018, 0.0084), (1, 0, 0), (0, 1, 0), (0, 0, 1))
texto(bm, "CR-V", 0.0038, M, 2, fuente_ttf="arialbd.ttf")
ob = publicar("LlaveInglesa", bm, [ACERO.name, HUECO.name, GRAB2.name], x=2.8,
             calcas={1: lambda c: (0, 0, 1) if c.z > 0.005 else (0, 0, -1), 2: (0, 0, 1)})
print(resumen(ob))

# =============================================================== ENGRANE
FIERRO = m_metal("Mat_Prop_Engrane", (0.42, 0.42, 0.44), rugos=0.4, oxido=0.85, escala=90.0,
                 suciedad=0.9, variacion=0.5)
N_D = 16
R_TIP, R_RAIZ, R_WEB = 0.048, 0.0405, 0.0162
Z0, Z1 = 0.004, 0.014
ext = []
for i in range(N_D):
    a0 = TAU * i / N_D
    da = TAU / N_D
    for f, r in ((0.00, R_RAIZ), (0.13, R_TIP), (0.37, R_TIP), (0.50, R_RAIZ), (0.75, R_RAIZ)):
        ext.append((r * math.cos(a0 + f * da), r * math.sin(a0 + f * da)))
bm = bmesh.new()


def anillo(pts, z):
    return [bm.verts.new((x, y, z)) for x, y in pts]


inte = [(R_WEB * math.cos(math.atan2(y, x)), R_WEB * math.sin(math.atan2(y, x))) for x, y in ext]
e0, e1 = anillo(ext, Z0), anillo(ext, Z1)
i0, i1 = anillo(inte, Z0), anillo(inte, Z1)
n = len(ext)
for k in range(n):
    q = (k + 1) % n
    for cara in ((e1[k], e1[q], i1[q], i1[k]), (e0[k], i0[k], i0[q], e0[q]),
                 (e0[k], e0[q], e1[q], e1[k]), (i0[k], i1[k], i1[q], i0[q])):
        bm.faces.new(cara).material_index = 0
antes = set(bm.verts)
biselar_silueta(bm, e0 + e1, 0.0008, 1)
# cubo con barreno y cuñero
PERF_CUBO = [(0.0068, 0.0), (0.0170, 0.0), (0.0172, 0.0012), (0.0172, 0.0168), (0.0170, 0.018),
             (0.0068, 0.018), (0.0068, 0.0)]
lathe(bm, PERF_CUBO, segs=32, mi=0, eje="Z")
box(bm, (0.0072, 0.0, 0.009), (0.0026, 0.0030, 0.0182), 1)
# marca estampada
M = en_cara((0.0, -0.028, Z1 + 0.0002), (1, 0, 0), (0, 1, 0), (0, 0, 1))
texto(bm, "Z16  M3", 0.0035, M, 2, fuente_ttf="arialbd.ttf")
ob = publicar("Engrane", bm, [FIERRO.name, HUECO.name, GRAB2.name], x=3.2, calcas={2: (0, 0, 1)})
print(resumen(ob))

# =============================================================== PIEDRA
ROCA = m_piedra("Mat_Prop_Piedra", (0.47, 0.45, 0.42), escala=20.0, musgo=0.35)
bm = bmesh.new()
bmesh.ops.create_icosphere(bm, subdivisions=4, radius=1.0)
sem = Vector((3.1, 1.7, 5.3))
for v in bm.verts:
    d = v.co.normalized()
    s = 1.0 + 0.20 * noise.fractal(d * 1.1 + sem, 0.45, 2.0, 3) + 0.025 * noise.noise(d * 4.5)
    v.co = Vector((d.x * 0.056, d.y * 0.043, d.z * 0.036)) * s
astillar(bm, (0.030, 0.0, 0.010), (0.9, 0.1, 0.35))
astillar(bm, (-0.020, -0.028, 0.0), (-0.2, -0.95, 0.15))
zmin = min(v.co.z for v in bm.verts)
for v in bm.verts:
    if v.co.z < zmin + 0.012:
        v.co.z = zmin + 0.012 - (zmin + 0.012 - v.co.z) * 0.25
zmin = min(v.co.z for v in bm.verts)
for v in bm.verts:
    v.co.z -= zmin
for f in bm.faces:
    f.smooth = True
ob = publicar("Piedra", bm, [ROCA.name], x=3.6)
print(resumen(ob))

guardar()
