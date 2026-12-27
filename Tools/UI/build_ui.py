"""
Draws the images of the interface and adapts its font.

pip install pillow fonttools
python Tools/UI/build_ui.py path/to/Jersey10-Regular.ttf

One pixel of these images is two units of the canvas, one pixel of the font is one unit.
The font is Jersey 10 (SIL Open Font License), from github.com/google/fonts/tree/main/ofl/jersey10
"""
import hashlib
import math
import re
import sys
from pathlib import Path

from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[2]
OUTPUT = ROOT / 'Assets/Resources/UI'
FONT = ROOT / 'Assets/Resources/Font/NebulaPixel.ttf'
META = (ROOT / 'Assets/Images/Texture/Ground.png.meta')

BLACK, NAVY, NAVY_LIGHT, NAVY_DARK = '#07080d', '#171a26', '#222739', '#0f111a'
SLATE, SLATE_LIGHT, SLATE_DARK = '#4a5270', '#6f7a9e', '#30364d'
BLUE, BLUE_LIGHT, BLUE_DARK = '#2650b8', '#6d9bff', '#183479'
YELLOW, ORANGE, WHITE = '#e8b93a', '#f0682a', '#f2f4fa'
GREEN, GREEN_LIGHT, GREEN_DARK = '#35c66a', '#8df5ae', '#1d7a43'


def guid(name):
    return hashlib.md5(f'nebula-ui/{name}'.encode()).hexdigest()


def write_meta(path, name, border=0):
    # Unity completes the file on the first import, so it's only written once
    if Path(f'{path}.meta').exists():
        return

    text = META.read_text()
    left, bottom, right, top = border if isinstance(border, tuple) else (border,) * 4
    for pattern, value in (
            (r'guid: \w+', f'guid: {guid(name)}'),
            (r'wrap(\w): -1', r'wrap\1: 1'),
            (r'nPOTScale: 1', 'nPOTScale: 0'),
            (r'spriteMode: 0', 'spriteMode: 1'),
            (r'spriteMeshType: 1', 'spriteMeshType: 0'),
            (r'spritePixelsToUnits: 100', 'spritePixelsToUnits: 50'),
            (r'spriteBorder: .*', f'spriteBorder: {{x: {left}, y: {bottom}, z: {right}, w: {top}}}'),
            (r'alphaIsTransparency: 0', 'alphaIsTransparency: 1'),
            (r'textureType: 0', 'textureType: 8'),
            (r'spriteID: ?\n', f'spriteID: {guid(name + "/sprite")}\n')):
        text = re.sub(pattern, value, text)
    Path(f'{path}.meta').write_text(text)


def write_folder(path):
    path.mkdir(parents=True, exist_ok=True)
    Path(f'{path}.meta').write_text(
        f'fileFormatVersion: 2\nguid: {guid(path.name + "/folder")}\nfolderAsset: yes\nDefaultImporter:\n'
        '  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n')


def save(image, name, border=0):
    path = OUTPUT / f'{name}.png'
    image.save(path)
    write_meta(path, name, border)


def new(width, height=None):
    image = Image.new('RGBA', (width, height or width))
    return image, ImageDraw.Draw(image)


# Frames, that stretch by the middle

def window():
    """Border, light on the top, and a hard shadow to the right and down"""
    image, draw = new(16)
    draw.rectangle((2, 2, 15, 15), '#07080d90')
    draw.rectangle((0, 0, 13, 13), BLACK)
    draw.rectangle((1, 1, 12, 12), SLATE)
    draw.line((1, 1, 12, 1), SLATE_LIGHT)
    draw.line((1, 1, 1, 12), SLATE_LIGHT)
    draw.rectangle((2, 2, 11, 11), NAVY)
    draw.rectangle((2, 2, 11, 2), NAVY_DARK)
    for corner in ((0, 0), (13, 0), (0, 13)):
        image.putpixel(corner, (0, 0, 0, 0))
    save(image, 'Window', (5, 7, 7, 5))


def box(name, border, light, fill, bottom=None):
    image, draw = new(8)
    draw.rectangle((0, 0, 7, 7), BLACK)
    draw.rectangle((1, 1, 6, 6), border)
    draw.rectangle((2, 2, 5, 5), fill)
    draw.line((1, 1, 6, 1), light)
    if bottom:
        draw.line((1, 6, 6, 6), bottom)
    for x in (0, 7):
        for y in (0, 7):
            image.putpixel((x, y), (0, 0, 0, 0))
    save(image, name, 3)


def frames():
    window()
    box('Button', SLATE, SLATE_LIGHT, SLATE_DARK, '#20253a')
    box('ButtonHover', SLATE_LIGHT, '#a5b0d3', SLATE, SLATE_DARK)
    box('ButtonSelected', BLUE_LIGHT, '#b5ccff', BLUE, BLUE_DARK)
    box('ButtonDisabled', '#2a2f42', '#2a2f42', '#1c2030')
    box('Slot', SLATE_DARK, NAVY_DARK, NAVY_DARK)
    box('Key', '#aab3cc', WHITE, '#d5dbea', '#7a849f')

    for name, light, color, dark in (('BarGreen', GREEN_LIGHT, GREEN, GREEN_DARK), ('BarBlue', '#a9c6ff', '#4a7dea', BLUE),
                                     ('BarYellow', '#fff0a8', YELLOW, '#a06c10')):
        image, draw = new(4, 6)
        draw.rectangle((0, 0, 2, 5), color)
        draw.line((0, 0, 2, 0), light)
        draw.line((0, 5, 2, 5), dark)
        save(image, name)


# Icons

def outline(image):
    """Black around what was drawn"""
    result = image.copy()
    for x in range(image.width):
        for y in range(image.height):
            if image.getpixel((x, y))[3]:
                continue
            near = [(x + i, y + j) for i, j in ((1, 0), (-1, 0), (0, 1), (0, -1))]
            if any(0 <= i < image.width and 0 <= j < image.height and image.getpixel((i, j))[3] for i, j in near):
                result.putpixel((x, y), (7, 8, 13, 255))
    return result


def icon(name, draw_icon, *colors):
    image, draw = new(16)
    draw_icon(draw, *colors)
    save(outline(image), name)


def lump(draw, dark, color, light):
    draw.polygon([(2, 12), (2, 8), (5, 4), (10, 3), (13, 7), (13, 11), (11, 13), (4, 13)], dark)
    draw.polygon([(3, 10), (4, 7), (6, 5), (10, 4), (11, 7), (8, 10)], color)
    draw.line((5, 7, 7, 5), light)
    draw.point([(9, 6), (5, 8), (11, 10), (10, 11)], light)


def ingot(draw, dark, color, light):
    draw.polygon([(1, 12), (3, 6), (12, 6), (14, 12)], color)
    draw.rectangle((1, 11, 14, 13), dark)
    draw.rectangle((4, 4, 11, 6), light)
    draw.line((4, 9, 11, 9), dark)


def gem(draw, dark, color, light):
    draw.polygon([(1, 6), (4, 3), (11, 3), (14, 6), (8, 13), (7, 13)], color)
    draw.polygon([(5, 7), (10, 7), (8, 12), (7, 12)], dark)
    draw.line((4, 4, 10, 4), light)
    draw.line((3, 5, 5, 5), light)


def log(draw, dark, color, light):
    draw.rectangle((2, 5, 11, 11), color)
    draw.line((2, 11, 11, 11), dark)
    draw.line((3, 8, 8, 8), dark)
    draw.ellipse((9, 4, 14, 12), light)
    draw.rectangle((11, 7, 12, 9), dark)


def drop(draw, dark, color, light):
    draw.polygon([(7, 2), (8, 2), (12, 8), (12, 11), (10, 13), (5, 13), (3, 11), (3, 8)], color)
    draw.line((6, 13, 10, 13), dark)
    draw.line((12, 9, 12, 11), dark)
    draw.line((5, 8, 5, 10), light)
    draw.point((6, 6), light)


def cube(draw, dark, color, light):
    draw.polygon([(2, 5), (7, 2), (8, 2), (13, 5), (13, 11), (8, 14), (7, 14), (2, 11)], color)
    draw.polygon([(3, 5), (7, 3), (8, 3), (12, 5), (8, 7), (7, 7)], light)
    draw.polygon([(8, 8), (13, 6), (13, 11), (8, 13)], dark)


def bottle(draw, dark, color, light):
    draw.rectangle((6, 1, 9, 3), SLATE_LIGHT)
    draw.rectangle((4, 4, 11, 14), color)
    draw.line((5, 3, 10, 3), color)
    draw.line((11, 4, 11, 14), dark)
    draw.line((5, 5, 5, 12), light)
    draw.rectangle((4, 9, 11, 10), WHITE)


def bolt(draw, dark, color, light):
    draw.polygon([(9, 1), (3, 8), (7, 8), (5, 14), (12, 6), (8, 6), (10, 1)], color)
    draw.line((8, 2, 4, 7), light)
    draw.line((6, 13, 11, 7), dark)


def chip(draw, dark, color, light):
    for i in (4, 7, 10):
        for line in ((i, 1, i, 14), (1, i, 14, i)):
            draw.line(line, YELLOW)
    draw.rectangle((3, 3, 12, 12), color)
    draw.rectangle((5, 5, 10, 10), dark)
    draw.line((3, 3, 11, 3), light)
    draw.line((3, 3, 3, 11), light)
    draw.rectangle((6, 6, 7, 7), light)


def coil(draw, dark, color, light):
    draw.ellipse((1, 3, 14, 13), color)
    draw.ellipse((3, 5, 12, 11), dark)
    draw.ellipse((4, 6, 11, 10), color)
    draw.ellipse((6, 7, 9, 9), (0, 0, 0, 0))
    draw.line((5, 3, 10, 3), light)
    draw.rectangle((11, 11, 14, 14), YELLOW)


def pipe(draw, dark, color, light):
    draw.rectangle((3, 5, 12, 10), color)
    draw.line((3, 5, 12, 5), light)
    draw.line((3, 10, 12, 10), dark)
    for x in (1, 12):
        draw.rectangle((x, 3, x + 2, 12), color)
        draw.line((x, 3, x + 2, 3), light)
        draw.line((x, 12, x + 2, 12), dark)


def shards(draw, dark, color, light):
    """Crystals that grow from the floor"""
    for x, top, width in ((2, 7, 3), (10, 5, 3), (5, 1, 5)):
        draw.polygon([(x, 13), (x, top + 2), (x + width // 2, top), (x + width, top + 2), (x + width, 13)], color)
        draw.line((x + width, top + 2, x + width, 13), dark)
        draw.line((x + 1, top + 2, x + 1, 11), light)


def scrap(draw, dark, color, light):
    draw.polygon([(1, 11), (5, 5), (9, 8), (6, 13)], color)
    draw.polygon([(7, 4), (12, 2), (14, 8), (10, 10)], light)
    draw.line((2, 11, 6, 13), dark)
    draw.rectangle((8, 10, 13, 13), dark)
    draw.point([(9, 11), (11, 12), (4, 8)], ORANGE)
    draw.line((10, 4, 12, 7), dark)


def blob(draw, dark, color, light):
    draw.ellipse((1, 5, 10, 13), color)
    draw.ellipse((7, 3, 14, 11), color)
    draw.line((3, 13, 10, 13), dark)
    draw.ellipse((9, 5, 11, 7), light)
    draw.ellipse((3, 8, 5, 10), dark)
    draw.point([(5, 6), (12, 9), (8, 11)], light)


def heap(draw, dark, color, light):
    draw.polygon([(1, 13), (4, 8), (7, 4), (9, 4), (12, 9), (14, 13)], color)
    draw.line((1, 13, 14, 13), dark)
    draw.point([(7, 6), (5, 9), (9, 8), (4, 11), (8, 11), (11, 11)], light)
    draw.point([(8, 5), (10, 9), (6, 11), (10, 12)], dark)


def pane(draw, dark, color, light):
    draw.rectangle((2, 2, 13, 13), dark)
    draw.rectangle((3, 3, 12, 12), color)
    draw.line((4, 9, 9, 4), light)
    draw.line((5, 11, 11, 5), light)


def wafer(draw, dark, color, light):
    draw.ellipse((1, 1, 14, 14), color)
    for i in (5, 10):
        draw.line((i, 2, i, 13), dark)
        draw.line((2, i, 13, i), dark)
    draw.arc((1, 1, 14, 14), 170, 290, light)


def board(draw, dark, color, light):
    draw.rectangle((1, 3, 14, 12), color)
    draw.line((1, 12, 14, 12), dark)
    draw.rectangle((5, 5, 9, 9), NAVY)
    draw.point((6, 6), WHITE)
    for line in ((2, 5, 4, 5), (2, 8, 4, 8), (10, 6, 13, 6), (10, 9, 12, 9), (7, 10, 7, 11)):
        draw.line(line, YELLOW)
    draw.point([(12, 4), (3, 10)], light)


def cell(draw, dark, color, light):
    draw.rectangle((6, 1, 9, 2), SLATE_LIGHT)
    draw.rectangle((4, 3, 11, 14), color)
    draw.rectangle((4, 3, 11, 5), YELLOW)
    draw.line((11, 3, 11, 14), dark)
    draw.line((5, 6, 5, 13), light)
    draw.line((7, 8, 7, 11), WHITE)
    draw.line((6, 9, 9, 9), WHITE)
    draw.line((6, 10, 9, 10), WHITE)


def bullets(draw, dark, color, light):
    for x in (1, 6, 11):
        draw.rectangle((x, 6, x + 3, 13), color)
        draw.rectangle((x, 3, x + 3, 5), ORANGE)
        draw.line((x + 1, 1, x + 2, 1), ORANGE)
        draw.line((x + 1, 2, x + 2, 2), ORANGE)
        draw.line((x + 3, 6, x + 3, 13), dark)
        draw.line((x, 6, x, 12), light)


def blocks(draw, dark, color, light):
    for x, y in ((1, 8), (8, 8), (4, 2)):
        draw.rectangle((x, y, x + 6, y + 5), color)
        draw.line((x, y, x + 6, y), light)
        draw.line((x, y + 5, x + 6, y + 5), dark)
        draw.line((x + 6, y + 1, x + 6, y + 5), dark)


def dynamite(draw, dark, color, light):
    for x in (2, 6, 10):
        draw.rectangle((x, 5, x + 3, 14), color)
        draw.line((x, 5, x, 14), light)
        draw.line((x + 3, 5, x + 3, 14), dark)
    draw.rectangle((2, 8, 13, 10), NAVY)
    draw.line((8, 4, 10, 2), WHITE)
    draw.point([(11, 1), (12, 2), (11, 3)], YELLOW)


def rod(draw, dark, color, light):
    draw.rectangle((4, 1, 11, 3), SLATE_LIGHT)
    draw.rectangle((4, 12, 11, 14), SLATE_LIGHT)
    draw.rectangle((5, 4, 10, 11), color)
    draw.line((10, 4, 10, 11), dark)
    draw.line((6, 4, 6, 11), light)
    draw.line((5, 7, 10, 7), NAVY)


def rocket(draw, dark, color, light):
    draw.polygon([(7, 1), (8, 1), (10, 5), (10, 11), (5, 11), (5, 5)], light)
    draw.polygon([(7, 1), (8, 1), (10, 4), (5, 4)], color)
    draw.polygon([(4, 8), (4, 13), (2, 13), (2, 11)], color)
    draw.polygon([(11, 8), (11, 13), (13, 13), (13, 11)], color)
    draw.rectangle((7, 6, 8, 8), BLUE_LIGHT)
    draw.line((10, 5, 10, 11), dark)
    draw.rectangle((6, 12, 9, 13), YELLOW)
    draw.line((7, 14, 8, 14), ORANGE)


def carrot(draw, dark, color, light):
    draw.polygon([(4, 6), (9, 4), (12, 8), (3, 14), (2, 13)], color)
    draw.line((12, 8, 4, 13), dark)
    draw.line((5, 7, 3, 12), light)
    draw.point([(8, 8), (6, 10)], dark)
    for leaf in ((10, 5, 9, 1), (11, 5, 13, 2), (11, 6, 14, 5)):
        draw.line(leaf, GREEN)
    draw.point([(9, 1), (13, 2), (14, 5)], GREEN_LIGHT)


def bowl(draw, dark, color, light):
    draw.ellipse((1, 5, 14, 9), color)
    draw.polygon([(1, 8), (14, 8), (11, 13), (4, 13)], SLATE_LIGHT)
    draw.line((4, 13, 11, 13), SLATE)
    draw.line((2, 9, 5, 12), WHITE)
    draw.point([(5, 6), (9, 7), (11, 6)], light)
    draw.point([(7, 7), (4, 7), (12, 7)], dark)
    draw.line((5, 3, 6, 1), WHITE)
    draw.line((9, 3, 10, 1), WHITE)


def steak(draw, dark, color, light):
    draw.ellipse((1, 3, 13, 13), light)
    draw.ellipse((2, 4, 12, 12), color)
    draw.arc((2, 4, 12, 12), 20, 160, dark)
    draw.rectangle((5, 6, 7, 8), WHITE)
    draw.point([(9, 6), (10, 8), (8, 10), (4, 9)], light)


def drumstick(draw, dark, color, light):
    draw.line((9, 9, 13, 13), WHITE, 2)
    draw.rectangle((12, 11, 14, 12), WHITE)
    draw.rectangle((11, 13, 12, 14), WHITE)
    draw.ellipse((1, 1, 10, 10), color)
    draw.arc((1, 1, 10, 10), 0, 110, dark)
    draw.line((3, 5, 5, 3), light)
    draw.point((4, 6), light)


def squares(draw, *_):
    for (x, y), color in zip(((2, 2), (9, 2), (2, 9), (9, 9)), (ORANGE, '#4a9bea', GREEN, YELLOW)):
        draw.rectangle((x, y, x + 4, y + 4), color)
        draw.line((x, y, x + 3, y), WHITE)


def gear(draw, dark, color, light):
    for angle in range(0, 360, 45):
        x, y = 7.5 + 5.5 * math.cos(math.radians(angle)), 7.5 + 5.5 * math.sin(math.radians(angle))
        draw.rectangle((round(x - 1), round(y - 1), round(x + 1), round(y + 1)), color)
    draw.ellipse((3, 3, 12, 12), color)
    draw.arc((3, 3, 12, 12), 180, 280, light)
    draw.ellipse((6, 6, 9, 9), dark)


def crate(draw, dark, color, light):
    draw.rectangle((2, 2, 13, 13), color)
    draw.line((4, 4, 11, 11), dark, 2)
    draw.line((11, 4, 4, 11), dark, 2)
    draw.rectangle((2, 2, 13, 13), None, light)
    draw.line((2, 13, 13, 13), dark)
    draw.line((13, 3, 13, 13), dark)


def arrows(draw, dark, color, light):
    draw.rectangle((1, 4, 14, 11), dark)
    draw.line((1, 4, 14, 4), light)
    draw.line((1, 11, 14, 11), light)
    for x in (3, 7, 11):
        draw.line((x, 6, x + 1, 7), color)
        draw.line((x + 1, 8, x, 9), color)
        draw.line((x + 1, 7, x + 1, 8), color)


def shield(draw, dark, color, light):
    draw.polygon([(2, 3), (7, 1), (8, 1), (13, 3), (13, 8), (8, 14), (7, 14), (2, 8)], color)
    draw.polygon([(8, 2), (12, 4), (12, 8), (8, 13)], dark)
    draw.line((3, 4, 7, 2), light)
    draw.line((3, 4, 3, 8), light)


def clock(draw, dark, color, light):
    draw.ellipse((1, 1, 14, 14), color)
    draw.ellipse((3, 3, 12, 12), light)
    draw.line((7, 5, 7, 8), dark)
    draw.line((7, 8, 10, 8), dark)


def sign(symbol):
    """Circle with a symbol, for the messages"""
    def draw_sign(draw, dark, color, light):
        draw.ellipse((1, 1, 14, 14), color)
        draw.arc((1, 1, 14, 14), 180, 290, light)
        for shape in symbol:
            draw.line(shape, WHITE, 2)
    return draw_sign


def icons():
    energy = '#b57a10', YELLOW, '#fff0a8'
    cable = '#a83c12', ORANGE, '#ffb184'
    grey = '#4c5368', '#9aa3ba', '#e4e9f5'

    for name, shape, *colors in (
            ('Energy', bolt, *energy), ('Water', drop, '#1f5fb0', '#3f97ee', '#c3e4ff'),
            ('Ice', cube, '#5aa0cc', '#8fd2f2', '#e2f8ff'), ('Stone', lump, '#50566a', '#7e869c', '#b6bdd0'),
            ('Wood', log, '#5c3419', '#96592b', '#d69a5a'), ('Hydrogen', bottle, '#1d4d9c', '#3a83e6', '#a9d2ff'),
            ('Oxygen', bottle, '#1d7a43', GREEN, '#a8f7c2'), ('Carbon', bottle, '#33384a', '#5b6278', '#a7aec2'),
            ('Coal', lump, '#1b1d27', '#383c4c', '#8088a0'), ('Steel', ingot, '#59627a', '#8f99b3', '#dfe5f3'),
            ('Copper', lump, '#8a3f1c', '#cf6c35', '#ffb98c'), ('Iron', lump, '#6b4a42', '#a5786b', '#e3c1b4'),
            ('Gold', lump, '#a06c10', YELLOW, '#fff0a8'), ('Diamond', gem, '#2b8fb8', '#5ed0ee', '#e0fbff'),
            ('EletronicParts', chip, '#12502f', '#2a9455', '#7ce0a2'), ('Cable', coil, *cable),
            ('Pipe', pipe, *grey), ('Titanium', ingot, '#3f5f78', '#7fb0cc', '#d8f1ff'),
            ('Uranium', lump, '#3c6b12', '#7fd12e', '#d8ff9a'), ('Sulfur', lump, '#94830f', '#e6d53c', '#fffbb0'),
            ('NebulaCrystal', shards, '#6a1fa0', '#b850f0', '#f1c4ff'), ('Scrap', scrap, '#4d3a33', '#8a6655', '#a7aec2'),
            ('Biomass', blob, '#7a1530', '#c9304f', '#ff9fae'), ('Sand', heap, '#a07a3a', '#dcb765', '#fbe6ae'),
            ('Glass', pane, '#5aa0cc', '#a9def5', WHITE), ('Silicon', wafer, '#3b3f66', '#6f76b8', '#c2c8ff'),
            ('Circuit', board, '#0f4a3a', '#1f8f6a', '#8df5ae'), ('Plastic', cube, '#a83c6e', '#ee6fa8', '#ffc0dc'),
            ('BatteryCell', cell, '#17633a', '#2fae5e', '#a8f7c2'), ('Ammo', bullets, '#8a5a08', YELLOW, '#fff0a8'),
            ('Concrete', blocks, '#5b6070', '#8d93a3', '#c5cad6'), ('Explosive', dynamite, '#7a1c1c', '#cf3d36', '#ff9c94'),
            ('NuclearFuel', rod, '#3c8b12', '#8cf23a', '#e6ffb8'), ('Rocket', rocket, '#8a93ad', '#cf3d36', '#e4e9f5'),
            ('Vegetable', carrot, '#a83c12', ORANGE, '#ffb184'), ('Soup', bowl, '#1d7a43', '#7fd12e', '#fff0a8'),
            ('Stew', bowl, '#7a1530', '#b8502a', '#ffb98c'), ('AlienMeat', steak, '#6a1fa0', '#c9304f', '#ff9fae')):
        icon(f'Materials/{name}', shape, *colors)

    for name, shape, *colors in (
            ('All', squares), ('Generator', bolt, *energy), ('Machine', gear, *grey),
            ('Wire', coil, *cable), ('Gas', bottle, '#1d4d9c', '#3a83e6', '#a9d2ff'),
            ('Transport', arrows, '#30364d', YELLOW, '#9aa3ba'), ('Storage', crate, '#5c3419', '#96592b', '#d69a5a'),
            ('Defense', shield, '#8f2320', '#cf3d36', '#ff9c94')):
        icon(f'Categories/{name}', shape, *colors)

    icon('Food', drumstick, '#8a3f1c', '#cf6c35', '#ffb98c')
    icon('Time', clock, '#1c2030', '#4a7dea', WHITE)
    icon('Info', sign([(7, 4, 7, 5), (7, 7, 7, 11)]), BLUE_DARK, '#4a7dea', '#b5ccff')
    icon('Success', sign([(4, 7, 6, 10), (6, 10, 10, 5)]), GREEN_DARK, '#2aa858', GREEN_LIGHT)
    icon('Warning', sign([(7, 4, 7, 8), (7, 10, 7, 11)]), '#8a5a08', '#d99a1c', '#ffe29a')
    icon('Error', sign([(5, 5, 10, 10), (10, 5, 5, 10)]), '#7a1c1c', '#cf3d36', '#ff9c94')


# Font

def font(source):
    """
    Jersey 10 with an em of 16 pixels, so the font size 16 has no blurry edge,
    and with the letters that the game uses and it doesn't have
    """
    from fontTools.pens.ttGlyphPen import TTGlyphPen
    from fontTools.ttLib import TTFont

    pixel = 75
    data = TTFont(source)
    data['head'].unitsPerEm = 16 * pixel

    # The top and the bottom of the line also stay on the edge of a pixel
    for table, top, bottom in ((data['hhea'], 'ascent', 'descent'), (data['OS/2'], 'sTypoAscender', 'sTypoDescender')):
        setattr(table, top, 13 * pixel)
        setattr(table, bottom, -4 * pixel)
    data['hhea'].lineGap = data['OS/2'].sTypoLineGap = 0
    data['OS/2'].usWinAscent, data['OS/2'].usWinDescent = 13 * pixel, 4 * pixel

    for name, codes, bottom, rows in (
            ('twosuperior', (0xB2,), 5, ('.##.', '#..#', '..#.', '.#..', '####')),
            ('uni03BC', (0xB5, 0x3BC), -2, ('##...##', '##...##', '##...##', '##...##', '##...##', '##..###', '#####.#', '##.....', '##.....'))):
        pen = TTGlyphPen(None)
        for y, row in enumerate(reversed(rows)):
            for run in re.finditer('#+', row):
                x0, x1, y0, y1 = (i * pixel for i in (run.start(), run.end(), bottom + y, bottom + y + 1))
                pen.moveTo((x0, y0))
                for point in ((x0, y1), (x1, y1), (x1, y0)):
                    pen.lineTo(point)
                pen.closePath()
        data.setGlyphOrder(data.getGlyphOrder() + ([name] if name not in data.getGlyphOrder() else []))
        data['glyf'][name] = pen.glyph()
        data['hmtx'][name] = ((len(rows[0]) + 1) * pixel, 0)
        for table in data['cmap'].tables:
            if table.isUnicode():
                table.cmap.update(dict.fromkeys(codes, name))

    for record in data['name'].names:
        if record.nameID in (1, 3, 4, 6, 16):
            record.string = 'NebulaPixel' if record.nameID in (3, 6) else 'Nebula Pixel'
    data.save(FONT)

    Path(f'{FONT}.meta').write_text(f'''fileFormatVersion: 2
guid: {guid('font')}
TrueTypeFontImporter:
  externalObjects: {{}}
  serializedVersion: 4
  fontSize: 16
  forceTextureCase: -2
  characterSpacing: 0
  characterPadding: 1
  includeFontData: 1
  fontNames:
  - Nebula Pixel
  fallbackFontReferences: []
  customCharacters: 
  fontRenderingMode: 2
  ascentCalculationMode: 1
  useLegacyBoundsCalculation: 0
  shouldRoundAdvanceValue: 1
  userData: 
  assetBundleName: 
  assetBundleVariant: 
''')


if __name__ == '__main__':
    write_folder(OUTPUT)
    for folder in ('Materials', 'Categories', 'Items'):
        write_folder(OUTPUT / folder)
    frames()
    icons()
    if len(sys.argv) > 1:
        font(sys.argv[1])
