"""
Construye el complejo completo NO LINEAL de Poolrooms UTEZ (TN_UTEZ_Poolrooms.blend, 68 x 76 m,
6 zonas interconectadas), además del modelo 3D del Jefe Araña (SM_PoolSpider.fbx) y las
válvulas hidráulicas (SM_PoolValve.fbx).

Ejecucion:
    "D:/blender.exe" -b --python "Documentacion juego/05-arte/blender/poolrooms/01_poolrooms.py"
"""
import json
import math
import os
import sys
import bpy
import bmesh
from mathutils import Vector, Matrix, Euler
import numpy as np

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
BLENDER_ROOT = os.path.abspath(os.path.join(SCRIPT_DIR, ".."))
REPO_ROOT = os.path.abspath(os.path.join(BLENDER_ROOT, "..", "..", ".."))
if BLENDER_ROOT not in sys.path:
    sys.path.insert(0, BLENDER_ROOT)

import tnlib  # noqa: E402
from tnlib import box, cyl, coll, commit, place  # noqa: E402

BLEND_PATH = os.path.join(BLENDER_ROOT, "TN_UTEZ_Poolrooms.blend")
TEX_DIR = os.path.join(
    REPO_ROOT, "TurnoNocturnoUTEZ", "Assets", "_Project", "Art", "Textures", "PoolroomsUTEZ"
)
MODEL_DIR = os.path.join(
    REPO_ROOT, "TurnoNocturnoUTEZ", "Assets", "_Project", "Art", "Models", "PoolroomsUTEZ"
)
os.makedirs(TEX_DIR, exist_ok=True)
os.makedirs(MODEL_DIR, exist_ok=True)


# ----------------------------------------------------------------- texturas


def save_rgba_png(name, rgba_float, size, lineal):
    im = bpy.data.images.get(name)
    if im is not None:
        bpy.data.images.remove(im)
    im = bpy.data.images.new(name, size, size, alpha=True, float_buffer=False, is_data=lineal)
    im.colorspace_settings.name = "Non-Color" if lineal else "sRGB"
    im.pixels.foreach_set(rgba_float.ravel())
    im.update()
    path = os.path.join(TEX_DIR, name + ".png")
    im.filepath_raw = path
    im.file_format = "PNG"
    im.save()
    return path


def make_tile_textures(prefix, base_rgb, grout_rgb, tiles_per_m=4, size=512, smooth_tile=0.88, seed=1):
    rng = np.random.default_rng(seed)
    coords = np.linspace(0.0, 1.0, size, endpoint=False)
    uu, vv = np.meshgrid(coords, coords)

    fx = (uu * tiles_per_m) % 1.0
    fy = (vv * tiles_per_m) % 1.0
    ix = np.floor(uu * tiles_per_m).astype(np.int32) % tiles_per_m
    iy = np.floor(vv * tiles_per_m).astype(np.int32) % tiles_per_m

    gw = 0.045
    dx = np.minimum(fx, 1.0 - fx)
    dy = np.minimum(fy, 1.0 - fy)
    d = np.minimum(dx, dy)
    grout_mask = np.clip(1.0 - d / gw, 0.0, 1.0)

    cell_var = rng.uniform(-0.035, 0.035, size=(tiles_per_m, tiles_per_m))
    tile_delta = cell_var[iy, ix]
    micro = rng.uniform(-0.012, 0.012, size=(size, size))

    bc = np.ones((size, size, 4), dtype=np.float32)
    for c in range(3):
        tcol = np.clip(base_rgb[c] + tile_delta + micro, 0.0, 1.0)
        bc[:, :, c] = tcol * (1.0 - grout_mask) + grout_rgb[c] * grout_mask
    save_rgba_png(f"BK_{prefix}_BaseColor", bc, size, lineal=False)

    height = np.clip(d / gw, 0.0, 1.0).astype(np.float32)
    gx = np.roll(height, -1, axis=1) - np.roll(height, 1, axis=1)
    gy = np.roll(height, -1, axis=0) - np.roll(height, 1, axis=0)
    strength = 1.8
    nx = -gx * strength
    ny = -gy * strength
    nz = np.ones_like(nx)
    norm_len = np.sqrt(nx * nx + ny * ny + nz * nz)
    nrm = np.ones((size, size, 4), dtype=np.float32)
    nrm[:, :, 0] = np.clip((nx / norm_len) * 0.5 + 0.5, 0.0, 1.0)
    nrm[:, :, 1] = np.clip((ny / norm_len) * 0.5 + 0.5, 0.0, 1.0)
    nrm[:, :, 2] = np.clip((nz / norm_len) * 0.5 + 0.5, 0.0, 1.0)
    save_rgba_png(f"BK_{prefix}_Normal", nrm, size, lineal=True)

    ms = np.zeros((size, size, 4), dtype=np.float32)
    ms[:, :, 0] = 0.02
    ms[:, :, 1] = 0.02
    ms[:, :, 2] = 0.02
    ms[:, :, 3] = np.clip(smooth_tile * (1.0 - grout_mask) + 0.25 * grout_mask, 0.0, 1.0)
    save_rgba_png(f"BK_{prefix}_MetallicSmoothness", ms, size, lineal=True)


def make_skylight_textures(size=512):
    coords = np.linspace(0.0, 1.0, size, endpoint=False)
    uu, vv = np.meshgrid(coords, coords)
    frame = (uu < 0.06) | (uu > 0.94) | (vv < 0.06) | (vv > 0.94) | (
        np.abs(uu - 0.5) < 0.025
    ) | (np.abs(vv - 0.5) < 0.025)

    bc = np.ones((size, size, 4), dtype=np.float32)
    bc[:, :, 0] = np.where(frame, 0.72, 0.88)
    bc[:, :, 1] = np.where(frame, 0.78, 0.97)
    bc[:, :, 2] = np.where(frame, 0.80, 1.00)
    save_rgba_png("BK_PoolSkylight_BaseColor", bc, size, lineal=False)

    nrm = np.ones((size, size, 4), dtype=np.float32)
    nrm[:, :, 0] = 0.5
    nrm[:, :, 1] = 0.5
    nrm[:, :, 2] = 1.0
    save_rgba_png("BK_PoolSkylight_Normal", nrm, size, lineal=True)

    ms = np.zeros((size, size, 4), dtype=np.float32)
    ms[:, :, 0] = np.where(frame, 0.25, 0.0)
    ms[:, :, 1] = ms[:, :, 0]
    ms[:, :, 2] = ms[:, :, 0]
    ms[:, :, 3] = np.where(frame, 0.55, 0.90)
    save_rgba_png("BK_PoolSkylight_MetallicSmoothness", ms, size, lineal=True)

    em = np.ones((size, size, 4), dtype=np.float32)
    em[:, :, 0] = np.where(frame, 0.0, 0.82)
    em[:, :, 1] = np.where(frame, 0.0, 0.96)
    em[:, :, 2] = np.where(frame, 0.0, 1.00)
    save_rgba_png("BK_PoolSkylight_Emission", em, size, lineal=False)


def make_ladder_textures(size=256):
    rng = np.random.default_rng(7)
    noise = rng.uniform(-0.03, 0.03, size=(size, size)).astype(np.float32)
    bc = np.ones((size, size, 4), dtype=np.float32)
    bc[:, :, 0] = np.clip(0.78 + noise, 0.0, 1.0)
    bc[:, :, 1] = np.clip(0.81 + noise, 0.0, 1.0)
    bc[:, :, 2] = np.clip(0.83 + noise, 0.0, 1.0)
    save_rgba_png("BK_PoolLadder_BaseColor", bc, size, lineal=False)

    nrm = np.ones((size, size, 4), dtype=np.float32)
    nrm[:, :, 0] = 0.5
    nrm[:, :, 1] = 0.5
    nrm[:, :, 2] = 1.0
    save_rgba_png("BK_PoolLadder_Normal", nrm, size, lineal=True)

    ms = np.ones((size, size, 4), dtype=np.float32)
    ms[:, :, 0] = 0.88
    ms[:, :, 1] = 0.88
    ms[:, :, 2] = 0.88
    ms[:, :, 3] = 0.84
    save_rgba_png("BK_PoolLadder_MetallicSmoothness", ms, size, lineal=True)


def generate_all_textures():
    make_tile_textures(
        "PoolTileWhite",
        base_rgb=(0.91, 0.93, 0.91),
        grout_rgb=(0.68, 0.76, 0.77),
        tiles_per_m=4,
        size=512,
        smooth_tile=0.88,
        seed=11,
    )
    make_tile_textures(
        "PoolTileCyan",
        base_rgb=(0.28, 0.74, 0.79),
        grout_rgb=(0.20, 0.50, 0.56),
        tiles_per_m=4,
        size=512,
        smooth_tile=0.92,
        seed=23,
    )
    make_skylight_textures(512)
    make_ladder_textures(256)


# ----------------------------------------------------------------- materiales Blender


def ensure_materials():
    tnlib.mat("Mat_Pool_TileWhite", base=(0.91, 0.93, 0.91), rough=0.14, metal=0.02)
    tnlib.mat("Mat_Pool_TileCyan", base=(0.28, 0.74, 0.79), rough=0.10, metal=0.02)
    tnlib.mat(
        "Mat_Pool_Skylight",
        base=(0.88, 0.97, 1.0),
        rough=0.15,
        metal=0.0,
        emit=(0.82, 0.96, 1.0),
        emit_str=3.0,
    )
    tnlib.mat("Mat_Pool_Ladder", base=(0.78, 0.81, 0.83), rough=0.18, metal=0.88)
    tnlib.mat("Mat_Pool_Water", base=(0.22, 0.80, 0.85), rough=0.04, metal=0.0, alpha=0.44)
    tnlib.mat("Mat_Spider_Chitin", base=(0.06, 0.05, 0.07), rough=0.22, metal=0.35)
    tnlib.mat(
        "Mat_Spider_Eyes",
        base=(1.0, 0.12, 0.08),
        rough=0.10,
        metal=0.0,
        emit=(1.0, 0.10, 0.06),
        emit_str=5.5,
    )
    tnlib.mat("Mat_Valve_Red", base=(0.78, 0.11, 0.09), rough=0.32, metal=0.45)


# ----------------------------------------------------------------- geometria & UV


def apply_box_uv(bm, scale=1.0):
    uv_layer = bm.loops.layers.uv.verify()
    for f in bm.faces:
        n = f.normal
        ax, ay, az = abs(n.x), abs(n.y), abs(n.z)
        for loop in f.loops:
            co = loop.vert.co
            if az >= ax and az >= ay:
                u, v = co.x * scale, co.y * scale
            elif ax >= ay:
                u, v = co.y * scale, co.z * scale
            else:
                u, v = co.x * scale, co.z * scale
            loop[uv_layer].uv = (u, v)


def build_piece(name, bm, mat_name, kit_col, smooth_all=False):
    tnlib.fixnormals(bm)
    apply_box_uv(bm, scale=1.0)
    ob = commit(name, bm, [mat_name], kit_col, smooth_all=smooth_all)
    ob.hide_render = True
    return ob


def ellipsoid(bm, center, radii, rot_euler=(0.0, 0.0, 0.0), mi=0, u_segs=24, v_segs=16):
    """Crea un elipsoide/esfera suave con sombreado continuo (sin cubos)."""
    before = set(bm.faces)
    res = bmesh.ops.create_uvsphere(bm, u_segments=u_segs, v_segments=v_segs, radius=1.0)
    verts = res["verts"]
    rot_m = Euler(rot_euler, "XYZ").to_matrix()
    cx, cy, cz = center
    rx, ry, rz = radii
    for v in verts:
        p = Vector((v.co.x * rx, v.co.y * ry, v.co.z * rz))
        p = rot_m @ p
        v.co = Vector((p.x + cx, p.y + cy, p.z + cz))
    for f in set(bm.faces) - before:
        f.material_index = mi
        f.smooth = True


def limb_segment(bm, p0, p1, r0, r1, mi=0, segs=18, cap_ends=True):
    """Crea un cilindro/cono suave orientado exactamente a lo largo del vector p0 -> p1."""
    v0 = Vector(p0)
    v1 = Vector(p1)
    diff = v1 - v0
    length = diff.length
    if length < 1e-5:
        return
    mid = (v0 + v1) * 0.5
    rot_q = Vector((0.0, 0.0, 1.0)).rotation_difference(diff.normalized())
    mat = Matrix.Translation(mid) @ rot_q.to_matrix().to_4x4()

    before = set(bm.faces)
    bmesh.ops.create_cone(
        bm,
        cap_ends=cap_ends,
        cap_tris=True,
        segments=segs,
        radius1=r0,
        radius2=r1,
        depth=length,
        matrix=mat,
    )
    for f in set(bm.faces) - before:
        f.material_index = mi
        f.smooth = True


def torus_ring(bm, center, major_r, minor_r, axis="Y", mi=0, major_segs=36, minor_segs=16):
    """Crea un toroide circular continuo y suave (para el volante de la valvula y anillos)."""
    cx, cy, cz = center
    ring_verts = []
    for i in range(major_segs):
        theta = 2.0 * math.pi * (i / major_segs)
        ct, st = math.cos(theta), math.sin(theta)
        col = []
        for j in range(minor_segs):
            phi = 2.0 * math.pi * (j / minor_segs)
            cp, sp = math.cos(phi), math.sin(phi)
            r = major_r + minor_r * cp
            h = minor_r * sp
            if axis == "Y":
                pos = (cx + r * ct, cy + h, cz + r * st)
            elif axis == "X":
                pos = (cx + h, cy + r * ct, cz + r * st)
            else:
                pos = (cx + r * ct, cy + r * st, cz + h)
            col.append(bm.verts.new(pos))
        ring_verts.append(col)

    for i in range(major_segs):
        ni = (i + 1) % major_segs
        for j in range(minor_segs):
            nj = (j + 1) % minor_segs
            v00 = ring_verts[i][j]
            v10 = ring_verts[ni][j]
            v11 = ring_verts[ni][nj]
            v01 = ring_verts[i][nj]
            try:
                f = bm.faces.new((v00, v10, v11, v01))
                f.material_index = mi
                f.smooth = True
            except ValueError:
                pass


def create_kit_pieces():
    kit = coll("Kit_Poolrooms")

    # 1. PoolFloor: 4.0 x 4.0 x 0.20 (top z=0.0)
    bm = bmesh.new()
    box(bm, (0.0, 0.0, -0.10), (4.0, 4.0, 0.20))
    build_piece("BK_PoolFloor", bm, "Mat_Pool_TileCyan", kit)

    # 2. PoolWalkway: 4.0 x 4.0 x 0.45 (top z=0.45)
    bm = bmesh.new()
    box(bm, (0.0, 0.0, 0.225), (4.0, 4.0, 0.45))
    build_piece("BK_PoolWalkway", bm, "Mat_Pool_TileWhite", kit)

    # 3. PoolBridge: pasarela elevada sobre el agua con parapetos bajos (top z=0.45, luz libre debajo)
    bm = bmesh.new()
    box(bm, (0.0, 0.0, 0.36), (4.0, 4.0, 0.18))
    # Cuatro patas de soporte en las esquinas para que el agua pase por debajo
    for sx in (-1.75, 1.75):
        for sy in (-1.75, 1.75):
            box(bm, (sx, sy, 0.14), (0.45, 0.45, 0.28))
    build_piece("BK_PoolBridge", bm, "Mat_Pool_TileWhite", kit)

    # 4. PoolStepEdge: escalon perimetral sumergido (4.0 ancho x 0.55 fondo x 0.23 alto)
    # Permite al jugador subir desde cualquier piscina (z=0.0) a cualquier pasarela (z=0.45)
    bm = bmesh.new()
    box(bm, (0.0, 0.0, 0.115), (4.0, 0.55, 0.23))
    build_piece("BK_PoolStepEdge", bm, "Mat_Pool_TileCyan", kit)

    # 5. PoolStairs: escalera monumental 2.4 ancho x 1.6 fondo x 0.45 alto (sube hacia +Y)
    bm = bmesh.new()
    steps = 4
    step_d = 1.6 / steps
    step_h = 0.45 / steps
    for i in range(steps):
        h = (i + 1) * step_h
        cy = -0.8 + (i + 0.5) * step_d
        box(bm, (0.0, cy, h * 0.5), (2.4, step_d, h))
    build_piece("BK_PoolStairs", bm, "Mat_Pool_TileWhite", kit)

    # 6. PoolWall: 4.0 ancho x 0.32 grueso x 4.20 alto
    bm = bmesh.new()
    box(bm, (0.0, 0.0, 2.10), (4.0, 0.32, 4.20))
    build_piece("BK_PoolWall", bm, "Mat_Pool_TileWhite", kit)

    # 7. PoolWallArch: 4.0 ancho x 0.40 grueso x 4.20 alto, vano arqueado 2.50 x 3.25
    bm = bmesh.new()
    box(bm, (-1.625, 0.0, 2.10), (0.75, 0.40, 4.20))
    box(bm, (1.625, 0.0, 2.10), (0.75, 0.40, 4.20))
    segs = 12
    r = 1.25
    zc = 2.00
    ztop = 4.20
    y0, y1 = -0.20, 0.20
    for i in range(segs):
        a0 = math.pi * (i / segs)
        a1 = math.pi * ((i + 1) / segs)
        x0 = -r * math.cos(a0)
        z0 = zc + r * math.sin(a0)
        x1 = -r * math.cos(a1)
        z1 = zc + r * math.sin(a1)
        bm.faces.new([bm.verts.new((x0, y0, z0)), bm.verts.new((x1, y0, z1)),
                      bm.verts.new((x1, y0, ztop)), bm.verts.new((x0, y0, ztop))])
        bm.faces.new([bm.verts.new((x1, y1, z1)), bm.verts.new((x0, y1, z0)),
                      bm.verts.new((x0, y1, ztop)), bm.verts.new((x1, y1, ztop))])
        bm.faces.new([bm.verts.new((x0, y0, z0)), bm.verts.new((x0, y1, z0)),
                      bm.verts.new((x1, y1, z1)), bm.verts.new((x1, y0, z1))])
        bm.faces.new([bm.verts.new((x0, y0, ztop)), bm.verts.new((x1, y0, ztop)),
                      bm.verts.new((x1, y1, ztop)), bm.verts.new((x0, y1, ztop))])
    tnlib.weld(bm, 0.0005)
    build_piece("BK_PoolWallArch", bm, "Mat_Pool_TileWhite", kit)

    # 8. PoolWallWindow: muro divisorio liminal con 3 ventanas verticales abiertas
    bm = bmesh.new()
    # Base baja (z 0..1.10) y dintel alto (z 2.90..4.20)
    box(bm, (0.0, 0.0, 0.55), (4.0, 0.36, 1.10))
    box(bm, (0.0, 0.0, 3.55), (4.0, 0.36, 1.30))
    # 4 postes verticales dejando 3 vanos de ventana
    for px in (-1.70, -0.56, 0.56, 1.70):
        box(bm, (px, 0.0, 2.00), (0.60, 0.36, 1.80))
    build_piece("BK_PoolWallWindow", bm, "Mat_Pool_TileWhite", kit)

    # 9. PoolPillar: columna cuadrada 0.85 x 0.85 x 4.20
    bm = bmesh.new()
    box(bm, (0.0, 0.0, 2.10), (0.85, 0.85, 4.20), bev=0.04, segs=1)
    build_piece("BK_PoolPillar", bm, "Mat_Pool_TileWhite", kit)

    # 10. PoolPillarRound: columna cilindrica r=0.48, h=4.20
    bm = bmesh.new()
    cyl(bm, (0.0, 0.0, 2.10), 0.48, 0.48, 4.20, segs=20, smooth=True)
    build_piece("BK_PoolPillarRound", bm, "Mat_Pool_TileWhite", kit, smooth_all=True)

    # 11. PoolCeil: 4.0 x 4.0 x 0.20 (bottom z=4.20)
    bm = bmesh.new()
    box(bm, (0.0, 0.0, 4.30), (4.0, 4.0, 0.20))
    build_piece("BK_PoolCeil", bm, "Mat_Pool_TileWhite", kit)

    # 12. PoolSkylight: modulo 4.0 x 4.0 con marco cerrado y panel emisor
    bm = bmesh.new()
    box(bm, (-1.80, 0.0, 4.35), (0.40, 4.00, 0.30))
    box(bm, (1.80, 0.0, 4.35), (0.40, 4.00, 0.30))
    box(bm, (0.0, -1.80, 4.35), (3.20, 0.40, 0.30))
    box(bm, (0.0, 1.80, 4.35), (3.20, 0.40, 0.30))
    box(bm, (0.0, 0.0, 4.46), (3.24, 3.24, 0.08))
    tnlib.fixnormals(bm)
    apply_box_uv(bm, scale=1.0)
    for f in bm.faces:
        c = f.calc_center_median()
        f.material_index = 1 if (c.z > 4.40 and abs(c.x) < 1.61 and abs(c.y) < 1.61) else 0
    ob_sky = commit("BK_PoolSkylight", bm, ["Mat_Pool_TileWhite", "Mat_Pool_Skylight"], kit)
    ob_sky.hide_render = True

    # 13. PoolLadder: escalerilla cromada de alberca ajustada a la altura real de la plataforma (z=0.0 a z=0.45)
    # En espacio local: y=0 es la pared vertical de la plataforma seca; y<0 es el lado del agua; y>0 se ancla sobre la plataforma (z=0.45)
    bm = bmesh.new()
    for sx in (-0.26, 0.26):
        # Tubo vertical dentro del agua (z=0.02 a z=0.72 en y=-0.10)
        limb_segment(bm, (sx, -0.10, 0.02), (sx, -0.10, 0.72), 0.024, 0.024, mi=0, segs=16)
        # Curva superior del pasamanos que entra hacia la plataforma seca (y=-0.10 -> y=+0.22) y baja a anclarse en z=0.45
        limb_segment(bm, (sx, -0.10, 0.72), (sx, -0.02, 0.82), 0.024, 0.024, mi=0, segs=16)
        ellipsoid(bm, (sx, -0.02, 0.82), (0.025, 0.025, 0.025), mi=0, u_segs=12, v_segs=10)
        limb_segment(bm, (sx, -0.02, 0.82), (sx, 0.16, 0.82), 0.024, 0.024, mi=0, segs=16)
        ellipsoid(bm, (sx, 0.16, 0.82), (0.025, 0.025, 0.025), mi=0, u_segs=12, v_segs=10)
        limb_segment(bm, (sx, 0.16, 0.82), (sx, 0.22, 0.45), 0.024, 0.024, mi=0, segs=16)
        # Chapeton circular de anclaje sobre el azulejo seco (z=0.45) y en la pared baja (z=0.08)
        cyl(bm, (sx, 0.22, 0.46), 0.048, 0.048, 0.02, segs=16)
        limb_segment(bm, (sx, -0.10, 0.08), (sx, 0.0, 0.08), 0.020, 0.020, mi=0, segs=12)
    # Peldaños antideslizantes entre el fondo (z=0.0) y la plataforma (z=0.45)
    for rz in (0.15, 0.30, 0.44):
        limb_segment(bm, (-0.26, -0.10, rz), (0.26, -0.10, rz), 0.020, 0.020, mi=0, segs=14)
    build_piece("BK_PoolLadder", bm, "Mat_Pool_Ladder", kit, smooth_all=True)

    # 14. PoolSlideTube: banca sumergida de descanso de azulejo cian (sin escalones flotantes)
    bm = bmesh.new()
    box(bm, (0.0, 0.0, 0.16), (1.80, 0.55, 0.32), bev=0.03, segs=2)
    build_piece("BK_PoolSlideTube", bm, "Mat_Pool_TileCyan", kit)

    # 15. PoolWater: plano 4.0 x 4.0 a z=0.22
    bm = bmesh.new()
    v0 = bm.verts.new((-2.0, -2.0, 0.22))
    v1 = bm.verts.new((2.0, -2.0, 0.22))
    v2 = bm.verts.new((2.0, 2.0, 0.22))
    v3 = bm.verts.new((-2.0, 2.0, 0.22))
    bm.faces.new([v0, v1, v2, v3])
    build_piece("BK_PoolWater", bm, "Mat_Pool_Water", kit)


# ----------------------------------------------------------------- Jefe Arana + Valvula 3D (Geometria Curva Organica)


def export_spider_boss():
    """Construye y exporta SM_PoolSpider.fbx con geometria curva organica de alta resolucion:
    cefalotorax y abdomen esculpidos con elipsoides suaves, 8 ojos esfericos brillantes,
    pedipalpos, queliceros curvos y 8 patas cilindricas articuladas con esferas en las uniones."""
    sp_col = coll("Kit_Characters")
    for o in list(sp_col.objects):
        bpy.data.objects.remove(o, do_unlink=True)

    root = bpy.data.objects.new("PoolSpider", None)
    sp_col.objects.link(root)

    # 1. Cuerpo organico (Cefalotorax + Cintura/Pedicelo + Abdomen + 8 Ojos esfericos + Hileras)
    bm = bmesh.new()
    # Caparazon del cefalotorax (elipsoide organico inclinado)
    ellipsoid(bm, (0.0, -0.20, 0.45), (0.34, 0.38, 0.22), rot_euler=(0.10, 0.0, 0.0), mi=0, u_segs=28, v_segs=18)
    # Frente craneal donde se alojan los ojos y queliceros
    ellipsoid(bm, (0.0, -0.44, 0.47), (0.24, 0.20, 0.17), rot_euler=(0.18, 0.0, 0.0), mi=0, u_segs=22, v_segs=14)
    # Cresta toracica dorsal
    ellipsoid(bm, (0.0, -0.14, 0.62), (0.18, 0.25, 0.09), mi=0, u_segs=20, v_segs=12)
    # Pedicelo (cintura estrecha entre cefalotorax y abdomen)
    limb_segment(bm, (0.0, 0.10, 0.44), (0.0, 0.26, 0.49), 0.14, 0.17, mi=0, segs=18)

    # Abdomen bulboso de viuda negra / tarantula abisal (dos elipsoides fundidos en forma de gota)
    ellipsoid(bm, (0.0, 0.64, 0.58), (0.48, 0.56, 0.42), rot_euler=(-0.14, 0.0, 0.0), mi=0, u_segs=32, v_segs=22)
    ellipsoid(bm, (0.0, 0.94, 0.53), (0.35, 0.36, 0.31), rot_euler=(-0.22, 0.0, 0.0), mi=0, u_segs=24, v_segs=16)

    # Hileras traseras (spinnerets) en la punta posterior del abdomen
    for sx in (-0.09, 0.09):
        limb_segment(bm, (sx, 1.18, 0.44), (sx * 1.35, 1.32, 0.37), 0.055, 0.018, mi=0, segs=12)

    # Marcas/nodulos dorsales rojos bioluminiscentes sobre el abdomen (elipsoides suaves, mi=1)
    dorsal_marks = [
        (0.0, 0.44, 0.94, (0.19, 0.06, 0.045)),
        (0.0, 0.64, 0.98, (0.25, 0.07, 0.050)),
        (0.0, 0.84, 0.92, (0.17, 0.06, 0.042)),
        (-0.26, 0.62, 0.88, (0.06, 0.14, 0.04)),
        (0.26, 0.62, 0.88, (0.06, 0.14, 0.04)),
    ]
    for mx, my, mz, mrad in dorsal_marks:
        ellipsoid(bm, (mx, my, mz), mrad, mi=1, u_segs=16, v_segs=10)

    # 8 ojos esfericos rojos brillantes en dos hileras curvas al frente de la cabeza
    eye_layout = [
        (-0.075, -0.60, 0.51, 0.048),
        (0.075, -0.60, 0.51, 0.048),
        (-0.165, -0.57, 0.53, 0.040),
        (0.165, -0.57, 0.53, 0.040),
        (-0.055, -0.58, 0.58, 0.032),
        (0.055, -0.58, 0.58, 0.032),
        (-0.220, -0.52, 0.56, 0.030),
        (0.220, -0.52, 0.56, 0.030),
    ]
    for ex, ey, ez, er in eye_layout:
        ellipsoid(bm, (ex, ey, ez), (er, er * 0.85, er), mi=1, u_segs=14, v_segs=10)

    # 2 Pedipalpos delanteros curvos
    for side in (-1.0, 1.0):
        p0 = (side * 0.18, -0.50, 0.40)
        p1 = (side * 0.28, -0.72, 0.45)
        p2 = (side * 0.24, -0.92, 0.28)
        p3 = (side * 0.19, -0.98, 0.12)
        limb_segment(bm, p0, p1, 0.045, 0.038, mi=0, segs=14)
        ellipsoid(bm, p1, (0.042, 0.042, 0.042), mi=0, u_segs=12, v_segs=10)
        limb_segment(bm, p1, p2, 0.038, 0.028, mi=0, segs=14)
        ellipsoid(bm, p2, (0.030, 0.030, 0.030), mi=0, u_segs=12, v_segs=10)
        limb_segment(bm, p2, p3, 0.028, 0.012, mi=0, segs=12)

    tnlib.fixnormals(bm)
    apply_box_uv(bm, scale=1.0)
    body_ob = commit("Body", bm, ["Mat_Spider_Chitin", "Mat_Spider_Eyes"], sp_col, smooth_all=True)
    body_ob.parent = root

    # 2. Queliceros / Colmillos curvos (Mandible_L, Mandible_R)
    for side, sname in ((-1.0, "Mandible_L"), (1.0, "Mandible_R")):
        bm_m = bmesh.new()
        # Bulbo basal del quelicero
        ellipsoid(bm_m, (0.0, -0.08, -0.03), (0.085, 0.14, 0.10), rot_euler=(0.35, 0.0, 0.0), mi=0, u_segs=18, v_segs=14)
        # Colmillo curvo en 3 tramos conicos hasta terminar en aguja venenosa roja
        f0 = (0.0, -0.17, -0.07)
        f1 = (-side * 0.02, -0.26, -0.16)
        f2 = (-side * 0.05, -0.29, -0.27)
        f3 = (-side * 0.08, -0.27, -0.36)
        limb_segment(bm_m, f0, f1, 0.046, 0.032, mi=0, segs=14)
        limb_segment(bm_m, f1, f2, 0.032, 0.018, mi=1, segs=14)
        limb_segment(bm_m, f2, f3, 0.018, 0.003, mi=1, segs=12)
        tnlib.fixnormals(bm_m)
        m_ob = commit(sname, bm_m, ["Mat_Spider_Chitin", "Mat_Spider_Eyes"], sp_col, smooth_all=True)
        m_ob.parent = body_ob
        m_ob.location = (side * 0.11, -0.52, 0.43)

    # 3. 8 Patas cilindricas articuladas (Leg_L0..L3, Leg_R0..R3) con capsulas y esferas en las coyunturas
    leg_specs = [
        # (idx, y_hip, y_sweep, reach_x, knee_h)
        (0, -0.36, -0.62, 1.28, 0.92),
        (1, -0.21, -0.20, 1.48, 1.00),
        (2, -0.06,  0.22, 1.45, 0.98),
        (3,  0.09,  0.65, 1.30, 0.90),
    ]
    for side, prefix in ((-1.0, "Leg_L"), (1.0, "Leg_R")):
        for idx, y_hip, y_sweep, reach_x, knee_h in leg_specs:
            bm_l = bmesh.new()
            hip_z = 0.42

            # Puntos anatomicos de la pata (origen = cadera)
            p_hip = (0.0, 0.0, 0.0)
            p_coxa = (side * 0.18, y_sweep * 0.12, 0.08)
            p_knee = (side * (reach_x * 0.52), y_sweep * 0.48, knee_h - hip_z)
            p_patella = (side * (reach_x * 0.64), y_sweep * 0.60, (knee_h - hip_z) * 0.86)
            p_ankle = (side * (reach_x * 0.90), y_sweep * 0.86, 0.28 - hip_z)
            p_tip = (side * reach_x, y_sweep, -hip_z)

            # Esfera de articulacion de cadera
            ellipsoid(bm_l, p_hip, (0.082, 0.082, 0.082), mi=0, u_segs=14, v_segs=10)
            # Tramo 1: Coxa / Trocanter
            limb_segment(bm_l, p_hip, p_coxa, 0.078, 0.072, mi=0, segs=16)
            ellipsoid(bm_l, p_coxa, (0.075, 0.075, 0.075), mi=0, u_segs=14, v_segs=10)

            # Tramo 2: Femur arqueado hacia arriba
            limb_segment(bm_l, p_coxa, p_knee, 0.074, 0.058, mi=0, segs=18)
            # Coyuntura de la rodilla alta con anillo bioluminiscente rojo
            ellipsoid(bm_l, p_knee, (0.068, 0.068, 0.068), mi=1, u_segs=16, v_segs=12)

            # Tramo 3: Patela corta + Tibia
            limb_segment(bm_l, p_knee, p_patella, 0.062, 0.054, mi=0, segs=16)
            ellipsoid(bm_l, p_patella, (0.056, 0.056, 0.056), mi=0, u_segs=14, v_segs=10)
            limb_segment(bm_l, p_patella, p_ankle, 0.054, 0.036, mi=0, segs=16)
            ellipsoid(bm_l, p_ankle, (0.040, 0.040, 0.040), mi=1, u_segs=14, v_segs=10)

            # Tramo 4: Metatarso y garra conica afilada hasta el suelo
            limb_segment(bm_l, p_ankle, p_tip, 0.035, 0.007, mi=0, segs=14)

            # Espinas quitinosas conicas en el femur y la tibia
            mid_fem = (
                0.5 * (p_coxa[0] + p_knee[0]),
                0.5 * (p_coxa[1] + p_knee[1]),
                0.5 * (p_coxa[2] + p_knee[2]),
            )
            spine_tip1 = (mid_fem[0] + side * 0.06, mid_fem[1], mid_fem[2] + 0.14)
            limb_segment(bm_l, mid_fem, spine_tip1, 0.022, 0.003, mi=0, segs=10)

            tnlib.fixnormals(bm_l)
            apply_box_uv(bm_l, scale=1.0)
            l_ob = commit(f"{prefix}{idx}", bm_l, ["Mat_Spider_Chitin", "Mat_Spider_Eyes"], sp_col, smooth_all=True)
            l_ob.parent = root
            l_ob.location = (side * 0.28, y_hip, hip_z)

    # Seleccionar toda la jerarquia de la arana y exportar FBX
    for o in bpy.context.view_layer.objects:
        o.select_set(False)
    for o in sp_col.objects:
        o.hide_set(False)
        o.select_set(True)
    bpy.context.view_layer.objects.active = root

    fbx_path = os.path.join(MODEL_DIR, "SM_PoolSpider.fbx")
    bpy.ops.export_scene.fbx(
        filepath=fbx_path,
        use_selection=True,
        object_types={"EMPTY", "MESH"},
        apply_scale_options="FBX_SCALE_NONE",
        bake_space_transform=False,
        mesh_smooth_type="FACE",
        use_tspace=True,
        use_mesh_modifiers=True,
        add_leaf_bones=False,
        bake_anim=False,
        path_mode="STRIP",
    )
    for o in sp_col.objects:
        o.hide_render = True


def export_valve_model():
    """Construye y exporta SM_PoolValve.fbx con tuberia cilindrica bridada y un volante
    circular toroidal suave (torus_ring + rayos cilindricos, cero cuadrados)."""
    v_col = coll("Kit_Interactables")
    for o in list(v_col.objects):
        bpy.data.objects.remove(o, do_unlink=True)

    # 1. Base, columna de tuberia hidraulica, bridas y cuerpo de valvula
    bm_b = bmesh.new()
    # Brida circular de piso con pernos
    cyl(bm_b, (0.0, 0.0, 0.03), 0.25, 0.25, 0.06, mi=0, segs=28)
    cyl(bm_b, (0.0, 0.0, 0.08), 0.14, 0.12, 0.06, mi=0, segs=24)
    for bi in range(8):
        ang = 2.0 * math.pi * (bi / 8.0)
        cyl(bm_b, (0.19 * math.cos(ang), 0.19 * math.sin(ang), 0.065), 0.020, 0.020, 0.025, mi=0, segs=6)

    # Columna vertical cilindrica suave
    cyl(bm_b, (0.0, 0.0, 0.55), 0.082, 0.082, 0.94, mi=0, segs=24)
    # Anillos de brida intermedios
    for fz in (0.45, 0.88):
        torus_ring(bm_b, (0.0, 0.0, fz), 0.095, 0.022, axis="Z", mi=0, major_segs=28, minor_segs=12)

    # Camara esferica del cuerpo de la valvula en z=1.02
    ellipsoid(bm_b, (0.0, 0.0, 1.02), (0.145, 0.145, 0.145), mi=0, u_segs=24, v_segs=16)
    # Cuello horizontal y prensaestopas hacia el volante (-Y)
    limb_segment(bm_b, (0.0, 0.0, 1.02), (0.0, -0.15, 1.02), 0.095, 0.085, mi=0, segs=22)
    torus_ring(bm_b, (0.0, -0.14, 1.02), 0.095, 0.018, axis="Y", mi=0, major_segs=24, minor_segs=12)
    #Vastago metalico del eje
    limb_segment(bm_b, (0.0, -0.14, 1.02), (0.0, -0.23, 1.02), 0.038, 0.038, mi=0, segs=18)

    tnlib.fixnormals(bm_b)
    apply_box_uv(bm_b, scale=1.0)
    base_ob = commit("PoolValve", bm_b, ["Mat_Pool_Ladder"], v_col, smooth_all=True)

    # 2. Volante rojo circular suave (Wheel) con origen en el eje de giro (0, -0.22, 1.02)
    bm_w = bmesh.new()
    R_w = 0.28
    # Aro exterior toroidal 100% redondo y suave
    torus_ring(bm_w, (0.0, 0.0, 0.0), R_w, 0.036, axis="Y", mi=0, major_segs=40, minor_segs=18)
    # 6 protuberancias esfericas ergonomicas en el aro exterior
    for k in range(6):
        ang = 2.0 * math.pi * (k / 6.0)
        ellipsoid(
            bm_w,
            ((R_w + 0.012) * math.cos(ang), 0.0, (R_w + 0.012) * math.sin(ang)),
            (0.044, 0.042, 0.044),
            mi=0,
            u_segs=14,
            v_segs=10,
        )
    # 6 rayos cilindricos suaves que van del cubo central al aro toroidal
    for k in range(6):
        ang = 2.0 * math.pi * (k / 6.0)
        p_in = (0.055 * math.cos(ang), 0.0, 0.055 * math.sin(ang))
        p_out = ((R_w - 0.015) * math.cos(ang), 0.0, (R_w - 0.015) * math.sin(ang))
        limb_segment(bm_w, p_in, p_out, 0.022, 0.018, mi=0, segs=14, cap_ends=False)

    # Cubo central (hub) redondeado y tuerca ciega
    limb_segment(bm_w, (0.0, -0.035, 0.0), (0.0, 0.035, 0.0), 0.072, 0.072, mi=0, segs=24)
    ellipsoid(bm_w, (0.0, -0.038, 0.0), (0.055, 0.028, 0.055), mi=0, u_segs=18, v_segs=12)

    tnlib.fixnormals(bm_w)
    apply_box_uv(bm_w, scale=1.0)
    wheel_ob = commit("Wheel", bm_w, ["Mat_Valve_Red"], v_col, smooth_all=True)
    wheel_ob.parent = base_ob
    wheel_ob.location = (0.0, -0.22, 1.02)

    for o in bpy.context.view_layer.objects:
        o.select_set(False)
    base_ob.hide_set(False)
    wheel_ob.hide_set(False)
    base_ob.select_set(True)
    wheel_ob.select_set(True)
    bpy.context.view_layer.objects.active = base_ob

    fbx_path = os.path.join(MODEL_DIR, "SM_PoolValve.fbx")
    bpy.ops.export_scene.fbx(
        filepath=fbx_path,
        use_selection=True,
        object_types={"MESH"},
        apply_scale_options="FBX_SCALE_NONE",
        bake_space_transform=False,
        mesh_smooth_type="FACE",
        use_tspace=True,
        use_mesh_modifiers=True,
        add_leaf_bones=False,
        bake_anim=False,
        path_mode="STRIP",
    )
    base_ob.hide_render = True
    wheel_ob.hide_render = True


# ----------------------------------------------------------------- Mapa No Lineal 17x19 (68x76 m)

# Columnas: ix = -8 .. +8 (17 celdas de 4m = 68m)
# Filas:    iy = +9 .. -9 (19 celdas de 4m = 76m)
# Leyenda:
#   '.' = Vacio exterior (genera muro perimetral automatico)
#   'D' = Plataforma seca de azulejo blanco (z = 0.45 m)
#   'B' = Puente seco elevado sobre agua (z = 0.45 m + agua debajo)
#   'W' = Piscina inundada (piso cian z = 0.0 m + agua z = 0.22 m)
#   'P' = Piscina inundada con columna cilindrica (PoolPillarRound)
#   'Q' = Piscina inundada con columna cuadrada (PoolPillar)
#   'C' = Plataforma seca con columna cuadrada (PoolPillar)
MAPA_ROWS = [
    # iy = +9 (Vestibulo Sur de Entrada)
    (9,  "......DDDDD......"),
    (8,  "....DDDDDDDDD...."),
    (7,  "..DDWWWWBWWWWDD.."),
    (6,  ".DDWWPWWBWWPWWDD."),
    (5,  ".DWWWWWBBBWWWWWD."),
    (4,  "DDWPWWWWBWWWWPWDD"),
    (3,  "DWWWWWWWBWWWWWWWD"),
    (2,  "DWPW.WWDDDWW.WPWD"),
    (1,  "DBBB.WDDDDDW.BBBD"),
    (0,  "DWPWBBBDDDBBBWPWD"),
    (-1, "DWWW.WDDDDDW.WWWD"),
    (-2, "DWPW.WWDDDWW.WPWD"),
    (-3, "DDWWWWWBBBWWWWWDD"),
    (-4, "DDDWPWWWBWWWPWDDD"),
    (-5, ".DDWWWWWBWWWWWDD."),
    (-6, "..DWWQWWBWWQWWD.."),
    (-7, "..DDWWWWBWWWWDD.."),
    (-8, "...DDDDDDDDDDD..."),
    (-9, "......DDDDD......"),
]


def assemble_level():
    sc_col = coll("Poolrooms_Ensamblado")
    for o in list(sc_col.objects):
        bpy.data.objects.remove(o, do_unlink=True)

    def get_src(pieza):
        return bpy.data.objects["BK_" + pieza]

    instancias = []
    luces = []
    celdas_meta = []
    counts = {}

    def put(pieza, x, y, z=0.0, rotz_deg=0.0, nombre=None):
        counts[pieza] = counts.get(pieza, 0) + 1
        nm = nombre or f"{pieza}_{counts[pieza]:04d}"
        place(get_src(pieza), nm, (x, y, z), (0.0, 0.0, math.radians(rotz_deg)), sc_col)
        instancias.append(
            {
                "pieza": pieza,
                "nombre": nm,
                "pos": [round(x, 4), round(y, 4), round(z, 4)],
                "rot_deg": [0.0, 0.0, round(rotz_deg, 2)],
            }
        )

    grid = {}
    for iy, row_str in MAPA_ROWS:
        assert len(row_str) == 17, f"Fila iy={iy} longitud {len(row_str)} != 17"
        for col_idx, ch in enumerate(row_str):
            ix = col_idx - 8
            grid[(ix, iy)] = ch

    def cell_at(ix, iy):
        return grid.get((ix, iy), ".")

    def is_dry_cell(ch):
        return ch in ("D", "B", "C")

    def is_water_cell(ch):
        return ch in ("W", "P", "Q")

    # 1. Celdas: pisos, pasarelas, puentes, agua, columnas, techos y tragaluces
    for (ix, iy), ch in sorted(grid.items()):
        if ch == ".":
            continue
        x = ix * 4.0
        y = iy * 4.0

        celdas_meta.append(
            {
                "ix": ix,
                "iy": iy,
                "tipo": ch,
                "seco": is_dry_cell(ch),
                "x": x,
                "y": y,
            }
        )

        if ch in ("D", "C"):
            put("PoolWalkway", x, y, 0.0)
            if ch == "C":
                put("PoolPillar", x, y, 0.0)
        elif ch == "B":
            put("PoolFloor", x, y, 0.0)
            put("PoolWater", x, y, 0.0)
            put("PoolBridge", x, y, 0.0)
        elif ch in ("W", "P", "Q"):
            put("PoolFloor", x, y, 0.0)
            put("PoolWater", x, y, 0.0)
            if ch == "P":
                put("PoolPillarRound", x, y, 0.0)
            elif ch == "Q":
                put("PoolPillar", x, y, 0.0)

        # Escalones perimetrales sumergidos en todo borde donde una piscina ('W'/'P'/'Q')
        # toca una plataforma seca ('D'/'B'/'C'), para que el jugador pueda salir del agua
        # en cualquier punto sin atorarse jamas.
        if is_water_cell(ch):
            for dx, dy, rot_edge in ((0, 1, 0.0), (0, -1, 180.0), (1, 0, -90.0), (-1, 0, 90.0)):
                nch = cell_at(ix + dx, iy + dy)
                if is_dry_cell(nch):
                    ex = x + dx * 1.72
                    ey = y + dy * 1.72
                    put("PoolStepEdge", ex, ey, 0.0, rot_edge)

        # Tragaluces distribuidos con ritmo arquitectonico
        is_sky = (
            (ix == 0 and iy in (8, 4, 0, -4, -8))
            or (abs(ix) == 2 and iy in (6, 2, -2, -6))
            or (abs(ix) == 6 and iy in (4, 0, -4))
            or (abs(ix) == 7 and iy in (2, -2))
        )
        if is_sky:
            put("PoolSkylight", x, y, 0.0)
            luces.append(
                {
                    "nombre": f"Skylight_{ix}_{iy}",
                    "pos": [round(x, 3), round(y, 3), 3.92],
                    "color": [0.76, 0.96, 1.0],
                    "intensity": 2.5,
                    "range": 14.5,
                }
            )
        else:
            put("PoolCeil", x, y, 0.0)

        # Muros perimetrales (e interiores donde hay '.')
        # Borde Norte (-Y en Blender):
        if cell_at(ix, iy - 1) == ".":
            put("PoolWall", x, y - 2.0, 0.0, 0.0)
        # Borde Sur (+Y en Blender):
        if cell_at(ix, iy + 1) == ".":
            put("PoolWall", x, y + 2.0, 0.0, 0.0)
        # Borde Oeste (-X en Blender):
        if cell_at(ix - 1, iy) == ".":
            put("PoolWall", x - 2.0, y, 0.0, 90.0)
        # Borde Este (+X en Blender):
        if cell_at(ix + 1, iy) == ".":
            put("PoolWall", x + 2.0, y, 0.0, 90.0)

    # 2. Arcos interiores, ventanas liminales, escaleras monumentales, escalerillas y toboganes
    # Arcos que enmarcan el paso hacia la Gran Rotonda (iy=+5 -> +4) y hacia el Santuario Norte (iy=-4 -> -5)
    for ax in (-12.0, -4.0, 0.0, 4.0, 12.0):
        put("PoolWallArch", ax, 18.0, 0.0, 0.0)
        put("PoolWallArch", ax, -14.0, 0.0, 0.0)

    # Arcos y muros con ventana en el Laberinto del Ala Oeste y la Galeria del Ala Este (x = +-24, +-28)
    for sx in (-1.0, 1.0):
        put("PoolWallArch", sx * 24.0, 10.0, 0.0, 0.0)
        put("PoolWallWindow", sx * 28.0, 10.0, 0.0, 0.0)
        put("PoolWallArch", sx * 28.0, 2.0, 0.0, 0.0)
        put("PoolWallWindow", sx * 24.0, -6.0, 0.0, 0.0)
        put("PoolWallArch", sx * 28.0, -6.0, 0.0, 0.0)
        # Arcos que cruzan los puentes Este-Oeste en iy=0 (x = +-16)
        put("PoolWallArch", sx * 14.0, 0.0, 0.0, 90.0)
        put("PoolWallArch", sx * 18.0, 0.0, 0.0, 90.0)

    # Arcos monumentales alrededor de la Isla Central de la Rotonda (x=+-6, y=+-10)
    for ax in (-4.0, 0.0, 4.0):
        put("PoolWallArch", ax, 10.0, 0.0, 0.0)
        put("PoolWallArch", ax, -10.0, 0.0, 0.0)

    # Escalerillas cromadas ancladas EXACTAMENTE en el borde vertical entre agua ('W') y plataforma seca ('D')
    # (y>0 local entra a la plataforma seca; y<0 local queda hacia el agua)
    for lx, ly, lrot in (
        # Borde Sur (plataforma seca iy=8 en y=32, agua iy=7 en y=28 -> borde en y=30.0, plataforma hacia +Y -> rot=0)
        (-8.0, 30.0, 0.0), (8.0, 30.0, 0.0),
        # Isla Central (ix=-1..+1 -> borde Oeste en x=-6.0 con plataforma hacia +X -> rot=-90; borde Este en x=+6.0 con plataforma hacia -X -> rot=+90)
        (-6.0, 4.0, -90.0), (6.0, 4.0, 90.0),
        (-6.0, -4.0, -90.0), (6.0, -4.0, 90.0),
        # Borde Norte (plataforma seca iy=-8 en y=-32, agua iy=-7 en y=-28 -> borde en y=-30.0, plataforma hacia -Y -> rot=180)
        (-8.0, -30.0, 180.0), (8.0, -30.0, 180.0),
    ):
        put("PoolLadder", lx, ly, 0.0, lrot)

    return instancias, luces, celdas_meta


# ----------------------------------------------------------------- export FBX + JSON


def solo(obj):
    for o in bpy.context.view_layer.objects:
        o.select_set(False)
    obj.hide_set(False)
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj


def export_fbx_and_json(instancias, luces, celdas_meta):
    kit = bpy.data.collections["Kit_Poolrooms"]
    exported = 0
    for o in sorted(kit.objects, key=lambda x: x.name):
        pieza = o.name[3:]  # sin BK_
        tmp = o.copy()
        tmp.data = o.data.copy()
        bpy.context.scene.collection.objects.link(tmp)
        tmp.location = (0.0, 0.0, 0.0)
        tmp.rotation_euler = (0.0, 0.0, 0.0)
        tmp.hide_render = False
        solo(tmp)
        bpy.ops.export_scene.fbx(
            filepath=os.path.join(MODEL_DIR, f"SM_{pieza}.fbx"),
            use_selection=True,
            object_types={"MESH"},
            apply_scale_options="FBX_SCALE_NONE",
            bake_space_transform=False,
            mesh_smooth_type="FACE",
            use_tspace=True,
            use_mesh_modifiers=True,
            add_leaf_bones=False,
            bake_anim=False,
            path_mode="STRIP",
        )
        bpy.data.objects.remove(tmp, do_unlink=True)
        exported += 1

    layout = {
        "proyecto": "Turno Nocturno: UTEZ - Complejo No Lineal Poolrooms + Jefe Arana",
        "unidades": "metros",
        "ejes": "coordenadas de BLENDER (Z arriba). Misma conversion que el pasillo.",
        "instancias": instancias,
        "luces": luces,
        "celdas": celdas_meta,
    }
    json_path = os.path.join(MODEL_DIR, "layout_poolrooms.json")
    with open(json_path, "w", encoding="utf-8") as f:
        json.dump(layout, f, indent=1, ensure_ascii=False)

    print(
        f"[Poolrooms] {exported} piezas FBX + SM_PoolSpider.fbx + SM_PoolValve.fbx, "
        f"{len(instancias)} instancias, {len(luces)} luces, {len(celdas_meta)} celdas -> {MODEL_DIR}"
    )


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    generate_all_textures()
    ensure_materials()
    create_kit_pieces()
    export_spider_boss()
    export_valve_model()
    instancias, luces, celdas_meta = assemble_level()
    bpy.ops.wm.save_as_mainfile(filepath=BLEND_PATH)
    export_fbx_and_json(instancias, luces, celdas_meta)


if __name__ == "__main__":
    main()
