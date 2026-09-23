"""
sintetizar.py — sonidos del juego hechos por codigo (sin librerias externas).

    python sintetizar.py [carpeta de salida]

Escribe WAV mono de 16 bits a 44.1 kHz en `../../..*/Assets/_Project/Audio/SFX` (o en la
carpeta que se le pase). Todo es sintesis fisica sencilla:

  - golpe = transitorio (ruido muy corto filtrado) + cuerpo (senos que se apagan).
  - el material se decide con las frecuencias del cuerpo y con cuanto tardan en apagarse:
    el vidrio son muchos parciales altos y cortos, el metal pocos y largos, la madera
    pocos y bajos, la piedra casi puro golpe.
  - lo que rebota (lata, engrane) repite el golpe varias veces, cada vez mas bajito.
  - el motor de la grabadora es un zumbido de 50 Hz con sus armonicos + siseo de cinta,
    con cruce al final para que el loop no truene.

Asi no hace falta bajar bancos de sonido (ni su licencia) y cualquier golpe se puede
retocar cambiando numeros.
"""
import array
import math
import os
import random
import struct
import sys
import wave

SR = 44100
rnd = random.Random(7)


# ------------------------------------------------------------------ utilidades

def vacio(dur):
    return [0.0] * int(SR * dur)


def ruido(dur):
    return [rnd.uniform(-1.0, 1.0) for _ in range(int(SR * dur))]


def env(n, ataque, caida, potencia=1.0):
    """Sobre exponencial: sube en `ataque` s y cae con constante `caida` s."""
    a = max(1, int(SR * ataque))
    out = []
    for i in range(n):
        subida = min(1.0, i / a)
        out.append(subida * math.exp(-i / (SR * caida)) ** potencia)
    return out


def aplicar(s, e):
    return [x * y for x, y in zip(s, e)]


def mezclar(destino, s, inicio=0.0, gan=1.0):
    i0 = int(SR * inicio)
    if len(destino) < i0 + len(s):
        destino.extend([0.0] * (i0 + len(s) - len(destino)))
    for i, x in enumerate(s):
        destino[i0 + i] += x * gan
    return destino


def biquad(s, tipo, f0, q):
    """Filtro biquad (RBJ). tipo: lp, hp, bp."""
    w0 = 2.0 * math.pi * f0 / SR
    c, sn = math.cos(w0), math.sin(w0)
    alfa = sn / (2.0 * q)
    if tipo == "lp":
        b0, b1, b2 = (1 - c) / 2, 1 - c, (1 - c) / 2
    elif tipo == "hp":
        b0, b1, b2 = (1 + c) / 2, -(1 + c), (1 + c) / 2
    else:
        b0, b1, b2 = alfa, 0.0, -alfa
    a0, a1, a2 = 1 + alfa, -2 * c, 1 - alfa
    b0, b1, b2, a1, a2 = b0 / a0, b1 / a0, b2 / a0, a1 / a0, a2 / a0
    out = []
    x1 = x2 = y1 = y2 = 0.0
    for x in s:
        y = b0 * x + b1 * x1 + b2 * x2 - a1 * y1 - a2 * y2
        out.append(y)
        x2, x1 = x1, x
        y2, y1 = y1, y
    return out


def modal(parciales, dur):
    """parciales = [(frecuencia, ganancia, segundos en apagarse)]."""
    n = int(SR * dur)
    out = [0.0] * n
    for f, g, caida in parciales:
        fase = rnd.uniform(0, math.tau)
        w = 2.0 * math.pi * f / SR
        k = 1.0 / (SR * caida)
        for i in range(n):
            out[i] += g * math.sin(w * i + fase) * math.exp(-i * k)
    return out


def transitorio(dur, f0, q, caida):
    return aplicar(biquad(ruido(dur), "bp", f0, q), env(int(SR * dur), 0.0005, caida))


def normalizar(s, pico=0.89):
    m = max(abs(x) for x in s) or 1.0
    return [x * (pico / m) for x in s]


def suavizar_bordes(s, ms=4.0):
    n = int(SR * ms / 1000.0)
    for i in range(min(n, len(s))):
        k = i / n
        s[i] *= k
        s[-1 - i] *= k
    return s


def cruzar(s, ms=25.0):
    """Deja el buffer listo para loop: la cola se cruza sobre la cabeza."""
    n = int(SR * ms / 1000.0)
    if len(s) <= 2 * n:
        return s
    cuerpo = s[:-n]
    cola = s[-n:]
    for i in range(n):
        k = i / n
        cuerpo[i] = cuerpo[i] * k + cola[i] * (1.0 - k)
    return cuerpo


def guardar(nombre, s, carpeta, pico=0.89):
    s = normalizar(suavizar_bordes(list(s)), pico)
    datos = array.array("h", (int(max(-1.0, min(1.0, x)) * 32767) for x in s))
    ruta = os.path.join(carpeta, nombre + ".wav")
    with wave.open(ruta, "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(datos.tobytes())
    print(f"  {nombre}.wav  {len(s) / SR:.2f} s")


# ------------------------------------------------------------------ materiales

def inarmonicos(f0, n, disp=1.0):
    """Frecuencias de un cuerpo solido: no son multiplos exactos."""
    base = [1.0, 1.73, 2.41, 3.22, 4.51, 5.37, 6.63, 7.91, 9.24, 10.8]
    return [f0 * base[i % len(base)] * (1.0 + disp * rnd.uniform(-0.04, 0.04)) for i in range(n)]


def vidrio(semilla):
    rnd.seed(semilla)
    s = vacio(0.9)
    # el estallido
    mezclar(s, aplicar(biquad(ruido(0.18), "hp", 2200, 0.8), env(int(SR * 0.18), 0.001, 0.035)), 0.0, 0.9)
    mezclar(s, transitorio(0.03, 5200, 1.2, 0.006), 0.0, 0.8)
    # esquirlas que caen
    for k in range(14):
        f = rnd.uniform(1800, 6500)
        t = rnd.uniform(0.02, 0.62)
        cai = rnd.uniform(0.02, 0.06)
        mezclar(s, modal([(f, 1.0, cai), (f * 1.87, 0.5, cai * 0.7)], cai * 4), t,
                rnd.uniform(0.10, 0.35))
    return s


def ceramica(semilla):
    rnd.seed(semilla)
    s = vacio(0.6)
    mezclar(s, transitorio(0.02, 3000, 0.9, 0.005), 0.0, 0.9)
    mezclar(s, modal([(f, 1.0 / (1 + i), 0.09 / (1 + 0.5 * i)) for i, f in enumerate(inarmonicos(900, 5))], 0.35),
            0.0, 0.8)
    for k in range(6):
        f = rnd.uniform(900, 2600)
        t = rnd.uniform(0.05, 0.4)
        mezclar(s, modal([(f, 1.0, 0.04)], 0.16), t, rnd.uniform(0.08, 0.22))
    return s


def metal(semilla, f0=520.0, largo=1.1, golpes=1):
    rnd.seed(semilla)
    s = vacio(largo + 0.3 * golpes)
    t = 0.0
    g = 1.0
    for k in range(golpes):
        mezclar(s, transitorio(0.02, 3800, 1.0, 0.004), t, 0.5 * g)
        parc = [(f, 1.0 / (1 + 0.7 * i), largo * (0.9 - 0.08 * i))
                for i, f in enumerate(inarmonicos(f0 * rnd.uniform(0.95, 1.05), 7))]
        mezclar(s, modal(parc, largo), t, 0.8 * g)
        t += rnd.uniform(0.09, 0.2)
        g *= 0.55
    return s


def lata(semilla):
    rnd.seed(semilla)
    s = vacio(1.2)
    t, g = 0.0, 1.0
    for k in range(5):
        mezclar(s, transitorio(0.012, 4200, 1.1, 0.003), t, 0.6 * g)
        parc = [(f, 1.0 / (1 + i), 0.13 - 0.012 * i) for i, f in enumerate(inarmonicos(1150 * rnd.uniform(0.9, 1.1), 6))]
        mezclar(s, modal(parc, 0.30), t, 0.7 * g)
        t += rnd.uniform(0.06, 0.16)
        g *= 0.62
    return s


def madera(semilla, f0=150.0):
    """Libro: golpe sordo y hojas."""
    rnd.seed(semilla)
    s = vacio(0.5)
    mezclar(s, modal([(f0, 1.0, 0.10), (f0 * 2.3, 0.5, 0.06), (f0 * 3.9, 0.25, 0.04)], 0.30), 0.0, 0.9)
    mezclar(s, aplicar(biquad(ruido(0.05), "lp", 900, 0.8), env(int(SR * 0.05), 0.001, 0.012)), 0.0, 0.7)
    # hojas
    mezclar(s, aplicar(biquad(ruido(0.22), "hp", 3000, 0.7), env(int(SR * 0.22), 0.01, 0.06)), 0.01, 0.22)
    return s


def piedra(semilla, f0=210.0, grava=0.35):
    rnd.seed(semilla)
    s = vacio(0.6)
    mezclar(s, transitorio(0.015, 1500, 0.8, 0.004), 0.0, 0.8)
    mezclar(s, modal([(f0, 1.0, 0.05), (f0 * 1.9, 0.6, 0.035), (f0 * 3.4, 0.3, 0.02)], 0.2), 0.0, 0.9)
    for k in range(4):
        mezclar(s, aplicar(biquad(ruido(0.04), "bp", rnd.uniform(1200, 3500), 1.2),
                           env(int(SR * 0.04), 0.001, 0.01)), rnd.uniform(0.03, 0.35), grava)
    return s


def plastico(semilla):
    """Teclado: carcasa hueca y teclas."""
    rnd.seed(semilla)
    s = vacio(0.7)
    mezclar(s, modal([(f, 1.0 / (1 + i), 0.05) for i, f in enumerate(inarmonicos(380, 4))], 0.22), 0.0, 0.85)
    mezclar(s, aplicar(biquad(ruido(0.06), "bp", 1800, 0.9), env(int(SR * 0.06), 0.001, 0.015)), 0.0, 0.5)
    for k in range(7):
        mezclar(s, aplicar(biquad(ruido(0.02), "bp", rnd.uniform(2000, 4500), 1.5),
                           env(int(SR * 0.02), 0.0005, 0.005)), rnd.uniform(0.01, 0.45),
                rnd.uniform(0.15, 0.4))
    return s


def grapadora(semilla):
    rnd.seed(semilla)
    s = metal(semilla, f0=900.0, largo=0.45, golpes=2)
    mezclar(s, aplicar(biquad(ruido(0.03), "bp", 1500, 1.0), env(int(SR * 0.03), 0.001, 0.008)), 0.0, 0.4)
    return s


# ---------------------------------------------------------------- grabadora

def motor(dur=2.4, base=50.0, siseo=0.22):
    """Zumbido del motor + siseo de cinta, listo para loop."""
    rnd.seed(101)
    n = int(SR * dur)
    s = [0.0] * n
    for k, g in ((1, 1.0), (2, 0.45), (3, 0.3), (4, 0.12), (6, 0.07)):
        f = base * k
        w = 2.0 * math.pi * f / SR
        fase = rnd.uniform(0, math.tau)
        for i in range(n):
            s[i] += g * math.sin(w * i + fase)
    # el motor no es perfecto: le sube y baja un poco
    w2 = 2.0 * math.pi * 3.1 / SR
    for i in range(n):
        s[i] *= 0.85 + 0.15 * math.sin(w2 * i)
    hiss = biquad(biquad(ruido(dur), "hp", 1800, 0.7), "lp", 9000, 0.7)
    for i in range(n):
        s[i] = s[i] * 0.5 + hiss[i] * siseo
    return cruzar(s, 40.0)


def clic_mecanico(semilla, fuerte=True):
    rnd.seed(semilla)
    s = vacio(0.35)
    mezclar(s, aplicar(biquad(ruido(0.02), "bp", 2400, 0.9), env(int(SR * 0.02), 0.0004, 0.004)), 0.0,
            0.9 if fuerte else 0.6)
    mezclar(s, modal([(120, 1.0, 0.05), (260, 0.5, 0.03)], 0.2), 0.002, 0.7 if fuerte else 0.4)
    if fuerte:
        # el solenoide del relevador
        mezclar(s, aplicar(biquad(ruido(0.012), "bp", 900, 1.2), env(int(SR * 0.012), 0.0003, 0.003)), 0.03, 0.5)
    return s


def frenada():
    """Al terminar de grabar: clic y el motor bajando de vueltas."""
    rnd.seed(303)
    s = vacio(0.8)
    mezclar(s, clic_mecanico(304, fuerte=False), 0.0, 1.0)
    n = int(SR * 0.55)
    caida = [0.0] * n
    fase = 0.0
    for i in range(n):
        t = i / n
        f = 52.0 * (1.0 - 0.75 * t)
        fase += 2.0 * math.pi * f / SR
        caida[i] = (math.sin(fase) + 0.4 * math.sin(2 * fase)) * (1.0 - t) ** 1.5
    mezclar(s, caida, 0.03, 0.7)
    hiss = biquad(ruido(0.5), "hp", 2500, 0.7)
    mezclar(s, aplicar(hiss, env(int(SR * 0.5), 0.005, 0.12)), 0.03, 0.12)
    return s


# ------------------------------------------------------------------ programa

PLAN = [
    ("Impacto_Vidrio_1", lambda: vidrio(11), 0.92),
    ("Impacto_Vidrio_2", lambda: vidrio(12), 0.92),
    ("Impacto_Vidrio_3", lambda: vidrio(13), 0.92),
    ("Impacto_Ceramica_1", lambda: ceramica(21), 0.9),
    ("Impacto_Ceramica_2", lambda: ceramica(22), 0.9),
    ("Impacto_Metal_1", lambda: metal(31, 520.0, 1.1), 0.9),
    ("Impacto_Metal_2", lambda: metal(32, 700.0, 0.9), 0.9),
    ("Impacto_Metal_3", lambda: metal(33, 430.0, 1.3, golpes=2), 0.9),
    ("Impacto_Lata_1", lambda: lata(41), 0.85),
    ("Impacto_Lata_2", lambda: lata(42), 0.85),
    ("Impacto_Libro_1", lambda: madera(51, 150.0), 0.88),
    ("Impacto_Libro_2", lambda: madera(52, 132.0), 0.88),
    ("Impacto_Piedra_1", lambda: piedra(61, 210.0), 0.88),
    ("Impacto_Piedra_2", lambda: piedra(62, 260.0), 0.88),
    ("Impacto_Ladrillo_1", lambda: piedra(71, 120.0, grava=0.5), 0.9),
    ("Impacto_Ladrillo_2", lambda: piedra(72, 140.0, grava=0.55), 0.9),
    ("Impacto_Plastico_1", lambda: plastico(81), 0.85),
    ("Impacto_Plastico_2", lambda: plastico(82), 0.85),
    ("Impacto_Grapadora_1", lambda: grapadora(91), 0.88),
    ("Impacto_Grapadora_2", lambda: grapadora(92), 0.88),
    ("Grabadora_Motor", lambda: motor(2.4), 0.6),
    ("Grabadora_Zumbido", lambda: motor(3.0, base=50.0, siseo=0.1), 0.35),
    ("Grabadora_Inicio", lambda: clic_mecanico(201), 0.85),
    ("Grabadora_Fin", lambda: frenada(), 0.8),
]

if __name__ == "__main__":
    carpeta = sys.argv[1] if len(sys.argv) > 1 else os.path.join(
        r"C:\Users\oscar\Documents\GitHub\TurnoNocturnoUTEZ\TurnoNocturnoUTEZ\Assets\_Project\Audio", "SFX")
    os.makedirs(carpeta, exist_ok=True)
    print("sonidos ->", carpeta)
    for nombre, hacer, pico in PLAN:
        guardar(nombre, hacer(), carpeta, pico)
    print(f"{len(PLAN)} sonidos listos")
