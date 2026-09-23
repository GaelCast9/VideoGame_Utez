"""
proplib — modelado de los objetos del juego de Turno Nocturno: UTEZ
(casilleros, linterna, bateria, llave y objetos que se lanzan).

Todo corre en Blender SIN interfaz, sobre su propio archivo:

    blender -b TN_UTEZ_Props.blend --python props/01_casilleros.py

(el addon de BlenderMCP se queda con TN_UTEZ_Aulas.blend abierto; cambiarle el
archivo al Blender con interfaz podia tumbar la conexion).

Convenciones de las piezas:
  - metros, Z arriba, origen en la BASE de la pieza (lo que se apoya en el piso),
  - el FRENTE mira a -Y de Blender, que en Unity es +Z (el export es el mismo de
    las aulas: unity = (-x, z, -y)),
  - una pieza = un objeto BK_* con sus materiales procedurales; al hornear se
    colapsan a UNA textura por pieza (bakelib).
Los materiales usan coordenadas de OBJETO (no de mundo): las piezas se hornean en
el origen y el patron no debe depender de donde quedo el objeto.
"""
import bpy
import bmesh
import math
import os
import sys
from mathutils import Matrix, Vector

RAIZ = r"C:\Users\oscar\Documents\Documentacion juego\05-arte\blender"
if RAIZ not in sys.path:
    sys.path.insert(0, RAIZ)
import tnlib  # noqa: E402
import bakelib  # noqa: E402
from tnlib import box, commit, coll  # noqa: E402,F401

ARCHIVO = os.path.join(RAIZ, "TN_UTEZ_Props.blend")
OUT_BAKE = r"C:\Users\oscar\Downloads\TN_UTEZ_PropsBake"
OUT_FBX = r"C:\Users\oscar\Downloads\TN_UTEZ_PropsFBX"
FUENTES = r"C:\Windows\Fonts"

TAU = math.tau


# ============================================================== archivo

def abrir():
    """El script se lanza con el .blend como argumento; si no existe, se crea."""
    if bpy.data.filepath and os.path.normcase(bpy.data.filepath) == os.path.normcase(ARCHIVO):
        return
    if os.path.exists(ARCHIVO):
        bpy.ops.wm.open_mainfile(filepath=ARCHIVO)
    else:
        bpy.ops.wm.read_factory_settings(use_empty=True)
        bpy.ops.wm.save_as_mainfile(filepath=ARCHIVO)


def guardar():
    bpy.ops.wm.save_as_mainfile(filepath=ARCHIVO)


def kit():
    return coll("Props")


def publicar(nombre, bm, mats, x=0.0, calcas=()):
    """Convierte el bmesh en la pieza BK_<nombre> (colocada en fila para verlas).

    Los n-gonos (tapas de perfiles, paletas, etiquetas) se triangulan aqui con
    ear-clip: si viajan como n-gonos concavos, Unity los puede triangular mal.
    `calcas` = {indice de material: direccion}: calcomanias planas (textos, sellos).
    Son superficies ABIERTAS y el recalculo de normales las deja al azar; cada
    componente abierto de ese material se orienta hacia la direccion dada (un
    vector, o una funcion del centro del componente). Los componentes cerrados
    (cajitas del mismo material) no se tocan."""
    grandes = [f for f in bm.faces if len(f.verts) > 4]
    if grandes:
        bmesh.ops.triangulate(bm, faces=grandes, quad_method="BEAUTY", ngon_method="EAR_CLIP")
    ob = commit("BK_" + nombre, bm, mats, kit())
    ob.location = (x, 0.0, 0.0)
    if calcas:
        orientar_calcas(ob, calcas)
    return ob


def orientar_calcas(ob, calcas):
    me = ob.data
    bm = bmesh.new()
    bm.from_mesh(me)
    bm.faces.ensure_lookup_table()
    visto = set()
    vueltas = 0
    for f0 in bm.faces:
        if f0.index in visto or f0.material_index not in calcas:
            continue
        # componente conectado (por aristas) del mismo material
        comp, pila = [], [f0]
        visto.add(f0.index)
        while pila:
            f = pila.pop()
            comp.append(f)
            for e in f.edges:
                for g in e.link_faces:
                    if g.index not in visto and g.material_index == f0.material_index:
                        visto.add(g.index)
                        pila.append(g)
        abierto = any(len([g for g in e.link_faces if g.material_index == f0.material_index]) < 2
                      for f in comp for e in f.edges)
        if not abierto:
            continue
        area = sum(f.calc_area() for f in comp) or 1.0
        n = sum((f.normal * f.calc_area() for f in comp), Vector()) / area
        c = sum((f.calc_center_median() * f.calc_area() for f in comp), Vector()) / area
        d = calcas[f0.material_index]
        if n.length < 0.5:
            # banda cerrada (cinta alrededor de un cilindro): la normal media se anula y no
            # dice nada; se decide cara por cara
            malas = [f for f in comp
                     if f.normal.dot(Vector(d(f.calc_center_median()) if callable(d) else d)) < 0]
            if malas:
                bmesh.ops.reverse_faces(bm, faces=malas)
                vueltas += len(malas)
            continue
        d = Vector(d(c) if callable(d) else d)
        if n.dot(d) < 0:
            bmesh.ops.reverse_faces(bm, faces=comp)
            vueltas += len(comp)
    bm.to_mesh(me)
    bm.free()
    me.update()
    if vueltas:
        print(f"  {ob.name}: {vueltas} caras de calcomania volteadas")


def radial(c):
    """Hacia afuera del eje Z (logos sobre tazas y matraces)."""
    return (c.x, c.y, 0.0)


# ============================================================== geometria

def lathe(bm, perfil, segs=24, mi=0, eje="Y", tapa_ini=False, tapa_fin=False,
          suave=True, centro=(0.0, 0.0, 0.0), arco=None, cerrar_arco=False):
    """Superficie de revolucion. perfil = [(radio, t), ...] a lo largo del eje.

    eje Y: (r cos a, t, r sin a); eje Z: (r cos a, r sin a, t).
    Con `arco` = (a0, a1) solo se barre ese tramo (sin cerrar la costura).
    """
    cx, cy, cz = centro
    cerrado = arco is None
    a0, a1 = (0.0, TAU) if cerrado else arco
    n = segs if cerrado else segs + 1
    anillos = []
    for r, t in perfil:
        fila = []
        for i in range(n):
            a = a0 + (a1 - a0) * i / segs
            ca, sa = math.cos(a), math.sin(a)
            if eje == "Y":
                co = (cx + r * ca, cy + t, cz + r * sa)
            elif eje == "X":
                co = (cx + t, cy + r * ca, cz + r * sa)
            else:
                co = (cx + r * ca, cy + r * sa, cz + t)
            fila.append(bm.verts.new(co))
        anillos.append(fila)
    caras = []
    for k in range(len(anillos) - 1):
        A, B = anillos[k], anillos[k + 1]
        for i in range(n if cerrado else n - 1):
            j = (i + 1) % n
            try:
                f = bm.faces.new((A[i], A[j], B[j], B[i]))
            except ValueError:
                continue
            f.material_index = mi
            f.smooth = suave
            caras.append(f)
    if not cerrado and cerrar_arco:
        # perfil cerrado barrido en un tramo: tapas en los dos cortes
        for i, inv in ((0, True), (n - 1, False)):
            col = [anillos[k][i] for k in range(len(anillos))]
            try:
                f = bm.faces.new(list(reversed(col)) if inv else col)
                f.material_index = mi
                caras.append(f)
            except ValueError:
                pass
    if cerrado and tapa_ini and perfil[0][0] > 1e-6:
        f = bm.faces.new(list(reversed(anillos[0])))
        f.material_index = mi
        caras.append(f)
    if cerrado and tapa_fin and perfil[-1][0] > 1e-6:
        f = bm.faces.new(anillos[-1])
        f.material_index = mi
        caras.append(f)
    return caras


def toro(bm, centro, R, r, seg_mayor=24, seg_menor=8, mi=0, eje="Z", arco=None):
    """Toro (anillos, argollas, asas). `arco` = (a0, a1) para media argolla."""
    cerrado = arco is None
    a0, a1 = (0.0, TAU) if cerrado else arco
    nM = seg_mayor if cerrado else seg_mayor + 1
    anillos = []
    for i in range(nM):
        a = a0 + (a1 - a0) * i / seg_mayor
        fila = []
        for k in range(seg_menor):
            b = TAU * k / seg_menor
            rr = R + r * math.cos(b)
            h = r * math.sin(b)
            p = Vector((rr * math.cos(a), rr * math.sin(a), h))
            if eje == "X":
                p = Vector((p.z, p.x, p.y))
            elif eje == "Y":
                p = Vector((p.x, p.z, p.y))
            fila.append(bm.verts.new(Vector(centro) + p))
        anillos.append(fila)
    caras = []
    for i in range(nM if cerrado else nM - 1):
        A, B = anillos[i], anillos[(i + 1) % nM]
        for k in range(seg_menor):
            q = (k + 1) % seg_menor
            f = bm.faces.new((A[k], B[k], B[q], A[q]))
            f.material_index = mi
            f.smooth = True
            caras.append(f)
    if not cerrado:
        for fila in (anillos[0], anillos[-1]):
            try:
                f = bm.faces.new(fila)
                f.material_index = mi
            except ValueError:
                pass
    return caras


def tubo(bm, puntos, radio, segs=8, mi=0, tapas=True):
    """Tubo a lo largo de una polilinea (cables, cordones). Marcos por transporte."""
    pts = [Vector(p) for p in puntos]
    if len(pts) < 2:
        return []
    tang = []
    for i in range(len(pts)):
        a = pts[max(0, i - 1)]
        b = pts[min(len(pts) - 1, i + 1)]
        tang.append((b - a).normalized())
    ref = Vector((0, 0, 1)) if abs(tang[0].z) < 0.9 else Vector((1, 0, 0))
    u = tang[0].cross(ref).normalized()
    anillos = []
    for i, p in enumerate(pts):
        t = tang[i]
        u = (u - t * u.dot(t)).normalized()
        v = t.cross(u)
        rr = radio(i / (len(pts) - 1)) if callable(radio) else radio
        anillos.append([bm.verts.new(p + (u * math.cos(TAU * k / segs) + v * math.sin(TAU * k / segs)) * rr)
                        for k in range(segs)])
    caras = []
    for i in range(len(anillos) - 1):
        A, B = anillos[i], anillos[i + 1]
        for k in range(segs):
            q = (k + 1) % segs
            f = bm.faces.new((A[k], A[q], B[q], B[k]))
            f.material_index = mi
            f.smooth = True
            caras.append(f)
    if tapas:
        for fila, inv in ((anillos[0], True), (anillos[-1], False)):
            f = bm.faces.new(list(reversed(fila)) if inv else fila)
            f.material_index = mi
            caras.append(f)
    return caras


def caja_rot(bm, centro, tam, rot, mi=0, bev=0.0):
    """Caja con rotacion (euler XYZ en radianes) alrededor de su centro."""
    antes = set(bm.verts)
    box(bm, (0, 0, 0), tam, mi, bev=bev)
    nuevos = [v for v in bm.verts if v not in antes]
    M = Matrix.Translation(Vector(centro)) @ Matrix.LocRotScale(None, _euler(rot), None)
    for v in nuevos:
        v.co = M @ v.co
    return nuevos


def _euler(rot):
    from mathutils import Euler
    return Euler(rot, "XYZ").to_quaternion()


def mover(verts, M):
    for v in verts:
        v.co = M @ v.co


def agregar_malla(bm, me, M=None, mi=0, suave=False):
    """Copia una malla (texto, recortes) dentro del bmesh con transformacion."""
    mapa = {}
    for v in me.vertices:
        co = v.co if M is None else M @ v.co
        mapa[v.index] = bm.verts.new(co)
    caras = []
    for p in me.polygons:
        try:
            f = bm.faces.new([mapa[i] for i in p.vertices])
        except ValueError:
            continue
        f.material_index = mi
        f.smooth = suave
        caras.append(f)
    return caras


_fuentes = {}


def fuente(archivo):
    if archivo not in _fuentes:
        _fuentes[archivo] = bpy.data.fonts.load(os.path.join(FUENTES, archivo), check_existing=True)
    return _fuentes[archivo]


def texto(bm, cadena, alto, M, mi=0, extruir=0.0, fuente_ttf="arialbd.ttf",
          alinear="CENTER", espacio=1.0, resol=2, ancho_max=None):
    """Texto plano como geometria, en el plano XY del texto (Z = normal).

    `alto` es la altura de las MAYUSCULAS en metros. M coloca el texto: su origen
    es el centro de la linea base (alinear CENTER) y su +Z es hacia donde mira.
    Devuelve (caras, ancho).
    """
    cu = bpy.data.curves.new("tmp_texto", "FONT")
    cu.body = cadena
    cu.font = fuente(fuente_ttf)
    cu.size = alto / 0.72           # la altura de mayusculas es ~0.72 del size
    cu.extrude = extruir
    cu.resolution_u = resol
    cu.align_x = alinear
    cu.space_character = espacio
    cu.fill_mode = "BOTH" if extruir > 0 else "FRONT"
    ob = bpy.data.objects.new("tmp_texto", cu)
    bpy.context.scene.collection.objects.link(ob)
    dg = bpy.context.evaluated_depsgraph_get()
    me = bpy.data.meshes.new_from_object(ob.evaluated_get(dg))
    xs = [v.co.x for v in me.vertices] or [0.0]
    ancho = max(xs) - min(xs)
    if ancho_max and ancho > ancho_max:
        s = ancho_max / ancho
        for v in me.vertices:
            v.co *= s
        ancho = ancho_max
    caras = agregar_malla(bm, me, M, mi)
    bpy.data.objects.remove(ob)
    bpy.data.curves.remove(cu)
    bpy.data.meshes.remove(me)
    return caras, ancho


def envolver_z(verts, radio, centro=(0.0, 0.0), ang0=-math.pi / 2):
    """Enrolla vertices hechos en un plano (x = arco, y = altura, z = salida) sobre un
    cilindro vertical: x pasa a angulo, z a radio. ang0 = hacia donde queda x = 0
    (-pi/2 = mirando a -Y)."""
    for v in verts:
        x, y, z = v.co
        a = ang0 + x / radio
        r = radio + z
        v.co = Vector((centro[0] + r * math.cos(a), centro[1] + r * math.sin(a), y))


def en_cara(origen, derecha, arriba, normal):
    """Matriz que pone el plano XY del texto sobre una cara."""
    d, a, n = Vector(derecha).normalized(), Vector(arriba).normalized(), Vector(normal).normalized()
    M = Matrix((
        (d.x, a.x, n.x, origen[0]),
        (d.y, a.y, n.y, origen[1]),
        (d.z, a.z, n.z, origen[2]),
        (0, 0, 0, 1),
    ))
    return M


def remache(bm, centro, normal, r=0.006, alto=0.003, mi=0, segs=6):
    """Cabeza de remache (media esfera aplanada) orientada segun la normal."""
    n = Vector(normal).normalized()
    q = Vector((0, 0, 1)).rotation_difference(n)
    perfil = [(r, 0.0), (r * 0.8, alto * 0.7), (r * 0.25, alto)]
    antes = set(bm.verts)
    lathe(bm, perfil, segs=segs, mi=mi, eje="Z", tapa_fin=True)
    M = Matrix.Translation(Vector(centro)) @ q.to_matrix().to_4x4()
    mover([v for v in bm.verts if v not in antes], M)


def tela(bm, ancho, alto, M, nx=6, ny=8, arruga=0.012, caida=0.0, mi=0, semilla=1):
    """Trapo: rejilla con arrugas (dos caras separadas para que se vea por ambos lados)."""
    import random
    rnd = random.Random(semilla)
    antes = set(bm.verts)
    filas = []
    for j in range(ny + 1):
        fila = []
        for i in range(nx + 1):
            x = (i / nx - 0.5) * ancho * (1.0 + 0.25 * j / ny)
            y = -j / ny * alto
            z = rnd.uniform(-arruga, arruga) + caida * (j / ny) ** 2
            fila.append(bm.verts.new((x, y, z)))
        filas.append(fila)
    for j in range(ny):
        for i in range(nx):
            f = bm.faces.new((filas[j][i], filas[j][i + 1], filas[j + 1][i + 1], filas[j + 1][i]))
            f.material_index = mi
            f.smooth = True
    nuevas = [f for f in bm.faces if all(v not in antes for v in f.verts)]
    res = bmesh.ops.solidify(bm, geom=nuevas, thickness=0.002)
    mover([v for v in bm.verts if v not in antes], M)
    return res


# ============================================================== materiales

def _nt(m):
    m.use_nodes = True
    return m.node_tree


def nuevo_mat(nombre):
    viejo = bpy.data.materials.get(nombre)
    if viejo is not None:
        bpy.data.materials.remove(viejo)
    m = bpy.data.materials.new(nombre)
    nt = _nt(m)
    for n in list(nt.nodes):
        nt.nodes.remove(n)
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    out.location = (900, 0)
    b = nt.nodes.new("ShaderNodeBsdfPrincipled")
    b.location = (500, 0)
    nt.links.new(b.outputs["BSDF"], out.inputs["Surface"])
    return m, nt, b


def sock(nodo, clave, salida=False):
    col = nodo.outputs if salida else nodo.inputs
    for s in col:
        if s.identifier == clave:
            return s
    for s in col:
        if s.name == clave and s.enabled:
            return s
    raise KeyError(f"{nodo.bl_idname}: sin socket {clave}")


class Nodos:
    """Atajos para armar arboles de nodos sin repetir 5 lineas por nodo."""

    def __init__(self, nt):
        self.nt = nt
        self.x = -1600

    def n(self, tipo, **props):
        nodo = self.nt.nodes.new(tipo)
        nodo.location = (self.x, 0)
        self.x += 40
        for k, v in props.items():
            if "." in k:
                a, b = k.split(".", 1)
                setattr(getattr(nodo, a), b, v)
            else:
                setattr(nodo, k, v)
        return nodo

    def link(self, a, b):
        self.nt.links.new(a, b)

    def val(self, v):
        """Constante o socket -> socket (crea un Value si hace falta)."""
        if hasattr(v, "is_output"):
            return v
        n = self.n("ShaderNodeValue")
        n.outputs[0].default_value = v
        return n.outputs[0]

    def coord(self, escala=1.0):
        tc = self.n("ShaderNodeTexCoord")
        if escala == 1.0:
            return tc.outputs["Object"]
        m = self.n("ShaderNodeVectorMath", operation="SCALE")
        self.link(tc.outputs["Object"], m.inputs[0])
        m.inputs["Scale"].default_value = escala
        return m.outputs["Vector"]

    def ruido(self, vec, escala=10.0, detalle=4.0, rugos=0.55, distor=0.0, dim="3D"):
        n = self.n("ShaderNodeTexNoise", noise_dimensions=dim)
        self.link(vec, n.inputs["Vector"])
        n.inputs["Scale"].default_value = escala
        n.inputs["Detail"].default_value = detalle
        n.inputs["Roughness"].default_value = rugos
        n.inputs["Distortion"].default_value = distor
        return n

    def voronoi(self, vec, escala=10.0, rasgo="F1", dist="EUCLIDEAN", aleat=1.0):
        n = self.n("ShaderNodeTexVoronoi", feature=rasgo, distance=dist)
        self.link(vec, n.inputs["Vector"])
        n.inputs["Scale"].default_value = escala
        n.inputs["Randomness"].default_value = aleat
        return n

    def math(self, op, a, b=None, clamp=False):
        n = self.n("ShaderNodeMath", operation=op, use_clamp=clamp)
        self.link(self.val(a), n.inputs[0])
        if b is not None:
            self.link(self.val(b), n.inputs[1])
        return n.outputs[0]

    def mapa(self, v, a0, a1, b0=0.0, b1=1.0, clamp=True):
        n = self.n("ShaderNodeMapRange", clamp=clamp)
        self.link(self.val(v), n.inputs["Value"])
        n.inputs["From Min"].default_value = a0
        n.inputs["From Max"].default_value = a1
        n.inputs["To Min"].default_value = b0
        n.inputs["To Max"].default_value = b1
        return n.outputs["Result"]

    def rampa(self, fac, paradas, interp="LINEAR"):
        n = self.n("ShaderNodeValToRGB")
        self.link(self.val(fac), n.inputs["Fac"])
        el = n.color_ramp.elements
        n.color_ramp.interpolation = interp
        while len(el) > 1:
            el.remove(el[-1])
        el[0].position = paradas[0][0]
        el[0].color = (*paradas[0][1], 1.0)
        for pos, c in paradas[1:]:
            e = el.new(pos)
            e.color = (*c, 1.0)
        return n.outputs["Color"]

    def mezcla(self, fac, a, b, tipo="RGBA", modo="MIX"):
        n = self.n("ShaderNodeMix", data_type=tipo, blend_type=modo, clamp_factor=True)
        sufijo = {"RGBA": "Color", "FLOAT": "Float", "VECTOR": "Vector"}[tipo]
        self.link(self.val(fac), sock(n, "Factor_Float"))
        for clave, v in (("A_" + sufijo, a), ("B_" + sufijo, b)):
            s = sock(n, clave)
            if hasattr(v, "is_output"):
                self.link(v, s)
            else:
                s.default_value = (*v, 1.0) if tipo == "RGBA" and len(v) == 3 else v
        return sock(n, "Result_" + sufijo, True)

    def color(self, c):
        n = self.n("ShaderNodeRGB")
        n.outputs[0].default_value = (*c, 1.0)
        return n.outputs[0]

    def relieve(self, alto, fuerza=0.3, dist=0.002, normal=None):
        n = self.n("ShaderNodeBump")
        n.inputs["Strength"].default_value = fuerza
        n.inputs["Distance"].default_value = dist
        self.link(self.val(alto), n.inputs["Height"])
        if normal is not None:
            self.link(normal, n.inputs["Normal"])
        return n.outputs["Normal"]

    def ao(self, distancia=0.02, solo_local=True):
        n = self.n("ShaderNodeAmbientOcclusion", only_local=solo_local, samples=8)
        n.inputs["Distance"].default_value = distancia
        return n.outputs["AO"]

    def borde(self, radio=0.003):
        """0 en caras planas, 1 en aristas (desgaste de pintura)."""
        bev = self.n("ShaderNodeBevel", samples=8)
        bev.inputs["Radius"].default_value = radio
        geo = self.n("ShaderNodeNewGeometry")
        d = self.n("ShaderNodeVectorMath", operation="DOT_PRODUCT")
        self.link(bev.outputs["Normal"], d.inputs[0])
        self.link(geo.outputs["Normal"], d.inputs[1])
        return self.mapa(sock(d, "Value", True), 0.995, 0.90)

    def altura(self, z0, z1):
        """0 abajo (z0) -> 1 arriba (z1), en coordenadas de objeto."""
        tc = self.n("ShaderNodeTexCoord")
        sep = self.n("ShaderNodeSeparateXYZ")
        self.link(tc.outputs["Object"], sep.inputs[0])
        return self.mapa(sep.outputs["Z"], z0, z1)

    def componente(self, eje, vec=None):
        if vec is None:
            vec = self.n("ShaderNodeTexCoord").outputs["Object"]
        sep = self.n("ShaderNodeSeparateXYZ")
        self.link(vec, sep.inputs[0])
        return sep.outputs[eje]


def salida(nd, b, color, rugos, metal=0.0, normal=None, emision=None, fuerza_em=1.0,
           alfa=None):
    def put(entrada, v):
        s = b.inputs[entrada]
        if hasattr(v, "is_output"):
            nd.link(v, s)
        else:
            s.default_value = (*v, 1.0) if entrada == "Base Color" else v
    put("Base Color", color)
    put("Roughness", rugos)
    put("Metallic", metal)
    if normal is not None:
        nd.link(normal, b.inputs["Normal"])
    if emision is not None:
        put_e = b.inputs["Emission Color"]
        if hasattr(emision, "is_output"):
            nd.link(emision, put_e)
        else:
            put_e.default_value = (*emision, 1.0)
        b.inputs["Emission Strength"].default_value = fuerza_em
    if alfa is not None:
        b.inputs["Alpha"].default_value = alfa


# ---------------------------------------------------------- recetas

def m_pintura(nombre, color, oxido=0.35, desgaste=0.5, suciedad=0.6, escala=6.0,
              color_oxido=((0.14, 0.06, 0.03), (0.30, 0.12, 0.05), (0.44, 0.21, 0.08)),
              rugos=0.55, alto_suciedad=0.5, abolladuras=0.3, oxido_abajo=0.4):
    """Lamina pintada vieja: manchas de oxido rotas, escurrimientos, aristas
    despintadas, oxido y mugre concentrados abajo."""
    m, nt, b = nuevo_mat(nombre)
    nd = Nodos(nt)
    co = nd.coord()
    r1 = nd.ruido(co, escala=escala, detalle=8.0, rugos=0.65, distor=0.5)
    r2 = nd.ruido(co, escala=escala * 7.0, detalle=3.0, rugos=0.5)
    r3 = nd.ruido(co, escala=escala * 30.0, detalle=2.0)
    r4 = nd.ruido(co, escala=escala * 2.2, detalle=3.0)
    # manchas: umbral sobre ruido grande, rotas por otro ruido para que no sean "camuflaje"
    mancha = nd.math("MULTIPLY",
                     nd.mapa(nd.math("ADD", r1.outputs["Fac"], nd.math("MULTIPLY", r2.outputs["Fac"], 0.35)),
                             1.02 - oxido * 0.40, 1.16 - oxido * 0.40),
                     nd.mapa(r4.outputs["Fac"], 0.38, 0.62))
    # escurrimiento vertical: ruido estirado en z
    estir = nd.n("ShaderNodeVectorMath", operation="MULTIPLY")
    nd.link(co, estir.inputs[0])
    estir.inputs[1].default_value = (escala * 9.0, escala * 9.0, escala * 0.5)
    esc = nd.ruido(estir.outputs["Vector"], escala=1.0, detalle=2.0)
    chorro = nd.math("MULTIPLY", nd.mapa(esc.outputs["Fac"], 0.58, 0.78), oxido * 0.8)
    borde = nd.math("MULTIPLY", nd.borde(0.004), desgaste)
    borde = nd.math("MULTIPLY", borde, nd.mapa(r2.outputs["Fac"], 0.35, 0.6))
    abajo = nd.math("SUBTRACT", 1.0, nd.altura(0.0, 0.40))
    ox_abajo = nd.math("MULTIPLY", nd.math("MULTIPLY", abajo, oxido_abajo),
                       nd.mapa(r2.outputs["Fac"], 0.25, 0.6))
    f_oxido = nd.math("MAXIMUM", nd.math("MAXIMUM", mancha, chorro),
                      nd.math("MAXIMUM", borde, ox_abajo), clamp=True)
    c_pint = nd.mezcla(nd.mapa(r3.outputs["Fac"], 0.3, 0.7), color,
                       tuple(max(0.0, c * 0.78) for c in color))
    c_pint = nd.mezcla(nd.mapa(r1.outputs["Fac"], 0.3, 0.7, 0.0, 0.35), c_pint,
                       tuple(min(1.0, c * 1.25) for c in color))
    c_oxi = nd.rampa(r2.outputs["Fac"], [(0.3, color_oxido[0]), (0.55, color_oxido[1]),
                                         (0.8, color_oxido[2])])
    c = nd.mezcla(f_oxido, c_pint, c_oxi)
    # mugre: abajo y en huecos
    ao = nd.ao(0.03)
    abajo_s = nd.math("SUBTRACT", 1.0, nd.altura(0.0, alto_suciedad))
    f_suc = nd.math("MULTIPLY", nd.math("MAXIMUM", abajo_s, nd.math("SUBTRACT", 1.0, ao)), suciedad)
    c = nd.mezcla(f_suc, c, (0.045, 0.04, 0.035))
    rug = nd.mezcla(f_oxido, rugos, 0.9, tipo="FLOAT")
    # relieve: poros del oxido + abolladuras suaves
    alto = nd.math("ADD", nd.math("MULTIPLY", f_oxido, r3.outputs["Fac"]),
                   nd.math("MULTIPLY", r1.outputs["Fac"], abolladuras))
    nrm = nd.relieve(alto, fuerza=0.35, dist=0.002)
    met = nd.mezcla(borde, 0.0, 0.6, tipo="FLOAT")
    salida(nd, b, c, rug, met, nrm)
    return m


def m_metal(nombre, color=(0.55, 0.55, 0.56), rugos=0.35, oxido=0.2, escala=40.0,
            suciedad=0.5, variacion=1.0):
    """Metal desnudo gastado (bisagras, jaladeras, grapadora, candado)."""
    m, nt, b = nuevo_mat(nombre)
    nd = Nodos(nt)
    co = nd.coord()
    r1 = nd.ruido(co, escala=escala, detalle=5.0, rugos=0.6)
    r2 = nd.ruido(co, escala=escala * 6.0, detalle=2.0)
    f_ox = nd.mapa(r1.outputs["Fac"], 1.0 - oxido * 0.55, 1.08 - oxido * 0.55)
    c_ox = nd.rampa(r2.outputs["Fac"], [(0.3, (0.22, 0.08, 0.03)), (0.7, (0.48, 0.2, 0.06))])
    c = nd.mezcla(f_ox, nd.mezcla(nd.mapa(r2.outputs["Fac"], 0.3, 0.7, 0.0, variacion), color,
                                  tuple(x * 0.7 for x in color)), c_ox)
    ao = nd.ao(0.01)
    c = nd.mezcla(nd.math("MULTIPLY", nd.math("SUBTRACT", 1.0, ao), suciedad), c, (0.04, 0.035, 0.03))
    rug = nd.mezcla(f_ox, nd.mapa(r2.outputs["Fac"], 0.3, 0.7, rugos * 0.8, rugos * 1.3), 0.85,
                    tipo="FLOAT")
    met = nd.mezcla(f_ox, 1.0, 0.1, tipo="FLOAT")
    nrm = nd.relieve(nd.math("MULTIPLY", f_ox, r2.outputs["Fac"]), fuerza=0.4, dist=0.0015)
    salida(nd, b, c, rug, met, nrm)
    return m


def m_laton(nombre, verdin=0.5, escala=90.0, estriado=None):
    """Laton viejo con verdin en los huecos (llaves, linterna).

    estriado = (eje, dientes, paso) agrega moleteado en diamante alrededor de `eje`.
    """
    m, nt, b = nuevo_mat(nombre)
    nd = Nodos(nt)
    co = nd.coord()
    r1 = nd.ruido(co, escala=escala, detalle=5.0, rugos=0.6)
    r2 = nd.ruido(co, escala=escala * 5.0, detalle=2.0)
    ao = nd.ao(0.006)
    hueco = nd.math("SUBTRACT", 1.0, ao)
    f_verde = nd.math("MULTIPLY", nd.math("ADD", nd.mapa(hueco, 0.05, 0.4),
                                          nd.mapa(r1.outputs["Fac"], 0.62, 0.72)), verdin, clamp=True)
    c_lat = nd.rampa(r2.outputs["Fac"], [(0.25, (0.27, 0.19, 0.08)), (0.6, (0.50, 0.37, 0.17)),
                                         (0.85, (0.62, 0.50, 0.27))])
    # mugre grande a manchas
    r3 = nd.ruido(co, escala=escala * 0.25, detalle=4.0)
    c_lat = nd.mezcla(nd.mapa(r3.outputs["Fac"], 0.45, 0.7, 0.0, 0.55), c_lat, (0.10, 0.08, 0.05))
    c_ver = nd.rampa(r1.outputs["Fac"], [(0.3, (0.16, 0.36, 0.28)), (0.7, (0.30, 0.52, 0.42))])
    c = nd.mezcla(f_verde, c_lat, c_ver)
    c = nd.mezcla(nd.math("MULTIPLY", hueco, 0.8), c, (0.05, 0.04, 0.02))
    rug = nd.mezcla(f_verde, nd.mapa(r2.outputs["Fac"], 0.3, 0.7, 0.28, 0.5), 0.85, tipo="FLOAT")
    met = nd.mezcla(f_verde, 1.0, 0.0, tipo="FLOAT")
    alto = nd.math("MULTIPLY", f_verde, r2.outputs["Fac"])
    if estriado is not None:
        alto = nd.math("ADD", alto, moleteado(nd, *estriado))
    nrm = nd.relieve(alto, fuerza=0.55, dist=0.0012)
    salida(nd, b, c, rug, met, nrm)
    return m


def moleteado(nd, eje="Y", dientes=40, paso=0.004):
    """Diamantes alrededor de un eje: min(|sin(N a + k t)|, |sin(N a - k t)|).

    (El producto de los dos senos NO sirve: es cos(2B) - cos(2A), una reticula
    alineada con los ejes, no diamantes.)"""
    tc = nd.n("ShaderNodeTexCoord")
    sep = nd.n("ShaderNodeSeparateXYZ")
    nd.link(tc.outputs["Object"], sep.inputs[0])
    ejes = {"Y": ("X", "Z", "Y"), "X": ("Y", "Z", "X"), "Z": ("X", "Y", "Z")}[eje]
    a = nd.math("ARCTAN2", sep.outputs[ejes[1]], sep.outputs[ejes[0]])
    t = sep.outputs[ejes[2]]
    k = TAU / paso
    s1 = nd.math("SINE", nd.math("ADD", nd.math("MULTIPLY", a, dientes), nd.math("MULTIPLY", t, k)))
    s2 = nd.math("SINE", nd.math("SUBTRACT", nd.math("MULTIPLY", a, dientes), nd.math("MULTIPLY", t, k)))
    return nd.math("MINIMUM", nd.math("ABSOLUTE", s1), nd.math("ABSOLUTE", s2))


def m_plastico(nombre, color, rugos=0.45, suciedad=0.5, escala=30.0, amarilleo=0.0,
               rayones=0.3):
    m, nt, b = nuevo_mat(nombre)
    nd = Nodos(nt)
    co = nd.coord()
    r1 = nd.ruido(co, escala=escala, detalle=4.0)
    r2 = nd.ruido(co, escala=escala * 8.0, detalle=2.0)
    base = nd.mezcla(nd.math("MULTIPLY", nd.mapa(r1.outputs["Fac"], 0.35, 0.7), amarilleo),
                     color, (color[0] * 0.95, color[1] * 0.85, color[2] * 0.55))
    ao = nd.ao(0.01)
    c = nd.mezcla(nd.math("MULTIPLY", nd.math("ADD", nd.math("SUBTRACT", 1.0, ao),
                                              nd.mapa(r1.outputs["Fac"], 0.6, 0.8, 0.0, 0.4)),
                          suciedad), base, (0.08, 0.07, 0.05))
    ray = nd.mapa(r2.outputs["Fac"], 0.68, 0.72)
    rug = nd.mezcla(nd.math("MULTIPLY", ray, rayones), rugos, 0.8, tipo="FLOAT")
    nrm = nd.relieve(nd.math("MULTIPLY", ray, rayones), fuerza=0.2, dist=0.0005)
    salida(nd, b, c, rug, 0.0, nrm)
    return m


def m_ceramica(nombre, color=(0.86, 0.84, 0.78), manchas=0.6, escala=25.0, cafe=False):
    m, nt, b = nuevo_mat(nombre)
    nd = Nodos(nt)
    co = nd.coord()
    r1 = nd.ruido(co, escala=escala, detalle=5.0, distor=0.6)
    r2 = nd.ruido(co, escala=escala * 6.0, detalle=2.0)
    f_man = nd.math("MULTIPLY", nd.mapa(r1.outputs["Fac"], 0.58, 0.66), manchas)
    tono = (0.25, 0.14, 0.06) if cafe else (0.30, 0.26, 0.20)
    c = nd.mezcla(f_man, color, tono)
    ao = nd.ao(0.012)
    c = nd.mezcla(nd.math("MULTIPLY", nd.math("SUBTRACT", 1.0, ao), 0.7), c, (0.08, 0.06, 0.04))
    rug = nd.mezcla(f_man, 0.12, 0.7, tipo="FLOAT")
    nrm = nd.relieve(nd.math("MULTIPLY", r2.outputs["Fac"], 0.2), fuerza=0.1, dist=0.0005)
    salida(nd, b, c, rug, 0.0, nrm)
    return m


def m_papel(nombre, color=(0.80, 0.76, 0.64), manchas=0.5, escala=30.0, rayado=None):
    """Papel/carton viejo. rayado = (eje, paso) dibuja las hojas del canto de un libro."""
    m, nt, b = nuevo_mat(nombre)
    nd = Nodos(nt)
    co = nd.coord()
    r1 = nd.ruido(co, escala=escala, detalle=6.0, distor=0.5)
    r2 = nd.ruido(co, escala=escala * 10.0, detalle=2.0)
    f_man = nd.math("MULTIPLY", nd.mapa(r1.outputs["Fac"], 0.55, 0.7), manchas)
    c = nd.mezcla(f_man, color, (0.45, 0.36, 0.22))
    alto = nd.math("MULTIPLY", r2.outputs["Fac"], 0.2)
    if rayado is not None:
        eje, paso = rayado
        comp = nd.componente(eje)
        hojas = nd.math("SINE", nd.math("MULTIPLY", comp, TAU / paso))
        hojas2 = nd.mapa(hojas, -1.0, 1.0)
        c = nd.mezcla(nd.math("MULTIPLY", nd.math("SUBTRACT", 1.0, hojas2), 0.35), c, (0.35, 0.3, 0.22))
        alto = nd.math("ADD", alto, nd.math("MULTIPLY", hojas2, 0.6))
    ao = nd.ao(0.01)
    c = nd.mezcla(nd.math("MULTIPLY", nd.math("SUBTRACT", 1.0, ao), 0.7), c, (0.06, 0.05, 0.04))
    nrm = nd.relieve(alto, fuerza=0.3, dist=0.0006)
    salida(nd, b, c, 0.85, 0.0, nrm)
    return m


def m_tela(nombre, color=(0.45, 0.40, 0.28), escala=60.0, suciedad=0.6):
    m, nt, b = nuevo_mat(nombre)
    nd = Nodos(nt)
    co = nd.coord()
    trama = nd.n("ShaderNodeTexWave", wave_type="BANDS", bands_direction="X")
    nd.link(co, trama.inputs["Vector"])
    trama.inputs["Scale"].default_value = escala * 3.0
    trama2 = nd.n("ShaderNodeTexWave", wave_type="BANDS", bands_direction="Y")
    nd.link(co, trama2.inputs["Vector"])
    trama2.inputs["Scale"].default_value = escala * 3.0
    tej = nd.math("MULTIPLY", trama.outputs["Fac"], trama2.outputs["Fac"])
    r1 = nd.ruido(co, escala=escala * 0.3, detalle=6.0, distor=0.8)
    c = nd.mezcla(nd.math("MULTIPLY", nd.mapa(r1.outputs["Fac"], 0.45, 0.75), suciedad), color,
                  (0.12, 0.10, 0.06))
    nrm = nd.relieve(tej, fuerza=0.5, dist=0.0008)
    salida(nd, b, c, 0.95, 0.0, nrm)
    return m


def m_cinta(nombre, color=(0.28, 0.28, 0.27), escala=200.0):
    """Cinta de aislar/ducto: tela fina con brillo y mugre."""
    m, nt, b = nuevo_mat(nombre)
    nd = Nodos(nt)
    co = nd.coord()
    r1 = nd.ruido(co, escala=escala, detalle=3.0)
    r2 = nd.ruido(co, escala=escala * 0.15, detalle=5.0)
    c = nd.mezcla(nd.mapa(r2.outputs["Fac"], 0.4, 0.7, 0.0, 0.6), color,
                  (color[0] * 0.55, color[1] * 0.52, color[2] * 0.48))
    nrm = nd.relieve(r1.outputs["Fac"], fuerza=0.25, dist=0.0004)
    salida(nd, b, c, nd.mapa(r2.outputs["Fac"], 0.3, 0.7, 0.45, 0.8), 0.0, nrm)
    return m


def m_vidrio(nombre, tinte=(0.78, 0.84, 0.80), suciedad=0.5, escala=40.0):
    """Vidrio para hornear: el color lleva la mugre; en Unity va transparente."""
    m, nt, b = nuevo_mat(nombre)
    nd = Nodos(nt)
    co = nd.coord()
    r1 = nd.ruido(co, escala=escala, detalle=5.0, distor=0.7)
    f = nd.math("MULTIPLY", nd.mapa(r1.outputs["Fac"], 0.5, 0.75), suciedad)
    c = nd.mezcla(f, tinte, (0.42, 0.40, 0.33))
    rug = nd.mezcla(f, 0.05, 0.6, tipo="FLOAT")
    salida(nd, b, c, rug, 0.0)
    return m


def m_liquido(nombre, color=(0.62, 0.66, 0.52)):
    m, nt, b = nuevo_mat(nombre)
    nd = Nodos(nt)
    r1 = nd.ruido(nd.coord(), escala=30.0, detalle=3.0)
    c = nd.mezcla(nd.mapa(r1.outputs["Fac"], 0.3, 0.7), color, tuple(x * 0.75 for x in color))
    salida(nd, b, c, 0.08, 0.0)
    return m


def m_lente(nombre, grietas=True):
    """Vidrio de la linterna: estrellado, y con emision tibia (se hornea aparte)."""
    m, nt, b = nuevo_mat(nombre)
    nd = Nodos(nt)
    co = nd.coord()
    vor = nd.voronoi(co, escala=70.0, rasgo="DISTANCE_TO_EDGE")
    grieta = nd.mapa(vor.outputs["Distance"], 0.0, 0.03, 1.0, 0.0) if grietas else 0.0
    r1 = nd.ruido(co, escala=120.0, detalle=3.0)
    c = nd.mezcla(grieta, (0.80, 0.82, 0.78), (0.95, 0.95, 0.92))
    c = nd.mezcla(nd.mapa(r1.outputs["Fac"], 0.5, 0.8, 0.0, 0.4), c, (0.35, 0.32, 0.25))
    em = nd.mezcla(grieta, (1.0, 0.93, 0.78), (0.75, 0.68, 0.55))
    nrm = nd.relieve(grieta, fuerza=0.4, dist=0.0005)
    salida(nd, b, c, 0.08, 0.0, nrm, emision=em, fuerza_em=1.0)
    return m


def m_color(nombre, color, rugos=0.6, metal=0.0, ruido=0.15, escala=40.0):
    """Color casi liso con poca variacion (pintura de texto, etiquetas, goma)."""
    m, nt, b = nuevo_mat(nombre)
    nd = Nodos(nt)
    r1 = nd.ruido(nd.coord(), escala=escala, detalle=4.0)
    c = nd.mezcla(nd.math("MULTIPLY", nd.mapa(r1.outputs["Fac"], 0.3, 0.8), ruido), color,
                  (color[0] * 0.5, color[1] * 0.5, color[2] * 0.5))
    salida(nd, b, c, rugos, metal)
    return m


def m_pila(nombre, y0=0.0, y1=0.05):
    """Pila AA vieja: forro verde con una banda blanca al centro (a lo largo de Y)."""
    m, nt, b = nuevo_mat(nombre)
    nd = Nodos(nt)
    y = nd.componente("Y")
    medio, media = (y0 + y1) / 2, (y1 - y0) * 0.13
    dist = nd.math("ABSOLUTE", nd.math("SUBTRACT", y, medio))
    banda = nd.mapa(dist, media + 0.0006, media - 0.0006)
    r1 = nd.ruido(nd.coord(), escala=80.0, detalle=4.0)
    c = nd.mezcla(banda, (0.16, 0.34, 0.13), (0.84, 0.82, 0.72))
    c = nd.mezcla(nd.math("MULTIPLY", nd.mapa(r1.outputs["Fac"], 0.5, 0.75), 0.6), c, (0.25, 0.2, 0.1))
    salida(nd, b, c, 0.4, 0.0)
    return m


def m_ladrillo(nombre, color=(0.50, 0.24, 0.14), escala=30.0):
    """Tabique rojo recocido: manchas de coccion, poros, polvo en las aristas."""
    m, nt, b = nuevo_mat(nombre)
    nd = Nodos(nt)
    co = nd.coord()
    r1 = nd.ruido(co, escala=escala * 0.3, detalle=5.0, distor=0.4)
    r2 = nd.ruido(co, escala=escala * 4.0, detalle=3.0)
    vor = nd.voronoi(co, escala=escala * 2.5)
    c = nd.rampa(r1.outputs["Fac"], [(0.30, (0.24, 0.09, 0.05)), (0.50, color),
                                     (0.68, (0.66, 0.36, 0.22)), (0.85, (0.58, 0.44, 0.34))])
    # vetas de coccion y salitre
    r4 = nd.ruido(co, escala=escala * 1.5, detalle=4.0, distor=1.2)
    c = nd.mezcla(nd.math("MULTIPLY", nd.mapa(r4.outputs["Fac"], 0.60, 0.70), 0.55), c, (0.20, 0.08, 0.05))
    c = nd.mezcla(nd.math("MULTIPLY", nd.mapa(r4.outputs["Fac"], 0.30, 0.22), 0.35), c, (0.70, 0.64, 0.56))
    poro = nd.mapa(vor.outputs["Distance"], 0.0, 0.09, 1.0, 0.0)
    c = nd.mezcla(nd.math("MULTIPLY", poro, 0.75), c, (0.10, 0.04, 0.02))
    c = nd.mezcla(nd.math("MULTIPLY", nd.borde(0.004), 0.2), c, (0.66, 0.50, 0.40))
    ao = nd.ao(0.01)
    c = nd.mezcla(nd.math("MULTIPLY", nd.math("SUBTRACT", 1.0, ao), 0.7), c, (0.08, 0.05, 0.04))
    alto = nd.math("SUBTRACT", nd.math("MULTIPLY", r2.outputs["Fac"], 0.5), nd.math("MULTIPLY", poro, 0.6))
    nrm = nd.relieve(alto, fuerza=0.55, dist=0.002)
    salida(nd, b, c, 0.93, 0.0, nrm)
    return m


def m_piedra(nombre, color=(0.40, 0.39, 0.37), escala=18.0, musgo=0.3, relieve=0.6):
    """Piedra de jardin: motas claras, grietas oscuras, algo de liquen arriba y tierra abajo."""
    m, nt, b = nuevo_mat(nombre)
    nd = Nodos(nt)
    co = nd.coord()
    r1 = nd.ruido(co, escala=escala, detalle=8.0, rugos=0.7, distor=0.3)
    r2 = nd.ruido(co, escala=escala * 6.0, detalle=4.0)
    r3 = nd.ruido(co, escala=escala * 0.6, detalle=3.0)
    c = nd.rampa(r1.outputs["Fac"], [(0.3, tuple(x * 0.6 for x in color)), (0.5, color),
                                     (0.72, tuple(min(1.0, x * 1.35) for x in color))])
    c = nd.mezcla(nd.math("MULTIPLY", nd.mapa(r2.outputs["Fac"], 0.62, 0.66), 0.6), c, (0.66, 0.64, 0.60))
    geo = nd.n("ShaderNodeNewGeometry")
    arriba = nd.mapa(nd.componente("Z", geo.outputs["Normal"]), 0.3, 0.9)
    f_mus = nd.math("MULTIPLY", nd.math("MULTIPLY", arriba, nd.mapa(r3.outputs["Fac"], 0.5, 0.62)), musgo)
    c = nd.mezcla(f_mus, c, (0.22, 0.27, 0.14))
    abajo = nd.math("SUBTRACT", 1.0, nd.altura(0.0, 0.02))
    c = nd.mezcla(nd.math("MULTIPLY", abajo, 0.6), c, (0.16, 0.12, 0.08))
    ao = nd.ao(0.015)
    c = nd.mezcla(nd.math("MULTIPLY", nd.math("SUBTRACT", 1.0, ao), 0.8), c, (0.05, 0.05, 0.04))
    alto = nd.math("ADD", r1.outputs["Fac"], nd.math("MULTIPLY", r2.outputs["Fac"], 0.35))
    nrm = nd.relieve(alto, fuerza=relieve, dist=0.003)
    salida(nd, b, c, 0.92, 0.0, nrm)
    return m


def m_madera(nombre, color=(0.34, 0.20, 0.11), escala=5.0, eje="X", desgaste=0.6, manchas=0.5):
    """Madera barnizada vieja: veta a lo largo de `eje`, aristas gastadas y manchas de agua."""
    m, nt, b = nuevo_mat(nombre)
    nd = Nodos(nt)
    co = nd.coord()
    est = nd.n("ShaderNodeVectorMath", operation="MULTIPLY")
    nd.link(co, est.inputs[0])
    est.inputs[1].default_value = {"X": (0.06, 1.0, 1.0), "Y": (1.0, 0.06, 1.0), "Z": (1.0, 1.0, 0.06)}[eje]
    onda = nd.n("ShaderNodeTexWave", wave_type="BANDS", bands_direction={"X": "Y", "Y": "X", "Z": "X"}[eje])
    nd.link(est.outputs["Vector"], onda.inputs["Vector"])
    onda.inputs["Scale"].default_value = escala
    onda.inputs["Distortion"].default_value = 7.0
    onda.inputs["Detail"].default_value = 4.0
    onda.inputs["Detail Scale"].default_value = 1.5
    veta = onda.outputs["Fac"]
    oscuro = tuple(x * 0.55 for x in color)
    claro = tuple(min(1.0, x * 1.3) for x in color)
    c = nd.rampa(veta, [(0.2, oscuro), (0.55, color), (0.9, claro)])
    r1 = nd.ruido(co, escala=escala * 1.2, detalle=5.0, distor=0.6)
    r2 = nd.ruido(est.outputs["Vector"], escala=escala * 30.0, detalle=2.0)
    # manchas de agua y mugre
    c = nd.mezcla(nd.math("MULTIPLY", nd.mapa(r1.outputs["Fac"], 0.6, 0.72), manchas), c,
                  tuple(x * 0.45 for x in color))
    # aristas gastadas: madera cruda mas clara
    c = nd.mezcla(nd.math("MULTIPLY", nd.borde(0.004), desgaste), c, (0.42, 0.30, 0.19))
    # rayones finos
    ray = nd.mapa(r2.outputs["Fac"], 0.66, 0.70)
    c = nd.mezcla(nd.math("MULTIPLY", ray, 0.30), c, (0.45, 0.33, 0.22))
    ao = nd.ao(0.02)
    c = nd.mezcla(nd.math("MULTIPLY", nd.math("SUBTRACT", 1.0, ao), 0.75), c, (0.04, 0.03, 0.02))
    rug = nd.mezcla(nd.mapa(r1.outputs["Fac"], 0.45, 0.7), 0.42, 0.8, tipo="FLOAT")
    nrm = nd.relieve(nd.math("ADD", nd.math("MULTIPLY", veta, 0.3), ray), fuerza=0.25, dist=0.001)
    salida(nd, b, c, rug, 0.0, nrm)
    return m


def m_corroido(nombre, color=(0.33, 0.32, 0.30), escala=60.0, oxido=0.7, verdin=0.5):
    """Metal muy corroido (casquillos del fusible): oxido y verdin a manchas."""
    m, nt, b = nuevo_mat(nombre)
    nd = Nodos(nt)
    co = nd.coord()
    r1 = nd.ruido(co, escala=escala, detalle=6.0, rugos=0.65, distor=0.4)
    r2 = nd.ruido(co, escala=escala * 1.7, detalle=4.0, distor=0.8)
    r3 = nd.ruido(co, escala=escala * 8.0, detalle=2.0)
    f_ox = nd.mapa(r1.outputs["Fac"], 0.60 - oxido * 0.22, 0.68 - oxido * 0.22)
    f_ver = nd.math("MULTIPLY", nd.mapa(r2.outputs["Fac"], 0.62, 0.69), verdin)
    c_met = nd.mezcla(nd.mapa(r3.outputs["Fac"], 0.3, 0.7), color, tuple(x * 0.7 for x in color))
    c_ox = nd.rampa(r3.outputs["Fac"], [(0.3, (0.20, 0.08, 0.03)), (0.7, (0.46, 0.21, 0.07))])
    c = nd.mezcla(f_ox, c_met, c_ox)
    c_ver = nd.rampa(r3.outputs["Fac"], [(0.3, (0.13, 0.29, 0.23)), (0.7, (0.30, 0.50, 0.40))])
    c = nd.mezcla(f_ver, c, c_ver)
    ao = nd.ao(0.008)
    c = nd.mezcla(nd.math("MULTIPLY", nd.math("SUBTRACT", 1.0, ao), 0.8), c, (0.04, 0.035, 0.03))
    f_corr = nd.math("MAXIMUM", f_ox, f_ver)
    rug = nd.mezcla(f_corr, 0.35, 0.9, tipo="FLOAT")
    met = nd.mezcla(f_corr, 1.0, 0.0, tipo="FLOAT")
    nrm = nd.relieve(nd.math("MULTIPLY", f_corr, r3.outputs["Fac"]), fuerza=0.5, dist=0.001)
    salida(nd, b, c, rug, met, nrm)
    return m


def m_emisor(nombre, color=(0.95, 0.86, 0.62), luz=(1.0, 0.72, 0.36)):
    """Caratula iluminada (vumetros, piloto): se hornea con emision, en Unity se enciende."""
    m, nt, b = nuevo_mat(nombre)
    nd = Nodos(nt)
    r1 = nd.ruido(nd.coord(), escala=90.0, detalle=3.0)
    c = nd.mezcla(nd.mapa(r1.outputs["Fac"], 0.5, 0.8, 0.0, 0.35), color, (0.55, 0.45, 0.30))
    em = nd.mezcla(nd.mapa(r1.outputs["Fac"], 0.5, 0.8, 0.0, 0.35), luz, tuple(x * 0.7 for x in luz))
    salida(nd, b, c, 0.3, 0.0, None, emision=em, fuerza_em=1.0)
    return m


def m_piel(nombre, color=(0.66, 0.46, 0.35), poros=900.0, mugre=0.45):
    """Piel del personaje: poro fino, venas/sombras suaves y mugre de andar a oscuras."""
    m, nt, b = nuevo_mat(nombre)
    nd = Nodos(nt)
    co = nd.coord()
    poro = nd.ruido(co, escala=poros, detalle=2.0, rugos=0.6)
    manto = nd.ruido(co, escala=18.0, detalle=5.0, distor=0.4)
    c = nd.rampa(manto.outputs["Fac"], [(0.35, tuple(x * 0.80 for x in color)), (0.5, color),
                                        (0.68, tuple(min(1.0, x * 1.12) for x in color))])
    # nudillos y pliegues: lo que sobresale se pone rojizo, lo hundido se ensucia
    ao = nd.ao(0.012)
    c = nd.mezcla(nd.math("MULTIPLY", nd.math("SUBTRACT", 1.0, ao), mugre), c, (0.22, 0.16, 0.12))
    c = nd.mezcla(nd.math("MULTIPLY", nd.borde(0.002), 0.14), c, (0.70, 0.40, 0.34))
    alto = nd.math("ADD", nd.math("MULTIPLY", poro.outputs["Fac"], 0.7), manto.outputs["Fac"])
    nrm = nd.relieve(alto, fuerza=0.22, dist=0.0006)
    salida(nd, b, c, nd.mapa(poro.outputs["Fac"], 0.4, 0.6, 0.45, 0.62), 0.0, nrm)
    return m


def m_cuero(nombre, color=(0.13, 0.10, 0.08), escala=55.0, raspones=0.6):
    """Cuero de bota: grano de celdas, raspones claros en las aristas y polvo abajo."""
    m, nt, b = nuevo_mat(nombre)
    nd = Nodos(nt)
    co = nd.coord()
    grano = nd.voronoi(co, escala=escala * 6.0, rasgo="DISTANCE_TO_EDGE")
    arrugas = nd.ruido(co, escala=escala * 0.5, detalle=6.0, distor=0.6)
    c = nd.rampa(arrugas.outputs["Fac"], [(0.35, tuple(x * 0.7 for x in color)), (0.5, color),
                                          (0.7, tuple(min(1.0, x * 1.5) for x in color))])
    c = nd.mezcla(nd.math("MULTIPLY", nd.borde(0.005), raspones), c, (0.46, 0.38, 0.30))
    c = nd.mezcla(nd.math("MULTIPLY", nd.math("SUBTRACT", 1.0, nd.altura(0.0, 0.06)), 0.55), c,
                  (0.32, 0.29, 0.24))
    alto = nd.math("ADD", nd.math("MULTIPLY", grano.outputs["Distance"], 0.6), arrugas.outputs["Fac"])
    nrm = nd.relieve(alto, fuerza=0.45, dist=0.0015)
    salida(nd, b, c, nd.mapa(arrugas.outputs["Fac"], 0.35, 0.7, 0.72, 0.48), 0.0, nrm)
    return m


def m_carne(nombre, color=(0.60, 0.52, 0.50), pliegue=(0.19, 0.11, 0.11), vena=(0.38, 0.13, 0.17),
            claro=(0.78, 0.72, 0.69), escala=5.0, venas=0.75, humedad=0.35):
    """Piel de criatura (colores medidos de la hoja de referencia del monstruo): gris rosado
    muy pálido, pliegues rojizos, venas moradas y hueso que se transparenta en las aristas."""
    m, nt, b = nuevo_mat(nombre)
    nd = Nodos(nt)
    co = nd.coord()
    manto = nd.ruido(co, escala=escala, detalle=6.0, distor=0.6)
    c = nd.rampa(manto.outputs["Fac"], [(0.30, tuple(x * 0.86 for x in color)), (0.52, color),
                                        (0.74, tuple((a + b2) * 0.5 for a, b2 in zip(color, claro)))])
    # red de venas: bordes finos de voronoi, solo donde el ruido lo permite
    vor = nd.voronoi(co, escala=escala * 5.0, rasgo="DISTANCE_TO_EDGE")
    red = nd.mapa(vor.outputs["Distance"], 0.0, 0.012, 1.0, 0.0)
    donde = nd.mapa(nd.ruido(co, escala=escala * 1.3, detalle=3.0).outputs["Fac"], 0.46, 0.62)
    v = nd.math("MULTIPLY", nd.math("MULTIPLY", red, donde), venas)
    c = nd.mezcla(v, c, vena)
    # capilares: ruido fino estirado
    cap = nd.mapa(nd.ruido(co, escala=escala * 22.0, detalle=4.0, distor=2.5).outputs["Fac"], 0.6, 0.7)
    c = nd.mezcla(nd.math("MULTIPLY", cap, 0.25), c, vena)
    # cavidades hundidas y rojizas, aristas (hueso) claras
    ao = nd.ao(0.035)
    c = nd.mezcla(nd.math("MULTIPLY", nd.math("SUBTRACT", 1.0, ao), 0.9), c, pliegue)
    # curvatura (solo Cycles): lo hundido se oscurece y lo saliente se aclara. Al hornear de
    # la malla alta, cada estría del músculo queda marcada como en un esculpido
    geo = nd.n("ShaderNodeNewGeometry")
    cav = nd.mapa(geo.outputs["Pointiness"], 0.45, 0.55)
    c = nd.mezcla(nd.math("MULTIPLY", nd.math("SUBTRACT", 1.0, cav), 0.75), c, pliegue)
    c = nd.mezcla(nd.math("MULTIPLY", cav, 0.25), c, claro)
    c = nd.mezcla(nd.math("MULTIPLY", nd.borde(0.008), 0.18), c, claro)
    # relieve: poros, arrugas y venas levantadas
    poros = nd.ruido(co, escala=escala * 70.0, detalle=2.0)
    arr = nd.ruido(co, escala=escala * 9.0, detalle=8.0, distor=1.4)
    alto = nd.math("ADD", nd.math("MULTIPLY", poros.outputs["Fac"], 0.25),
                   nd.math("ADD", nd.math("MULTIPLY", arr.outputs["Fac"], 0.6), nd.math("MULTIPLY", v, 0.5)))
    nrm = nd.relieve(alto, fuerza=0.38, dist=0.0015)
    rug = nd.mapa(nd.ruido(co, escala=escala * 3.0, detalle=3.0).outputs["Fac"], 0.4, 0.65,
                  0.62 - humedad * 0.4, 0.62)
    salida(nd, b, c, rug, 0.0, nrm)
    return m


def _estirado(nd, co, x, y, z):
    """Coordenadas escaladas distinto por eje (para chorros que bajan: z corto)."""
    n = nd.n("ShaderNodeVectorMath", operation="MULTIPLY")
    nd.link(co, n.inputs[0])
    n.inputs[1].default_value = (x, y, z)
    return n.outputs["Vector"]


def m_carne_sangre(nombre, base=(0.050, 0.009, 0.006), oscuro=(0.010, 0.0022, 0.0016),
                   claro=(0.24, 0.050, 0.020), sangre=(0.11, 0.004, 0.003), costra=(0.020, 0.006, 0.004),
                   piel=(0.30, 0.21, 0.18), escala=5.0, jirones=0.30, chorros=1.0, venas=0.6, focos=(),
                   huesos=()):
    """Carne viva empapada de sangre (la segunda hoja del monstruo): casi negra en lo hondo,
    las crestas de las fibras rojo anaranjado (donde brilla mojado), sangre oscura y brillante
    que escurre hacia abajo en chorros, costras secas y jirones de la piel pálida de antes.

    Las fibras vienen de la geometría (criatura.fibras en la malla alta). Su curvatura va
    medida en dos atributos de la malla (criatura.curvatura): "curv_f" (cada fibra) y
    "curv_g" (los surcos entre músculos). Sin ellos (malla baja) todo queda como surco."""
    m, nt, b = nuevo_mat(nombre)
    nd = Nodos(nt)
    co = nd.coord()
    manto = nd.ruido(co, escala=escala, detalle=6.0, distor=0.8)
    c = nd.rampa(manto.outputs["Fac"], [(0.30, tuple(x * 0.60 for x in base)), (0.50, base),
                                        (0.72, tuple(min(1.0, x * 1.5) for x in base))])
    # fibras: cresta rojo anaranjado, surco negro; y los surcos grandes entre músculos
    fina = nd.n("ShaderNodeAttribute", attribute_name="curv_f", attribute_type="GEOMETRY").outputs["Fac"]
    gruesa = nd.n("ShaderNodeAttribute", attribute_name="curv_g", attribute_type="GEOMETRY").outputs["Fac"]
    cresta = nd.mapa(fina, 0.60, 0.88)
    surco = nd.mapa(fina, 0.47, 0.25)
    grande = nd.mapa(gruesa, 0.46, 0.20)
    c = nd.mezcla(nd.math("MULTIPLY", cresta, 0.95), c, claro)
    c = nd.mezcla(nd.math("MULTIPLY", surco, 0.85), c, oscuro)
    c = nd.mezcla(nd.math("MULTIPLY", grande, 0.95), c, (0.006, 0.0014, 0.001))
    ao = nd.ao(0.03)
    hueco = nd.math("SUBTRACT", 1.0, ao)
    c = nd.mezcla(nd.math("MULTIPLY", hueco, 0.92), c, (0.007, 0.0018, 0.0012))
    # venas moradas bajo la carne
    vor = nd.voronoi(co, escala=escala * 6.0, rasgo="DISTANCE_TO_EDGE")
    red = nd.mapa(vor.outputs["Distance"], 0.0, 0.010, 1.0, 0.0)
    c = nd.mezcla(nd.math("MULTIPLY", red, venas), c, (0.040, 0.010, 0.028))
    # jirones de la piel pálida (con el borde oscuro, desgarrado)
    jir = nd.ruido(co, escala=escala * 1.7, detalle=6.0, distor=1.4).outputs["Fac"]
    resto = nd.math("MULTIPLY", nd.mapa(jir, 0.635, 0.665), jirones)
    borde_j = nd.math("MULTIPLY", nd.mapa(jir, 0.600, 0.635), nd.mapa(jir, 0.690, 0.650))
    c = nd.mezcla(nd.math("MULTIPLY", borde_j, 0.8 * jirones), c, oscuro)
    c = nd.mezcla(resto, c, piel)
    # costras secas (manchones mates)
    cos_ = nd.mapa(nd.ruido(co, escala=escala * 2.2, detalle=5.0, distor=0.5).outputs["Fac"], 0.56, 0.63)
    c = nd.mezcla(nd.math("MULTIPLY", cos_, 0.85), c, costra)
    # sangre fresca: charcos y chorros que bajan (ruido estirado en Z)
    charco = nd.mapa(nd.ruido(co, escala=escala * 0.8, detalle=4.0).outputs["Fac"], 0.56, 0.64)
    tira = nd.ruido(_estirado(nd, co, 1.0, 1.0, 0.07), escala=escala * 9.0, detalle=3.0, distor=0.3)
    chorro = nd.mapa(tira.outputs["Fac"], 0.60, 0.67)
    zona = nd.mapa(nd.ruido(co, escala=escala * 0.6, detalle=2.0).outputs["Fac"], 0.42, 0.58)
    fresca = nd.math("MAXIMUM", charco, nd.math("MULTIPLY", nd.math("MULTIPLY", chorro, zona), chorros),
                     clamp=True)
    # focos: donde muerde y desgarra (boca, garras) la sangre es más y escurre por debajo
    for centro, radio in focos:
        dist = nd.n("ShaderNodeVectorMath", operation="DISTANCE")
        nd.link(co, dist.inputs[0])
        dist.inputs[1].default_value = centro
        cerca = nd.mapa(sock(dist, "Value", True), radio, radio * 0.35)
        bajo = _estirado(nd, co, 1.0, 1.0, 0.25)
        tiras = nd.mapa(nd.ruido(bajo, escala=escala * 7.0, detalle=3.0).outputs["Fac"], 0.50, 0.60)
        fresca = nd.math("MAXIMUM", fresca, nd.math("MULTIPLY", cerca, nd.math("ADD", 0.45, tiras)), clamp=True)
    # hueso asomando (cráneo, pómulos): parches pálidos con grietas oscuras
    expuesto = None
    for centro, radio in huesos:
        dist = nd.n("ShaderNodeVectorMath", operation="DISTANCE")
        nd.link(co, dist.inputs[0])
        dist.inputs[1].default_value = centro
        cerca = nd.mapa(sock(dist, "Value", True), radio, radio * 0.45)
        parche = nd.mapa(nd.ruido(co, escala=escala * 4.0, detalle=5.0, distor=0.6).outputs["Fac"], 0.44, 0.52)
        e = nd.math("MULTIPLY", cerca, parche)
        expuesto = e if expuesto is None else nd.math("MAXIMUM", expuesto, e)
    if expuesto is not None:
        grieta = nd.mapa(nd.voronoi(co, escala=escala * 14.0, rasgo="DISTANCE_TO_EDGE").outputs["Distance"],
                         0.0, 0.03, 1.0, 0.0)
        c = nd.mezcla(nd.math("MULTIPLY", expuesto, 0.92), c, (0.36, 0.28, 0.20))
        c = nd.mezcla(nd.math("MULTIPLY", nd.math("MULTIPLY", expuesto, grieta), 0.8), c, (0.03, 0.01, 0.007))
    c = nd.mezcla(nd.math("MULTIPLY", fresca, 0.95), c, sangre)
    # relieve: la costra levanta, la sangre fresca alisa
    fino = nd.ruido(co, escala=escala * 60.0, detalle=2.0)
    arr = nd.ruido(co, escala=escala * 9.0, detalle=8.0, distor=1.4)
    alto = nd.math("ADD", nd.math("MULTIPLY", fino.outputs["Fac"], 0.25),
                   nd.math("ADD", nd.math("MULTIPLY", arr.outputs["Fac"], 0.5), nd.math("MULTIPLY", cos_, 0.6)))
    alto = nd.math("MULTIPLY", alto, nd.math("SUBTRACT", 1.0, nd.math("MULTIPLY", fresca, 0.8)))
    nrm = nd.relieve(alto, fuerza=0.40, dist=0.0015)
    # rugosidad: mojado (carne y sangre) brilla; costra y piel muerta, mate
    # (con todo brillando parecía barnizado: el brillo queda en crestas y sangre fresca)
    rug = nd.mapa(cresta, 0.0, 1.0, 0.58, 0.38)
    rug = nd.mezcla(fresca, rug, 0.16, tipo="FLOAT")
    rug = nd.mezcla(cos_, rug, 0.88, tipo="FLOAT")
    rug = nd.mezcla(resto, rug, 0.66, tipo="FLOAT")
    rug = nd.mezcla(nd.math("MULTIPLY", hueco, 0.7), rug, 0.85, tipo="FLOAT")
    salida(nd, b, c, rug, 0.0, nrm)
    return m


def m_hueso_sangre(nombre, color=(0.42, 0.33, 0.22), raiz=(0.07, 0.012, 0.008), punta=(0.10, 0.02, 0.012)):
    """Garra / diente: hueso amarillento con vetas, la raíz metida en carne y sangre seca en
    la punta (lo que ya desgarró)."""
    m, nt, b = nuevo_mat(nombre)
    nd = Nodos(nt)
    co = nd.coord()
    veta = nd.ruido(co, escala=120.0, detalle=4.0, distor=3.0)
    c = nd.rampa(veta.outputs["Fac"], [(0.35, tuple(x * 0.65 for x in color)), (0.55, color),
                                       (0.75, tuple(min(1, x * 1.15) for x in color))])
    ao = nd.ao(0.02)
    c = nd.mezcla(nd.math("MULTIPLY", nd.math("SUBTRACT", 1.0, ao), 0.95), c, raiz)
    mancha = nd.mapa(nd.ruido(co, escala=35.0, detalle=4.0).outputs["Fac"], 0.52, 0.64)
    c = nd.mezcla(nd.math("MULTIPLY", mancha, 0.8), c, punta)
    nrm = nd.relieve(veta.outputs["Fac"], fuerza=0.2, dist=0.0008)
    salida(nd, b, c, nd.mapa(mancha, 0.0, 1.0, 0.45, 0.15), 0.0, nrm)
    return m


def materiales_monstruo():
    """Los seis materiales del monstruo, en el orden de sus huecos (carne, garra, diente,
    oreja y alas, boca, ojo). Versión "con sangre" (ronda 5: el blanco no daba miedo)."""
    # focos de sangre en la pose de reposo: la boca y lo que escurre al pecho, las garras de
    # las manos y las de los pies
    focos = [((0.0, -0.575, 1.575), 0.11), ((0.0, -0.46, 1.36), 0.13),
             ((-0.653, -0.84, 0.30), 0.16), ((0.653, -0.84, 0.30), 0.16),
             ((-0.30, -0.08, 0.06), 0.13), ((0.30, -0.08, 0.06), 0.13)]
    craneo = [((0.0, -0.47, 1.745), 0.11), ((0.0, -0.575, 1.665), 0.06),
              ((-0.06, -0.575, 1.61), 0.045), ((0.06, -0.575, 1.61), 0.045)]
    carne = m_carne_sangre("Mat_Mon_Carne", focos=focos, huesos=craneo)
    garra = m_hueso_sangre("Mat_Mon_Garra")
    diente = m_hueso_sangre("Mat_Mon_Diente", color=(0.50, 0.42, 0.30), punta=(0.14, 0.020, 0.014))
    oreja = m_carne_sangre("Mat_Mon_Oreja", base=(0.070, 0.015, 0.012), claro=(0.22, 0.05, 0.034),
                           jirones=0.12, chorros=0.35, venas=1.0)
    boca = m_color("Mat_Mon_Boca", (0.030, 0.004, 0.004), rugos=0.12, ruido=0.3, escala=60.0)
    ojo = m_color("Mat_Mon_Ojo", (0.24, 0.18, 0.08), rugos=0.05, ruido=0.25, escala=60.0)
    return [carne, garra, diente, oreja, boca, ojo]


def m_garra(nombre, color=(0.62, 0.56, 0.50), punta=(0.20, 0.16, 0.13)):
    """Garra / espina / diente viejo: marfil sucio con vetas y la raíz oscura."""
    m, nt, b = nuevo_mat(nombre)
    nd = Nodos(nt)
    co = nd.coord()
    veta = nd.ruido(co, escala=120.0, detalle=4.0, distor=3.0)
    c = nd.rampa(veta.outputs["Fac"], [(0.35, tuple(x * 0.72 for x in color)), (0.55, color),
                                       (0.75, tuple(min(1, x * 1.12) for x in color))])
    ao = nd.ao(0.02)
    c = nd.mezcla(nd.math("MULTIPLY", nd.math("SUBTRACT", 1.0, ao), 0.9), c, punta)
    nrm = nd.relieve(veta.outputs["Fac"], fuerza=0.2, dist=0.0008)
    salida(nd, b, c, 0.38, 0.0, nrm)
    return m


# ============================================================== horneado y export

# Level_01 apaga los reflejos de entorno a proposito (el cielo por defecto volvia dorado
# todo lo brillante). Sin reflejos, un metal puro en URP se ve negro: el laton de la llave
# y el acero de la linterna se recortan a medio metal para que su color se lea con las
# lamparas y con la linterna.
METAL_MAX = 0.5


def hornear(plan, emision=(), samples=32):
    """plan = [(pieza, tam), ...]. Cada pieza se hornea sola en el origen."""
    import time
    bakelib.setup(samples=samples)
    os.makedirs(OUT_BAKE, exist_ok=True)
    t0 = time.time()
    for nombre, tam in plan:
        ob = bpy.data.objects[nombre]
        antes = tuple(ob.location)
        ob.location = (0.0, 0.0, 0.0)
        for o in bpy.data.objects:
            o.hide_render = o is not ob
        try:
            bakelib.bake_piece(ob, OUT_BAKE, size=tam, emision=nombre in emision, metal_max=METAL_MAX)
        finally:
            ob.location = antes
        print(f"  horneada {nombre} ({tam}) {time.time() - t0:.0f} s")
    for o in bpy.data.objects:
        o.hide_render = False


def exportar(nombres):
    """Un FBX por pieza, con UN material (el horneado), como las aulas."""
    os.makedirs(OUT_FBX, exist_ok=True)
    mh = bpy.data.materials.get("Mat_Horneado") or bpy.data.materials.new("Mat_Horneado")
    for nombre in nombres:
        ob = bpy.data.objects[nombre]
        tmp = ob.copy()
        tmp.data = ob.data.copy()
        bpy.context.scene.collection.objects.link(tmp)
        tmp.location = (0.0, 0.0, 0.0)
        tmp.data.materials.clear()
        tmp.data.materials.append(mh)
        bakelib.solo(tmp)
        bpy.ops.export_scene.fbx(
            filepath=os.path.join(OUT_FBX, "SM_" + nombre[3:] + ".fbx"),
            use_selection=True, object_types={"MESH"},
            apply_scale_options="FBX_SCALE_NONE", bake_space_transform=False,
            mesh_smooth_type="FACE", use_tspace=True, use_mesh_modifiers=True,
            add_leaf_bones=False, bake_anim=False, path_mode="STRIP")
        me = tmp.data
        bpy.data.objects.remove(tmp, do_unlink=True)
        bpy.data.meshes.remove(me)
        print("  exportada", nombre)


def resumen(ob):
    me = ob.data
    tris = sum(len(p.vertices) - 2 for p in me.polygons)
    xs = [v.co.x for v in me.vertices]; ys = [v.co.y for v in me.vertices]; zs = [v.co.z for v in me.vertices]
    return (f"{ob.name}: {tris} tris | {max(xs)-min(xs):.3f} x {max(ys)-min(ys):.3f} x "
            f"{max(zs)-min(zs):.3f} m | z {min(zs):.3f}..{max(zs):.3f}")
