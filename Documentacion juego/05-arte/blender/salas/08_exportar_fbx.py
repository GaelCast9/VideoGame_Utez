import bpy, os, json, math, sys, importlib
p = r"C:\Users\oscar\Documents\Documentacion juego\05-arte\blender"
if p not in sys.path: sys.path.insert(0, p)
import bakelib; importlib.reload(bakelib)
from bakelib import solo

FBX = r"C:\Users\oscar\Downloads\TN_UTEZ_AulasFBX"
os.makedirs(FBX, exist_ok=True)
kit = bpy.data.collections["Kit_Piezas"]
mh = bpy.data.materials.get("Mat_Horneado") or bpy.data.materials.new("Mat_Horneado")

prev = {o.name: tuple(o.location) for o in kit.objects}
n = 0
for o in sorted(kit.objects, key=lambda x: x.name):
    tmp = o.copy(); tmp.data = o.data.copy()
    bpy.context.scene.collection.objects.link(tmp)
    tmp.location = (0.0, 0.0, 0.0); tmp.hide_render = False
    tmp.data.materials.clear(); tmp.data.materials.append(mh)   # 1 material por pieza
    solo(tmp)
    bpy.ops.export_scene.fbx(
        filepath=os.path.join(FBX, "SM_" + o.name[3:] + ".fbx"),
        use_selection=True, object_types={'MESH'},
        apply_scale_options='FBX_SCALE_NONE', bake_space_transform=False,
        mesh_smooth_type='FACE', use_tspace=True, use_mesh_modifiers=True,
        add_leaf_bones=False, bake_anim=False, path_mode='STRIP')
    bpy.data.objects.remove(tmp, do_unlink=True)
    n += 1
for o in kit.objects:
    o.location = prev.get(o.name, (40.0, 0.0, 0.0)); o.hide_render = True

def instancias(nombre):
    c = bpy.data.collections[nombre]
    out = []
    for o in sorted(c.objects, key=lambda x: x.name):
        if not o.data or not o.data.name.startswith("BK_"):
            continue
        d = {"pieza": o.data.name[3:], "nombre": o.name,
             "pos": [round(v, 4) for v in o.location],
             "rot_deg": [round(math.degrees(v), 2) for v in o.rotation_euler]}
        # escala LOCAL de Blender (x, y, z) de la pieza; solo si no es 1
        if any(abs(v - 1.0) > 1e-4 for v in o.scale):
            d["escala"] = [round(v, 5) for v in o.scale]
        out.append(d)
    return out

CARA, FONDO, LARGO = 1.8355, 8.00, 14.00

def losas(nombre):
    # rectangulos de piso/techo que Unity arma con las piezas del pasillo
    return json.loads(bpy.data.collections[nombre].get("losas", "[]"))

def aula(nombre, lado, y0, ypuerta, largo=LARGO, sin_puerta=False):
    xa, xb = lado * CARA, lado * (CARA + FONDO)
    return {"nombre": nombre, "escena": nombre,
            "puerta_x": lado * 1.768, "puerta_y": ypuerta,
            "puerta_eje": "x", "sin_puerta": sin_puerta, "hoja": True,
            "x0": min(xa, xb), "x1": max(xa, xb), "y0": y0, "y1": y0 + largo,
            # franja libre entre el muro del pasillo y la primera columna de sillas
            # (x 1.84..3.03), fuera del trigger de salida (hasta 2.37) y entre dos filas
            "destino_dentro": [lado * 2.75, ypuerta + 0.10, 0.0],
            "destino_fuera": [0.0, ypuerta, 0.0],
            "piso_por_pieza": False, "instancias": instancias(nombre),
            "losas": losas(nombre)}

salas = [
    aula("Aula_101", +1,  -3.50,   2.50),
    aula("Aula_102", -1,  -3.50,   2.50),
    # 2026-09-23 (ronda 9): el aula cedio sus ultimos 4 m al bano de mujeres, que
    # se quedo con su puerta del pasillo. Se sigue construyendo la escena (para
    # verla y para el rediseño de la proxima ronda) pero sin puerta.
    aula("Aula_103", +1, -13.50, -16.50, largo=10.00, sin_puerta=True),
]
# el laboratorio se modela en coordenadas de mundo, no espejeado
salas.append({
    "nombre": "Lab_Computo", "escena": "Lab_Computo",
    "puerta_x": -1.768, "puerta_y": -16.50, "puerta_eje": "x", "hoja": True,
    "x0": -(CARA + FONDO), "x1": -CARA, "y0": -17.50, "y1": -3.50,
    # entre la punta del ala de la fila 1 y el muro de la puerta, fuera del trigger
    "destino_dentro": [-2.95, -16.75, 0.0],
    "destino_fuera": [0.0, -16.50, 0.0],
    "piso_por_pieza": False, "instancias": instancias("Lab_Computo"),
    "losas": losas("Lab_Computo"),
})
# BANO DE MUJERES (alumnas): los ultimos 4 m del Aula_103, con su misma puerta
# del pasillo (la de junto al pilar). "Mujeres a la izquierda" segun el usuario:
# yendo del acceso al cruce queda a mano izquierda.
salas.append({
    "nombre": "Bano_Mujeres", "escena": "Bano_Mujeres",
    "puerta_x": 1.768, "puerta_y": -16.50, "puerta_eje": "x", "hoja": True,
    "x0": CARA, "x1": CARA + FONDO, "y0": -17.50, "y1": -13.50,
    "destino_dentro": [2.75, -16.40, 0.0],
    "destino_fuera": [0.0, -16.50, 0.0],
    "piso_por_pieza": False, "instancias": instancias("Bano_Mujeres"),
    "losas": losas("Bano_Mujeres"),
})
# ALA DE SOPORTE Y SISTEMAS: pasillo, centro de computo, oficina de soporte, los
# cuartos del fondo y el bano de hombres. Dos entradas desde el cruce: el cancel
# (eje del pasillo) y la puerta del bano, junto a la escalera.
salas.append({
    "nombre": "Ala_Soporte", "escena": "Ala_Soporte",
    "puerta_x": 0.0, "puerta_y": -25.75, "puerta_eje": "y", "puerta_ancho": 3.40,
    "hoja": False,
    "x0": -9.8355, "x1": 10.1645, "y0": -39.75, "y1": -25.75,
    "destino_dentro": [0.0, -27.20, 0.0],
    "destino_fuera": [0.0, -24.30, 0.0],
    "puertas_extra": [{
        "nombre": "Bano_Hombres", "puerta_x": 2.56, "puerta_y": -25.75,
        "puerta_eje": "y", "puerta_ancho": 1.10, "hoja": True,
        "destino_dentro": [3.30, -27.20, 0.0],
        "destino_fuera": [2.56, -24.40, 0.0],
    }],
    # el ala da a la calle por tres lados: cada uno necesita su fondo opaco
    "fondos": [{"eje": "x", "v": -9.8355, "s": -1.0, "a": -39.75, "b": -25.75},
               {"eje": "x", "v": 10.1645, "s": 1.0, "a": -39.75, "b": -25.75},
               {"eje": "y", "v": -39.75, "s": -1.0, "a": -9.8355, "b": 10.1645}],
    "piso_por_pieza": False, "instancias": instancias("Ala_Soporte"),
    "losas": losas("Ala_Soporte"),
})
# bloque central (acceso + lobby + cruce + escalera): todo el fondo del edificio
salas.append({
    "nombre": "Vestibulo", "escena": "Vestibulo",
    "puerta_x": 0.0, "puerta_y": -17.75, "puerta_eje": "y", "hoja": False,
    "x0": -9.8355, "x1": 10.1645, "y0": -25.75, "y1": -17.75,
    "destino_dentro": [0.0, -19.20, 0.0],
    "destino_fuera": [0.0, -16.20, 0.0],
    "piso_por_pieza": True, "instancias": instancias("Vestibulo"),
    "losas": losas("Vestibulo"),
})

lay = {"proyecto": "Turno Nocturno: UTEZ - interiores de Docencia 4",
       "unidades": "metros",
       "ejes": "coordenadas de BLENDER (Z arriba). Misma conversion que el pasillo.",
       "edificio": {"fondo_m": 19.95, "cara_interior_muro_pasillo_x": CARA,
                    "fondo_aula_m": FONDO, "largo_aula_m": LARGO,
                    "modulo_m": 2.00, "loseta_m": 0.50,
                    "alto_libre_m": 3.05, "piso_a_piso_m": 3.50,
                    "nota": "el aula abarca 2 crujias de pilar (7.00 x 2 = 14.00)"},
       "salas": salas}
for dest in (os.path.join(FBX, "layout_aulas.json"),
             r"C:\Users\oscar\Documents\GitHub\TurnoNocturnoUTEZ\TurnoNocturnoUTEZ\Assets\_Project\Art\Models\AulasUTEZ\layout_aulas.json"):
    json.dump(lay, open(dest, "w", encoding="utf-8"), indent=1, ensure_ascii=False)

print("FBX:", n)
for s in salas:
    print(f"  {s['nombre']:14} {len(s['instancias']):4} inst")
bpy.ops.wm.save_mainfile()
