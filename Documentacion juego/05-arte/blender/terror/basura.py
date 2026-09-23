"""
Basura del pasillo abandonado — tema de terror (2026-09-19).

Lo que hay tirado en el piso de la referencia del usuario: pedazos del plafón que se cayó
(abajo de cada hueco), hojas de papel, bolas de papel, latas de refresco, tierra, escombro, las
escamas de pintura que soltó el muro y cartón. Cada pieza sale sola, en el origen, con UN
material horneado (como los props), y se exporta como SM_Basura_*.fbx.

  "C:/Program Files/Blender Foundation/Blender 5.2/blender.exe" -b --python terror/basura.py
(desde 05-arte/blender). Construye TN_UTEZ_Terror.blend, hornea a ~/Downloads/TN_UTEZ_TerrorBake,
exporta a ~/Downloads/TN_UTEZ_TerrorFBX y copia todo a Assets/_Project/Art/Terror/
{Models,Textures}/Basura. Después: Tools → TurnoNocturno → Tema → 6 (materiales y prefabs) y 5
(la reparte en las escenas).

Convenciones (las de proplib): metros, Z arriba, origen en la BASE, frente a -Y; los materiales
van en coordenadas de objeto.
"""
import bmesh
import bpy
import importlib
import math
import os
import random
import shutil
import sys

from mathutils import Matrix, Vector, noise

AQUI = os.path.dirname(os.path.abspath(__file__))
PROPS = os.path.join(os.path.dirname(AQUI), "props")
if PROPS not in sys.path:
    sys.path.insert(0, PROPS)
import proplib  # noqa: E402

importlib.reload(proplib)
from proplib import Nodos, TAU, mover, nuevo_mat, publicar, salida  # noqa: E402

proplib.ARCHIVO = os.path.join(os.path.dirname(AQUI), "TN_UTEZ_Terror.blend")
proplib.OUT_BAKE = r"C:\Users\oscar\Downloads\TN_UTEZ_TerrorBake"
proplib.OUT_FBX = r"C:\Users\oscar\Downloads\TN_UTEZ_TerrorFBX"
UNITY = r"C:\Users\oscar\Documents\GitHub\TurnoNocturnoUTEZ\TurnoNocturnoUTEZ\Assets\_Project\Art\Terror"

rnd = random.Random(20260919)


# ================================================================== materiales

def m_plafon_roto(nombre, grosor):
    """El plafón acústico: la cara blanca hueso con poros y fisuras, una mancha de agua y
    polvo; el canto roto, gris y fibroso."""
    m, nt, b = nuevo_mat(nombre)
    nd = Nodos(nt)
    co = nd.coord()
    cara = nd.altura(grosor * 0.82, grosor * 0.98)
    poro = nd.voronoi(co, escala=210.0, rasgo="F1")
    f_poro = nd.math("SUBTRACT", 1.0, nd.mapa(poro.outputs["Distance"], 0.0, 0.22))
    fis = nd.ruido(co, escala=70.0, detalle=3.0, distor=0.4)
    f_fis = nd.math("SUBTRACT", 1.0, nd.mapa(nd.math("ABSOLUTE", nd.math("SUBTRACT", fis.outputs["Fac"], 0.5)), 0.0, 0.03))
    r_agua = nd.ruido(co, escala=5.0, detalle=4.0, distor=0.6)
    f_agua = nd.mapa(r_agua.outputs["Fac"], 0.56, 0.60)
    aureola = nd.math("SUBTRACT", 1.0, nd.mapa(nd.math("ABSOLUTE", nd.math("SUBTRACT", r_agua.outputs["Fac"], 0.58)), 0.0, 0.012))
    c_cara = nd.mezcla(nd.math("MULTIPLY", f_poro, 0.6), (0.74, 0.72, 0.68), (0.40, 0.39, 0.37))
    c_cara = nd.mezcla(nd.math("MULTIPLY", f_fis, 0.5), c_cara, (0.36, 0.35, 0.33))
    c_cara = nd.mezcla(nd.math("MULTIPLY", f_agua, 0.7), c_cara, (0.52, 0.38, 0.20))
    c_cara = nd.mezcla(nd.math("MULTIPLY", aureola, 0.5), c_cara, (0.30, 0.20, 0.10))
    r_canto = nd.ruido(co, escala=140.0, detalle=4.0)
    c_canto = nd.mezcla(nd.mapa(r_canto.outputs["Fac"], 0.3, 0.7), (0.50, 0.48, 0.44), (0.66, 0.64, 0.60))
    c = nd.mezcla(cara, c_canto, c_cara)
    r_polvo = nd.ruido(co, escala=9.0, detalle=3.0)
    c = nd.mezcla(nd.math("MULTIPLY", nd.mapa(r_polvo.outputs["Fac"], 0.45, 0.7), 0.5), c, (0.34, 0.32, 0.29))
    alto = nd.math("ADD", nd.math("MULTIPLY", f_poro, -0.6), nd.math("MULTIPLY", r_canto.outputs["Fac"], 0.3))
    salida(nd, b, c, 0.93, 0.0, nd.relieve(alto, fuerza=0.35, dist=0.0008))
    return m


def m_hoja(nombre, amarillo=0.5):
    """Hoja de papel: renglones de texto impreso, amarillenta, con manchas y una huella."""
    m, nt, b = nuevo_mat(nombre)
    nd = Nodos(nt)
    co = nd.coord()
    base = (0.82 - 0.06 * amarillo, 0.79 - 0.08 * amarillo, 0.70 - 0.16 * amarillo)
    y = nd.componente("Y")
    x = nd.componente("X")
    renglon = nd.mapa(nd.math("SINE", nd.math("MULTIPLY", y, TAU / 0.0085)), 0.55, 1.0)
    estir = nd.n("ShaderNodeVectorMath", operation="MULTIPLY")
    nd.link(co, estir.inputs[0])
    estir.inputs[1].default_value = (90.0, 6.0, 1.0)
    palabras = nd.mapa(nd.ruido(estir.outputs["Vector"], escala=1.0, detalle=1.0).outputs["Fac"], 0.47, 0.53)
    margen = nd.math("MULTIPLY", nd.mapa(nd.math("ABSOLUTE", x), 0.088, 0.080),
                     nd.mapa(nd.math("ABSOLUTE", nd.math("SUBTRACT", y, 0.0)), 0.132, 0.124))
    texto = nd.math("MULTIPLY", nd.math("MULTIPLY", renglon, palabras), margen)
    c = nd.mezcla(nd.math("MULTIPLY", texto, 0.75), base, (0.20, 0.20, 0.23))
    r1 = nd.ruido(co, escala=14.0, detalle=5.0, distor=0.5)
    c = nd.mezcla(nd.math("MULTIPLY", nd.mapa(r1.outputs["Fac"], 0.56, 0.68), 0.6), c, (0.48, 0.38, 0.24))
    huella = nd.ruido(co, escala=4.0, detalle=6.0)
    c = nd.mezcla(nd.math("MULTIPLY", nd.mapa(huella.outputs["Fac"], 0.55, 0.62), 0.55), c, (0.22, 0.20, 0.17))
    alto = nd.math("MULTIPLY", nd.ruido(co, escala=300.0, detalle=2.0).outputs["Fac"], 0.2)
    salida(nd, b, c, 0.88, 0.0, nd.relieve(alto, fuerza=0.15, dist=0.0004))
    return m


def m_lata(nombre, color=(0.50, 0.03, 0.03)):
    """Lata de refresco: cuerpo rojo con una franja blanca en onda, tapas de aluminio, raspones
    y mugre. La lata va acostada a lo largo de X."""
    m, nt, b = nuevo_mat(nombre)
    nd = Nodos(nt)
    co = nd.coord()
    x = nd.componente("X")
    tapas = nd.mapa(nd.math("ABSOLUTE", x), 0.052, 0.056)
    ang = nd.n("ShaderNodeMath", operation="ARCTAN2")
    nd.link(nd.componente("Z"), ang.inputs[0])
    nd.link(nd.componente("Y"), ang.inputs[1])
    onda = nd.math("ADD", x, nd.math("MULTIPLY", nd.math("SINE", nd.math("MULTIPLY", ang.outputs[0], 2.0)), 0.012))
    franja = nd.math("SUBTRACT", 1.0, nd.mapa(nd.math("ABSOLUTE", onda), 0.006, 0.012))
    cuerpo = nd.mezcla(franja, color, (0.86, 0.84, 0.80))
    rasp = nd.ruido(co, escala=160.0, detalle=2.0)
    f_rasp = nd.mapa(rasp.outputs["Fac"], 0.66, 0.70)
    cuerpo = nd.mezcla(f_rasp, cuerpo, (0.62, 0.62, 0.64))
    c = nd.mezcla(tapas, cuerpo, (0.62, 0.62, 0.64))
    mug = nd.ruido(co, escala=20.0, detalle=4.0)
    c = nd.mezcla(nd.math("MULTIPLY", nd.mapa(mug.outputs["Fac"], 0.5, 0.7), 0.6), c, (0.10, 0.08, 0.06))
    metal = nd.math("MAXIMUM", tapas, f_rasp)
    salida(nd, b, c, nd.mezcla(metal, 0.45, 0.3, tipo="FLOAT"), nd.mezcla(metal, 0.2, 0.9, tipo="FLOAT"))
    return m


def m_tierra(nombre):
    """Tierra y polvo del piso: gris pardo, piedritas, más clara y fina en la orilla."""
    m, nt, b = nuevo_mat(nombre)
    nd = Nodos(nt)
    co = nd.coord()
    r1 = nd.ruido(co, escala=10.0, detalle=6.0, distor=0.4)
    r2 = nd.ruido(co, escala=90.0, detalle=3.0)
    piedra = nd.voronoi(co, escala=120.0, rasgo="F1")
    f_pied = nd.math("SUBTRACT", 1.0, nd.mapa(piedra.outputs["Distance"], 0.0, 0.3))
    c = nd.rampa(r1.outputs["Fac"], [(0.3, (0.09, 0.08, 0.07)), (0.55, (0.17, 0.15, 0.13)), (0.8, (0.27, 0.25, 0.22))])
    c = nd.mezcla(nd.math("MULTIPLY", f_pied, 0.6), c, (0.33, 0.31, 0.28))
    orilla = nd.math("SUBTRACT", 1.0, nd.altura(0.0, 0.012))
    c = nd.mezcla(nd.math("MULTIPLY", orilla, 0.5), c, (0.36, 0.34, 0.30))
    alto = nd.math("ADD", nd.math("MULTIPLY", f_pied, 0.5), nd.math("MULTIPLY", r2.outputs["Fac"], 0.4))
    salida(nd, b, c, 0.96, 0.0, nd.relieve(alto, fuerza=0.5, dist=0.002))
    return m


def m_escamas(nombre):
    """Escamas de pintura caídas: arriba la pintura beige vieja, abajo el yeso blanco."""
    m, nt, b = nuevo_mat(nombre)
    nd = Nodos(nt)
    co = nd.coord()
    geo = nd.n("ShaderNodeNewGeometry")
    arriba = nd.mapa(nd.componente("Z", geo.outputs["Normal"]), -0.2, 0.2)
    r1 = nd.ruido(co, escala=60.0, detalle=4.0)
    pintura = nd.mezcla(nd.mapa(r1.outputs["Fac"], 0.3, 0.7), (0.66, 0.60, 0.48), (0.54, 0.48, 0.38))
    yeso = nd.mezcla(nd.mapa(r1.outputs["Fac"], 0.3, 0.7), (0.80, 0.78, 0.74), (0.66, 0.64, 0.60))
    c = nd.mezcla(arriba, yeso, pintura)
    mug = nd.ruido(co, escala=12.0, detalle=3.0)
    c = nd.mezcla(nd.math("MULTIPLY", nd.mapa(mug.outputs["Fac"], 0.5, 0.7), 0.5), c, (0.22, 0.20, 0.17))
    salida(nd, b, c, 0.85, 0.0)
    return m


def m_carton(nombre):
    """Cartón mojado y pisado: café, con el corrugado marcado, tinta y manchas."""
    m, nt, b = nuevo_mat(nombre)
    nd = Nodos(nt)
    co = nd.coord()
    y = nd.componente("Y")
    corr = nd.mapa(nd.math("SINE", nd.math("MULTIPLY", y, TAU / 0.006)), -1.0, 1.0)
    r1 = nd.ruido(co, escala=8.0, detalle=5.0, distor=0.5)
    c = nd.mezcla(nd.mapa(r1.outputs["Fac"], 0.3, 0.7), (0.44, 0.31, 0.18), (0.32, 0.22, 0.12))
    tinta = nd.mapa(nd.ruido(co, escala=3.0, detalle=2.0).outputs["Fac"], 0.62, 0.64)
    c = nd.mezcla(nd.math("MULTIPLY", tinta, 0.8), c, (0.08, 0.07, 0.07))
    agua = nd.mapa(nd.ruido(co, escala=5.0, detalle=5.0).outputs["Fac"], 0.55, 0.60)
    c = nd.mezcla(nd.math("MULTIPLY", agua, 0.6), c, (0.20, 0.13, 0.07))
    alto = nd.math("MULTIPLY", corr, 0.25)
    salida(nd, b, c, 0.9, 0.0, nd.relieve(alto, fuerza=0.2, dist=0.001))
    return m


# ================================================================== piezas

def cortar(bm, punto, normal):
    """Corta con un plano y tapa: el canto de una rotura."""
    geom = bm.verts[:] + bm.edges[:] + bm.faces[:]
    res = bmesh.ops.bisect_plane(bm, geom=geom, dist=1e-6, plane_co=Vector(punto),
                                 plane_no=Vector(normal).normalized(), clear_outer=True)
    borde = [e for e in res["geom_cut"] if isinstance(e, bmesh.types.BMEdge)]
    if borde:
        bmesh.ops.holes_fill(bm, edges=borde, sides=0)


def plafon_roto(nombre, ancho, largo, cortes, inclinacion, grosor=0.016):
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts:
        v.co = Vector((v.co.x * ancho, v.co.y * largo, (v.co.z + 0.5) * grosor))
    for _ in range(cortes):
        a = rnd.uniform(0, TAU)
        n = Vector((math.cos(a), math.sin(a), 0.0))
        d = rnd.uniform(0.15, 0.42) * min(ancho, largo)
        cortar(bm, n * d, n)
    for f in bm.faces:
        f.material_index = 0
    # queda un poco ladeado, apoyado en lo que cayó con él
    M = Matrix.Rotation(math.radians(inclinacion), 4, "X") @ Matrix.Rotation(math.radians(inclinacion * 0.6), 4, "Y")
    mover(bm.verts[:], M)
    z0 = min(v.co.z for v in bm.verts)
    mover(bm.verts[:], Matrix.Translation((0, 0, -z0)))
    return publicar(nombre, bm, [m_plafon_roto("M_" + nombre, grosor).name])


def hoja(nombre, arruga, doblez, amarillo):
    """Hoja tamaño carta tirada: casi plana, con un doblez y arrugas suaves."""
    bm = bmesh.new()
    nx, ny = 7, 9
    ancho, alto = 0.216, 0.279
    filas = []
    fase = rnd.uniform(0, 10)
    for j in range(ny + 1):
        fila = []
        for i in range(nx + 1):
            x = (i / nx - 0.5) * ancho
            y = (j / ny - 0.5) * alto
            z = arruga * noise.noise(Vector((x * 18.0, y * 18.0, fase))) + arruga
            z += doblez * max(0.0, y - 0.03) * 0.5 + doblez * 0.4 * max(0.0, -x - 0.04)
            fila.append(bm.verts.new((x, y, z)))
        filas.append(fila)
    caras = []
    for j in range(ny):
        for i in range(nx):
            f = bm.faces.new((filas[j][i], filas[j][i + 1], filas[j + 1][i + 1], filas[j + 1][i]))
            f.smooth = True
            caras.append(f)
    bmesh.ops.solidify(bm, geom=caras, thickness=0.0008)
    z0 = min(v.co.z for v in bm.verts)
    mover(bm.verts[:], Matrix.Translation((0, 0, -z0)))
    return publicar(nombre, bm, [m_hoja("M_" + nombre, amarillo).name])


def bola_papel(nombre, radio):
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=3, radius=radio)
    fase = rnd.uniform(0, 10)
    for v in bm.verts:
        n = v.co.normalized()
        d = 0.35 * noise.noise(v.co * 28.0 + Vector((fase, 0, 0))) + 0.15 * noise.noise(v.co * 70.0)
        v.co = v.co + n * d * radio
        v.co.z *= 0.8
    for f in bm.faces:
        f.smooth = False
    z0 = min(v.co.z for v in bm.verts)
    mover(bm.verts[:], Matrix.Translation((0, 0, -z0)))
    return publicar(nombre, bm, [m_hoja("M_" + nombre, 0.7).name])


def lata(nombre, aplastada):
    """Lata de 355 ml acostada (a lo largo de X), abollada o aplastada."""
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=22, radius1=0.033, radius2=0.033, depth=0.122)
    bmesh.ops.subdivide_edges(bm, edges=[e for e in bm.edges if abs(e.verts[0].co.z - e.verts[1].co.z) > 0.1],
                              cuts=8, use_grid_fill=True)
    mover(bm.verts[:], Matrix.Rotation(math.radians(90.0), 4, "Y"))   # el eje pasa a X
    golpe = Vector((rnd.uniform(-0.03, 0.03), 0.0, 0.033))
    for v in bm.verts:
        # abolladura donde pegó
        d = (v.co - golpe).length
        v.co.z -= 0.012 * math.exp(-(d / 0.025) ** 2)
        if aplastada:
            # pisada: el medio se aplasta y las tapas se tuercen un poco
            k = math.exp(-(v.co.x / 0.04) ** 2)
            v.co.z *= 1.0 - 0.62 * k
            v.co.y *= 1.0 + 0.25 * k
    z0 = min(v.co.z for v in bm.verts)
    mover(bm.verts[:], Matrix.Translation((0, 0, -z0)))
    for f in bm.faces:
        f.smooth = True
    return publicar(nombre, bm, [m_lata("M_" + nombre).name])


def plasta(bm, radio, alto, semilla, anillos=6, segs=24):
    """Montoncito irregular (la plasta del 06): disco de anillos con borde ondulado."""
    def lim(a):
        return radio * (0.62 + 0.38 * noise.noise(Vector((math.cos(a) * 1.4, math.sin(a) * 1.4, semilla))))
    centro = bm.verts.new((0.0, 0.0, alto))
    filas = []
    for i in range(1, anillos + 1):
        t = i / anillos
        fila = []
        for j in range(segs):
            a = TAU * j / segs
            r = lim(a) * t
            x, y = r * math.cos(a), r * math.sin(a)
            h = alto * (1.0 - t * t) * (0.55 + 0.45 * noise.noise(Vector((x * 40.0, y * 40.0, semilla + 7.0))))
            fila.append(bm.verts.new((x, y, max(h, 0.0) if i < anillos else 0.0)))
        filas.append(fila)
    for j in range(segs):
        q = (j + 1) % segs
        bm.faces.new((centro, filas[0][j], filas[0][q])).smooth = True
        for i in range(anillos - 1):
            bm.faces.new((filas[i][j], filas[i + 1][j], filas[i + 1][q], filas[i][q])).smooth = True


def tierra(nombre, radio, alto):
    bm = bmesh.new()
    plasta(bm, radio, alto, rnd.uniform(0, 50))
    return publicar(nombre, bm, [m_tierra("M_" + nombre).name])


def escombro(nombre, piezas):
    """Pedacería de concreto y aplanado: piedras chicas juntas."""
    bm = bmesh.new()
    for k in range(piezas):
        r = rnd.uniform(0.012, 0.045)
        antes = set(bm.verts)
        bmesh.ops.create_icosphere(bm, subdivisions=1, radius=r)
        nuevos = [v for v in bm.verts if v not in antes]
        fase = rnd.uniform(0, 50)
        esc = Vector((rnd.uniform(0.7, 1.4), rnd.uniform(0.7, 1.4), rnd.uniform(0.45, 0.8)))
        for v in nuevos:
            v.co = v.co + v.co.normalized() * r * 0.35 * noise.noise(v.co * 40.0 + Vector((fase, 0, 0)))
            v.co = Vector((v.co.x * esc.x, v.co.y * esc.y, v.co.z * esc.z))
        rot = Matrix.Rotation(rnd.uniform(0, TAU), 4, "Z")
        pos = Vector((rnd.uniform(-0.16, 0.16), rnd.uniform(-0.09, 0.09), 0.0))
        mover(nuevos, rot)
        z0 = min(v.co.z for v in nuevos)
        mover(nuevos, Matrix.Translation(pos - Vector((0, 0, z0))))
    for f in bm.faces:
        f.smooth = False
    return publicar(nombre, bm, [proplib.m_piedra("M_" + nombre, color=(0.50, 0.49, 0.46), musgo=0.0, relieve=0.5).name])


def escamas(nombre, cuantas):
    """Las escamas de pintura que soltó el muro, regadas en una franja (junto al zoclo)."""
    bm = bmesh.new()
    for k in range(cuantas):
        r = rnd.uniform(0.008, 0.03)
        n = 8
        cx, cy = rnd.uniform(-0.3, 0.3), rnd.uniform(-0.07, 0.07)
        curva = rnd.uniform(-6.0, 10.0)
        arriba = rnd.random() < 0.75           # casi todas con la pintura hacia arriba
        antes = set(bm.verts)
        verts = []
        for i in range(n):
            a = TAU * i / n + rnd.uniform(-0.3, 0.3)
            rr = r * rnd.uniform(0.55, 1.0)
            x, y = math.cos(a) * rr, math.sin(a) * rr * rnd.uniform(0.5, 1.0)
            verts.append(bm.verts.new((x, y, curva * (x * x + y * y))))
        f = bm.faces.new(verts)
        if not arriba:
            f.normal_flip()
        bmesh.ops.solidify(bm, geom=[f], thickness=0.0008)
        nuevos = [v for v in bm.verts if v not in antes]
        rot = Matrix.Rotation(rnd.uniform(0, TAU), 4, "Z")
        mover(nuevos, rot)
        z0 = min(v.co.z for v in nuevos)
        mover(nuevos, Matrix.Translation((cx, cy, -z0)))
    return publicar(nombre, bm, [m_escamas("M_" + nombre).name])


def carton(nombre):
    """Una caja desarmada y pisada: dos hojas de cartón con el doblez levantado."""
    bm = bmesh.new()
    ancho, largo, g = 0.44, 0.34, 0.004
    nx, ny = 6, 6
    filas = []
    fase = rnd.uniform(0, 10)
    for j in range(ny + 1):
        fila = []
        for i in range(nx + 1):
            x = (i / nx - 0.5) * ancho
            y = (j / ny - 0.5) * largo
            z = 0.035 * max(0.0, 1.0 - abs(x) / 0.06) + 0.004 * noise.noise(Vector((x * 9.0, y * 9.0, fase))) + 0.004
            fila.append(bm.verts.new((x, y, z)))
        filas.append(fila)
    caras = []
    for j in range(ny):
        for i in range(nx):
            caras.append(bm.faces.new((filas[j][i], filas[j][i + 1], filas[j + 1][i + 1], filas[j + 1][i])))
    bmesh.ops.solidify(bm, geom=caras, thickness=g)
    z0 = min(v.co.z for v in bm.verts)
    mover(bm.verts[:], Matrix.Translation((0, 0, -z0)))
    return publicar(nombre, bm, [m_carton("M_" + nombre).name])


# ================================================================== todo

def construir():
    proplib.abrir()
    for ob in list(bpy.data.objects):
        if ob.name.startswith("BK_Basura_"):
            bpy.data.objects.remove(ob, do_unlink=True)
    piezas = [
        plafon_roto("Basura_Plafon1", 0.24, 0.17, 3, 4.0),
        plafon_roto("Basura_Plafon2", 0.30, 0.21, 2, 7.0),
        plafon_roto("Basura_Plafon3", 0.15, 0.12, 3, 2.0),
        plafon_roto("Basura_PlafonMitad", 0.49, 0.49, 1, 9.0),
        hoja("Basura_Hoja1", 0.002, 0.00, 0.4),
        hoja("Basura_Hoja2", 0.004, 0.06, 0.7),
        hoja("Basura_Hoja3", 0.006, 0.12, 1.0),
        bola_papel("Basura_Bola1", 0.034),
        bola_papel("Basura_Bola2", 0.026),
        lata("Basura_Lata1", False),
        lata("Basura_Lata2", True),
        tierra("Basura_Tierra1", 0.34, 0.03),
        tierra("Basura_Tierra2", 0.22, 0.018),
        escombro("Basura_Escombro", 9),
        escamas("Basura_Escamas", 22),
        carton("Basura_Carton"),
    ]
    for i, ob in enumerate(piezas):
        ob.location = (i * 0.6, 0.0, 0.0)
        print(proplib.resumen(ob))
    proplib.guardar()
    return piezas


def main():
    piezas = construir()
    tam = {"Basura_PlafonMitad": 1024, "Basura_Tierra1": 1024, "Basura_Carton": 1024}
    plan = [(ob.name, tam.get(ob.name[3:], 512)) for ob in piezas]
    proplib.hornear(plan, samples=16)
    proplib.exportar([ob.name for ob in piezas])
    # a Unity
    dm = os.path.join(UNITY, "Models", "Basura")
    dt = os.path.join(UNITY, "Textures", "Basura")
    os.makedirs(dm, exist_ok=True)
    os.makedirs(dt, exist_ok=True)
    n = 0
    for ob in piezas:
        nombre = ob.name[3:]
        shutil.copyfile(os.path.join(proplib.OUT_FBX, f"SM_{nombre}.fbx"), os.path.join(dm, f"SM_{nombre}.fbx"))
        for suf in ("BaseColor", "Normal", "MetallicSmoothness"):
            p = os.path.join(proplib.OUT_BAKE, f"{ob.name}_{suf}.png")
            if os.path.exists(p):
                shutil.copyfile(p, os.path.join(dt, f"{ob.name}_{suf}.png"))
                n += 1
    print(f"listo: {len(piezas)} piezas, {n} texturas en {UNITY}")


main()
