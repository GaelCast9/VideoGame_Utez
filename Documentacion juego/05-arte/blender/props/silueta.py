"""
silueta — medir un personaje en una hoja de referencia (fondo liso de estudio).

Separa la figura del fondo por distancia de color al fondo (que se estima por fila, así
aguanta el degradado de la luz de estudio) y limpia con apertura/cierre. De la máscara saca,
por cada altura, los tramos ocupados: con eso se modela cada sección del cuerpo con el ancho
y el fondo de la referencia.

Corre dentro de Blender (numpy viene con Blender).
"""
import bpy
import numpy as np


def cargar(ruta):
    img = bpy.data.images.load(ruta, check_existing=True)
    w, h = img.size
    px = np.array(img.pixels[:], dtype=np.float32).reshape(h, w, 4)[::-1, :, :3]   # fila 0 = arriba
    return px


def mascara(px, umbral=0.075, margen=24):
    """True donde hay figura. El fondo de cada fila se toma de los bordes izquierdo y derecho."""
    h, w, _ = px.shape
    izq = np.median(px[:, :margen, :], axis=1)
    der = np.median(px[:, -margen:, :], axis=1)
    fondo = (izq + der) * 0.5
    d = np.sqrt(((px - fondo[:, None, :]) ** 2).sum(-1))
    m = d > umbral
    return limpiar(m)


def _dilatar(m, r):
    out = m.copy()
    for dy in range(-r, r + 1):
        for dx in range(-r, r + 1):
            if dx * dx + dy * dy > r * r:
                continue
            out |= np.roll(np.roll(m, dy, 0), dx, 1)
    return out


def _erosionar(m, r):
    return ~_dilatar(~m, r)


def limpiar(m, r=2):
    m = _dilatar(_erosionar(m, r), r)          # apertura: quita motas y líneas finas
    m = _erosionar(_dilatar(m, r + 1), r + 1)  # cierre: tapa agujeros
    return m


def rellenar_huecos(m):
    """Tapa los huecos de la figura: el fondo que no se conecta con el borde de la imagen
    (la tela oscura que se confunde con el fondo, dentro del cuerpo) pasa a ser figura.
    Por tramos de fila + unión de conjuntos: rápido aun en una hoja de 4 megapíxeles."""
    h, w = m.shape
    padre = []

    def raiz(i):
        while padre[i] != i:
            padre[i] = padre[padre[i]]
            i = padre[i]
        return i

    filas = []
    borde = set()
    for y in range(h):
        fila = []
        for a, b in tramos(~m[y]):
            i = len(padre)
            padre.append(i)
            fila.append((a, b, i))
            if y == 0 or y == h - 1 or a == 0 or b == w:
                borde.add(i)
        if filas:
            prev = filas[-1]
            k = 0
            for a, b, i in fila:
                while k < len(prev) and prev[k][1] <= a:
                    k += 1
                j = k
                while j < len(prev) and prev[j][0] < b:
                    padre[raiz(prev[j][2])] = raiz(i)
                    j += 1
        filas.append(fila)
    fuera = {raiz(i) for i in borde}
    out = m.copy()
    for y, fila in enumerate(filas):
        for a, b, i in fila:
            if raiz(i) not in fuera:
                out[y, a:b] = True
    return out


def tramos(fila):
    """[(x0, x1), ...] de los tramos True de una fila (x1 exclusivo)."""
    f = np.concatenate([[False], fila, [False]]).astype(np.int8)
    d = np.diff(f)
    ini = np.where(d == 1)[0]
    fin = np.where(d == -1)[0]
    return list(zip(ini.tolist(), fin.tolist()))


def guardar_mascara(m, ruta):
    h, w = m.shape
    img = bpy.data.images.new("mascara", w, h, alpha=False)
    a = np.zeros((h, w, 4), np.float32)
    a[..., 0] = a[..., 1] = a[..., 2] = m.astype(np.float32)
    a[..., 3] = 1
    img.pixels = a[::-1].ravel()
    img.filepath_raw = ruta
    img.file_format = "PNG"
    img.save()
