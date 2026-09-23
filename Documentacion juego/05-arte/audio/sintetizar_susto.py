"""
Los dos sonidos del susto de VER al monstruo (tema de terror, 2026-09-19). Son nuestros
(sintetizados), así que no tienen licencia de terceros.

  Tension/Avistamiento_Golpe.wav    golpe grave: un subgrave que cae de 72 a 38 Hz, con el
                                    chasquido del golpe y un retumbe que se apaga en 2 s.
  Tension/Avistamiento_Zumbido.wav  zumbido de oído: dos tonos agudos que baten (7.6 kHz), como
                                    el pitido que queda después de un susto; entra, se sostiene
                                    y se va en 4 s.

Los toca SonidosJuego.Avistamiento() (lo llama Avistamiento.cs la primera vez que el monstruo
entra a la vista). Se corre con el Python de Blender (numpy):
  "C:/Program Files/Blender Foundation/Blender 5.2/5.2/python/bin/python.exe" sintetizar_susto.py
Después: Tools → TurnoNocturno → Sonido → 1 - Banco y lanzables.
"""
import os
import wave

import numpy as np

UNITY = r"C:\Users\oscar\Documents\GitHub\TurnoNocturnoUTEZ\TurnoNocturnoUTEZ\Assets\_Project\Audio\Tension"
TASA = 44100
rng = np.random.default_rng(20260919)


def escribir(ruta, lr):
    lr = np.clip(lr, -1.0, 1.0)
    datos = (lr.T * 32767.0).astype("<i2")
    with wave.open(ruta, "wb") as w:
        w.setnchannels(2)
        w.setsampwidth(2)
        w.setframerate(TASA)
        w.writeframes(datos.tobytes())


def pasabajos(x, fc):
    """Un polo, dos veces (12 dB/octava)."""
    a = 1.0 - np.exp(-2.0 * np.pi * fc / TASA)
    for _ in range(2):
        y = np.empty_like(x)
        acc = 0.0
        for i in range(len(x)):
            acc += a * (x[i] - acc)
            y[i] = acc
        x = y
    return x


def normalizar(x, pico_db):
    return x * (10 ** (pico_db / 20.0) / max(1e-9, np.abs(x).max()))


def golpe():
    dur = 2.8
    t = np.arange(int(TASA * dur)) / TASA
    f = 38.0 + (72.0 - 38.0) * np.exp(-t / 0.25)          # el tono cae
    fase = 2.0 * np.pi * np.cumsum(f) / TASA
    grave = np.sin(fase) * np.exp(-t / 0.75)
    ruido = rng.standard_normal(len(t))
    chasquido = pasabajos(ruido * np.exp(-t / 0.025), 320.0) * 6.0
    retumbe = pasabajos(ruido, 85.0) * np.exp(-t / 1.1) * 9.0
    mezcla = grave + 0.5 * chasquido + 0.6 * retumbe
    n = int(0.05 * TASA)
    mezcla[-n:] *= np.linspace(1.0, 0.0, n)
    mezcla = normalizar(mezcla, -1.0)
    retardo = int(0.007 * TASA)                           # un poco de anchura
    derecha = np.concatenate([np.zeros(retardo), mezcla[:-retardo]])
    return np.stack([mezcla, derecha])


def zumbido():
    dur = 4.0
    t = np.arange(int(TASA * dur)) / TASA
    entra = np.clip(t / 0.35, 0.0, 1.0)
    entra = entra * entra * (3.0 - 2.0 * entra)
    sale = np.where(t < 1.6, 1.0, np.exp(-(t - 1.6) / 0.7))
    env = entra * sale
    canales = []
    for f1, f2 in ((7600.0, 7690.0), (7620.0, 7705.0)):   # cada oído un poco distinto
        tono = (0.6 * np.sin(2 * np.pi * f1 * t + 0.3 * np.sin(2 * np.pi * 5.0 * t))
                + 0.4 * np.sin(2 * np.pi * f2 * t))
        silbido = rng.standard_normal(len(t))
        silbido = silbido - pasabajos(silbido, 5000.0)    # solo lo agudo
        canales.append((tono + 0.05 * silbido) * env)
    lr = np.stack(canales)
    n = int(0.05 * TASA)
    lr[:, -n:] *= np.linspace(1.0, 0.0, n)
    return normalizar(lr, -14.0)


def main():
    os.makedirs(UNITY, exist_ok=True)
    escribir(os.path.join(UNITY, "Avistamiento_Golpe.wav"), golpe())
    escribir(os.path.join(UNITY, "Avistamiento_Zumbido.wav"), zumbido())
    print("listo:", UNITY)


if __name__ == "__main__":
    main()
