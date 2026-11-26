"""Regenera el modelo y los mapas de color del Vigilante. Requiere Python y Pillow."""

from pathlib import Path
from math import sin, cos, pi, exp
from random import Random
from PIL import Image, ImageDraw, ImageFilter

ART = Path(__file__).resolve().parents[3] / "TurnoNocturnoUTEZ/Assets/_Project/Art"
MODELS = ART / "Models/Docencia3"
MAPS = ART / "Textures/Docencia3"
MODELS.mkdir(exist_ok=True)
MAPS.mkdir(exist_ok=True)
rng = Random(302)


class Surface:
    def __init__(self, name):
        self.name = name
        self.vertices = []
        self.uv = []
        self.faces = []

    def grid(self, cols, rows, point, hole=None):
        start = len(self.vertices) + 1
        for j in range(rows + 1):
            for i in range(cols + 1):
                u, v = i / cols, j / rows
                self.vertices.append(point(u, v))
                self.uv.append((u, 1 - v))
        for j in range(rows):
            for i in range(cols):
                if hole and hole((i + 0.5) / cols, (j + 0.5) / rows):
                    continue
                a = start + j * (cols + 1) + i
                self.faces.append((a, a + cols + 1, a + cols + 2, a + 1))

    def tube(self, rings, folds=0, hem=0, columns=32):
        # Secciones desde el cuello al bajo; cada radio y centro define la anatomía.
        def point(u, v):
            index = min(len(rings) - 1, round(v * (len(rings) - 1)))
            x, y, z, w, d = rings[index]
            a = (u - 0.5) * 2 * pi
            wave = 1 + folds * (0.65 * sin(9 * a + v * 1.4) + 0.35 * sin(17 * a - v))
            edge = hem * (v**5) * (0.55 * sin(5 * a) + 0.45 * sin(13 * a))
            return x + w * sin(a) * wave, y + edge, z + d * cos(a) * wave

        self.grid(columns, len(rings) - 1, point)

    def save(self):
        with (MODELS / (self.name + ".obj")).open(
            "w", encoding="ascii", newline="\n"
        ) as f:
            f.write("o " + self.name + "\n")
            for x, y, z in self.vertices:
                f.write(f"v {-x:.5f} {y:.5f} {z:.5f}\n")
            for u, v in self.uv:
                f.write(f"vt {u:.5f} {v:.5f}\n")
            f.write("s 1\n")
            for face in self.faces:
                f.write("f " + " ".join(f"{n}/{n}" for n in reversed(face)) + "\n")


cloth, bone, leather, face = [
    Surface(s) for s in ("Gabardina", "Manos", "Cuero", "Careta")
]
cloth.tube(
    [
        (0, 2.09, 0.08, 0.16, 0.14),
        (-0.025, 2.03, 0, 0.36, 0.24),
        (-0.03, 1.92, -0.04, 0.41, 0.26),
        (0, 1.77, -0.03, 0.33, 0.22),
        (0.02, 1.56, -0.06, 0.24, 0.17),
        (0, 1.37, -0.07, 0.25, 0.19),
        (0, 1.16, -0.09, 0.30, 0.23),
        (0.02, 0.90, -0.12, 0.38, 0.27),
        (0.02, 0.62, -0.14, 0.43, 0.30),
        (0.03, 0.42, -0.16, 0.46, 0.33),
    ],
    0.13,
    0.22,
    80,
)
# Canesú plegado: hombro levantado y vuelo independiente sobre las mangas.
cloth.tube(
    [
        (-0.03, 2.15, 0.07, 0.13, 0.12),
        (-0.04, 2.10, 0.02, 0.23, 0.19),
        (-0.05, 2.05, 0, 0.34, 0.25),
        (-0.04, 1.98, -0.02, 0.44, 0.29),
        (-0.04, 1.88, -0.025, 0.46, 0.30),
    ],
    0.06,
    0.055,
    64,
)
leather.tube([(0, 1.57, -0.06, 0.255, 0.18), (0, 1.50, -0.06, 0.252, 0.183)], 0.02)
# Capucha inclinada hacia delante, con un fondo oscuro detrás de las cuencas.
cloth.tube(
    [
        (-0.12, 2.60, -0.04, 0.005, 0.008),
        (-0.10, 2.55, -0.01, 0.12, 0.12),
        (-0.08, 2.49, 0.025, 0.21, 0.18),
        (-0.07, 2.39, 0.065, 0.245, 0.214),
        (-0.05, 2.25, 0.08, 0.234, 0.215),
        (-0.035, 2.12, 0.08, 0.21, 0.18),
        (0, 2.00, 0.055, 0.195, 0.16),
    ],
    0.08,
    0.045,
    64,
)
leather.tube(
    [
        (-0.08, 2.51, 0.22, 0.08, 0.045),
        (-0.065, 2.44, 0.22, 0.175, 0.076),
        (-0.05, 2.30, 0.21, 0.162, 0.075),
        (-0.02, 2.12, 0.21, 0.09, 0.05),
    ],
    columns=48,
)


def face_point(u, v):
    x = 2 * u - 1
    width = 0.19 * (0.08 + 0.92 * sin(pi * v) ** 0.53)
    # Pómulos, arco de las cejas y puente nasal en la misma superficie.
    orbit = exp(-(((abs(x) - 0.43) / 0.26) ** 2) - ((v - 0.41) / 0.11) ** 2)
    ridge = exp(-((x / 0.16) ** 2) - ((v - 0.50) / 0.20) ** 2)
    cheek = exp(-(((abs(x) - 0.51) / 0.23) ** 2) - ((v - 0.60) / 0.11) ** 2)
    z = 0.294 + 0.072 * (1 - x * x) + 0.052 * ridge + 0.023 * cheek - 0.043 * orbit
    return (
        -0.085 + 0.069 * v + x * width,
        2.52 - 0.463 * v - 0.039 * x,
        z - 0.052 * (abs(x) ** 3),
    )


def apertures(u, v):
    x = 2 * u - 1
    return ((abs(x) - 0.43) / 0.285) ** 2 + (
        (v - 0.42 + 0.053 * abs(x)) / 0.072
    ) ** 2 < 1 or ((x / 0.11) ** 2 + ((v - 0.76) / 0.127) ** 2 < 1)


face.grid(80, 72, face_point, apertures)
for side in (-1, 1):
    s = side
    raised = s == 1
    elbow_y, palm_y = (1.53, 1.66) if raised else (1.43, 0.84)
    elbow_z, palm_z = (0.11, 0.47) if raised else (0.015, 0.20)
    cloth.tube(
        [
            (s * 0.26, 2.00, -0.025, 0.14, 0.16),
            (s * 0.35, 1.91, -0.04, 0.145, 0.15),
            (s * 0.40, 1.72, 0.015, 0.11, 0.115),
            (s * 0.48, elbow_y, elbow_z, 0.093, 0.11),
            (s * 0.47, elbow_y - 0.03, elbow_z + 0.04, 0.092, 0.09),
            (s * 0.42, (elbow_y + palm_y) / 2, (elbow_z + palm_z) / 2, 0.08, 0.08),
            (s * 0.38, palm_y + 0.06, palm_z, 0.08, 0.075),
        ],
        0.10,
        0.022,
    )
    bone.tube(
        [
            (s * 0.38, palm_y + 0.085, palm_z, 0.042, 0.036),
            (s * 0.38, palm_y + 0.02, palm_z + 0.02, 0.072, 0.04),
            (s * 0.38, palm_y - 0.07, palm_z + 0.03, 0.068, 0.033),
        ],
        columns=16,
    )
    for k in range(5):
        dx = (k - 2) * 0.032
        length = 0.13 + 0.06 * sin(pi * k / 4)
        bone.tube(
            [
                (s * (0.38 + dx), palm_y - 0.045, palm_z + 0.02, 0.021, 0.019),
                (s * (0.38 + dx * 1.35), palm_y - 0.10, palm_z + 0.045, 0.017, 0.014),
                (s * (0.38 + dx * 1.65), palm_y - length, palm_z + 0.083, 0.013, 0.013),
                (
                    s * (0.38 + dx * 1.52),
                    palm_y - length - 0.034,
                    palm_z + 0.11,
                    0.002,
                    0.002,
                ),
            ],
            columns=10,
        )
    x = s * 0.15
    z = s * 0.09
    leather.tube(
        [
            (x, 1.1, z, 0.105, 0.10),
            (x, 0.68, z - 0.02, 0.10, 0.10),
            (x, 0.50, z + 0.02, 0.09, 0.10),
            (x, 0.28, z, 0.068, 0.07),
            (x, 0.18, z, 0.079, 0.085),
            (x, 0.12, z + 0.08, 0.095, 0.18),
            (x, 0.045, z + 0.11, 0.103, 0.20),
            (x, 0.018, z + 0.11, 0.097, 0.19),
        ],
        0.035,
    )
for surface in (cloth, bone, leather, face):
    surface.save()

# Mapas UV originales: trama de sarga y costuras, piel manchada, craquelado del esmalte.
N = 512


def texture(name, base, cloth_weave=False):
    noise = Image.new("L", (24, 24))
    noise.putdata([rng.randrange(256) for _ in range(24 * 24)])
    broad = noise.resize((N, N), Image.Resampling.BICUBIC).load()
    im = Image.new("RGB", (N, N))
    px = im.load()
    for y in range(N):
        for x in range(N):
            fade = (broad[x, y] - 127) * 0.16 + rng.gauss(0, 4)
            if cloth_weave:
                fade += 3 * sin((x + y) * 2.3) + 3 * cos(x * 1.7) - 17 * (y / N) ** 5
            px[x, y] = tuple(max(0, min(255, int(c + fade))) for c in base)
    draw = ImageDraw.Draw(im)
    if cloth_weave:
        for pos in [65, 188, 318, 447]:
            draw.line((pos, 0, pos, N), fill=(27, 26, 23), width=5)
            for y in range(2, N, 8):
                draw.line((pos - 2, y, pos - 1, y + 4), fill=(112, 97, 78))
        for i in range(280):
            x, y = rng.randrange(N), rng.randrange(N)
            draw.line((x, y, x + 1, y + rng.randint(2, 15)), fill=(81, 76, 65))
    elif name == "Careta":
        for i in range(30):
            x, y = (
                rng.choice([rng.randint(0, 85), rng.randint(420, 511)]),
                rng.randrange(N),
            )
            for j in range(rng.randrange(4, 14)):
                a, b = x + rng.randint(-12, 15), y + rng.randint(-10, 12)
                draw.line((x, y, a, b), fill=(86, 68, 47))
                x, y = a, b
        # Fractura reparada con grapas ennegrecidas bajo el ojo derecho.
        draw.line(
            [(336, 216), (325, 245), (340, 262), (318, 301), (324, 325), (308, 351)],
            fill=(49, 42, 32),
            width=3,
        )
        for x, y in [(330, 236), (332, 270), (322, 294), (322, 320)]:
            draw.line((x - 7, y - 2, x + 8, y + 2), fill=(47, 40, 30), width=5)
            draw.line((x - 6, y - 3, x + 7, y + 1), fill=(135, 115, 80), width=2)
        for x in [141, 158, 354, 373]:
            draw.polygon(
                [
                    (x - 5, 196),
                    (x + 4, 202),
                    (x + 2, 252),
                    (x - 4, rng.randrange(270, 324)),
                ],
                fill=(104, 87, 64),
            )
    im.save(MAPS / (name + ".png"))


texture("Gabardina", (80, 76, 65), True)
texture("Manos", (136, 116, 99))
texture("Cuero", (59, 44, 34))
texture("Careta", (190, 177, 149))
