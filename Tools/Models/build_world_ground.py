"""
Builds the ground of each region: seamless textures of 16x16 cells, like the one of build_ground.py.

    pip install numpy pillow
    python Tools/Models/build_world_ground.py
"""
import hashlib
import re
import sys
from pathlib import Path

import numpy as np
from PIL import Image

sys.path.append(str(Path(__file__).resolve().parent))
import build_ground as base

ROOT = Path(__file__).resolve().parents[2]
OUTPUT = ROOT / "Assets/Resources/World"
SIZE, CELL = base.SIZE, base.CELL

# Four tones of the soil, the patches, the small specks and how strong are the lines of the cells
GROUNDS = {
    "Crater": dict(soil=((34, 34, 52), (41, 41, 61), (48, 48, 71), (57, 56, 82)), patch=(66, 52, 68), specks=((96, 92, 132), (70, 150, 170), (24, 24, 38)), craters=7),
    "Dust": dict(soil=((74, 48, 50), (86, 57, 56), (98, 66, 62), (112, 77, 69)), patch=(62, 42, 50), specks=((150, 106, 88), (54, 36, 42), (176, 130, 100)), craters=6),
    "Frost": dict(soil=((128, 164, 200), (150, 186, 216), (172, 206, 230), (196, 224, 242)), patch=(108, 146, 190), specks=((236, 248, 255), (96, 130, 172), (220, 240, 252)), craters=0),
    "Spore": dict(soil=((26, 62, 54), (32, 76, 62), (40, 90, 70), (50, 106, 78)), patch=(54, 46, 74), specks=((94, 190, 124), (20, 44, 44), (214, 90, 130)), craters=0),
    "Graveyard": dict(soil=((58, 62, 76), (67, 72, 87), (77, 82, 98), (89, 94, 110)), patch=(82, 64, 58), specks=((140, 146, 164), (38, 40, 52), (166, 96, 52)), craters=5),
    "Ash": dict(soil=((44, 30, 34), (54, 36, 38), (64, 42, 42), (78, 50, 46)), patch=(32, 24, 32), specks=((206, 80, 36), (24, 18, 26), (120, 78, 66)), craters=4),
    "Toxic": dict(soil=((58, 66, 34), (70, 79, 38), (82, 92, 42), (97, 107, 48)), patch=(50, 46, 54), specks=((180, 220, 60), (38, 42, 30), (130, 140, 66)), craters=4),
    "Crystal": dict(soil=((62, 40, 92), (74, 48, 108), (87, 57, 124), (102, 68, 142)), patch=(50, 40, 96), specks=((226, 140, 255), (40, 28, 66), (140, 200, 255)), craters=0),
    "Hive": dict(soil=((72, 24, 44), (86, 29, 51), (100, 35, 58), (118, 43, 66)), patch=(56, 22, 50), specks=((210, 90, 110), (44, 16, 34), (232, 196, 120)), craters=0),
    "Edge": dict(soil=((20, 20, 32), (24, 24, 38), (28, 28, 44), (33, 33, 51)), patch=(18, 18, 28), specks=((44, 44, 66), (14, 14, 22), (50, 50, 76)), craters=4),
    "Ice": dict(soil=((150, 210, 240), (168, 222, 247), (186, 232, 252), (206, 242, 255)), patch=(134, 196, 234), specks=((255, 255, 255), (120, 180, 224), (240, 252, 255)), craters=0, cracks=(236, 250, 255)),
    "Lava": dict(soil=((214, 60, 16), (238, 92, 20), (252, 132, 30), (255, 184, 56)), patch=(92, 30, 26), specks=((255, 232, 130), (120, 36, 24), (255, 206, 80)), craters=0, line=.93),
    "Acid": dict(soil=((116, 170, 24), (142, 200, 32), (168, 226, 44), (200, 246, 78)), patch=(84, 130, 28), specks=((240, 255, 160), (92, 140, 26), (226, 255, 120)), craters=0, line=.93),
}
GLOW = {"Lava": .85, "Acid": .5, "Ice": .12}


def cracks(image, color, dice):
    """Lines that walk over the texture"""
    for _ in range(9):
        x, y = dice.integers(0, SIZE, 2)
        dx = dice.choice((-1, 1))
        for _ in range(int(dice.integers(30, 80))):
            image[y % SIZE, x % SIZE] = color
            if dice.random() < .7:
                x += dx
            if dice.random() < .5:
                y += dice.choice((-1, 1), p=(.2, .8))


def build(name, soil, patch, specks, craters, line=.80, cracks_color=None):
    base.dice = dice = np.random.default_rng(int(hashlib.md5(name.encode()).hexdigest()[:8], 16))
    height = base.noise(5) * .5 + base.noise(12) * .32 + base.noise(28) * .18
    rank = (np.argsort(np.argsort(height.ravel())) / height.size).reshape(SIZE, SIZE)
    image = np.array(soil, float)[np.digitize(rank, (.22, .62, .88))]
    image += ((dice.random((SIZE, SIZE)) - .5) * 5)[..., None]

    area = base.noise(7) * .6 + base.noise(20) * .4
    image[area > np.quantile(area, .91)] = patch

    base.specks(image, 130, specks[0], 1)
    base.specks(image, 70, specks[1], 2)
    base.specks(image, 40, specks[2], 1)
    if cracks_color:
        cracks(image, cracks_color, dice)

    rows, columns = np.mgrid[:SIZE, :SIZE]
    for _ in range(craters):
        y, x = dice.integers(0, SIZE, 2)
        radius = dice.integers(4, 11)
        dy = (rows - y + SIZE / 2) % SIZE - SIZE / 2
        dx = (columns - x + SIZE / 2) % SIZE - SIZE / 2
        distance = np.hypot(dx, dy)
        border = (distance < radius) & (distance > radius - 2)
        image[distance < radius] = np.array(soil[0]) * .85
        image[border & (dy + dx > 0)] = np.array(soil[3]) * 1.15
        image[border & (dy + dx <= 0)] = np.array(soil[0]) * .65

    # Borders of the cells
    image[::CELL] *= line
    image[1:, ::CELL][np.arange(SIZE - 1) % CELL != CELL - 1] *= line
    return np.clip(image, 0, 255).astype("uint8")


def guid(name):
    return hashlib.md5(f"nebula-world/{name}".encode()).hexdigest()


def write_meta(name, source):
    path = OUTPUT / f"{name}.meta"
    if not path.exists():
        path.write_text(re.sub(r"guid: \w+", f"guid: {guid(name)}", source.read_text(), count=1))


if __name__ == "__main__":
    material = (ROOT / "Assets/Images/Materials/Ground.mat").read_text()
    texture = re.search(r"guid: (\w+)", (ROOT / "Assets/Images/Texture/Ground.png.meta").read_text())[1]
    for title, options in GROUNDS.items():
        options = dict(options)
        pixels = build(title, cracks_color=options.pop("cracks", None), **options)
        name = f"Ground{title}"
        Image.fromarray(pixels).save(OUTPUT / f"{name}.png")
        write_meta(f"{name}.png", ROOT / "Assets/Images/Texture/Ground.png.meta")

        # The size of the texture comes from the mesh of each chunk
        text = material.replace("m_Name: Ground", f"m_Name: {name}").replace(texture, guid(f"{name}.png"))
        text = re.sub(r"m_Scale: \{x: 62.5, y: 62.5\}\n(\s+)m_Offset: .*", r"m_Scale: {x: 1, y: 1}\n\1m_Offset: {x: 0, y: 0}", text)
        if title in GLOW:
            glow = GLOW[title]
            text = re.sub(r"(- _EmissionMap:\n\s+m_Texture: )\{fileID: 0\}", rf"\1{{fileID: 2800000, guid: {guid(f'{name}.png')}, type: 3}}", text)
            text = text.replace("m_ShaderKeywords: \n", "m_ShaderKeywords: _EMISSION\n").replace("m_LightmapFlags: 4", "m_LightmapFlags: 2")
            text = re.sub(r"_EmissionColor: .*", f"_EmissionColor: {{r: {glow}, g: {glow}, b: {glow}, a: 1}}", text)
        (OUTPUT / f"{name}.mat").write_text(text)
        write_meta(f"{name}.mat", ROOT / "Assets/Images/Materials/Ground.mat.meta")
