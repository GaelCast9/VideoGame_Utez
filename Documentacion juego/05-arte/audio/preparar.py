"""
Prepara los sonidos descargados (descargas/mixkit y descargas/kenney) y los deja en Unity
(Assets/_Project/Audio/<Grupo>/) con nombres en español. Ver LEEME.md y CREDITOS.md.

Qué les hace a los WAV de Mixkit (los OGG de Kenney se copian tal cual: ya vienen parejos):
  · "golpe": quita el silencio del principio (la tecla y el sonido deben ir juntos), corta lo
    que sobra con un desvanecido y lo normaliza a -1 dB de pico,
  · "recorte": saca un pedazo (un solo latido de una grabación de muchos),
  · "bucle": lo deja repitiéndose sin corte (el final se funde con el principio) y lo nivela
    por volumen promedio, para que los ambientes suenen parejos entre sí,
  · mono para lo que suena en 3D (Unity lo ubica en el espacio; en estéreo no se puede).

Se corre con el Python de Blender (trae numpy):
  "C:/Program Files/Blender Foundation/Blender 5.2/blender.exe" -b --python preparar.py
"""
import os
import shutil
import wave

import numpy as np

AQUI = os.path.dirname(os.path.abspath(__file__))
MIXKIT = os.path.join(AQUI, "descargas", "mixkit")
KENNEY = os.path.join(AQUI, "descargas", "kenney")
UNITY = r"C:\Users\oscar\Documents\GitHub\TurnoNocturnoUTEZ\TurnoNocturnoUTEZ\Assets\_Project\Audio"

# (id de Mixkit, grupo, nombre, modo, opciones)
#   golpe:   dur = segundos que se dejan; pico = dB de pico
#   recorte: desde, hasta (segundos)
#   bucle:   cruce = segundos que se funden; rms = dB de volumen promedio
MIXKIT_A_UNITY = [
    # jugador (la respiración es suya: estéreo, se oye adentro de la cabeza)
    (2232, "Jugador", "Respiracion_Agitada", "bucle", dict(cruce=0.6, rms=-22, mono=False)),
    (495, "Jugador", "Latido_1", "recorte", dict(desde=0.22, hasta=0.95, mono=False)),
    (495, "Jugador", "Latido_2", "recorte", dict(desde=1.12, hasta=1.85, mono=False)),
    (493, "Jugador", "Latido_Fuerte", "recorte", dict(desde=0.03, hasta=0.58, mono=False)),
    (2582, "Jugador", "Linterna_Clic_1", "golpe", dict(dur=0.35)),
    (2579, "Jugador", "Linterna_Clic_2", "golpe", dict(dur=0.2)),
    (1489, "Jugador", "Lanzar_1", "golpe", dict(dur=1.0, pico=-3)),
    (2605, "Jugador", "Lanzar_2", "golpe", dict(dur=0.9, pico=-3)),
    (2858, "Jugador", "Bateria_Clic", "golpe", dict(dur=0.6)),
    # mundo
    (1534, "Mundo", "Casillero_Abre", "golpe", dict(dur=2.0)),
    (201, "Mundo", "Casillero_Cierra", "golpe", dict(dur=1.6)),
    (195, "Mundo", "Puerta_Abre_1", "golpe", dict(dur=2.4)),
    (189, "Mundo", "Puerta_Cierra_1", "golpe", dict(dur=2.2)),
    (196, "Mundo", "Puerta_Portazo", "golpe", dict(dur=0.6)),
    (2842, "Mundo", "Puerta_Llave", "golpe", dict(dur=2.3)),
    (200, "Mundo", "Porton_Abre", "golpe", dict(dur=2.5)),
    (2602, "Mundo", "Panel_Encendido", "golpe", dict(dur=4.5, pico=-2)),
    (1808, "Mundo", "Panel_Interruptor", "golpe", dict(dur=0.9)),
    (2132, "Mundo", "Panel_Zumbido", "bucle", dict(cruce=1.0, rms=-26)),
    (910, "Mundo", "Lamparas_Zumbido", "bucle", dict(cruce=0.8, rms=-26)),
    (3096, "Mundo", "Grabadora_Boton", "golpe", dict(dur=1.2)),
    # ambiente: las camas en estéreo (suenan por todos lados), los sustos en mono (vienen de un lugar)
    (2482, "Ambiente", "Ambiente_Terror", "bucle", dict(cruce=3.0, rms=-24, mono=False)),
    (1172, "Ambiente", "Viento_Interior", "bucle", dict(cruce=2.0, rms=-26, mono=False)),
    (1275, "Ambiente", "Aullido_Interior", "bucle", dict(cruce=2.0, rms=-28, mono=False)),
    (2500, "Ambiente", "Ambiente_Tumba", "bucle", dict(cruce=3.0, rms=-26, mono=False)),
    (1879, "Ambiente", "Goteo", "bucle", dict(cruce=0.5, rms=-30)),
    (337, "Ambiente", "Susto_Crujido", "golpe", dict(dur=1.0)),
    (197, "Ambiente", "Susto_Golpes", "golpe", dict(dur=1.15)),
    (820, "Ambiente", "Susto_Herramienta", "golpe", dict(dur=0.75)),
    (2839, "Ambiente", "Susto_Llaves", "golpe", dict(dur=1.1)),
    # monstruo
    (2240, "Monstruo", "Respira_1", "golpe", dict(dur=5.2, pico=-3)),
    (2234, "Monstruo", "Respira_2", "golpe", dict(dur=3.4, pico=-3)),
    (1978, "Monstruo", "Respira_3", "golpe", dict(dur=4.3, pico=-3)),
    (1956, "Monstruo", "Grune_1", "golpe", dict(dur=2.2)),
    (1966, "Monstruo", "Grune_2", "golpe", dict(dur=1.6)),
    (1973, "Monstruo", "Grune_3", "golpe", dict(dur=3.1)),
    (1957, "Monstruo", "Grune_4", "golpe", dict(dur=2.0)),
    (1963, "Monstruo", "Grito_1", "golpe", dict(dur=2.2)),
    (307, "Monstruo", "Grito_2", "golpe", dict(dur=3.6)),
    (1975, "Monstruo", "Paso_1", "golpe", dict(dur=1.0)),
    (1974, "Monstruo", "Paso_2", "golpe", dict(dur=1.2)),
    (2233, "Monstruo", "Jadeo", "golpe", dict(dur=2.1)),
    (2235, "Monstruo", "Atrapa", "golpe", dict(dur=1.0)),
    # tensión (música de susto: estéreo)
    (565, "Tension", "Golpe_Susto", "golpe", dict(dur=4.2, mono=False)),
    (2484, "Tension", "Inicio_Persecucion", "golpe", dict(dur=12.5, mono=False, pico=-2)),
    (489, "Tension", "Cama_Persecucion", "bucle", dict(cruce=2.0, rms=-20, mono=False)),
    (2630, "Tension", "Fin_Partida", "golpe", dict(dur=8.0, mono=False)),
]

# (paquete de Kenney, archivo, grupo, nombre en Unity)
KENNEY_A_UNITY = []
for i in range(5):
    KENNEY_A_UNITY.append(("kenney_impact-sounds", f"footstep_concrete_00{i}.ogg", "Jugador", f"Paso_Loseta_{i + 1}"))
    KENNEY_A_UNITY.append(("kenney_impact-sounds", f"footstep_wood_00{i}.ogg", "Jugador", f"Paso_Madera_{i + 1}"))
for i in range(4):
    KENNEY_A_UNITY.append(("kenney_rpg-audio", f"cloth{i + 1}.ogg", "Jugador", f"Recoger_{i + 1}"))
KENNEY_A_UNITY += [
    ("kenney_rpg-audio", "handleSmallLeather.ogg", "Jugador", "Recoger_5"),
    ("kenney_rpg-audio", "clothBelt.ogg", "Jugador", "Guardar"),
    ("kenney_rpg-audio", "metalLatch.ogg", "Mundo", "Casillero_Pestillo"),
    ("kenney_rpg-audio", "doorOpen_1.ogg", "Mundo", "Puerta_Abre_2"),
    ("kenney_rpg-audio", "doorOpen_2.ogg", "Mundo", "Puerta_Abre_3"),
    ("kenney_rpg-audio", "doorClose_1.ogg", "Mundo", "Puerta_Cierra_2"),
    ("kenney_rpg-audio", "doorClose_2.ogg", "Mundo", "Puerta_Cierra_3"),
    ("kenney_rpg-audio", "doorClose_4.ogg", "Mundo", "Puerta_Cierra_4"),
    ("kenney_rpg-audio", "metalClick.ogg", "Mundo", "Puerta_Cerrada_1"),
    ("kenney_rpg-audio", "metalLatch.ogg", "Mundo", "Puerta_Cerrada_2"),
    ("kenney_impact-sounds", "impactMetal_light_000.ogg", "Mundo", "Porton_Cerrado"),
    ("kenney_interface-sounds", "glitch_002.ogg", "Mundo", "Panel_Negado"),
    ("kenney_rpg-audio", "creak1.ogg", "Ambiente", "Susto_Rechinido_1"),
    ("kenney_rpg-audio", "creak2.ogg", "Ambiente", "Susto_Rechinido_2"),
    ("kenney_rpg-audio", "creak3.ogg", "Ambiente", "Susto_Rechinido_3"),
    ("kenney_impact-sounds", "impactSoft_heavy_000.ogg", "Monstruo", "Paso_Carne_1"),
    ("kenney_impact-sounds", "impactSoft_heavy_001.ogg", "Monstruo", "Paso_Carne_2"),
    ("kenney_impact-sounds", "impactSoft_heavy_002.ogg", "Monstruo", "Paso_Carne_3"),
    ("kenney_interface-sounds", "click_001.ogg", "UI", "Clic_1"),
    ("kenney_interface-sounds", "click_002.ogg", "UI", "Clic_2"),
    ("kenney_interface-sounds", "click_003.ogg", "UI", "Clic_3"),
    ("kenney_interface-sounds", "open_001.ogg", "UI", "Abrir"),
    ("kenney_interface-sounds", "close_001.ogg", "UI", "Cerrar"),
    ("kenney_interface-sounds", "switch_001.ogg", "UI", "Cambiar_1"),
    ("kenney_interface-sounds", "switch_002.ogg", "UI", "Cambiar_2"),
    ("kenney_interface-sounds", "switch_003.ogg", "UI", "Cambiar_3"),
    ("kenney_interface-sounds", "tick_001.ogg", "UI", "Tick"),
    ("kenney_interface-sounds", "error_004.ogg", "UI", "Error"),
    ("kenney_interface-sounds", "confirmation_001.ogg", "UI", "Confirmar"),
    ("kenney_interface-sounds", "drop_001.ogg", "UI", "Soltar"),
    # campana grave al completar el nivel o escapar (Unity la baja de tono: más solemne)
    ("kenney_impact-sounds", "impactBell_heavy_001.ogg", "Tension", "Fin_Nivel"),
]
# golpes de los lanzables, por material
for grupo, archivos in {
    "Vidrio": ["impactGlass_heavy_000", "impactGlass_heavy_001", "impactGlass_heavy_002"],
    "Ceramica": ["impactPlate_medium_000", "impactPlate_medium_001", "impactPlate_medium_002"],
    "MetalLigero": ["impactMetal_light_000", "impactMetal_light_001", "impactMetal_light_002"],
    "Metal": ["impactMetal_medium_000", "impactMetal_medium_001", "impactMetal_heavy_000"],
    "Lata": ["impactTin_medium_000", "impactTin_medium_001", "impactTin_medium_002"],
    "Plastico": ["impactGeneric_light_000", "impactGeneric_light_001", "impactGeneric_light_002"],
    "Piedra": ["impactMining_000", "impactMining_001", "impactMining_002"],
    "Ladrillo": ["impactMining_003", "impactMining_004", "impactPunch_heavy_000"],
    "Libro": ["impactSoft_medium_000", "impactSoft_medium_001", "impactSoft_medium_002"],
}.items():
    for i, a in enumerate(archivos):
        KENNEY_A_UNITY.append(("kenney_impact-sounds", a + ".ogg", "Impactos", f"{grupo}_{i + 1}"))
for i in range(3):
    KENNEY_A_UNITY.append(("kenney_rpg-audio", f"bookPlace{i + 1}.ogg", "Impactos", f"Libro_{i + 4}"))


# ---------------------------------------------------------------- lectura y escritura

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
    else:
        raise ValueError(f"{ruta}: {ancho * 8} bits no previsto")
    return x.reshape(-1, canales), tasa


def escribir(ruta, x, tasa):
    x = np.clip(x, -1.0, 1.0)
    datos = (x * 32767.0).astype("<i2")
    with wave.open(ruta, "wb") as w:
        w.setnchannels(x.shape[1])
        w.setsampwidth(2)
        w.setframerate(tasa)
        w.writeframes(datos.tobytes())


def db_a_lineal(d):
    return 10.0 ** (d / 20.0)


def rampa(n, sube=True):
    r = 0.5 - 0.5 * np.cos(np.linspace(0.0, np.pi, n, dtype=np.float32))
    return r if sube else r[::-1]


# ---------------------------------------------------------------- los tres modos

def golpe(x, tasa, dur=None, pico=-1.0, **_):
    envolvente = np.abs(x).max(axis=1)
    umbral = float(envolvente.max()) * 0.03
    inicio = int(np.argmax(envolvente > umbral))
    inicio = max(0, inicio - int(0.005 * tasa))      # 5 ms antes del golpe
    x = x[inicio:].copy()
    if dur is not None and len(x) > int(dur * tasa):
        x = x[:int(dur * tasa)].copy()
    # desvanecido al final (60 ms) para que no truene al cortar
    n = min(len(x), int(0.06 * tasa))
    x[-n:] *= rampa(n, sube=False)[:, None]
    return x * (db_a_lineal(pico) / max(1e-6, float(np.abs(x).max())))


def recorte(x, tasa, desde, hasta, pico=-1.0, **_):
    x = x[int(desde * tasa):int(hasta * tasa)].copy()
    n1, n2 = int(0.005 * tasa), int(0.08 * tasa)
    x[:n1] *= rampa(n1)[:, None]
    x[-n2:] *= rampa(n2, sube=False)[:, None]
    return x * (db_a_lineal(pico) / max(1e-6, float(np.abs(x).max())))


def bucle(x, tasa, cruce=1.0, rms=-24.0, **_):
    # fuera el silencio del principio y el desvanecido del final (lo trae el archivo)
    mono = np.abs(x).max(axis=1)
    umbral = float(mono.max()) * 0.02
    i0 = int(np.argmax(mono > umbral))
    i1 = len(mono) - int(np.argmax(mono[::-1] > umbral))
    x = x[i0:i1]
    c = min(int(cruce * tasa), len(x) // 3)
    # el final (últimos c) se funde sobre el principio: al repetir, del último cuadro se pasa
    # al que le seguía en la grabación
    cuerpo = x[:len(x) - c].copy()
    cola = x[len(x) - c:]
    cuerpo[:c] = cuerpo[:c] * rampa(c)[:, None] + cola * rampa(c, sube=False)[:, None]
    actual = float(np.sqrt((cuerpo ** 2).mean()))
    return cuerpo * (db_a_lineal(rms) / max(1e-6, actual))


MODOS = {"golpe": golpe, "recorte": recorte, "bucle": bucle}


def main():
    hechos = 0
    for id_, grupo, nombre, modo, op in MIXKIT_A_UNITY:
        fuente = next((f for f in os.listdir(MIXKIT) if f.startswith(f"{id_}_")), None)
        if fuente is None:
            print("FALTA", id_, nombre)
            continue
        x, tasa = leer(os.path.join(MIXKIT, fuente))
        op = dict(op)
        mono = op.pop("mono", True)
        if mono:
            x = x.mean(axis=1, keepdims=True)
        y = MODOS[modo](x, tasa, **op)
        carpeta = os.path.join(UNITY, grupo)
        os.makedirs(carpeta, exist_ok=True)
        escribir(os.path.join(carpeta, nombre + ".wav"), y, tasa)
        hechos += 1
        print(f"{grupo}/{nombre}.wav  {len(y) / tasa:5.2f} s  {'mono' if mono else 'estéreo'}  ({fuente})")
    for paquete, archivo, grupo, nombre in KENNEY_A_UNITY:
        fuente = None
        for raiz, _, archivos in os.walk(os.path.join(KENNEY, paquete)):
            if archivo in archivos:
                fuente = os.path.join(raiz, archivo)
                break
        if fuente is None:
            print("FALTA", paquete, archivo)
            continue
        carpeta = os.path.join(UNITY, grupo)
        os.makedirs(carpeta, exist_ok=True)
        shutil.copyfile(fuente, os.path.join(carpeta, nombre + ".ogg"))
        hechos += 1
    print("listo:", hechos, "archivos en", UNITY)


main()
