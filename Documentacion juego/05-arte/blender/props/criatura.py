"""
criatura — modelado orgánico (personajes y criaturas) para Turno Nocturno: UTEZ.

Lo que se aprendió con el primer personaje: armar un cuerpo con cilindros y cajas da un
maniquí. Aquí se trabaja como en ZBrush, pero por código:

  1. ESQUELETO: aristas con un radio en cada articulación (modificador Skin). Da brazos,
     piernas y columna con transiciones suaves, y el mismo esqueleto sirve para la armadura.
  2. PIEZAS: costillas, vértebras, pelvis, cráneo esculpido (una esfera deformada con
     "golpes" gaussianos: órbitas, pómulos, nariz)...
  3. FUNDIR: todo lo carnoso se une con un Remesh por vóxeles (como el DynaMesh) y se
     suaviza. Las uniones quedan orgánicas, como esculpidas.
  4. DETALLE: fibras de músculo y tendón desplazando la superficie a lo largo del hueso
     más cercano.
  5. PESOS: cada vértice se pega al hueso de la pieza de la que salió (KD-tree sobre la
     geometría de origen), así un brazo que pasa junto a la pierna no le roba vértices.

Lo delgado (garras, dientes, orejas, tentáculos) no entra al vóxel: se perdería.
Convenciones de siempre: metros, Z arriba, frente a -Y (en Unity +Z).
"""
import math

import bmesh
import bpy
import numpy as np
from mathutils import Matrix, Vector, kdtree, noise

TAU = math.tau


# ============================================================== esqueleto (Skin)

class Esqueleto:
    """Articulaciones con radio + aristas. `objeto()` crea la malla con el modificador Skin."""

    def __init__(self):
        self.pos = {}
        self.rad = {}
        self.aristas = []

    def j(self, nombre, p, r):
        self.pos[nombre] = Vector(p)
        self.rad[nombre] = (r, r) if not isinstance(r, tuple) else r
        return nombre

    def e(self, *cadena):
        for a, b in zip(cadena, cadena[1:]):
            self.aristas.append((a, b))

    def objeto(self, nombre, subdiv=2):
        nombres = list(self.pos)
        idx = {n: i for i, n in enumerate(nombres)}
        me = bpy.data.meshes.new(nombre)
        me.from_pydata([self.pos[n] for n in nombres],
                       [(idx[a], idx[b]) for a, b in self.aristas], [])
        ob = bpy.data.objects.new(nombre, me)
        bpy.context.scene.collection.objects.link(ob)
        ob.modifiers.new("Skin", "SKIN")
        # una raíz por componente conexo (si no, el Skin no sabe por dónde empezar)
        padre = list(range(len(nombres)))

        def raiz(i):
            while padre[i] != i:
                padre[i] = padre[padre[i]]
                i = padre[i]
            return i

        for a, b in self.aristas:
            padre[raiz(idx[a])] = raiz(idx[b])
        vistas = set()
        for n, i in idx.items():
            d = me.skin_vertices[0].data[i]
            d.radius = self.rad[n]
            r = raiz(i)
            d.use_root = r not in vistas
            vistas.add(r)
        if subdiv:
            s = ob.modifiers.new("Sub", "SUBSURF")
            s.levels = subdiv
            s.render_levels = subdiv
        return ob


def evaluar(ob, quitar=True):
    """Malla con todos los modificadores aplicados (sin operadores: funciona en -b)."""
    dg = bpy.context.evaluated_depsgraph_get()
    me = bpy.data.meshes.new_from_object(ob.evaluated_get(dg))
    if quitar:
        datos = ob.data
        bpy.data.objects.remove(ob, do_unlink=True)
        if datos.users == 0:
            bpy.data.meshes.remove(datos)
    return me


def malla_de_bm(nombre, bm):
    me = bpy.data.meshes.new(nombre)
    bm.to_mesh(me)
    bm.free()
    return me


# ============================================================== fundir (vóxeles)

def fundir(nombre, mallas, voxel=0.004, suave=6, factor=0.5, volumen=True):
    """Une mallas con un Remesh por vóxeles y las suaviza. Devuelve una malla nueva."""
    bm = bmesh.new()
    for me in mallas:
        bm.from_mesh(me)
    me = malla_de_bm(nombre + "_bruto", bm)
    ob = bpy.data.objects.new(nombre + "_tmp", me)
    bpy.context.scene.collection.objects.link(ob)
    r = ob.modifiers.new("Rem", "REMESH")
    r.mode = "VOXEL"
    r.voxel_size = voxel
    r.use_smooth_shade = True
    if suave:
        if volumen:
            s = ob.modifiers.new("Suave", "LAPLACIANSMOOTH")
            s.iterations = suave
            s.lambda_factor = factor
            s.use_volume_preserve = True
            s.use_normalized = True
        else:
            s = ob.modifiers.new("Suave", "SMOOTH")
            s.iterations = suave
            s.factor = factor
    salida = evaluar(ob)
    salida.name = nombre
    return salida


def decimar(me, caras_objetivo):
    n = len(me.polygons)
    if n <= caras_objetivo:
        return me
    ob = bpy.data.objects.new("dec_tmp", me)
    bpy.context.scene.collection.objects.link(ob)
    d = ob.modifiers.new("Dec", "DECIMATE")
    d.ratio = caras_objetivo / n
    d.use_collapse_triangulate = False
    out = evaluar(ob, quitar=False)
    bpy.data.objects.remove(ob, do_unlink=True)
    return out


# ============================================================== geometría base

def esfera(bm, centro, radios, u=32, v=20, mi=0, M=None):
    """Elipsoide (esfera escalada) con giro opcional M (3x3)."""
    res = bmesh.ops.create_uvsphere(bm, u_segments=u, v_segments=v, radius=1.0)
    vs = res["verts"]
    for vv in vs:
        p = Vector((vv.co.x * radios[0], vv.co.y * radios[1], vv.co.z * radios[2]))
        if M is not None:
            p = M @ p
        vv.co = p + Vector(centro)
    for f in {f for vv in vs for f in vv.link_faces}:
        f.material_index = mi
        f.smooth = True
    return vs


def musculo(bm, a, b, t, radio, largo, mi=0, u=20, v=12, aplanar=1.0, giro=0.0):
    """Vientre de músculo: elipsoide orientado sobre el hueso a->b, centrado en t (0..1).
    `largo` es el semieje a lo largo del hueso; `aplanar` < 1 lo aplasta de lado."""
    a, b = Vector(a), Vector(b)
    d = (b - a).normalized()
    M = Vector((0, 0, 1)).rotation_difference(d).to_matrix()
    if giro:
        M = Matrix.Rotation(giro, 3, d) @ M
    return esfera(bm, a.lerp(b, t), (radio, radio * aplanar, largo), u, v, mi, M=M)


def loft_z(bm, secciones, mi=0, tapas=True):
    """Superficie por secciones horizontales: [(z, cx, cy, rx, ry, n), ...] (superelipse)."""
    segs = 24
    anillos = []
    for z, cx, cy, rx, ry, n in secciones:
        fila = []
        for k in range(segs):
            a = TAU * k / segs
            ca, sa = math.cos(a), math.sin(a)
            x = math.copysign(abs(ca) ** (2.0 / n), ca) * rx
            y = math.copysign(abs(sa) ** (2.0 / n), sa) * ry
            fila.append(bm.verts.new((cx + x, cy + y, z)))
        anillos.append(fila)
    for i in range(len(anillos) - 1):
        A, B = anillos[i], anillos[i + 1]
        for k in range(segs):
            q = (k + 1) % segs
            f = bm.faces.new((A[k], A[q], B[q], B[k]))
            f.material_index = mi
            f.smooth = True
    if tapas:
        bm.faces.new(list(reversed(anillos[0]))).material_index = mi
        bm.faces.new(anillos[-1]).material_index = mi


def loft_asim(bm, secciones, mi=0, tapas=True, segs=32):
    """Como loft_z, pero cada sección es (z, cx, cy, rx, r_frente, r_atras, n): el frente
    (-Y) y la espalda (+Y) con radios distintos, como un torso o una cara. `n` puede ser
    un par (n_frente, n_atras): una cara es casi plana adelante y redonda atrás."""
    anillos = []
    for z, cx, cy, rx, rf, ra, n in secciones:
        nf, na = n if isinstance(n, tuple) else (n, n)
        fila = []
        for k in range(segs):
            a = TAU * k / segs
            ca, sa = math.cos(a), math.sin(a)
            e = nf if sa < 0 else na
            x = math.copysign(abs(ca) ** (2.0 / e), ca) * rx
            y = math.copysign(abs(sa) ** (2.0 / e), sa) * (ra if sa > 0 else rf)
            fila.append(bm.verts.new((cx + x, cy + y, z)))
        anillos.append(fila)
    for i in range(len(anillos) - 1):
        A, B = anillos[i], anillos[i + 1]
        for k in range(segs):
            q = (k + 1) % segs
            f = bm.faces.new((A[k], A[q], B[q], B[k]))
            f.material_index = mi
            f.smooth = True
    if tapas:
        bm.faces.new(list(reversed(anillos[0]))).material_index = mi
        bm.faces.new(anillos[-1]).material_index = mi


def tubo_elip(bm, puntos, rx, ry, segs=16, mi=0, tapas=True):
    """Tubo de sección elíptica: el radio `rx` va sobre la X del mundo (el ancho que se ve de
    frente) y `ry` sobre lo perpendicular (el fondo que se ve de lado). Para piernas y mangas,
    que son más anchas que hondas o al revés."""
    pts = [Vector(p) for p in puntos]
    n = len(pts)
    anillos = []
    for i, p in enumerate(pts):
        t = (pts[min(n - 1, i + 1)] - pts[max(0, i - 1)]).normalized()
        u = Vector((1, 0, 0))
        u = (u - t * u.dot(t)).normalized()
        w = t.cross(u)
        anillos.append([bm.verts.new(p + u * math.cos(TAU * k / segs) * rx[i] + w * math.sin(TAU * k / segs) * ry[i])
                        for k in range(segs)])
    for i in range(n - 1):
        A, B = anillos[i], anillos[i + 1]
        for k in range(segs):
            q = (k + 1) % segs
            f = bm.faces.new((A[k], A[q], B[q], B[k]))
            f.material_index = mi
            f.smooth = True
    if tapas:
        bm.faces.new(list(reversed(anillos[0]))).material_index = mi
        bm.faces.new(anillos[-1]).material_index = mi


def cinta(bm, puntos, ancho, grueso, afuera, mi=0):
    """Cinta plana (tirante, correa) por una curva. `afuera(p)` da la dirección hacia afuera
    de la superficie sobre la que va (el grueso sale hacia allá)."""
    pts = [Vector(p) for p in puntos]
    n = len(pts)
    filas = []
    for i, p in enumerate(pts):
        t = (pts[min(n - 1, i + 1)] - pts[max(0, i - 1)]).normalized()
        o = Vector(afuera(p))
        o = (o - t * o.dot(t)).normalized()
        w = t.cross(o).normalized() * (ancho * 0.5)
        filas.append([bm.verts.new(p + w), bm.verts.new(p + w + o * grueso),
                      bm.verts.new(p - w + o * grueso), bm.verts.new(p - w)])
    for i in range(n - 1):
        A, B = filas[i], filas[i + 1]
        for k in range(4):
            q = (k + 1) % 4
            f = bm.faces.new((A[k], A[q], B[q], B[k]))
            f.material_index = mi
            f.smooth = True
    bm.faces.new(list(reversed(filas[0]))).material_index = mi
    bm.faces.new(filas[-1]).material_index = mi


def curvatura(me, nombre, escala, anillos=1, suavizar=0, quitar_forma=0):
    """Curvatura por vértice guardada como atributo de color de punto `nombre` (0..1: 0.5 es
    plano, más es cresta, menos es surco), para que el material pinte con la forma de verdad.
    `quitar_forma` = pasadas de promedio que se restan: queda solo el detalle fino (un
    tentáculo delgado es curvo entero y, sin esto, salía todo como cresta).

    Es el Laplaciano contra la normal: cuánto se sale el vértice del promedio de su vecindad.
    `anillos` = qué tan lejos mira (1: cada fibra; 10: los surcos entre músculos); `escala` =
    la altura (m) que cuenta como curvatura completa. (El Pointiness de Cycles hace algo
    parecido, pero no se puede afinar y en esta malla salía casi plano.)"""
    n = len(me.vertices)
    co = np.empty(n * 3)
    me.vertices.foreach_get("co", co)
    co = co.reshape(n, 3)
    nor = np.empty(n * 3)
    me.vertices.foreach_get("normal", nor)
    nor = nor.reshape(n, 3)
    ar = np.empty(len(me.edges) * 2, dtype=np.int64)
    me.edges.foreach_get("vertices", ar)
    ar = ar.reshape(-1, 2)
    cnt = np.zeros(n)
    np.add.at(cnt, ar[:, 0], 1.0)
    np.add.at(cnt, ar[:, 1], 1.0)
    cnt = np.maximum(cnt, 1.0)

    def promedio(v):
        acc = np.zeros_like(v)
        np.add.at(acc, ar[:, 0], v[ar[:, 1]])
        np.add.at(acc, ar[:, 1], v[ar[:, 0]])
        return acc / (cnt[:, None] if v.ndim == 2 else cnt)

    lisa = co.copy()
    for _ in range(anillos):
        lisa = promedio(lisa)
    k = -((lisa - co) * nor).sum(1) / escala
    if quitar_forma:
        forma = k.copy()
        for _ in range(quitar_forma):
            forma = promedio(forma)
        k = k - forma
    for _ in range(suavizar):
        k = promedio(k)
    val = np.clip(0.5 + 0.5 * k, 0.0, 1.0)
    attr = me.color_attributes.get(nombre)
    if attr is not None:
        me.color_attributes.remove(attr)
    attr = me.color_attributes.new(nombre, "FLOAT_COLOR", "POINT")
    cols = np.ones((n, 4), dtype=np.float32)
    cols[:, 0] = cols[:, 1] = cols[:, 2] = val
    attr.data.foreach_set("color", cols.ravel())
    return val


def ajustar_a_silueta(me, mascaras, maximo=0.04, paso=0.001, filtro=None, suavizar=0, tope=None):
    """Empuja cada vértice por su normal hasta el borde de las siluetas de la referencia.

    mascaras = [(m, proyectar), ...]: m es la silueta (alto x ancho, True = figura) y
    proyectar(co) -> (x, y) en píxeles (co es un array N x 3). Un vértice crece mientras su
    proyección siga dentro de TODAS las siluetas; si ya estaba fuera de alguna, se encoge
    hasta entrar. Así el contorno sale igual al de la hoja de frente y de lado.

    `suavizar` = pasadas de promedio con los vecinos, sin pasarse nunca del tope: dos vistas
    solas dan esquinas de caja (la "envolvente visual"); esto las redondea.
    `tope` = máximo por vértice (array): donde la silueta miente (un fleco que cuelga delante
    de la frente se vería como una visera) se crece menos."""
    n = len(me.vertices)
    co = np.empty(n * 3)
    me.vertices.foreach_get("co", co)
    co = co.reshape(n, 3)
    nor = np.empty(n * 3)
    me.vertices.foreach_get("normal", nor)
    nor = nor.reshape(n, 3)
    usar = np.ones(n, bool) if filtro is None else np.asarray(filtro, bool)

    def dentro(p):
        ok = np.ones(len(p), bool)
        for m, proyectar in mascaras:
            x, y = proyectar(p)
            xi = np.round(x).astype(int)
            yi = np.round(y).astype(int)
            valido = (xi >= 0) & (xi < m.shape[1]) & (yi >= 0) & (yi < m.shape[0])
            r = np.zeros(len(p), bool)
            r[valido] = m[yi[valido], xi[valido]]
            ok &= r
        return ok

    pasos = int(round(maximo / paso))
    d = np.zeros(n)
    base = dentro(co)
    # crecer: el último paso que sigue adentro sin haber salido antes
    vivo = base & usar
    for k in range(1, pasos + 1):
        ok = dentro(co + nor * (k * paso))
        vivo &= ok
        d[vivo] = k * paso
    # encoger: los que están fuera entran
    falta = (~base) & usar
    for k in range(1, pasos + 1):
        if not falta.any():
            break
        ok = dentro(co - nor * (k * paso))
        entra = falta & ok
        d[entra] = -k * paso
        falta &= ~ok
    if tope is not None:
        d = np.minimum(d, tope)
    if suavizar:
        ar = np.empty(len(me.edges) * 2, dtype=np.int64)
        me.edges.foreach_get("vertices", ar)
        ar = ar.reshape(-1, 2)
        tope = d.copy()
        for _ in range(suavizar):
            acc = np.zeros(n)
            cnt = np.zeros(n)
            np.add.at(acc, ar[:, 0], d[ar[:, 1]])
            np.add.at(cnt, ar[:, 0], 1.0)
            np.add.at(acc, ar[:, 1], d[ar[:, 0]])
            np.add.at(cnt, ar[:, 1], 1.0)
            prom = np.where(cnt > 0, acc / np.maximum(cnt, 1.0), d)
            d = np.where(usar, np.minimum(0.5 * (d + prom), tope), d)
    me.vertices.foreach_set("co", (co + nor * d[:, None]).ravel())
    me.update()
    return d


def membrana(bm, bordes_a, bordes_b, n=12, agujeros=(), mi=0, comba=0.0):
    """Tela entre dos curvas (listas de puntos del mismo largo), con agujeros elípticos
    en coordenadas (u, v) de 0 a 1: [(u, v, ru, rv), ...]. Sin grosor (va con Solidify)."""
    A = curva_suave(bordes_a, n)
    B = curva_suave(bordes_b, n)
    filas = []
    for i in range(n):
        fila = []
        for j in range(n):
            t = j / (n - 1)
            p = A[i].lerp(B[i], t) + Vector((0, 0, -comba * math.sin(math.pi * t)))
            fila.append(bm.verts.new(p))
        filas.append(fila)
    for i in range(n - 1):
        for j in range(n - 1):
            uc, vc = (i + 0.5) / (n - 1), (j + 0.5) / (n - 1)
            if any(((uc - hu) / hru) ** 2 + ((vc - hv) / hrv) ** 2 < 1.0 for hu, hv, hru, hrv in agujeros):
                continue
            f = bm.faces.new((filas[i][j], filas[i + 1][j], filas[i + 1][j + 1], filas[i][j + 1]))
            f.material_index = mi
            f.smooth = True


def tubo_r(bm, puntos, radios, segs=10, mi=0, tapas=True):
    """Tubo por una polilínea con un radio por punto (curvas suaves: dar muchos puntos)."""
    pts = [Vector(p) for p in puntos]
    n = len(pts)
    if n < 2:
        return []
    tang = [(pts[min(n - 1, i + 1)] - pts[max(0, i - 1)]).normalized() for i in range(n)]
    ref = Vector((0, 0, 1)) if abs(tang[0].z) < 0.9 else Vector((1, 0, 0))
    u = tang[0].cross(ref).normalized()
    anillos = []
    for i, p in enumerate(pts):
        t = tang[i]
        u = (u - t * u.dot(t)).normalized()
        w = t.cross(u)
        r = radios[i]
        anillos.append([bm.verts.new(p + (u * math.cos(TAU * k / segs) + w * math.sin(TAU * k / segs)) * r)
                        for k in range(segs)])
    caras = []
    for i in range(n - 1):
        A, B = anillos[i], anillos[i + 1]
        for k in range(segs):
            q = (k + 1) % segs
            f = bm.faces.new((A[k], A[q], B[q], B[k]))
            f.material_index = mi
            f.smooth = True
            caras.append(f)
    if tapas:
        for fila, inv in ((anillos[0], True), (anillos[-1], False)):
            if radios[0 if inv else -1] > 1e-5:
                f = bm.faces.new(list(reversed(fila)) if inv else fila)
                f.material_index = mi
                caras.append(f)
    return caras


def cono(bm, base, punta, r, segs=8, mi=0, curva=0.0, lado=None, pasos=6):
    """Garra / diente / espina: cono (curvo si `curva` != 0, hacia `lado`)."""
    base, punta = Vector(base), Vector(punta)
    eje = punta - base
    if lado is None:
        lado = eje.cross(Vector((0, 0, 1)) if abs(eje.normalized().z) < 0.9 else Vector((1, 0, 0)))
    lado = Vector(lado).normalized()
    pts, rs = [], []
    for i in range(pasos + 1):
        t = i / pasos
        p = base + eje * t + lado * (curva * eje.length * math.sin(math.pi * t) * 0.5 + curva * eje.length * t * t * 0.5)
        pts.append(p)
        rs.append(r * (1.0 - t) ** 0.85 + (0.0004 if i < pasos else 0.0))
    rs[-1] = 0.0
    return tubo_r(bm, pts, rs, segs=segs, mi=mi)


def curva_suave(puntos, n=24):
    """Catmull-Rom por puntos de control: devuelve n puntos sobre la curva."""
    P = [Vector(p) for p in puntos]
    if len(P) == 2:
        return [P[0].lerp(P[1], i / (n - 1)) for i in range(n)]
    P = [P[0] * 2 - P[1]] + P + [P[-1] * 2 - P[-2]]
    segs = len(P) - 3
    out = []
    for i in range(n):
        t = i / (n - 1) * segs
        k = min(int(t), segs - 1)
        u = t - k
        p0, p1, p2, p3 = P[k], P[k + 1], P[k + 2], P[k + 3]
        out.append(0.5 * ((2 * p1) + (-p0 + p2) * u + (2 * p0 - 5 * p1 + 4 * p2 - p3) * u * u
                          + (-p0 + 3 * p1 - 3 * p2 + p3) * u * u * u))
    return out


def suavizar_tabla(filas, n=3):
    """Catmull-Rom sobre una tabla de secciones medidas [(z, a, b, ...), ...]: mete n-1 filas
    intermedias en cada tramo. Un loft por las filas medidas solas deja escalones (se veían
    como bandas en el torso); interpolado, la superficie corre lisa."""
    P = [np.array(f, dtype=float) for f in filas]
    P = [P[0] * 2 - P[1]] + P + [P[-1] * 2 - P[-2]]
    out = []
    for k in range(1, len(P) - 2):
        p0, p1, p2, p3 = P[k - 1], P[k], P[k + 1], P[k + 2]
        for i in range(n):
            u = i / n
            out.append(0.5 * ((2 * p1) + (-p0 + p2) * u + (2 * p0 - 5 * p1 + 4 * p2 - p3) * u * u
                              + (-p0 + 3 * p1 - 3 * p2 + p3) * u * u * u))
    out.append(P[-2])
    return [tuple(float(x) for x in f) for f in out]


def radios_perfil(n, perfil):
    """perfil = [(t, r), ...] con t de 0 a 1: radio interpolado para n puntos."""
    out = []
    for i in range(n):
        t = i / (n - 1)
        for (t0, r0), (t1, r1) in zip(perfil, perfil[1:]):
            if t0 <= t <= t1:
                k = (t - t0) / max(1e-9, t1 - t0)
                k = k * k * (3 - 2 * k)
                out.append(r0 + (r1 - r0) * k)
                break
        else:
            out.append(perfil[-1][1])
    return out


# ============================================================== esculpir

def golpes(vs, lista):
    """Esculpe: cada golpe es (centro, radio, alto) y empuja por la normal radial respecto
    a `origen` con caída gaussiana. alto > 0 saca, < 0 hunde. Opcional: escala por eje
    (centro, (rx, ry, rz), alto) para golpes alargados."""
    for vv in vs:
        p = vv.co
        d_total = 0.0
        for g in lista:
            c, r, h = g[0], g[1], g[2]
            if isinstance(r, tuple):
                dx = (p.x - c[0]) / r[0]
                dy = (p.y - c[1]) / r[1]
                dz = (p.z - c[2]) / r[2]
                q = dx * dx + dy * dy + dz * dz
            else:
                q = ((p - Vector(c)).length / r) ** 2
            if q < 9.0:
                d_total += h * math.exp(-q)
        vv.co = p + vv.normal * d_total


# ============================================================== detalle de fibras

def huesos_cercanos(co, segs, bloque=8000):
    """Para cada vértice (N,3): índice del segmento más cercano, parámetro t y distancia.
    segs = array (B, 2, 3). Vectorizado con numpy, por bloques (N x B x 3 no cabe entero)."""
    A = segs[:, 0, :][None, :, :]
    AB = (segs[:, 1, :] - segs[:, 0, :])[None, :, :]
    L2 = np.maximum((AB * AB).sum(-1), 1e-12)
    ks, ts, ds = [], [], []
    for i in range(0, len(co), bloque):
        P = co[i:i + bloque, None, :]
        t = np.clip(((P - A) * AB).sum(-1) / L2, 0.0, 1.0)
        Q = A + AB * t[..., None]
        d2 = ((P - Q) ** 2).sum(-1)
        k = d2.argmin(1)
        fila = np.arange(len(k))
        ks.append(k)
        ts.append(t[fila, k])
        ds.append(np.sqrt(d2[fila, k]))
    return np.concatenate(ks), np.concatenate(ts), np.concatenate(ds)


def fibras(me, segs, fuerza=0.0015, escala=55.0, largo=0.12, semilla=0.0, mascara=None, crestas=False):
    """Desplaza la superficie con ruido estirado a lo largo del hueso más cercano: sale el
    aspecto fibroso de músculo seco y tendón. `crestas`: perfil de hebras (1 - |ruido|): en vez
    de lomas suaves, haces separados por surcos finos, como raíces o cuerdas de carne."""
    n = len(me.vertices)
    co = np.empty(n * 3, dtype=np.float64)
    me.vertices.foreach_get("co", co)
    co = co.reshape(n, 3)
    me.calc_normals_split() if hasattr(me, "calc_normals_split") else None
    nor = np.empty(n * 3, dtype=np.float64)
    me.vertices.foreach_get("normal", nor)
    nor = nor.reshape(n, 3)
    k, _, _ = huesos_cercanos(co, segs)
    ejes = segs[:, 1, :] - segs[:, 0, :]
    ejes /= np.maximum(np.linalg.norm(ejes, axis=1, keepdims=True), 1e-9)
    nuevo = co.copy()
    for i in range(n):
        if mascara is not None and not mascara[i]:
            continue
        d = Vector(ejes[k[i]])
        u = d.orthogonal().normalized()
        w = d.cross(u)
        p = Vector(co[i])
        q = Vector((p.dot(u) * escala, p.dot(w) * escala, p.dot(d) * escala * largo + semilla))
        if crestas:
            h = (1.0 - 2.2 * abs(noise.noise(q))) + 0.35 * (1.0 - 2.2 * abs(noise.noise(q * 2.3 + Vector((3.1, 0, 0)))))
        else:
            h = noise.noise(q) + 0.5 * noise.noise(q * 2.3)
        nuevo[i] = co[i] + nor[i] * h * fuerza
    me.vertices.foreach_set("co", nuevo.ravel())
    me.update()


# ============================================================== pesos

def pesos(ob, arm, fuentes, suavizados=3):
    """Pesos de piel por procedencia.

    fuentes = [(malla_de_origen, [(hueso, hacia_hueso_opcional), ...]), ...]: cada pieza de
    origen dice a qué huesos pertenece. Para las piezas con varios huesos (el esqueleto
    Skin, los tentáculos), el peso sale de la distancia a cada segmento de hueso.
    """
    huesos = {b.name: (arm.matrix_world @ b.head_local, arm.matrix_world @ b.tail_local)
              for b in arm.data.bones}
    # KD-tree sobre la geometría de origen, cada vértice con su lista de huesos
    todos = []
    for me_f, lista in fuentes:
        for v in me_f.vertices:
            todos.append((v.co.copy(), lista))
    kd = kdtree.KDTree(len(todos))
    for i, (p, _) in enumerate(todos):
        kd.insert(p, i)
    kd.balance()

    me = ob.data
    grupos = {}
    for nombre in huesos:
        grupos[nombre] = ob.vertex_groups.get(nombre) or ob.vertex_groups.new(name=nombre)

    pesos_v = []
    for v in me.vertices:
        p = ob.matrix_world @ v.co
        cand = {}
        for (q, i, dist) in kd.find_n(p, 6):
            for h in todos[i][1]:
                cand[h] = cand.get(h, 0) + 1.0 / (dist + 0.004)
        # dentro de los huesos candidatos, reparte por distancia al segmento
        w = {}
        for h in cand:
            a, b = huesos[h]
            ab = b - a
            t = max(0.0, min(1.0, (p - a).dot(ab) / max(ab.length_squared, 1e-12)))
            d = (p - (a + ab * t)).length
            w[h] = cand[h] / (d * d + 0.0004)
        s = sum(w.values()) or 1.0
        mejores = sorted(w.items(), key=lambda kv: -kv[1])[:3]
        s = sum(x for _, x in mejores) or 1.0
        pesos_v.append({h: x / s for h, x in mejores})

    # suavizado sobre la malla (evita cortes secos en las articulaciones)
    vecinos = [[] for _ in me.vertices]
    for e in me.edges:
        a, b = e.vertices
        vecinos[a].append(b)
        vecinos[b].append(a)
    for _ in range(suavizados):
        nuevo = []
        for i, w in enumerate(pesos_v):
            acc = dict(w)
            for j in vecinos[i]:
                for h, x in pesos_v[j].items():
                    acc[h] = acc.get(h, 0.0) + x * 0.5
            mejores = sorted(acc.items(), key=lambda kv: -kv[1])[:4]
            s = sum(x for _, x in mejores) or 1.0
            nuevo.append({h: x / s for h, x in mejores})
        pesos_v = nuevo

    for i, w in enumerate(pesos_v):
        for h, x in w.items():
            if x > 0.01:
                grupos[h].add([i], x, "REPLACE")

    mod = ob.modifiers.new("Armadura", "ARMATURE")
    mod.object = arm
    ob.parent = arm


def uv_por_huesos(ob, arm, margen=0.002, frente=None, escalas=None, capas=0.0, celda=0.012, tapas=False):
    """UV de criatura: cada zona (el hueso que más pesa en ella) se desenrolla como un
    cilindro alrededor de su hueso: u = ángulo por el radio medio, v = largo. Todo queda en
    metros (misma densidad de textura en todo el cuerpo) y la costura cae sola donde el
    ángulo da la vuelta. Después se empacan las islas.

    `frente` (un vector, p. ej. -Y): la costura se va al lado contrario (la espalda, la nuca,
    la suela), donde no se ve. `escalas` = {hueso: factor}: más textura para la cara.
    `capas` (m): una cara que queda tapada por otra en el mismo ángulo y altura (más adentro
    que eso) va a su propia isla. `tapas`: las puntas de hueso van planas.

    (El Smart UV Project de los props, en una malla orgánica de 60k triángulos, sacaba miles
    de islas diminutas y la textura quedaba casi vacía.)"""
    me = ob.data
    escalas = escalas or {}
    huesos = {}
    for g in ob.vertex_groups:
        b = arm.data.bones.get(g.name)
        if b is None:
            continue
        a = arm.matrix_world @ b.head_local
        c = arm.matrix_world @ b.tail_local
        d = (c - a).normalized()
        u0 = None
        if frente is not None:
            for ref in (Vector(frente), Vector((0, 0, 1))):
                q = ref - d * ref.dot(d)
                if q.length > 0.5:
                    u0 = q.normalized()
                    break
        if u0 is None:
            u0 = d.orthogonal().normalized()
        huesos[g.index] = (a, d, u0, d.cross(u0), escalas.get(g.name, 1.0))
    dom = []
    for v in me.vertices:
        mejor, gi = 0.0, -1
        for g in v.groups:
            if g.weight > mejor and g.group in huesos:
                mejor, gi = g.weight, g.group
        dom.append(gi)

    bm = bmesh.new()
    bm.from_mesh(me)
    bm.faces.ensure_lookup_table()
    uv = bm.loops.layers.uv.verify()
    cara_h = []
    for f in bm.faces:
        cuenta = {}
        for v in f.verts:
            cuenta[dom[v.index]] = cuenta.get(dom[v.index], 0) + 1
        cara_h.append(max(cuenta, key=cuenta.get))
    # radio medio de cada zona (para que el ángulo pase a metros)
    suma, n = {}, {}
    for f, g in zip(bm.faces, cara_h):
        if g < 0:
            continue
        a, d, u0, w0, _ = huesos[g]
        for v in f.verts:
            q = v.co - a
            r = (q - d * q.dot(d)).length
            suma[g] = suma.get(g, 0.0) + r
            n[g] = n.get(g, 0) + 1
    radio = {g: max(0.004, suma[g] / n[g]) for g in suma}
    # primero, por cara: ángulos y largos de sus esquinas, y su centro (u, t, radio)
    datos = []
    for f, g in zip(bm.faces, cara_h):
        if g < 0:
            datos.append(None)
            continue
        a, d, u0, w0, k = huesos[g]
        angs, largos = [], []
        for l in f.loops:
            q = l.vert.co - a
            t = q.dot(d)
            r = q - d * t
            angs.append(math.atan2(r.dot(w0), r.dot(u0)))
            largos.append(t)
        if max(angs) - min(angs) > math.pi:
            angs = [x + TAU if x < 0 else x for x in angs]
        cc = f.calc_center_median() - a
        tc = cc.dot(d)
        radial = cc - d * tc
        # tapa: la punta del hueso (coronilla, punta de la bota) mira a lo largo del eje; en
        # cilíndrico ahí todos los ángulos se juntan: va plana, vista desde el eje
        tapa = tapas and abs(f.normal.dot(d)) > 0.75 and radial.length < 0.7 * radio[g]
        # cascarón delgado (oreja, membrana): la cara que mira HACIA el eje cae en el mismo
        # ángulo que la de atrás y se pisarían en la textura; va a una isla aparte
        dentro = (not tapa) and radial.length > 1e-6 and f.normal.dot(radial) < 0
        uc = math.atan2(radial.dot(w0), radial.dot(u0)) * radio[g]
        datos.append((g, angs, largos, tapa, dentro, uc, tc, radial.length))
    # capas: donde dos superficies caen en el mismo ángulo y altura (el cuello dentro de la
    # capucha, la frente bajo el fleco), la de adentro va a su propia isla: si no, las dos
    # comparten textura y una sale pintada con la otra
    tapado = [False] * len(datos)
    if capas > 0:
        tope = {}
        for x in datos:
            if x is None or x[3] or x[4]:
                continue
            clave = (x[0], math.floor(x[5] / celda), math.floor(x[6] / celda))
            tope[clave] = max(tope.get(clave, 0.0), x[7])
        for i, x in enumerate(datos):
            if x is None or x[3] or x[4]:
                continue
            clave = (x[0], math.floor(x[5] / celda), math.floor(x[6] / celda))
            tapado[i] = x[7] < tope[clave] - capas
    for i, (f, x) in enumerate(zip(bm.faces, datos)):
        if x is None:
            for l in f.loops:
                l[uv].uv = (l.vert.co.x, l.vert.co.z)
            continue
        g, angs, largos, tapa, dentro = x[:5]
        a, d, u0, w0, k = huesos[g]
        if tapa:
            for l in f.loops:
                q = l.vert.co - a
                l[uv].uv = (q.dot(u0) * k + 110.0, q.dot(w0) * k)
            continue
        desp = 50.0 if dentro else (80.0 if tapado[i] else 0.0)
        for l, ang, t in zip(f.loops, angs, largos):
            l[uv].uv = ((ang * radio[g] + desp) * k, t * k)
    bm.to_mesh(me)
    bm.free()
    print(f"uv_por_huesos: {sum(1 for x in datos if x and x[3])} caras de tapa, "
          f"{sum(1 for x in datos if x and x[4])} de adentro, {sum(tapado)} tapadas por otra capa")

    # Al empacar, Blender corrige por la proporción de la imagen activa del material: con la
    # hoja de referencia (2816x1536) estiraba las islas casi 4 a 1. Se empaca sin materiales.
    guardados = list(me.materials)
    for i in range(len(guardados)):
        me.materials[i] = None
    for o in bpy.context.view_layer.objects:
        o.select_set(o is ob)
    bpy.context.view_layer.objects.active = ob
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.select_all(action="SELECT")
    bpy.ops.uv.pack_islands(rotate=True, margin=margen)
    bpy.ops.object.mode_set(mode="OBJECT")
    for i, m in enumerate(guardados):
        me.materials[i] = m


def armadura(nombre, huesos):
    """huesos = [(nombre, padre, cabeza, cola), ...] -> objeto armadura (en -b, sin operadores
    de UI: se entra a modo edición con el contexto del objeto)."""
    arm_d = bpy.data.armatures.new(nombre)
    arm = bpy.data.objects.new(nombre, arm_d)
    bpy.context.scene.collection.objects.link(arm)
    bpy.context.view_layer.objects.active = arm
    for o in bpy.context.view_layer.objects:
        o.select_set(o is arm)
    bpy.ops.object.mode_set(mode="EDIT")
    eb = arm_d.edit_bones
    for n, padre, cab, cola in huesos:
        b = eb.new(n)
        b.head = Vector(cab)
        b.tail = Vector(cola)
        if (b.tail - b.head).length < 1e-4:
            b.tail = b.head + Vector((0, 0, 0.02))
    for n, padre, cab, cola in huesos:
        if padre:
            eb[n].parent = eb[padre]
    bpy.ops.object.mode_set(mode="OBJECT")
    return arm
