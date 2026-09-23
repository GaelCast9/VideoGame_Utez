"""
Analiza los WAV descargados (duración, canales, nivel pico y RMS, silencio al empezar).
Se corre con el Python de Blender (trae numpy; en la consola de Windows no hay python):

  "C:/Program Files/Blender Foundation/Blender 5.2/blender.exe" -b --python analizar.py -- <carpeta>
"""
import os
import sys
import wave

import numpy as np

argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
carpeta = argv[0] if argv else os.path.join(os.path.dirname(__file__), "descargas", "mixkit")


def leer(ruta):
    with wave.open(ruta, "rb") as w:
        n, canales, ancho, tasa = w.getnframes(), w.getnchannels(), w.getsampwidth(), w.getframerate()
        datos = w.readframes(n)
    if ancho == 2:
        x = np.frombuffer(datos, dtype="<i2").astype(np.float32) / 32768.0
    elif ancho == 3:
        b = np.frombuffer(datos, dtype=np.uint8).reshape(-1, 3)
        v = (b[:, 0].astype(np.int32) | (b[:, 1].astype(np.int32) << 8) | (b[:, 2].astype(np.int32) << 16))
        v = np.where(v >= 1 << 23, v - (1 << 24), v)
        x = v.astype(np.float32) / float(1 << 23)
    elif ancho == 4:
        x = np.frombuffer(datos, dtype="<i4").astype(np.float32) / 2147483648.0
    else:
        x = (np.frombuffer(datos, dtype=np.uint8).astype(np.float32) - 128.0) / 128.0
    return x.reshape(-1, canales), tasa, ancho


def db(v):
    return 20.0 * np.log10(max(v, 1e-9))


for nombre in sorted(os.listdir(carpeta)):
    if not nombre.lower().endswith(".wav"):
        continue
    try:
        x, tasa, ancho = leer(os.path.join(carpeta, nombre))
    except Exception as e:
        print(f"{nombre}: ERROR {e}")
        continue
    mono = x.mean(axis=1)
    pico = float(np.abs(mono).max())
    rms = float(np.sqrt((mono ** 2).mean()))
    umbral = max(pico * 0.05, 1e-4)
    arranque = int(np.argmax(np.abs(mono) > umbral)) / tasa
    print(f"{nombre:44s} {x.shape[1]}ch {tasa}Hz {ancho * 8}bit {len(mono) / tasa:6.2f}s "
          f"pico {db(pico):6.1f} dB  rms {db(rms):6.1f} dB  silencio {arranque * 1000:5.0f} ms")
