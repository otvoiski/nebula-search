"""
Draws the marks of the map and the icons of the time. One pixel is two units of the canvas.

pip install pillow
python Tools/UI/build_world_ui.py
"""
import build_ui
from PIL import Image, ImageColor

COLORS = {
    'k': '#07080d', 'w': '#f2f4fa', 'y': '#e8b93a', 'Y': '#fff0a8', 'o': '#f0682a', 'g': '#35c66a', 'G': '#a8f7c2',
    'r': '#cf3d36', 'R': '#ff9c94', 'b': '#4a7dea', 'B': '#c3e4ff', 'p': '#a050e0', 'P': '#ecb8ff', 's': '#8f99b3', 'n': '#6f7a9e',
}

ICONS = {
    'MapPlayer': ('....kk....', '...kwwk...', '...kwwk...', '..kwwwwk..', '..kwwwwk..', '.kwwoowwk.', '.kwoooowk.', 'kwookkoowk', 'kookk.kkook'[:10], '.kk....kk.'),
    'MapBeacon': ('...kkk...', '..krRrk..', '..krrrk..', '...kkk...', '...ksk...', '...ksk...', '..ksssk..', '.ksssssk.', '.kkkkkkk.'),
    'MapBeaconOn': ('...kkk...', '..kgGgk..', '..kgggk..', '...kkk...', '...ksk...', '...ksk...', '..ksssk..', '.ksssssk.', '.kkkkkkk.'),
    'MapSupply': ('.........', 'kkkkkkkkk', 'kyYYYYYyk', 'kyyykyyyk', 'kkkkwkkkk', 'koookoook', 'koooooook', 'koooooook', 'kkkkkkkkk'),
    'MapNest': ('k...k...k', 'rk.krk.kr', 'krkrrrkrk', '.krrrrrk.', 'krrkrkrrk', 'krrrrrrrk', '.krkkkrk.', '..krrrk..', '...kkk...'),
    'MapWreck': ('....k....', '...kwk...', '..kwwwk..', '..kwbwk..', '.kkwwwkk.', 'kskwwwksk', 'ksskwkssk', '.kkoookk.', '...kkk...'),
    'MapMonolith': ('...kkk...', '..kpPpk..', '..kpPpk..', '..kpppk..', '..kpPpk..', '..kpppk..', '.kkpppkk.', 'knnnnnnnk', 'kkkkkkkkk'),
    'MapOre': ('.........', '...kkk...', '..kBBBk..', '.kBbbbBk.', 'kBbbbbbBk', '.kbbbbbk.', '..kbbbk..', '...kbk...', '....k....'),
    'MapPoint': ('..kkkkk..', '.kyyyyyk.', 'kyykkkyyk', 'kyykkkyyk', 'kyyykkyyk', '.kyyyyyk.', '..kykyk..', '...kyk...', '....k....'),
    'MapShip': ('....k....', '...kBk...', '..kwBwk..', '..kwwwk..', '.kywwwyk.', 'kwywwwywk', 'kwwkwkwwk', '.kkokokk.', '..kokok..'),
    'MapHorde': ('.kkkkkkk.', 'krrrrrrrk', 'krRRkRRrk', 'krRkkkRrk', 'krRRkRRrk', 'krrrkrrrk', 'krrrrrrrk', 'krrrkrrrk', '.kkkkkkk.'),
    'Sun': ('.....kk.....', '..k.kyyk.k..', '.kyk.kk.kyk.', '..kkkyykkk..', '.k.kyYYyk.k.', 'kykyYYYYykyk', 'kykyYYYYykyk', '.k.kyYYyk.k.', '..kkkyykkk..', '.kyk.kk.kyk.', '..k.kyyk.k..', '.....kk.....'),
    'Moon': ('....kkkk....', '..kkBBBBk...', '.kBBBBkk....', '.kBBBk......', 'kBBBk.......', 'kBBBk.......', 'kBBBk.......', 'kBBBBk....k.', '.kBBBBkkkBk.', '.kBBBBBBBBk.', '..kkBBBBkk..', '....kkkk....'),
}

if __name__ == '__main__':
    build_ui.write_folder(build_ui.OUTPUT / 'World')
    for name, rows in ICONS.items():
        image = Image.new('RGBA', (len(rows[0]), len(rows)))
        for y, row in enumerate(rows):
            for x, letter in enumerate(row):
                if letter != '.':
                    image.putpixel((x, y), ImageColor.getrgb(COLORS[letter]) + (255,))
        build_ui.save(image, f'World/{name}')
