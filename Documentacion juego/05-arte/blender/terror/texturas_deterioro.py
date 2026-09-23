"""
Texturas del deterioro — tema de terror (2026-09-19).

Dos mapas que se repiten sin costura. El shader `TurnoNocturno/Deterioro` los pega en
coordenadas de MUNDO encima de las texturas horneadas del kit: así cada tramo del pasillo se
descascara distinto aunque las piezas sean idénticas (horneado en Blender, la misma mancha
saldría en las 10 bahías).

  T_Terror_Descascarado.png  (2048², datos: sin sRGB)
     R  campo de pintura caída. Ecualizado: el shader pela donde R > 1 - cantidad, así que
        "cantidad" es la fracción del muro que queda sin pintura.
     G  grietas finas en la pintura que queda (craquelado).
     B  valor al azar por placa: cada escama con su tono.
     A  ruido fino (poros del aplanado).
  T_Terror_Mugre.png  (1024², datos)
     R  mugre: nube suave de varias escalas con grano.
     G  escurridos: chorros sueltos que bajan (fila creciente de la imagen = hacia abajo; en
        Unity eso es v decreciente, así que el shader usa v = +altura).
     B  campo de manchas de agua (el shader dibuja la mancha y su aureola).
     A  variación media.

Todo sale de ruido filtrado en frecuencia (se repite solo) y de celdas de Voronoi sobre una
rejilla que da la vuelta (las placas de pintura).

Se corre con el Python de Blender (trae numpy; en la consola de Windows no hay Python):
  "C:/Program Files/Blender Foundation/Blender 5.2/5.2/python/bin/python.exe" texturas_deterioro.py
Con `--prueba` además deja una vista previa en `terror/previas/`.
"""
import os
import struct
import sys
import zlib

import numpy as np

AQUI = os.path.dirname(os.path.abspath(__file__))
UNITY = r"C:\Users\oscar\Documents\GitHub\TurnoNocturnoUTEZ\TurnoNocturnoUTEZ\Assets\_Project\Art\Terror\Textures"
PREVIAS = os.path.join(AQUI, "previas")

rng = np.random.default_rng(20260919)


# ---------------------------------------------------------------- utilidades

def guardar_png(ruta, rgba):
    """PNG RGBA de 8 bits sin librerías (en el Python de Blender no hay PIL)."""
    alto, ancho = rgba.shape[:2]
    datos = np.clip(rgba * 255.0 + 0.5, 0, 255).astype(np.uint8)
    filas = np.concatenate([np.zeros((alto, 1), np.uint8), datos.reshape(alto, ancho * 4)], axis=1)
    crudo = zlib.compress(filas.tobytes(), 9)

    def trozo(tipo, contenido):
        return (struct.pack(">I", len(contenido)) + tipo + contenido
                + struct.pack(">I", zlib.crc32(tipo + contenido) & 0xFFFFFFFF))

    with open(ruta, "wb") as f:
        f.write(b"\x89PNG\r\n\x1a\n")
        f.write(trozo(b"IHDR", struct.pack(">IIBBBBB", ancho, alto, 8, 6, 0, 0, 0)))
        f.write(trozo(b"IDAT", crudo))
        f.write(trozo(b"IEND", b""))


def ruido(n, beta, fmin, fmax, ax=1.0, ay=1.0):
    """Ruido 1/f^beta que se repite sin costura (ruido blanco filtrado en frecuencia).
    fmin/fmax en ciclos por textura; ax/ay estiran la frecuencia por eje (ay > 1: vetas
    verticales)."""
    w = rng.standard_normal((n, n)).astype(np.float32)
    fy = np.fft.fftfreq(n)[:, None] * n
    fx = np.fft.fftfreq(n)[None, :] * n
    f = np.sqrt((fx * ax) ** 2 + (fy * ay) ** 2)
    f[0, 0] = 1e-6
    # banda con bordes suaves (con bordes duros salen anillos)
    banda = (1.0 - np.exp(-(f / fmin) ** 4)) * np.exp(-(f / fmax) ** 4)
    filtro = banda / f ** (beta / 2.0)
    filtro[0, 0] = 0.0
    x = np.real(np.fft.ifft2(np.fft.fft2(w) * filtro)).astype(np.float32)
    return (x - x.mean()) / (x.std() + 1e-9)


def a01(x):
    lo, hi = np.percentile(x, 0.5), np.percentile(x, 99.5)
    return np.clip((x - lo) / (hi - lo + 1e-9), 0.0, 1.0)


def ecualizar(x):
    """Rango uniforme 0..1: el umbral del shader pasa a ser fracción de área."""
    orden = np.argsort(x.ravel(), kind="stable")
    r = np.empty(orden.size, np.float32)
    r[orden] = np.linspace(0.0, 1.0, orden.size, dtype=np.float32)
    return r.reshape(x.shape)


def muestrear(campo, u, v):
    """Bilineal con vuelta (u, v en píxeles)."""
    n = campo.shape[0]
    u0 = np.floor(u).astype(np.int64)
    v0 = np.floor(v).astype(np.int64)
    fu = (u - u0).astype(np.float32)
    fv = (v - v0).astype(np.float32)
    u0 %= n
    v0 %= n
    u1 = (u0 + 1) % n
    v1 = (v0 + 1) % n
    a = campo[v0, u0] * (1 - fu) + campo[v0, u1] * fu
    b = campo[v1, u0] * (1 - fu) + campo[v1, u1] * fu
    return a * (1 - fv) + b * fv


def torcer(campo, amp, fmax=12.0):
    """Deforma el campo con otro ruido (bordes menos redondos, más de pintura real)."""
    n = campo.shape[0]
    wx = ruido(n, 2.0, 1.0, fmax) * amp
    wy = ruido(n, 2.0, 1.0, fmax) * amp
    yy, xx = np.mgrid[0:n, 0:n].astype(np.float32)
    return muestrear(campo, xx + wx, yy + wy)


def voronoi(n, celdas, torsion=0.0, jitter=0.95):
    """Celdas que dan la vuelta. Devuelve F1, F2 (en píxeles) y un valor al azar por celda."""
    cs = n / celdas
    pts = rng.uniform(0.5 - jitter / 2, 0.5 + jitter / 2, (celdas, celdas, 2)).astype(np.float32)
    val = rng.uniform(0.0, 1.0, (celdas, celdas)).astype(np.float32)
    yy, xx = np.mgrid[0:n, 0:n].astype(np.float32) + 0.5
    if torsion > 0:
        xx = xx + ruido(n, 2.2, 1.0, 24.0) * torsion
        yy = yy + ruido(n, 2.2, 1.0, 24.0) * torsion
    ci = np.floor(xx / cs).astype(np.int64)
    cj = np.floor(yy / cs).astype(np.int64)
    f1 = np.full((n, n), 1e9, np.float32)
    f2 = np.full((n, n), 1e9, np.float32)
    idv = np.zeros((n, n), np.float32)
    for dj in (-1, 0, 1):
        for di in (-1, 0, 1):
            ni = ci + di
            nj = cj + dj
            wi = ni % celdas
            wj = nj % celdas
            px = (ni + pts[wj, wi, 0]) * cs
            py = (nj + pts[wj, wi, 1]) * cs
            d = np.hypot(xx - px, yy - py)
            nuevo = d < f1
            f2 = np.where(nuevo, f1, np.minimum(f2, d))
            idv = np.where(nuevo, val[wj, wi], idv)
            f1 = np.where(nuevo, d, f1)
    return f1, f2, idv


def suave(a, b, x):
    t = np.clip((x - a) / (b - a), 0.0, 1.0)
    return t * t * (3 - 2 * t)


# ---------------------------------------------------------------- los dos mapas

def descascarado(n=2048):
    """Pintura que se cae a placas: zonas grandes donde el muro está peor, placas de
    Voronoi deformadas (las escamas) y su borde quebrado."""
    zona = a01(torcer(ruido(n, 2.3, 1.2, 36.0), amp=70.0))
    f1, f2, placa = voronoi(n, 34, torsion=16.0)
    g1, g2, placa_fina = voronoi(n, 88, torsion=7.0)
    fino = a01(ruido(n, 1.5, 60.0, 700.0))
    medio = a01(ruido(n, 1.9, 12.0, 160.0))
    # las escamas se sueltan por sus bordes: cerca de la junta entre placas sube el campo
    junta = 1.0 - suave(0.0, 7.0, f2 - f1)
    # (con la zona pesando 0.56 salían manchones grandes, "piel de vaca": con más peso a las
    #  placas la pintura se cae en escamas sueltas alrededor de las zonas malas)
    campo = (0.44 * zona + 0.26 * placa + 0.15 * placa_fina + 0.06 * medio + 0.03 * fino
             + 0.12 * junta * zona)
    campo = ecualizar(campo)

    # craquelado: líneas finas en las juntas de una red más chica, sobre todo cerca de lo pelado
    c1, c2, _ = voronoi(n, 150, torsion=3.0, jitter=0.9)
    grieta = (1.0 - suave(0.0, 1.6, c2 - c1)) * (0.35 + 0.65 * suave(0.35, 0.85, campo))
    return np.stack([campo, np.clip(grieta, 0, 1), placa, fino], axis=-1)


def escurridos(n, cuantos=70):
    """Chorros sueltos de agua sucia: cada uno arranca en algún punto, baja un largo al azar
    adelgazándose y aclarándose, con un ligero vaivén. Con ruido estirado salían todas las
    vetas iguales, como un código de barras."""
    campo = np.zeros((n, n), np.float32)
    yy = np.arange(n, dtype=np.float32)
    vaiven = ruido(n, 2.0, 1.0, 10.0)                  # desvío horizontal por altura
    for _ in range(cuantos):
        x0 = rng.uniform(0, n)
        y0 = rng.uniform(0, n)
        largo = rng.uniform(0.15, 0.85) * n
        ancho = rng.uniform(1.5, 9.0)
        fuerza = rng.uniform(0.35, 1.0)
        col = int(rng.integers(0, n))
        # a lo largo: de y0 hacia abajo (en la textura, hacia arriba = y crece), dando la vuelta
        t = ((yy - y0) % n) / largo                    # 0 en el arranque, 1 al final
        vivo = (t <= 1.0).astype(np.float32)
        tc = np.clip(t, 0.0, 1.0)                      # (1 - t)^1.6 con t > 1 da NaN
        perfil = fuerza * vivo * (1.0 - tc) ** 1.6 * (0.6 + 0.4 * np.exp(-tc * 6.0))
        centro = x0 + vaiven[:, col] * 6.0             # el chorro se mece un poco
        w = ancho * (1.0 - 0.6 * np.clip(t, 0, 1))     # se adelgaza al bajar
        xs = np.arange(n, dtype=np.float32)[None, :]
        dx = np.abs(((xs - centro[:, None]) + n / 2) % n - n / 2)
        campo = np.maximum(campo, perfil[:, None] * np.exp(-(dx / np.maximum(w[:, None], 0.8)) ** 2))
    # textura dentro del chorro (no es pintura lisa)
    return np.clip(campo * (0.75 + 0.5 * a01(ruido(n, 1.6, 30.0, 300.0))), 0.0, 1.0)


def mugre(n=1024):
    # mugre: nube suave de varias escalas, con grano; nada de manchones de bordes duros
    nube = a01(0.65 * ruido(n, 2.2, 1.0, 12.0) + 0.35 * ruido(n, 1.8, 8.0, 90.0))
    grano = a01(ruido(n, 1.2, 80.0, 500.0))
    manchon = np.clip(0.85 * nube + 0.15 * grano, 0.0, 1.0)
    escurrido = escurridos(n)
    agua = ecualizar(torcer(ruido(n, 2.1, 1.5, 14.0), amp=55.0))
    variacion = a01(ruido(n, 1.8, 6.0, 140.0))
    return np.stack([manchon, escurrido, agua, variacion], axis=-1)


# ---------------------------------------------------------------- vista previa

def previa(desc, mug):
    """Lo que hará el shader sobre un muro beige de 2.4 × 2.4 m con cuatro niveles de
    deterioro (sin luz: solo color), para revisar sin abrir Unity."""
    n = 768
    idx = (np.arange(n) * desc.shape[0] // n)
    d = desc[idx][:, idx]
    m = mug[(np.arange(n) * mug.shape[0] // n)][:, (np.arange(n) * mug.shape[0] // n)]
    pintura = np.array([0.72, 0.66, 0.55], np.float32)
    sustrato = np.array([0.46, 0.44, 0.40], np.float32)
    tiras = []
    for cantidad in (0.08, 0.22, 0.38, 0.55):
        t = 1.0 - cantidad
        cae = suave(t - 0.012, t + 0.012, d[..., 0])[..., None]
        borde = np.clip(1.0 - np.abs(d[..., 0] - t) / 0.02, 0, 1)[..., None]
        sus = sustrato * (0.78 + 0.44 * d[..., 3:4]) * (1.0 - 0.45 * np.clip(1 - (d[..., 0:1] - t) / 0.04, 0, 1) * cae)
        pin = pintura * (0.92 + 0.16 * d[..., 2:3]) * (1.0 - 0.5 * d[..., 1:2] * (1 - cae)) + 0.12 * borde * (1 - cae)
        col = pin * (1 - cae) + sus * cae
        suc = suave(0.35, 1.0, m[..., 0:1]) * 0.45
        col = col * (1 - suc) + col * np.array([0.55, 0.47, 0.36]) * suc
        esc = m[..., 1:2] * 0.5
        col = col * (1 - esc) + col * np.array([0.62, 0.52, 0.40]) * esc * 0.5
        tiras.append(col)
    img = np.concatenate(tiras, axis=1)
    return np.concatenate([img, np.ones(img.shape[:2] + (1,), np.float32)], axis=-1)


def main():
    os.makedirs(UNITY, exist_ok=True)
    d = descascarado()
    guardar_png(os.path.join(UNITY, "T_Terror_Descascarado.png"), d)
    print("T_Terror_Descascarado.png", d.shape)
    m = mugre()
    guardar_png(os.path.join(UNITY, "T_Terror_Mugre.png"), m)
    print("T_Terror_Mugre.png", m.shape)
    if "--prueba" in sys.argv:
        os.makedirs(PREVIAS, exist_ok=True)
        guardar_png(os.path.join(PREVIAS, "previa_deterioro.png"), previa(d, m))
        print("previa en", PREVIAS)


if __name__ == "__main__":
    main()
