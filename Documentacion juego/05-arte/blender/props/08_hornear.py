import bpy, sys, importlib
p = r"C:\Users\oscar\Documents\Documentacion juego\05-arte\blender\props"
if p not in sys.path: sys.path.insert(0, p)
import proplib; importlib.reload(proplib)
from proplib import *

# Horneado de los objetos del juego (una textura por pieza) a ~/Downloads/TN_UTEZ_PropsBake.
# Solo algunas: blender -b TN_UTEZ_Props.blend --python 08_hornear.py -- BK_Taza,BK_Libro
abrir()
PLAN = [
    ("BK_LockerNormal", 2048), ("BK_LockerSellado", 2048),
    ("BK_Linterna", 2048), ("BK_LinternaLente", 256),
    ("BK_Bateria", 1024), ("BK_LlaveAula", 1024),
    ("BK_Libro", 1024), ("BK_Matraz", 512), ("BK_MatrazLiquido", 256), ("BK_MatrazRoto", 512),
    ("BK_Grapadora", 1024), ("BK_Teclado", 1024), ("BK_Taza", 1024), ("BK_TazaRota", 512),
    # 2026-09-17: lanzables extra, fusible y el punto de guardado
    ("BK_Lata", 1024), ("BK_Ladrillo", 1024), ("BK_LlaveInglesa", 1024), ("BK_Engrane", 1024),
    ("BK_Piedra", 1024), ("BK_Fusible", 1024),
    ("BK_Grabadora", 2048), ("BK_GrabadoraLuz", 256), ("BK_Carrete", 512),
    ("BK_Mesita", 2048), ("BK_Papeles", 1024),
    # 2026-09-17: el personaje del jugador (las manos se ven de cerca todo el juego)
    ("BK_Cuerpo", 2048), ("BK_ManoDer", 2048), ("BK_ManoIzq", 2048),
    ("BK_BrazoDer", 1024), ("BK_BrazoIzq", 1024),
    ("BK_PiernaDer", 1024), ("BK_PiernaIzq", 1024), ("BK_Mochila", 1024),
]
EMISION = {"BK_LinternaLente", "BK_GrabadoraLuz"}
argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
if argv:
    quiero = set(argv[0].split(","))
    PLAN = [x for x in PLAN if x[0] in quiero]
hornear(PLAN, emision=EMISION, samples=16)
guardar()
