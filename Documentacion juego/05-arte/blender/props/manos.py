"""
manos — manos humanas por código para Turno Nocturno: UTEZ.

Las manos del primer intento eran tubos con dedos de caricatura. Aquí se arman como se
esculpe una mano de verdad:
  · palma por secciones (más ancha en los nudillos, más gruesa en la muñeca), con la
    eminencia del pulgar (tenar) y la del meñique,
  · cada dedo con sus tres falanges de largo y grosor medidos, nudillos más gruesos que la
    falange, yema redonda y uña,
  · tendones y venas en el dorso, arrugas en los nudillos,
  · todo fundido por vóxeles (como en criatura.py) para que la piel corra continua.

Los agarres se RESUELVEN, no se adivinan: dado el cilindro que se agarra (una lata, la
linterna), cada falange se dobla hasta que su punta toca la superficie (envolver).

Marco de trabajo: mano DERECHA, muñeca en el origen, dedos hacia -Y, dorso hacia +Z, pulgar
hacia +X (la palma mira a -Z). La izquierda sale en espejo (espejo_x).
"""
import math

import bmesh
import numpy as np
from mathutils import Matrix, Vector

import criatura as cr

R = math.radians


def V(x, y, z):
    return Vector((x, y, z))


# nombre, base (nudillo MCP), largos de las 3 falanges, radios (base, PIP, DIP, punta), abertura
DEDOS = [
    # (las bases, un poco más separadas que al principio: los dedos de 2 cm se encimaban y
    #  el vóxel los pegaba en un bloque)
    ("indice", (0.027, -0.089, 0.002), (0.043, 0.025, 0.020), (0.0098, 0.0090, 0.0080, 0.0068), 6.0),
    ("medio", (0.0085, -0.093, 0.003), (0.047, 0.029, 0.021), (0.0102, 0.0093, 0.0082, 0.0070), 0.0),
    ("anular", (-0.0105, -0.090, 0.002), (0.044, 0.027, 0.020), (0.0096, 0.0087, 0.0078, 0.0066), -5.0),
    ("menique", (-0.0275, -0.082, 0.000), (0.034, 0.021, 0.018), (0.0083, 0.0075, 0.0068, 0.0058), -11.0),
]
PULGAR_R = (0.0145, 0.0125, 0.0108, 0.0088)      # CMC, MCP, IP, punta

# palma: (y, centro x, centro z, medio ancho, grosor al dorso, grosor a la palma, n). n = (dorso,
# palma): el dorso con n < 2 queda arqueado de lado a lado (con n alto era una losa plana que
# la luz pintaba pareja, "de sábana"); la palma, más cuadrada
PALMA = [(0.006, 0.000, -0.003, 0.028, 0.015, 0.016, (2.0, 2.1)),
         (-0.015, 0.001, -0.002, 0.034, 0.0162, 0.018, (1.9, 2.3)),
         (-0.040, 0.000, -0.001, 0.039, 0.0156, 0.016, (1.85, 2.4)),
         (-0.065, -0.001, 0.000, 0.042, 0.0148, 0.014, (1.85, 2.45)),
         (-0.084, -0.001, 0.001, 0.041, 0.0138, 0.012, (1.9, 2.4)),
         (-0.092, 0.000, 0.002, 0.037, 0.0118, 0.010, (2.0, 2.2))]


def loft_y(bm, secciones, mi=0, segs=44):
    """Secciones en planos XZ a lo largo de Y: (y, cx, cz, medio ancho, dorso, palma, n).
    n: superelipse, o (n del dorso, n de la palma)."""
    anillos = []
    for y, cx, cz, hw, hd, hp, n in secciones:
        nd, np_ = n if isinstance(n, tuple) else (n, n)
        fila = []
        for k in range(segs):
            a = math.tau * k / segs
            ca, sa = math.cos(a), math.sin(a)
            e = nd if sa > 0 else np_
            x = math.copysign(abs(ca) ** (2.0 / e), ca) * hw
            z = math.copysign(abs(sa) ** (2.0 / e), sa) * (hd if sa > 0 else hp)
            fila.append(bm.verts.new((cx + x, y, cz + z)))
        anillos.append(fila)
    for i in range(len(anillos) - 1):
        A, B = anillos[i], anillos[i + 1]
        for k in range(segs):
            q = (k + 1) % segs
            f = bm.faces.new((A[k], B[k], B[q], A[q]))
            f.material_index = mi
            f.smooth = True
    bm.faces.new(anillos[0]).material_index = mi
    bm.faces.new(list(reversed(anillos[-1]))).material_index = mi


def loft_marcos(bm, secciones, mi=0, segs=28, tapas=True):
    """Loft de secciones sueltas, cada una en su propio marco:
    [(centro, u, w, medio ancho (sobre u), hacia +w, hacia -w, n)], con u y w perpendiculares
    (u = el ancho, w = el dorso). n: superelipse (2 = elipse, más = más cuadrada)."""
    anillos = []
    for c, u, w, hw, hd, hp, n in secciones:
        fila = []
        for k in range(segs):
            t = math.tau * k / segs
            ca, sa = math.cos(t), math.sin(t)
            x = math.copysign(abs(ca) ** (2.0 / n), ca) * hw
            z = math.copysign(abs(sa) ** (2.0 / n), sa) * (hd if sa > 0 else hp)
            fila.append(bm.verts.new(Vector(c) + u * x + w * z))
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


def perfil_falange(s, r, punta=False):
    """Medio ancho, dorso y palma de una falange en s (0 = su articulación de base, 1 = la
    siguiente): más ancha en las articulaciones (los cóndilos) y más delgada a media caña; el
    dorso algo plano; por la palma un cojín entre pliegue y pliegue (en el pliegue se hunde).
    En la última falange el dorso se aplana más (la cama de la uña) y la yema crece."""
    seno = math.sin(math.pi * s)
    hw = r * (1.00 - 0.09 * seno)
    hd = r * (0.88 - 0.05 * seno)
    hp = r * (0.80 + 0.30 * seno ** 1.4)
    if punta:
        hd *= 1.0 - 0.12 * min(1.0, s / 0.45)
        hp = r * (0.80 + 0.36 * math.sin(math.pi * min(1.0, 0.18 + s * 0.70)))
    return hw, hd, hp


def falange(bm, p0, p1, a, dorso, r0, r1, mi=0, punta=False, n=9):
    """Una falange de sección de verdad (ver perfil_falange), de p0 a p1. a: el eje de flexión
    (da el ancho), dorso: hacia la uña."""
    d = p1 - p0
    L = d.length
    d = d / L
    u = (a - d * a.dot(d)).normalized()
    w = d.cross(u)
    if w.dot(dorso) < 0:
        w = -w
    secs = []
    for k in range(n):
        s = k / (n - 1)
        hw, hd, hp = perfil_falange(s, r0 + (r1 - r0) * s, punta)
        secs.append((p0 + d * (L * s), u, w, hw, hd, hp, 2.4))
    loft_marcos(bm, secs, mi)
    return u, w


def direccion_dedo(abertura):
    return Matrix.Rotation(R(abertura), 3, "Z") @ V(0, -1, 0)


def cadena(base, f0, largos, flex):
    """Articulaciones de un dedo. f0: dirección de la falange estirada (en el plano de la
    palma); flex: grados en MCP, PIP y DIP (positivo = hacia la palma)."""
    a = V(0, 0, 1).cross(f0).normalized()      # eje de flexión
    pts, dirs = [Vector(base)], []
    tot = 0.0
    for L, fl in zip(largos, flex):
        tot += R(fl)
        d = Matrix.Rotation(tot, 3, a) @ f0
        dirs.append(d)
        pts.append(pts[-1] + d * L)
    return pts, dirs, a


def envolver(base, f0, largos, radios, cil_pt, cil_dir, cil_r, maximos=(95.0, 110.0, 85.0)):
    """Flexión (grados) para que el dedo abrace el cilindro (eje cil_pt + t*cil_dir, radio
    cil_r): cada falange se dobla lo justo para que su punta toque la superficie."""
    base = Vector(base)
    a = V(0, 0, 1).cross(f0).normalized()
    ejes_u, ejes_v = f0, a.cross(f0)            # en el plano del dedo: u = estirado, v = flexión
    cil_pt, cil_dir = Vector(cil_pt), Vector(cil_dir).normalized()
    den = cil_dir.dot(a)
    t = (base - cil_pt).dot(a) / den if abs(den) > 1e-6 else 0.0
    C = cil_pt + cil_dir * t
    cx, cy = (C - base).dot(ejes_u), (C - base).dot(ejes_v)
    sx, sy = 0.0, 0.0
    tot, flex = 0.0, []
    for i, L in enumerate(largos):
        D = cil_r + radios[i + 1]
        wx, wy = sx - cx, sy - cy
        rho = math.hypot(wx, wy)
        phi = math.atan2(wy, wx)
        th = tot
        if rho > 1e-6:
            k = (D * D - rho * rho - L * L) / (2.0 * L * rho)
            if k < -1.0:                        # no alcanza: que apunte al cilindro
                th = phi + math.pi
            elif k <= 1.0:
                cands = []
                for c in (phi + math.acos(k), phi - math.acos(k)):
                    while c < tot - math.pi:
                        c += math.tau
                    while c >= tot + math.pi:
                        c -= math.tau
                    if c >= tot - 1e-6:
                        cands.append(c)
                if cands:
                    th = min(cands)
            while th < tot - math.pi:
                th += math.tau
        rel = min(max(th - tot, 0.0), R(maximos[i]))
        tot += rel
        flex.append(math.degrees(rel))
        sx += L * math.cos(tot)
        sy += L * math.sin(tot)
    return flex


def _marco(x, y, z):
    """Matriz 3x3 con esas columnas (ejes locales -> mundo)."""
    return Matrix((tuple(x), tuple(y), tuple(z))).transposed()


NOMBRES_HUESO = {"indice": "Indice", "medio": "Medio", "anular": "Anular", "menique": "Menique"}


def mano_derecha(pose, mi_piel=0, mi_una=0):
    """Mano derecha en su marco, en una sola malla (para fundir). Ver mano_partes."""
    partes, _, unas, pliegues = mano_partes(pose, mi_piel, mi_una)
    bm = bmesh.new()
    for p in partes.values():
        me = bpy_malla(p)
        bm.from_mesh(me)
        _borrar_malla(me)
    return bm, unas, pliegues


def bpy_malla(bm_parte):
    import bpy
    me = bpy.data.meshes.new("mano_parte")
    bm_parte.to_mesh(me)
    return me


def _borrar_malla(me):
    import bpy
    bpy.data.meshes.remove(me)


def mano_partes(pose, mi_piel=0, mi_una=0, carpo=True):
    """Mano derecha en su marco, POR PARTES: {hueso: bmesh} (la palma es "Mano"; cada falange,
    "Indice1".."Menique3" y "Pulgar1".."Pulgar3"), para ponerle huesos y pesos. pose:
        'dedos': {nombre: (mcp, pip, dip)}   o   'cilindro': (punto, dirección, radio)
        'pulgar': [CMC, MCP, IP, punta]       'dorso_pulgar': vector (hacia donde mira su uña)
    carpo: redondea el final de la palma (el cuerpo; las de primera persona traen su muñeca).
    Devuelve (partes, huesos {nombre: (cabeza, cola, dorso)}, uñas, pliegues); uñas y pliegues
    son para después de fundir."""
    partes = {"Mano": bmesh.new()}
    huesos = {}
    bm = partes["Mano"]
    loft_y(bm, PALMA, mi_piel)
    # tenar (la base del pulgar) e hipotenar (el canto del meñique)
    cr.esfera(bm, V(0.020, -0.031, -0.011), (0.017, 0.026, 0.013), 20, 14, mi_piel,
              M=Matrix.Rotation(R(-25), 3, "Z"))
    cr.esfera(bm, V(-0.028, -0.048, -0.008), (0.011, 0.030, 0.010), 16, 12, mi_piel)
    if carpo:
        # carpo: redondea el paso de la palma a la muñeca (si no, queda un cajón). Con muñeca
        # propia hacía un escalón sobre ella: la mano parecía un guante puesto.
        cr.esfera(bm, V(0.0, 0.002, -0.002), (0.028, 0.018, 0.0165), 20, 14, mi_piel)
    unas, pliegues = [], []
    cil = pose.get("cilindro")
    for nombre, base, largos, radios, abre in DEDOS:
        f0 = direccion_dedo(abre)
        if cil is not None:
            flex = envolver(base, f0, largos, radios, cil[0], cil[1], cil[2])
        else:
            flex = pose["dedos"][nombre]
        pts, dirs, a = cadena(base, f0, largos, flex)
        hn = NOMBRES_HUESO[nombre]
        dorsos = [dirs[i].cross(a).normalized() for i in range(3)]
        for i in range(3):
            p0, p1 = pts[i], pts[i + 1]
            r0, r1 = radios[i], radios[i + 1]
            dorso = dorsos[i]
            hueso = f"{hn}{i + 1}"
            huesos[hueso] = (p0.copy(), p1.copy(), dorso)
            bf = partes.setdefault(hueso, bmesh.new())
            # la falange con su sección de verdad (antes: un tubo parejo = salchicha)
            falange(bf, p0, p1, a, dorso, r0, r1, mi_piel, punta=(i == 2))
            if i == 0:
                cr.esfera(bm, p0, (r0 * 0.93,) * 3, 24, 16, mi_piel)   # la base, en la palma
                pliegues.append((p0, a, dirs[0], dorso, r0, "mcp"))
            else:
                # la articulación rellena el lado de afuera del doblez y hace el nudillo; va un
                # poco hacia el dorso para que por la palma quede el pliegue entre los cojines
                b = (dorsos[i - 1] + dorso).normalized()
                cr.esfera(bf, p0 + b * (r0 * 0.07), (r0 * 0.90,) * 3, 24, 16, mi_piel)
                pliegues.append((p0, a, dirs[i], dorso, r0))
        d3 = dirs[2]
        n3 = dorsos[2]
        M = _marco(a, d3, n3)
        bf = partes[f"{hn}3"]
        # yema: redonda, pasa un poco más allá del hueso; aplastada por el lado de la uña
        cr.esfera(bf, pts[3] - d3 * radios[3] * 0.35 - n3 * radios[3] * 0.10,
                  (radios[3] * 0.98, radios[3] * 1.20, radios[3] * 0.90), 16, 12, mi_piel, M=M)
        # uña: lámina curva sobre la cama plana de la última falange, medio milímetro por encima
        # de la piel (antes quedaba enterrada y no se veía); la yema asoma por delante
        s_u = 0.62
        r_s = radios[2] + (radios[3] - radios[2]) * s_u
        _, hd_u, _ = perfil_falange(s_u, r_s, punta=True)
        c_una = pts[2] + d3 * (largos[2] * s_u) + n3 * (hd_u - 0.0005)
        r_una = (r_s * 0.80, largos[2] * 0.40, 0.0010)
        cr.esfera(bf, c_una, r_una, 16, 8, mi_una, M=M)
        unas.append((c_una, M, r_una))
        # cabeza del metacarpo (el nudillo que se marca, y mucho en el puño): alargada hacia la
        # muñeca, para que se funda con el dorso (redonda, en el puño parecía una perla)
        cr.esfera(bm, Vector(base) + V(0, 0.003, 0.0040), (radios[0] * 0.74, radios[0] * 1.05, radios[0] * 0.70),
                  20, 14, mi_piel)
        # tendón extensor desde la muñeca: relieve suave sobre la piel (ver `crestas`)
        ini = V(base[0] * 0.45, -0.004, 0.0126)
        fin = Vector(base) + V(0, 0.010, 0.0100)
        crestas(pliegues, cr.curva_suave([ini, ini.lerp(fin, 0.5) + V(0, 0, 0.0008), fin], 10), 0.0028, 0.00050)
    huesos["Mano"] = (V(0, 0, 0), V(0.008, -0.093, 0.003), V(0, 0, 1))
    # pulgar
    P = [Vector(p) for p in pose["pulgar"]]
    dt = (P[3] - P[2]).normalized()
    nt = Vector(pose["dorso_pulgar"])
    nt = (nt - dt * nt.dot(dt)).normalized()
    at = dt.cross(nt).normalized()
    Mt = _marco(at, dt, nt)
    dn_antes = None
    for i in range(3):
        hueso = f"Pulgar{i + 1}"
        di = (P[i + 1] - P[i]).normalized()
        dn = (nt - di * nt.dot(di)).normalized()
        huesos[hueso] = (P[i].copy(), P[i + 1].copy(), dn)
        bf = partes.setdefault(hueso, bmesh.new())
        falange(bf, P[i], P[i + 1], dn.cross(di), dn, PULGAR_R[i], PULGAR_R[i + 1], mi_piel, punta=(i == 2))
        if i == 0:
            cr.esfera(bm, P[i], (PULGAR_R[i] * 1.02,) * 3, 24, 16, mi_piel)
        else:
            b = (dn_antes + dn).normalized()
            cr.esfera(bf, P[i] + b * (PULGAR_R[i] * 0.07), (PULGAR_R[i] * 0.92,) * 3, 24, 16, mi_piel)
            pliegues.append((P[i], dn.cross(di), di, dn, PULGAR_R[i]))
        dn_antes = dn
    bf = partes["Pulgar3"]
    cr.esfera(bf, P[3] - dt * PULGAR_R[3] * 0.35 - nt * PULGAR_R[3] * 0.10,
              (PULGAR_R[3] * 1.0, PULGAR_R[3] * 1.20, PULGAR_R[3] * 0.90), 16, 12, mi_piel, M=Mt)
    s_u = 0.62
    r_s = PULGAR_R[2] + (PULGAR_R[3] - PULGAR_R[2]) * s_u
    _, hd_u, _ = perfil_falange(s_u, r_s, punta=True)
    c_una = P[2] + (P[3] - P[2]) * s_u + nt * (hd_u - 0.0005)
    r_una = (r_s * 0.82, (P[3] - P[2]).length * 0.40, 0.0011)
    cr.esfera(bf, c_una, r_una, 16, 8, mi_una, M=Mt)
    unas.append((c_una, Mt, r_una))
    # venas del dorso (la red que se marca en una mano de trabajo): de la muñeca hacia los
    # nudillos, con una rama que las cruza. Como tubos salían varillas pegadas; son relieves
    # suaves que se levantan sobre la piel ya fundida (`crestas`)
    for pts_v in ([V(0.006, 0.004, 0.0126), V(0.011, -0.030, 0.0138), V(0.018, -0.058, 0.0130)],
                  [V(-0.011, 0.002, 0.0124), V(-0.007, -0.030, 0.0139), V(-0.016, -0.056, 0.0129)],
                  [V(-0.008, -0.022, 0.0140), V(0.002, -0.036, 0.0144), V(0.012, -0.046, 0.0141)]):
        crestas(pliegues, cr.curva_suave(pts_v, 12), 0.0026, 0.00065)
    return partes, huesos, unas, pliegues


def crestas(pliegues, puntos, ancho, alto, paso=0.0025):
    """Un relieve a lo largo de una curva (vena, tendón), para después de fundir: golpes
    alargados en fila sobre la piel del dorso (+Z). Van en `pliegues` con el tipo "cresta"
    para que se muevan con la mano (colocar_partes) y los aplique `terminar`."""
    pts = [Vector(p) for p in puntos]
    largo = sum((b - a).length for a, b in zip(pts, pts[1:]))
    n = max(2, int(largo / paso) + 1)
    # muestras parejas sobre la curva
    acum = [0.0]
    for a, b in zip(pts, pts[1:]):
        acum.append(acum[-1] + (b - a).length)
    arriba = V(0, 0, 1)
    for k in range(n):
        s = largo * k / (n - 1)
        j = max(0, min(len(pts) - 2, next((i for i in range(len(acum) - 1) if acum[i + 1] >= s), len(pts) - 2)))
        t = (s - acum[j]) / max(1e-9, acum[j + 1] - acum[j])
        p = pts[j].lerp(pts[j + 1], t)
        d = (pts[j + 1] - pts[j]).normalized()
        a = arriba.cross(d).normalized()
        # (gaussianas que se enciman: la suma vale ~1.8 veces cada una)
        pliegues.append((p, a, d, arriba, paso * 1.0, "cresta", ancho, alto / 1.8))


def colocar_partes(partes, huesos, unas, pliegues, M, t=None):
    """Lleva la mano por partes (y sus huesos, uñas y pliegues) a otro marco: v -> M v + t."""
    t = Vector((0, 0, 0)) if t is None else Vector(t)
    M = Matrix(M)
    for bm in partes.values():
        for v in bm.verts:
            v.co = M @ v.co + t
        if M.determinant() < 0:
            bmesh.ops.reverse_faces(bm, faces=bm.faces[:])
    huesos = {n: (M @ a + t, M @ b + t, (M @ d).normalized()) for n, (a, b, d) in huesos.items()}
    unas = [(M @ c + t, M @ F, rr) for c, F, rr in unas]
    pliegues = [(M @ p + t, M @ a, M @ d, M @ n, r, *resto) for p, a, d, n, r, *resto in pliegues]
    return huesos, unas, pliegues


def mano_por_partes(pose, lado="R", mi_piel=0, mi_una=0, carpo=True):
    """La mano de ese lado por partes (la izquierda, en espejo)."""
    partes, huesos, unas, pliegues = mano_partes(pose, mi_piel, mi_una, carpo)
    if lado == "L":
        huesos, unas, pliegues = colocar_partes(partes, huesos, unas, pliegues, ESPEJO_X)
    return partes, huesos, unas, pliegues


def golpes_orientados(me, lista):
    """Golpes gaussianos en un marco propio: [(centro, (eje_a, eje_d, eje_n), (ra, rd, rn), alto)].
    (criatura.golpes estira en ejes del mundo; una arruga de nudillo va cruzada al dedo,
    que en un puño apunta a cualquier lado.)"""
    n = len(me.vertices)
    co = np.empty(n * 3)
    me.vertices.foreach_get("co", co)
    co = co.reshape(n, 3)
    nor = np.empty(n * 3)
    me.vertices.foreach_get("normal", nor)
    nor = nor.reshape(n, 3)
    desp = np.zeros(n)
    for c, ejes, radios, alto in lista:
        c = np.array(c)
        F = np.array([tuple(e) for e in ejes])            # filas = ejes
        cerca = np.abs(co - c).max(1) < 3.2 * max(radios)
        if not cerca.any():
            continue
        q = (co[cerca] - c) @ F.T
        w = np.exp(-((q / np.array(radios)) ** 2).sum(1))
        desp[cerca] += alto * w
    me.vertices.foreach_set("co", (co + nor * desp[:, None]).ravel())
    me.update()


def terminar(me, unas, pliegues, mi_una=1):
    """Después de fundir: arrugas en los nudillos (dorso y palma) y las uñas como material
    aparte."""
    G = []
    for p, a, d, dorso, r, *tipo in pliegues:
        if tipo and tipo[0] == "cresta":
            ancho, alto = tipo[1], tipo[2]
            G.append((p, (a, d, dorso), (ancho, r, 0.004), alto))
            continue
        if tipo and tipo[0] == "mcp":
            # sobre el nudillo de la base: tres arrugas cortas, más abiertas
            for k in (-1, 0, 1):
                G.append((p + d * (k * 0.0030 + 0.004) + dorso * (r * 1.0), (a, d, dorso),
                          (r * 0.75, 0.0008, 0.0025), -0.00045))
            continue
        # dorso de cada articulación: cinco arrugas cruzadas, la de en medio la más honda y las
        # de las orillas más cortas (con tres parejas parecía cortado a cuchillo)
        for k, alto in ((-2, -0.00035), (-1, -0.00062), (0, -0.00090), (1, -0.00062), (2, -0.00035)):
            G.append((p + d * (k * 0.0019) + dorso * (r * 0.98), (a, d, dorso),
                      (r * (1.15 - 0.12 * abs(k)), 0.0008, 0.0025), alto))
        G.append((p - dorso * (r * 0.84), (a, d, dorso), (r * 1.1, 0.0012, 0.0025), -0.00090))
    golpes_orientados(me, G)
    bm = bmesh.new()
    bm.from_mesh(me)
    bm.normal_update()
    for f in bm.faces:
        c = f.calc_center_median()
        for cu, M, rr in unas:
            q = M.transposed() @ (c - cu)
            if (q.x / (rr[0] * 1.15)) ** 2 + (q.y / (rr[1] * 1.12)) ** 2 + (q.z / 0.0042) ** 2 < 1.0 \
                    and f.normal.dot(M.col[2]) > 0.25:
                f.material_index = mi_una
                break
    bm.to_mesh(me)
    bm.free()
    return me


def colocar(bm, unas, pliegues, M, t=None):
    """Lleva la mano (y sus uñas y pliegues) a otro marco: v -> M v + t. Si M invierte
    (espejo), se voltean las caras."""
    t = Vector((0, 0, 0)) if t is None else Vector(t)
    M = Matrix(M)
    for v in bm.verts:
        v.co = M @ v.co + t
    if M.determinant() < 0:
        bmesh.ops.reverse_faces(bm, faces=bm.faces[:])
    unas = [(M @ c + t, M @ F, rr) for c, F, rr in unas]
    pliegues = [(M @ p + t, M @ a, M @ d, M @ n, r, *resto) for p, a, d, n, r, *resto in pliegues]
    return unas, pliegues


ESPEJO_X = Matrix(((-1, 0, 0), (0, 1, 0), (0, 0, 1)))


def mano(pose, lado="R", mi_piel=0, mi_una=0):
    """La mano de ese lado ("R" o "L") en el marco de trabajo (la izquierda, en espejo)."""
    bm, unas, pliegues = mano_derecha(pose, mi_piel, mi_una)
    if lado == "L":
        unas, pliegues = colocar(bm, unas, pliegues, ESPEJO_X)
    return bm, unas, pliegues


# ---------------------------------------------------------------- poses (mano derecha)
POSE_RELAJADA = {
    "dedos": {"indice": (16, 22, 10), "medio": (20, 27, 13), "anular": (24, 32, 15), "menique": (29, 37, 17)},
    "pulgar": [V(0.022, -0.012, -0.012), V(0.047, -0.040, -0.022), V(0.057, -0.068, -0.031), V(0.060, -0.093, -0.036)],
    "dorso_pulgar": V(1.0, 0.1, 0.6),
}
# agarre de una lata (radio 3.4 cm): el eje corre a lo largo de los nudillos, bajo la palma
CIL_LATA = (V(0.0, -0.068, -0.050), V(1.0, 0.0, 0.0), 0.034)
POSE_LATA = {
    "cilindro": CIL_LATA,
    "pulgar": [V(0.024, -0.012, -0.014), V(0.036, -0.022, -0.058), V(0.030, -0.045, -0.093), V(0.020, -0.070, -0.095)],
    "dorso_pulgar": V(0.3, 0.0, -1.0),
}
# agarre de la linterna (el tubo de 2.2 cm de radio)
CIL_LINTERNA = (V(0.0, -0.066, -0.037), V(1.0, 0.0, 0.0), 0.022)
POSE_LINTERNA = {
    "cilindro": CIL_LINTERNA,
    "pulgar": [V(0.024, -0.012, -0.014), V(0.036, -0.026, -0.046), V(0.030, -0.047, -0.069), V(0.020, -0.068, -0.071)],
    "dorso_pulgar": V(0.3, 0.0, -1.0),
}
