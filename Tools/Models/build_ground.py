"""
Builds the ground of the game: a seamless pixel texture of 16x16 cells, with 16 pixels on each cell.

    pip install numpy pillow
    python Tools/Models/build_ground.py
"""
import os

import numpy as np
from PIL import Image

OUTPUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Assets", "Images", "Texture", "Ground.png")
CELL = 16
SIZE = CELL * 16

SOIL = np.array([(30, 30, 46), (36, 36, 54), (42, 42, 62), (50, 49, 72)], float)
DUST = (62, 46, 58)
CRATER, CRATER_LIGHT, CRATER_DARK = (27, 27, 42), (62, 60, 86), (20, 20, 32)
LINE = .62

dice = np.random.default_rng(5)


def noise(frequency):
    """Smooth noise that repeats on the borders"""
    grid = dice.random((frequency, frequency))
    position = np.arange(SIZE) * frequency / SIZE
    first = position.astype(int)
    second = (first + 1) % frequency
    blend = position - first
    blend = blend * blend * (3 - 2 * blend)
    top = grid[np.ix_(first, first)] * (1 - blend) + grid[np.ix_(first, second)] * blend
    bottom = grid[np.ix_(second, first)] * (1 - blend) + grid[np.ix_(second, second)] * blend
    return top * (1 - blend)[:, None] + bottom * blend[:, None]


def specks(image, amount, color, size):
    for _ in range(amount):
        y, x = dice.integers(0, SIZE, 2)
        for row in range(size):
            for column in range(size + 1):
                image[(y + row) % SIZE, (x + column) % SIZE] = color


def build():
    height = noise(5) * .55 + noise(12) * .3 + noise(28) * .15
    rank = (np.argsort(np.argsort(height.ravel())) / height.size).reshape(SIZE, SIZE)
    image = SOIL[np.digitize(rank, (.22, .62, .88))]
    image += ((dice.random((SIZE, SIZE)) - .5) * 4)[..., None]

    dust = noise(7) * .6 + noise(20) * .4
    image[dust > np.quantile(dust, .93)] = DUST

    specks(image, 110, (66, 64, 92), 1)
    specks(image, 60, (24, 24, 38), 2)
    specks(image, 45, (120, 116, 160), 1)
    specks(image, 20, (70, 150, 170), 1)

    rows, columns = np.mgrid[:SIZE, :SIZE]
    for _ in range(9):
        y, x = dice.integers(0, SIZE, 2)
        radius = dice.integers(5, 12)
        dy = (rows - y + SIZE / 2) % SIZE - SIZE / 2
        dx = (columns - x + SIZE / 2) % SIZE - SIZE / 2
        distance = np.hypot(dx, dy)
        border = (distance < radius) & (distance > radius - 2)
        image[distance < radius] = CRATER
        image[border & (dy + dx > 0)] = CRATER_LIGHT
        image[border & (dy + dx <= 0)] = CRATER_DARK

    # Borders of the cells
    image[::CELL] *= LINE
    image[1:, ::CELL][np.arange(SIZE - 1) % CELL != CELL - 1] *= LINE
    Image.fromarray(np.clip(image, 0, 255).astype("uint8")).save(OUTPUT)


if __name__ == "__main__":
    build()
