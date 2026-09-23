"""
bakelib — horneado de materiales procedurales a texturas para Unity.

Trampas que ya nos costaron caro (NO tocar sin leer):

 1. El colorspace de una imagen se fija AL CREARLA y nunca despues. Si le cambias
    `colorspace_settings` a una imagen GENERATED despues de hornear, Blender
    regenera el buffer desde `generated_color` y te quedas con un PNG negro.

 2. Nunca `mesh.materials.clear()` sobre una malla ya asignada: Blender pone a 0
    el material_index de todos los poligonos y pierdes la asignacion.

 3. Para renderizar/guardar, ojo con MAX_PATH en Windows: rutas largas fallan sin
    mensaje util. Guardar en un directorio corto.

 4. El pase DIFFUSE/COLOR de Cycles pesa el color por (1 - metallic): donde hay metal
    sale NEGRO. Por eso el color se hornea con Metallic en 0, y el propio Metallic se
    hornea como color siguiendo su enlace (no su default_value, que vale 0 cuando el
    metal viene de nodos). Antes de 2026-09-17 las piezas con metal por nodos salian
    con el metal negro y el mapa metalico vacio.
"""

import bpy
import os

# ---------------------------------------------------------------- utilidades


def v3d():
    """Contexto con un area VIEW_3D. Los operadores de UV lo exigen, y cuando el
    script llega por el addon MCP el contexto activo no lo es."""
    for w in bpy.context.window_manager.windows:
        for a in w.screen.areas:
            if a.type == "VIEW_3D":
                for r in a.regions:
                    if r.type == "WINDOW":
                        return {"window": w, "area": a, "region": r,
                                "screen": w.screen, "scene": bpy.context.scene}
    return {}


def solo(obj):
    """Deja obj como unico seleccionado y activo."""
    for o in bpy.context.view_layer.objects:
        o.select_set(False)
    obj.hide_set(False)
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj


def ensure_uv(obj, angle=66.0, margin=0.02):
    """UV limpio para hornear. Las piezas son cajas: smart project va bien."""
    me = obj.data
    if not me.uv_layers:
        me.uv_layers.new(name="UVMap")
    solo(obj)
    with bpy.context.temp_override(**v3d()):
        bpy.ops.object.mode_set(mode="EDIT")
        bpy.ops.mesh.select_all(action="SELECT")
        bpy.ops.uv.smart_project(angle_limit=angle * 3.14159 / 180.0,
                                 island_margin=margin)
        bpy.ops.uv.select_all(action="SELECT")
        bpy.ops.uv.average_islands_scale()
        bpy.ops.uv.pack_islands(margin=margin)
        bpy.ops.object.mode_set(mode="OBJECT")
    return me.uv_layers.active


def img_new(name, size, lineal):
    """Crea (o reusa) la imagen destino. El colorspace se fija AQUI y ya no se toca."""
    im = bpy.data.images.get(name)
    if im is not None and (im.size[0] != size or im.size[1] != size):
        bpy.data.images.remove(im)
        im = None
    if im is None:
        im = bpy.data.images.new(name, size, size, alpha=True, float_buffer=False,
                                 is_data=lineal)
    im.colorspace_settings.name = "Non-Color" if lineal else "sRGB"
    return im


def _nodes_target(obj, im):
    """Mete un Image Texture con la imagen en cada material y lo deja activo."""
    creados = []
    for slot in obj.material_slots:
        m = slot.material
        if m is None or not m.use_nodes:
            continue
        n = m.node_tree.nodes.new("ShaderNodeTexImage")
        n.image = im
        n.select = True
        m.node_tree.nodes.active = n
        creados.append((m, n))
    return creados


def _limpiar(creados):
    for m, n in creados:
        try:
            m.node_tree.nodes.remove(n)
        except Exception:
            pass


def bake(obj, im, tipo, **kw):
    solo(obj)
    creados = _nodes_target(obj, im)
    try:
        bpy.ops.object.bake(type=tipo, use_clear=True, margin=6, **kw)
    finally:
        _limpiar(creados)


def save(im, path):
    """Guarda sin tocar el colorspace (ver trampa 1)."""
    im.filepath_raw = path
    im.file_format = "PNG"
    im.save()


# ------------------------------------------------------- lectura/escritura px

def px(im):
    import numpy as np
    a = np.empty(len(im.pixels), dtype="f")
    im.pixels.foreach_get(a)
    return a


def setpx(im, a):
    im.pixels.foreach_set(a)
    im.update()


# ---------------------------------------------------------------- escalares

def _desenchufar(m, s, valor):
    """Quita los enlaces de la entrada `s`, le pone `valor` y devuelve como estaba."""
    antes = (m, s, s.default_value if not hasattr(s.default_value, "__len__") else tuple(s.default_value),
             [l.from_socket for l in s.links])
    for l in list(s.links):
        m.node_tree.links.remove(l)
    s.default_value = valor
    return antes


def _enchufar(guardado):
    for m, s, valor, fuentes in reversed(guardado):
        for l in list(s.links):
            m.node_tree.links.remove(l)
        s.default_value = valor
        for f in fuentes:
            m.node_tree.links.new(f, s)


def _principled(obj):
    for slot in obj.material_slots:
        m = slot.material
        if m is None or not m.use_nodes:
            continue
        for n in m.node_tree.nodes:
            if n.type == "BSDF_PRINCIPLED":
                yield m, n


def _metal_cero(obj):
    """Metallic a 0 mientras se hornea el color (ver trampa 4)."""
    return [_desenchufar(m, n.inputs["Metallic"], 0.0) for m, n in _principled(obj)]


def _scalar_push(obj, campo):
    """Mete `campo` (su enlace, o su valor si no tiene) en Base Color para hornearlo
    como color. Metallic queda en 0 mientras tanto (ver trampa 4)."""
    guardado = []
    for m, n in _principled(obj):
        entrada = n.inputs[campo] if campo in n.inputs else None
        fuente = entrada.links[0].from_socket if entrada is not None and entrada.is_linked else None
        v = entrada.default_value if entrada is not None else 0.0
        bc = n.inputs["Base Color"]
        guardado.append(_desenchufar(m, bc, (v, v, v, 1.0)))
        if fuente is not None:
            m.node_tree.links.new(fuente, bc)
        guardado.append(_desenchufar(m, n.inputs["Metallic"], 0.0))
    return guardado


def _scalar_pop(guardado):
    _enchufar(guardado)


def setup(samples=48):
    sc = bpy.context.scene
    sc.render.engine = "CYCLES"
    sc.cycles.samples = samples
    sc.cycles.use_denoising = True
    sc.render.bake.use_selected_to_active = False
    sc.render.bake.margin = 6
    try:
        sc.render.bake.use_pass_direct = False
        sc.render.bake.use_pass_indirect = False
    except Exception:
        pass


def bake_piece(obj, carpeta, size=512, emision=False, metal_max=1.0):
    """Hornea una pieza a BaseColor / Normal / MetallicSmoothness (+ Emission).
    metal_max recorta el mapa metalico (los objetos del juego lo usan: en Unity no hay
    reflejos de entorno y un metal puro se ve negro). Devuelve la lista de archivos."""
    import numpy as np
    os.makedirs(carpeta, exist_ok=True)
    base = obj.name
    ensure_uv(obj)
    salidas = []

    # --- Base Color
    im = img_new(base + "_BaseColor", size, lineal=False)
    g = _metal_cero(obj)
    try:
        bake(obj, im, "DIFFUSE", pass_filter={"COLOR"})
    finally:
        _enchufar(g)
    p = os.path.join(carpeta, base + "_BaseColor.png")
    save(im, p); salidas.append(p)

    # --- Normal
    im = img_new(base + "_Normal", size, lineal=True)
    bake(obj, im, "NORMAL")
    p = os.path.join(carpeta, base + "_Normal.png")
    save(im, p); salidas.append(p)

    # --- Roughness y Metallic -> MetallicSmoothness (RGB=metal, A=1-rough)
    imr = img_new(base + "_R", size, lineal=True)
    bake(obj, imr, "ROUGHNESS")
    g = _scalar_push(obj, "Metallic")
    imm = img_new(base + "_M", size, lineal=True)
    try:
        bake(obj, imm, "DIFFUSE", pass_filter={"COLOR"})
    finally:
        _scalar_pop(g)

    r = px(imr); mm = px(imm)
    out = np.empty_like(r)
    metal = np.minimum(mm[0::4], metal_max)
    out[0::4] = metal
    out[1::4] = metal
    out[2::4] = metal
    out[3::4] = 1.0 - r[0::4]
    ims = img_new(base + "_MetallicSmoothness", size, lineal=True)
    setpx(ims, out)
    p = os.path.join(carpeta, base + "_MetallicSmoothness.png")
    save(ims, p); salidas.append(p)

    # --- Emission (solo donde haga falta)
    if emision:
        im = img_new(base + "_Emission", size, lineal=False)
        bake(obj, im, "EMIT")
        p = os.path.join(carpeta, base + "_Emission.png")
        save(im, p); salidas.append(p)

    return salidas


def bake_por_grupos(nombre, grupos, carpeta, size=2048):
    """Como bake_alto_bajo, pero por grupos que no se deben ver entre sí: [(bajo, alto,
    extrusión, distancia, margen), ...]. Cada `bajo` es un pedazo de la malla de juego (con
    sus mismas UV) y solo recibe rayos de SU `alto`. Todos caen en la misma imagen: el primer
    grupo la limpia, los demás escriben encima solo sus islas.

    Por qué: en el personaje la papada de la cabeza queda metida en el cuello de la capucha;
    horneando todo junto, los rayos de la capucha pegaban en la cara y salían parches de piel."""
    import numpy as np
    os.makedirs(carpeta, exist_ok=True)
    sc = bpy.context.scene
    sc.render.bake.use_selected_to_active = True

    def hornear(im, tipo, **kw):
        for i, (bajo, alto, extrusion, distancia, margen) in enumerate(grupos):
            sc.render.bake.cage_extrusion = extrusion
            sc.render.bake.max_ray_distance = distancia
            for o in bpy.context.view_layer.objects:
                o.select_set(False)
            alto.hide_set(False)
            bajo.hide_set(False)
            alto.select_set(True)
            bajo.select_set(True)
            bpy.context.view_layer.objects.active = bajo
            creados = _nodes_target(bajo, im)
            try:
                bpy.ops.object.bake(type=tipo, use_clear=(i == 0), margin=margen, **kw)
            finally:
                _limpiar(creados)

    salidas = []
    try:
        im = img_new(nombre + "_BaseColor", size, lineal=False)
        g = []
        for _, alto, *_ in grupos:
            g += _metal_cero(alto)
        try:
            hornear(im, "DIFFUSE", pass_filter={"COLOR"})
        finally:
            _enchufar(g)
        p = os.path.join(carpeta, nombre + "_BaseColor.png")
        save(im, p); salidas.append(p)

        im = img_new(nombre + "_Normal", size, lineal=True)
        hornear(im, "NORMAL")
        p = os.path.join(carpeta, nombre + "_Normal.png")
        save(im, p); salidas.append(p)

        imr = img_new(nombre + "_R", size, lineal=True)
        hornear(imr, "ROUGHNESS")
        r = px(imr)
        out = np.zeros_like(r)
        out[3::4] = 1.0 - r[0::4]
        ims = img_new(nombre + "_MetallicSmoothness", size, lineal=True)
        setpx(ims, out)
        p = os.path.join(carpeta, nombre + "_MetallicSmoothness.png")
        save(ims, p); salidas.append(p)
    finally:
        sc.render.bake.use_selected_to_active = False
    return salidas


def bake_alto_bajo(bajo, alto, carpeta, size=2048, extrusion=0.012, distancia=0.03, rehacer_uv=False):
    """Hornea el detalle de `alto` (malla densa, con fibras y pliegues) sobre las UV de
    `bajo` (la malla de juego): color (con la oclusión de los pliegues finos), normales y
    rugosidad. Es lo que se hace con las criaturas: la malla de juego es lisa y el detalle
    vive en las texturas."""
    import numpy as np
    os.makedirs(carpeta, exist_ok=True)
    base = bajo.name
    if rehacer_uv or not bajo.data.uv_layers:
        ensure_uv(bajo)          # las criaturas traen las suyas (criatura.uv_por_huesos)
    sc = bpy.context.scene
    sc.render.bake.use_selected_to_active = True
    sc.render.bake.cage_extrusion = extrusion
    sc.render.bake.max_ray_distance = distancia

    def hornear(im, tipo, **kw):
        for o in bpy.context.view_layer.objects:
            o.select_set(False)
        alto.hide_set(False)
        bajo.hide_set(False)
        alto.select_set(True)
        bajo.select_set(True)
        bpy.context.view_layer.objects.active = bajo
        creados = _nodes_target(bajo, im)
        try:
            bpy.ops.object.bake(type=tipo, use_clear=True, margin=8, **kw)
        finally:
            _limpiar(creados)

    salidas = []
    try:
        im = img_new(base + "_BaseColor", size, lineal=False)
        g = _metal_cero(alto)
        try:
            hornear(im, "DIFFUSE", pass_filter={"COLOR"})
        finally:
            _enchufar(g)
        p = os.path.join(carpeta, base + "_BaseColor.png")
        save(im, p); salidas.append(p)

        im = img_new(base + "_Normal", size, lineal=True)
        hornear(im, "NORMAL")
        p = os.path.join(carpeta, base + "_Normal.png")
        save(im, p); salidas.append(p)

        imr = img_new(base + "_R", size, lineal=True)
        hornear(imr, "ROUGHNESS")
        r = px(imr)
        out = np.zeros_like(r)
        out[3::4] = 1.0 - r[0::4]
        ims = img_new(base + "_MetallicSmoothness", size, lineal=True)
        setpx(ims, out)
        p = os.path.join(carpeta, base + "_MetallicSmoothness.png")
        save(ims, p); salidas.append(p)
    finally:
        sc.render.bake.use_selected_to_active = False
    return salidas
