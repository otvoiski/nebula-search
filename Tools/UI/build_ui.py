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

    for name, light, color, dark in (('BarGreen', GREEN_LIGHT, GREEN, GREEN_DARK), ('BarBlue', '#a9c6ff', '#4a7dea', BLUE)):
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
            ('Pipe', pipe, *grey)):
        icon(f'Materials/{name}', shape, *colors)

    for name, shape, *colors in (
            ('All', squares), ('Generator', bolt, *energy), ('Machine', gear, *grey),
            ('Wire', coil, *cable), ('Gas', bottle, '#1d4d9c', '#3a83e6', '#a9d2ff')):
        icon(f'Categories/{name}', shape, *colors)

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
