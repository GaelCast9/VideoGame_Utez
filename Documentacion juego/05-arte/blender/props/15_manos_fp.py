import bpy, bmesh, sys, importlib, math, os, random, json
from mathutils import Vector, Matrix, noise
p = r"C:\Users\oscar\Documents\Documentacion juego\05-arte\blender\props"
if p not in sys.path: sys.path.insert(0, p)
import proplib; importlib.reload(proplib)
from proplib import *
import criatura; importlib.reload(criatura)
from criatura import *
import manos; importlib.reload(manos)
import numpy as np

# Las manos de primera persona (las que se ven siempre), del personaje de la hoja:
#   · mano de verdad (manos.py): falanges medidas, nudillos, uñas, tendones, arrugas;
#     piel morena y sucia (tono medido en la hoja),
#   · la manga granate de la sudadera con el puño de resorte deshilachado.
#
# Mismo arreglo que las del primer intento (10_personaje.py), para que el Player las use igual:
#   BK_ManoDer / BK_ManoIzq, origen en la MUÑECA, dedos hacia -Y (adelante), antebrazo hacia
#   atrás y abajo.
#   · derecha: agarra lo del acceso rápido; el eje del agarre va VERTICAL (la lata parada),
#   · izquierda: empuña la linterna como antorcha; el eje del agarre va hacia ADELANTE.
# El agarre (punto y eje del cilindro que abrazan) queda en manos_fp_agarre.json: con eso
# Dev_SetupPersonajeUTEZ pone cada mano donde de verdad sujeta la linterna o el objeto.
proplib.ARCHIVO = os.path.join(proplib.RAIZ, "TN_UTEZ_Personajes.blend")
abrir()
R = math.radians
V = lambda x, y, z: Vector((x, y, z))
random.seed(5)

for n in [o.name for o in bpy.data.objects if o.name.startswith(("BK_ManoDer", "BK_ManoIzq"))]:
    bpy.data.objects.remove(bpy.data.objects[n], do_unlink=True)


# ============================================================== materiales
def m_piel_mano(nombre, dorso_c=(0.172, 0.096, 0.064), palma_c=(0.200, 0.114, 0.084)):
    """Piel de la mano de cerca (tono medido en la hoja). Lo que la separa de "madera":
      · dorso y palma de distinto color (la palma más clara y rosada), según el atributo
        "dorso" de la malla,
      · nudillos y yemas rojizos, pliegues oscuros de mugre (la curvatura de verdad:
        atributos "curv_f" y "curv_g"),
      · venas azuladas apenas, poro, manchas de tono y tizne a manchones,
      · el brillo cambia: más en nudillos y palma, mate donde hay mugre."""
    m, nt, b = nuevo_mat(nombre)
    nd = Nodos(nt)
    co = nd.coord()
    atr = lambda n: nd.n("ShaderNodeAttribute", attribute_name=n, attribute_type="GEOMETRY").outputs["Fac"]
    dorso = nd.mapa(atr("dorso"), 0.35, 0.65)
    fina, gruesa = atr("curv_f"), atr("curv_g")
    manto = nd.ruido(co, escala=26.0, detalle=5.0, distor=0.3)
    oscuro = nd.mezcla(dorso, tuple(x * 0.82 for x in palma_c), tuple(x * 0.82 for x in dorso_c))
    claro = nd.mezcla(dorso, tuple(x * 1.12 for x in palma_c), tuple(x * 1.12 for x in dorso_c))
    c = nd.mezcla(nd.mapa(manto.outputs["Fac"], 0.3, 0.7), oscuro, claro)
    # nudillos, yemas y la piel tirante de los dedos: rojizos
    saliente = nd.mapa(gruesa, 0.56, 0.85)
    c = nd.mezcla(nd.math("MULTIPLY", saliente, 0.55), c, (0.23, 0.085, 0.065))
    # manchas de tono (frío, raspones) sueltas
    rojo = nd.mapa(nd.ruido(co, escala=18.0, detalle=3.0).outputs["Fac"], 0.56, 0.72)
    c = nd.mezcla(nd.math("MULTIPLY", rojo, 0.30), c, (0.20, 0.075, 0.058))
    # venas del dorso: tono azulado muy leve donde el ruido estirado lo dice (solo dorso)
    vena = nd.mapa(nd.ruido(co, escala=60.0, detalle=2.0, distor=2.0).outputs["Fac"], 0.60, 0.66)
    c = nd.mezcla(nd.math("MULTIPLY", nd.math("MULTIPLY", vena, dorso), 0.22), c, (0.07, 0.07, 0.10))
    # mugre: en cada pliegue (curvatura fina hundida y oclusión) y a manchones; tizne en yemas
    surco = nd.mapa(fina, 0.44, 0.20)
    ao = nd.ao(0.004)
    hueco = nd.math("MAXIMUM", surco, nd.math("SUBTRACT", 1.0, ao))
    # (ronda 5: tan sucia como la mano de la referencia del usuario: pliegues negros, manchones
    #  de tierra, polvo seco encima del dorso y motas)
    c = nd.mezcla(nd.math("MULTIPLY", hueco, 0.95), c, (0.020, 0.015, 0.012))
    mancha = nd.ruido(co, escala=11.0, detalle=6.0, distor=0.5)
    sucio = nd.mapa(mancha.outputs["Fac"], 0.46, 0.70)
    c = nd.mezcla(nd.math("MULTIPLY", sucio, 0.72), c, (0.050, 0.041, 0.032))
    polvo = nd.mapa(nd.ruido(co, escala=30.0, detalle=4.0, distor=0.8).outputs["Fac"], 0.48, 0.66)
    c = nd.mezcla(nd.math("MULTIPLY", nd.math("MULTIPLY", polvo, dorso), 0.35), c, (0.105, 0.092, 0.080))
    motas = nd.mapa(nd.voronoi(co, escala=260.0).outputs["Distance"], 0.10, 0.03)
    c = nd.mezcla(nd.math("MULTIPLY", motas, 0.40), c, (0.035, 0.028, 0.022))
    tizne = nd.math("MULTIPLY", nd.math("SUBTRACT", 1.0, dorso),
                    nd.mapa(nd.ruido(co, escala=45.0, detalle=3.0).outputs["Fac"], 0.50, 0.66))
    c = nd.mezcla(nd.math("MULTIPLY", tizne, 0.60), c, (0.045, 0.040, 0.036))
    # relieve fino: poro y arrugas (más marcado: la piel curtida de la referencia)
    poro = nd.voronoi(co, escala=1600.0)
    arrugas = nd.ruido(co, escala=300.0, detalle=2.0)
    alto = nd.math("ADD", nd.math("MULTIPLY", poro.outputs["Distance"], 0.8),
                   nd.math("MULTIPLY", arrugas.outputs["Fac"], 0.7))
    nrm = nd.relieve(alto, fuerza=0.32, dist=0.0003)
    rug = nd.mapa(saliente, 0.0, 1.0, 0.68, 0.55)
    rug = nd.mezcla(nd.math("SUBTRACT", 1.0, dorso), rug, 0.58, tipo="FLOAT")
    rug = nd.mezcla(nd.math("MAXIMUM", sucio, hueco), rug, 0.86, tipo="FLOAT")
    salida(nd, b, c, rug, 0.0, nrm)
    return m


def m_una(nombre):
    """Uña: más pálida que la piel, con mugre metida en el borde."""
    m, nt, b = nuevo_mat(nombre)
    nd = Nodos(nt)
    co = nd.coord()
    # lisa y con brillo (con ruido fino parecía esponja); la mugre, solo en el borde (oclusión)
    vetas = nd.ruido(co, escala=140.0, detalle=2.0)
    c = nd.rampa(vetas.outputs["Fac"], [(0.3, (0.17, 0.110, 0.090)), (0.7, (0.21, 0.140, 0.115))])
    ao = nd.ao(0.003)
    c = nd.mezcla(nd.math("MULTIPLY", nd.math("SUBTRACT", 1.0, ao), 1.0), c, (0.020, 0.015, 0.012))
    # tierra en la uña, a manchones
    c = nd.mezcla(nd.math("MULTIPLY", nd.mapa(nd.ruido(co, escala=90.0, detalle=3.0).outputs["Fac"], 0.50, 0.66), 0.55),
                  c, (0.050, 0.040, 0.032))
    salida(nd, b, c, 0.28, 0.0, nd.relieve(vetas.outputs["Fac"], fuerza=0.02, dist=0.0002))
    return m


def m_felpa(nombre, color=(0.045, 0.016, 0.018)):
    """La sudadera granate de la hoja: felpa con bolitas, gastada en los bordes y sucia."""
    m, nt, b = nuevo_mat(nombre)
    nd = Nodos(nt)
    co = nd.coord()
    var = nd.ruido(co, escala=34.0, detalle=4.0)
    c = nd.rampa(var.outputs["Fac"], [(0.3, tuple(x * 0.75 for x in color)), (0.5, color),
                                      (0.72, tuple(x * 1.25 for x in color))])
    # gastado: más claro y rosáceo (la hoja lo tiene en codos y bordes)
    gasto = nd.mapa(nd.ruido(co, escala=8.0, detalle=4.0, distor=0.4).outputs["Fac"], 0.60, 0.76)
    c = nd.mezcla(nd.math("MULTIPLY", gasto, 0.55), c, (0.105, 0.058, 0.058))
    c = nd.mezcla(nd.math("MULTIPLY", nd.borde(0.004), 0.35), c, (0.12, 0.07, 0.07))
    # bolitas de pelusa
    bolas = nd.voronoi(co, escala=700.0)
    punto = nd.mapa(bolas.outputs["Distance"], 0.16, 0.05)
    c = nd.mezcla(nd.math("MULTIPLY", punto, 0.35), c, (0.10, 0.06, 0.062))
    # mugre y polvo en los pliegues
    ao = nd.ao(0.012)
    c = nd.mezcla(nd.math("MULTIPLY", nd.math("SUBTRACT", 1.0, ao), 0.8), c, (0.018, 0.012, 0.011))
    mugre = nd.mapa(nd.ruido(co, escala=14.0, detalle=6.0).outputs["Fac"], 0.58, 0.78)
    c = nd.mezcla(nd.math("MULTIPLY", mugre, 0.55), c, (0.040, 0.032, 0.026))
    fibra = nd.ruido(co, escala=900.0, detalle=2.0)
    alto = nd.math("ADD", nd.math("MULTIPLY", fibra.outputs["Fac"], 0.6), nd.math("MULTIPLY", punto, 0.5))
    salida(nd, b, c, 0.96, 0.0, nd.relieve(alto, fuerza=0.35, dist=0.0006))
    return m


PIEL = m_piel_mano("Mat_Mano_Piel")
UNA = m_una("Mat_Mano_Una")
FELPA = m_felpa("Mat_Mano_Felpa")
MATS = [PIEL.name, UNA.name, FELPA.name]
MP, MU, MF = 0, 1, 2


# ============================================================== una mano de primera persona
def columnas(x, y, z):
    return Matrix((tuple(x), tuple(y), tuple(z))).transposed()


E = manos.ESPEJO_X
# La izquierda empuña la linterna como antorcha: la linterna corre por el puño hacia adelante
# (lado del índice al frente); la mano apunta hacia arriba, un poco inclinada al frente, y el
# antebrazo baja hacia atrás. Ronda 5 (la referencia del usuario): la linterna va en la DERECHA
# con ese mismo agarre, así que la derecha es el espejo exacto de la izquierda.
M_IZQ = Matrix.Rotation(R(15), 3, "X") @ columnas(V(0, 1, 0), V(0, 0, -1), V(-1, 0, 0))
ANTEBRAZO_IZQ = V(0.18, 0.52, -0.83).normalized()
M_DER = E @ M_IZQ @ E
ANTEBRAZO_DER = E @ ANTEBRAZO_IZQ


def mano_fp(lado):
    """La mano (por partes, con sus huesos) en el marco de primera persona, empuñando la
    linterna. Devuelve la malla fundida, las fuentes para los pesos, los huesos, la matriz del
    marco y la dirección del antebrazo."""
    pose = manos.POSE_LINTERNA
    M, antebrazo = (M_DER, ANTEBRAZO_DER) if lado == "R" else (M_IZQ, ANTEBRAZO_IZQ)
    partes, huesos, unas, pli = manos.mano_por_partes(pose, lado, MP, MU, carpo=False)
    huesos, unas, pli = manos.colocar_partes(partes, huesos, unas, pli, M)
    # la muñeca sale de la palma con su misma sección y se dobla hacia el antebrazo (queda
    # metida en el puño de la manga)
    bw = bmesh.new()
    muneca(bw, M, antebrazo, MP)
    fuentes = [(malla_de_bm("mano_" + n, bm), [n]) for n, bm in partes.items()]
    fuentes.append((malla_de_bm("muneca", bw), ["Mano", "Antebrazo"]))
    # vóxel de 0.7 mm: con 0.9 las arrugas de los nudillos se borraban
    me = fundir("man_" + lado, [f for f, _ in fuentes], voxel=0.0007, suave=8, factor=0.5)
    manos.terminar(me, unas, pli, mi_una=MU)
    # lo que el material necesita saber de la forma: curvatura fina (arrugas, nudillos) y
    # gruesa, y si cada punto es dorso o palma (según el hueso más cercano)
    curvatura(me, "curv_f", escala=0.00045, anillos=1, quitar_forma=6)
    curvatura(me, "curv_g", escala=0.0022, anillos=8, suavizar=2)
    dorso_atributo(me, huesos)
    return me, fuentes, huesos, M, antebrazo


def agarre(cil, lado, M):
    """El cilindro que agarra (punto y eje) en el marco de la mano, para Unity."""
    p, d = Vector(cil[0]), Vector(cil[1])
    if lado == "L":
        p, d = E @ p, E @ d
    return M @ p, (M @ d).normalized()


def abrir_para_lata():
    """Cuánto se abre cada articulación (grados) para pasar del puño de la linterna (tubo de
    2.2 cm de radio, la pose del modelo) al agarre de la lata (3.4 cm), según `envolver`: así
    la misma mano sujeta los dos sin atravesarlos. El pulgar, por el ángulo entre sus falanges
    de una pose y la otra."""
    abrir = {}
    for nombre, base, largos, radios, abre in manos.DEDOS:
        f0 = manos.direccion_dedo(abre)
        lin = manos.envolver(base, f0, largos, radios, *manos.CIL_LINTERNA)
        lat = manos.envolver(base, f0, largos, radios, *manos.CIL_LATA)
        # la flexión es acumulada: cada articulación, lo suyo
        abrir[manos.NOMBRES_HUESO[nombre]] = [round(a - b, 2) for a, b in zip(lin, lat)]
    pl = [Vector(p) for p in manos.POSE_LINTERNA["pulgar"]]
    pa = [Vector(p) for p in manos.POSE_LATA["pulgar"]]
    absoluto = [math.degrees((pl[i + 1] - pl[i]).angle(pa[i + 1] - pa[i])) for i in range(3)]
    # (en Unity cada hueso gira con su padre: a cada uno le toca lo que cambia respecto del anterior)
    abrir["Pulgar"] = [round(max(0.0, absoluto[i] - (absoluto[i - 1] if i else 0.0)), 2) for i in range(3)]
    return abrir


def muneca(bm, M, antebrazo, mi):
    """La muñeca. Antes era un cilindro aparte, más grueso que el talón de la mano: la mano
    quedaba montada encima como un guante, con un escalón. Ahora arranca DENTRO de la palma con
    su misma sección (ancha y plana) y se curva hacia el antebrazo hasta el puño de la manga."""
    ancho = (M @ V(1, 0, 0)).normalized()
    dorso = (M @ V(0, 0, 1)).normalized()
    p0 = M @ V(0, -0.012, -0.0030)
    p1 = M @ V(0, 0.010, -0.0025)
    p2 = p1 + antebrazo * 0.062
    # (t, medio ancho, hacia el dorso, hacia la palma)
    perfil = [(0.0, 0.0280, 0.0150, 0.0160), (0.35, 0.0272, 0.0158, 0.0166), (1.0, 0.0290, 0.0185, 0.0190)]
    secs = []
    N = 14
    for k in range(N):
        t = k / (N - 1)
        p = p0 * (1 - t) ** 2 + p1 * (2 * (1 - t) * t) + p2 * (t * t)
        T = ((p1 - p0) * (1 - t) + (p2 - p1) * t).normalized()
        u = (ancho - T * ancho.dot(T)).normalized()
        w = T.cross(u)
        if w.dot(dorso) < 0:
            w = -w
        for (ta, *A), (tb, *B) in zip(perfil, perfil[1:]):
            if ta <= t <= tb:
                f = (t - ta) / (tb - ta)
                hw, hd, hp = (x + (y - x) * f for x, y in zip(A, B))
                break
        secs.append((p, u, w, hw, hd, hp, 2.3))
    manos.loft_marcos(bm, secs, mi, segs=56)


def dorso_atributo(me, huesos):
    """Atributo "dorso" (1 = dorso de mano y dedos, 0 = palma y yemas): la normal contra el
    dorso del hueso más cercano."""
    n = len(me.vertices)
    co = np.empty(n * 3)
    me.vertices.foreach_get("co", co)
    co = co.reshape(n, 3)
    nor = np.empty(n * 3)
    me.vertices.foreach_get("normal", nor)
    nor = nor.reshape(n, 3)
    nombres = list(huesos)
    segs = np.array([[tuple(huesos[k][0]), tuple(huesos[k][1])] for k in nombres], dtype=np.float64)
    dors = np.array([tuple(huesos[k][2]) for k in nombres])
    k, _, _ = huesos_cercanos(co, segs)
    val = np.clip(0.5 + 0.5 * (nor * dors[k]).sum(1), 0.0, 1.0)
    attr = me.color_attributes.new("dorso", "FLOAT_COLOR", "POINT")
    cols = np.ones((n, 4), dtype=np.float32)
    cols[:, 0] = cols[:, 1] = cols[:, 2] = val
    attr.data.foreach_set("color", cols.ravel())


def manga(antebrazo, lado):
    """Puño de resorte (con sus costillas y el borde deshilachado) y la manga holgada detrás."""
    eje = antebrazo
    u = Vector((1, 0, 0))
    u = (u - eje * u.dot(eje)).normalized()
    w = eje.cross(u)
    bm = bmesh.new()
    # puño: anillo grueso con 48 costillas; por dentro deja 2.5 mm de aire con la muñeca
    anillos = []
    pasos = [(0.018, 0.031, 0.037), (0.022, 0.034, 0.040), (0.034, 0.035, 0.041), (0.050, 0.036, 0.042),
             (0.060, 0.038, 0.045)]
    for k, (t, rx, ry) in enumerate(pasos):
        fila = []
        for j in range(96):
            a = math.tau * j / 96
            costilla = 1.0 + 0.022 * math.cos(48 * a)
            borde = 0.0
            if k == 0:     # el borde de enfrente, disparejo y comido
                borde = 0.004 * noise.noise(Vector((math.cos(a) * 3.0, math.sin(a) * 3.0, 1.7)))
            p = eje * (t + borde) + (u * math.cos(a) * rx + w * math.sin(a) * ry) * costilla
            fila.append(bm.verts.new(p))
        anillos.append(fila)
    for k in range(len(anillos) - 1):
        A_, B_ = anillos[k], anillos[k + 1]
        for j in range(96):
            q = (j + 1) % 96
            bm.faces.new((A_[j], A_[q], B_[q], B_[j])).smooth = True
    # borde doblado: el puño por dentro (queda hueco, se ve la sombra entre tela y muñeca)
    dentro = []
    for j in range(96):
        a = math.tau * j / 96
        p = eje * 0.026 + (u * math.cos(a) * 0.0265 + w * math.sin(a) * 0.0325)
        dentro.append(bm.verts.new(p))
    for j in range(96):
        q = (j + 1) % 96
        bm.faces.new((dentro[q], dentro[j], anillos[0][j], anillos[0][q])).smooth = True
    atras = []
    for j in range(96):
        a = math.tau * j / 96
        atras.append(bm.verts.new(eje * 0.060 + (u * math.cos(a) * 0.0265 + w * math.sin(a) * 0.0325)))
    for j in range(96):
        q = (j + 1) % 96
        bm.faces.new((dentro[j], dentro[q], atras[q], atras[j])).smooth = True
        bm.faces.new((atras[j], atras[q], anillos[-1][q], anillos[-1][j])).smooth = True
    me_puno = malla_de_bm("puno", bm)
    # la manga: holgada, más ancha hacia el codo
    bm = bmesh.new()
    pts = [eje * t for t in (0.055, 0.10, 0.16, 0.22, 0.28, 0.34)]
    tubo_elip(bm, pts, [0.040, 0.046, 0.051, 0.055, 0.057, 0.058], [0.046, 0.052, 0.057, 0.060, 0.062, 0.062],
              segs=40, mi=MF)
    me_manga = malla_de_bm("manga", bm)
    me = fundir("manga_" + lado, [me_puno, me_manga], voxel=0.0010, suave=2, factor=0.4)
    # pliegues de la manga: anillos irregulares a lo largo del antebrazo
    segs = np.array([[tuple(eje * 0.05), tuple(eje * 0.40)]])
    co = np.empty(len(me.vertices) * 3)
    me.vertices.foreach_get("co", co)
    co = co.reshape(-1, 3)
    largo = co @ np.array(tuple(eje))
    fibras(me, segs, fuerza=0.0040, escala=16.0, largo=2.2, semilla=3.0 + (lado == "L"), mascara=largo > 0.064)
    fibras(me, segs, fuerza=0.0015, escala=40.0, largo=1.4, semilla=9.0, mascara=largo > 0.062)
    # hebras sueltas colgando del borde (no entran al vóxel: son de medio milímetro)
    bh = bmesh.new()
    for k in range(16):
        a = random.uniform(0, math.tau)
        r0 = eje * 0.019 + (u * math.cos(a) * 0.034 + w * math.sin(a) * 0.040)
        caida = Vector((0, 0, -1)) * random.uniform(0.004, 0.012) - eje * random.uniform(0.002, 0.009)
        pts = cr_curva([r0, r0 + caida * 0.5 + (u * math.cos(a) + w * math.sin(a)) * 0.002, r0 + caida])
        tubo_r(bh, pts, [0.00055] * len(pts), 5, MF)
    return me, malla_de_bm("hebras", bh)


def cr_curva(p):
    return curva_suave(p, 8)


def juntar(nombre, partes):
    bm = bmesh.new()
    for me, mi in partes:
        n0 = len(bm.faces)
        bm.from_mesh(me)
        for f in list(bm.faces)[n0:]:
            if mi is not None:
                f.material_index = mi
            f.smooth = True
    return publicar(nombre, bm, MATS, x=0.0)


agarres = {}
# Ronda 5: solo la DERECHA (el usuario: "solo quiero la mano/brazo derecho"). Empuña la
# linterna como en su referencia; para la lata y los demás objetos, Unity abre los dedos lo que
# dice `abrir_objeto`. (La izquierda queda en el .blend de antes; ya no se exporta.)
for lado, nombre, clave in (("R", "ManoFP_Der", "ManoDer"),):
    me_mano, fuentes, huesos, M, antebrazo = mano_fp(lado)
    me_manga, me_hebras = manga(antebrazo, lado)
    fuentes.append((me_manga, ["Antebrazo"]))
    for n in [o.name for o in bpy.data.objects if o.name in ("BK_" + nombre, "BK_" + nombre + "Alto", "Arm_" + nombre)]:
        bpy.data.objects.remove(bpy.data.objects[n], do_unlink=True)
    alto = juntar(nombre + "Alto", [(me_mano, None), (me_manga, MF), (me_hebras, MF)])
    bajo = juntar(nombre, [(decimar(me_mano.copy(), 5600), None), (decimar(me_manga.copy(), 2200), MF)])
    alto.location = bajo.location = (0.0, 0.0, 0.0)
    # armadura: antebrazo, mano, tres falanges por dedo y el pulgar (17 huesos). En Unity
    # ManosPrimeraPersona dobla los dedos (agarrar, soltar, apretar la linterna, temblar)
    lista = [("Antebrazo", None, antebrazo * 0.30, V(0, 0, 0)),
             ("Mano", "Antebrazo", huesos["Mano"][0], huesos["Mano"][1])]
    for dedo in ("Indice", "Medio", "Anular", "Menique", "Pulgar"):
        for i in (1, 2, 3):
            n = f"{dedo}{i}"
            lista.append((n, "Mano" if i == 1 else f"{dedo}{i - 1}", huesos[n][0], huesos[n][1]))
    arm = armadura("Arm_" + nombre, lista)
    pesos(bajo, arm, fuentes, suavizados=2)
    redondo = lambda v: [round(x, 5) for x in v]
    pt, eje = agarre(manos.CIL_LINTERNA, lado, M)
    pt_o, eje_o = agarre(manos.CIL_LATA, lado, M)
    agarres[clave] = {"linterna": {"punto": redondo(pt), "eje": redondo(eje), "antebrazo": redondo(antebrazo)},
                      "objeto": {"punto": redondo(pt_o), "eje": redondo(eje_o), "antebrazo": redondo(antebrazo)},
                      "abrir_objeto": abrir_para_lata()}
    print(resumen(alto))
    print(resumen(bajo))
    print(nombre, "agarre", json.dumps(agarres[clave]), "huesos", len(arm.data.bones))
with open(os.path.join(OUT_BAKE, "manos_fp_agarre.json"), "w") as f:
    json.dump(agarres, f, indent=1)
guardar()
print("listo")
