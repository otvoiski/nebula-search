"""
Draws the icons of the combat. The weapons are drawn from their models.

    pip install pillow numpy
    python Tools/UI/build_combat_icons.py
"""
from pathlib import Path

import numpy as np
from PIL import Image

import build_ui

MODELS = Path(__file__).resolve().parents[2] / 'Assets/Resources/Combat'
WEAPONS = ('Pulsar', 'Saw', 'Grinder', 'Shredder', 'Boomer', 'Forge', 'Lance')
WIDTH, HEIGHT = 16, 12
# Drawn bigger first, and each pixel takes the color that it has more
DETAIL = 8


def read(name):
    """Points and color of each triangle"""
    points, uvs, triangles, colors = [], [], [], []
    for line in (MODELS / f'{name}.obj').read_text().splitlines():
        kind, *values = line.split() or ['']
        if kind == 'v':
            points.append([float(x) for x in values])
        elif kind == 'vt':
            uvs.append(float(values[0]))
        elif kind == 'f':
            corners = [[int(x) - 1 for x in value.split('/')] for value in values]
            for i in range(1, len(corners) - 1):
                triangles.append([points[corners[j][0]] for j in (0, i, i + 1)])
                colors.append(uvs[corners[0][1]])
    return np.array(triangles), np.array(colors)


def weapon(name, palette):
    """From the side, with the barrel to the right"""
    triangles, colors = read(name)
    side, up, depth = triangles[..., 2], triangles[..., 1], triangles[..., 0]
    width, height = (WIDTH - 2) * DETAIL, (HEIGHT - 2) * DETAIL
    scale = min(width / np.ptp(side), height / np.ptp(up))
    x = (side - (side.max() + side.min()) / 2) * scale + width / 2
    y = height / 2 - (up - (up.max() + up.min()) / 2) * scale

    image = np.zeros((height, width), int) - 1
    near = np.full((height, width), -np.inf)
    row, column = np.mgrid[0:height, 0:width] + .5
    for i in range(len(triangles)):
        (x0, x1, x2), (y0, y1, y2) = x[i], y[i]
        area = (y1 - y2) * (x0 - x2) + (x2 - x1) * (y0 - y2)
        if abs(area) < 1e-9:
            continue
        a = ((y1 - y2) * (column - x2) + (x2 - x1) * (row - y2)) / area
        b = ((y2 - y0) * (column - x2) + (x0 - x2) * (row - y2)) / area
        z = a * depth[i, 0] + b * depth[i, 1] + (1 - a - b) * depth[i, 2]
        inside = (a >= 0) & (b >= 0) & (a + b <= 1) & (z > near)
        near[inside] = z[inside]
        image[inside] = int(colors[i] * palette.width)

    icon, _ = build_ui.new(WIDTH, HEIGHT)
    for j in range(HEIGHT - 2):
        for i in range(WIDTH - 2):
            cell = image[j * DETAIL:(j + 1) * DETAIL, i * DETAIL:(i + 1) * DETAIL].ravel()
            cell = cell[cell >= 0]
            if len(cell) > DETAIL * DETAIL * .35:
                icon.putpixel((i + 1, j + 1), palette.getpixel((int(np.bincount(cell).argmax()), 4)) + (255,))
    build_ui.save(build_ui.outline(icon), f'Weapons/{name}')


def heart(draw, dark, color, light):
    draw.ellipse((1, 2, 7, 8), color)
    draw.ellipse((8, 2, 14, 8), color)
    draw.polygon([(1, 6), (14, 6), (8, 13), (7, 13)], color)
    draw.line((14, 6, 8, 13), dark)
    draw.line((3, 4, 4, 3), light)


def arrow(draw, dark, color, light):
    draw.polygon([(4, 2), (12, 7), (12, 8), (4, 13)], color)
    draw.line((4, 13, 11, 8), dark)
    draw.line((4, 2, 11, 7), light)


def marker(draw, dark, color, light):
    """Over the player, when there are many enemies around"""
    draw.polygon([(2, 4), (13, 4), (8, 12), (7, 12)], color)
    draw.line((13, 5, 8, 12), dark)
    draw.line((2, 4, 13, 4), light)


def main():
    build_ui.write_folder(build_ui.OUTPUT / 'Weapons')
    red = '#8c1420', '#e03a3a', '#ff9c94'
    image, draw = build_ui.new(4, 6)
    draw.rectangle((0, 0, 2, 5), red[1])
    draw.line((0, 0, 2, 0), red[2])
    draw.line((0, 5, 2, 5), red[0])
    build_ui.save(image, 'BarRed')

    build_ui.icon('Weapons/Health', heart, *red)
    build_ui.icon('Weapons/Arrow', arrow, *red)
    build_ui.icon('Weapons/Marker', marker, '#1c6fa8', '#54d6ff', '#dcfaff')
    palette = Image.open(MODELS / 'Palette.png').convert('RGB')
    for name in WEAPONS:
        weapon(name, palette)


if __name__ == '__main__':
    main()
