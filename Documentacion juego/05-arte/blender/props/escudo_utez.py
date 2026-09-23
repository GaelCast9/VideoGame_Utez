import bpy, sys, os
import numpy as np
# Cambia el escudo de la sudadera en la hoja del personaje: ARKHAM / EST. 1923 / UNIVERSITY
# -> UTEZ / EMILIANO ZAPATA / UNIVERSIDAD, con la misma letra de losa, contorno y desgaste.
# La gárgola del escudo y los cordones de la capucha se quedan como están.
#   1) escudo_texto.ps1 dibuja el texto en arco (máscara blanca sobre negro)
#   2) este script borra las letras viejas (las rellena con la tela de alrededor) y estampa
#      las nuevas con el color, la sombra de los pliegues y el desgaste de la original.
# Sale ~/Downloads/TN_UTEZ_PropsBake/ref_personaje_hoja_utez.png: 13_personaje.py la usa
# para pintar (las medidas siguen saliendo de la hoja original).
#   blender -b --python props/escudo_utez.py
HOJA = r"C:\Users\oscar\Documents\Documentacion juego\05-arte\referencias\personaje_hoja_original.jpg"
BAKE = os.path.join(os.path.expanduser("~"), "Downloads", "TN_UTEZ_PropsBake")
TEXTO = os.path.join(BAKE, "escudo_utez_texto.png")
SALIDA = os.path.join(BAKE, "ref_personaje_hoja_utez.png")
X0, Y0 = 440, 420                    # esquina de la región del texto (escudo_texto.ps1)


def cargar(ruta):
    img = bpy.data.images.load(ruta, check_existing=False)
    w, h = img.size
    a = np.array(img.pixels[:], dtype=np.float32).reshape(h, w, 4)[::-1].copy()
    bpy.data.images.remove(img)
    return a


def dilatar(m, r):
    out = m.copy()
    for dy in range(-r, r + 1):
        for dx in range(-r, r + 1):
            if dx * dx + dy * dy <= r * r:
                out |= np.roll(np.roll(m, dy, 0), dx, 1)
    return out


def borroso(a, pasos):
    for _ in range(pasos):
        a = (a + np.roll(a, 1, 0) + np.roll(a, -1, 0) + np.roll(a, 1, 1) + np.roll(a, -1, 1)) / 5.0
    return a


px = cargar(HOJA)[..., :3]
H, W, _ = px.shape
lum = px @ np.array([0.30, 0.59, 0.11], dtype=np.float32)
sat = px.max(2) - px.min(2)
yy, xx = np.mgrid[0:H, 0:W]


def caja(x0, x1, y0, y1):
    return (xx >= x0) & (xx < x1) & (yy >= y0) & (yy < y1)


# ---- 1) las letras viejas: claras y poco saturadas, dentro de sus cajas
cajas = caja(460, 686, 428, 497) | caja(476, 530, 502, 533) | caja(616, 670, 502, 533) | caja(472, 658, 545, 600)
cajas |= caja(1546, 1596, 432, 604)                      # lo que asoma del escudo en la vista de lado
cordones = (caja(533, 553, 400, 506) | caja(590, 610, 400, 506))
escudo = caja(524, 622, 476, 568)
letras = cajas & ~cordones & ~escudo & (lum > 0.185) & (sat < 0.22)
letras = dilatar(letras, 3) & cajas & ~cordones & ~escudo
print("píxeles de letra a borrar:", int(letras.sum()))

# el color del estampado original (lo más claro de ARKHAM)
m_ark = caja(460, 648, 428, 497) & ~cordones & ~escudo & (lum > 0.30)
color_print = np.median(px[m_ark], axis=0)
print("color del estampado:", np.round(color_print, 3))

# ---- 2) rellenar con la tela: difusión desde el borde + grano parecido al de la tela
relleno = px.copy()
# los cordones (claros) no deben teñir el relleno: se rellenan también y al final se reponen
letras = letras | (cordones & cajas)
conocido = (~letras).astype(np.float32)
relleno[letras] = 0.0
for _ in range(140):
    acc = np.zeros_like(relleno)
    peso = np.zeros_like(conocido)
    for dy, dx in ((1, 0), (-1, 0), (0, 1), (0, -1)):
        acc += np.roll(np.roll(relleno * conocido[..., None], dy, 0), dx, 1)
        peso += np.roll(np.roll(conocido, dy, 0), dx, 1)
    nuevo = letras & (peso > 0)
    relleno[nuevo] = acc[nuevo] / peso[nuevo][:, None]
    conocido = np.where(nuevo, 1.0, conocido)
rng = np.random.default_rng(4)
grano = borroso(rng.normal(0.0, 1.0, (H, W)).astype(np.float32), 1) * 0.020
relleno[letras] += grano[letras][:, None] * np.array([1.0, 0.75, 0.75])
px2 = relleno

# ---- 3) el estampado nuevo
t = cargar(TEXTO)[..., 0]
th, tw = t.shape
region = (slice(Y0, Y0 + th), slice(X0, X0 + tw))
lleno = t > 0.5
contorno = dilatar(lleno, 4) & ~dilatar(lleno, 2)          # el filete del estilo universitario
alfa = np.maximum(t, contorno.astype(np.float32) * 0.9)
# desgaste: grietas (bandas finas de un ruido) y parches gastados
r1 = borroso(rng.normal(0.0, 1.0, (th, tw)).astype(np.float32), 9)
r1 = (r1 - r1.mean()) / (r1.std() + 1e-6)
grietas = np.clip(1.0 - np.abs(r1) * 10.0, 0.0, 1.0)
r2 = borroso(rng.normal(0.0, 1.0, (th, tw)).astype(np.float32), 12)
r2 = (r2 - r2.min()) / (r2.max() - r2.min() + 1e-6)
motas = borroso((rng.random((th, tw)) < 0.015).astype(np.float32), 1) * 3.0
alfa = alfa * (1.0 - 0.85 * grietas) * (0.55 + 0.45 * r2) * (1.0 - 0.7 * motas)
# la sombra de los pliegues de la tela pasa por encima del estampado
tela = px2[region] @ np.array([0.30, 0.59, 0.11], dtype=np.float32)
sombra = np.clip(borroso(tela, 2) / np.median(tela), 0.55, 1.35)
estampa = color_print[None, None, :] * sombra[..., None]
px2[region] = px2[region] * (1.0 - alfa[..., None]) + estampa * alfa[..., None]
# los cordones van por encima del estampado: se reponen del original
px2[cordones] = px[cordones]

out = bpy.data.images.new("hoja_utez", W, H, alpha=False)
a = np.ones((H, W, 4), np.float32)
a[..., :3] = np.clip(px2, 0.0, 1.0)
out.pixels = a[::-1].ravel()
out.filepath_raw = SALIDA
out.file_format = "PNG"
out.save()
print("listo", SALIDA)
