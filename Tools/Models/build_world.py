"""
Builds the models of the map: rocks, plants, resources, wrecks and places (OBJ meshes, palette and materials).

    pip install bpy
    python Tools/Models/build_world.py

It uses the shapes of build_models.py with its own palette, so the machines don't change.
Each file goes to Assets/Resources/World, because the map is created by code and loads them by name.
"""
import hashlib
import math
import os
import random
import re

import build_models as base
from build_models import FRONT, SIDE, Model

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..")
OUTPUT = os.path.join(ROOT, "Assets", "Resources", "World")


def solid(*color, smooth=.15):
    return color, 0.0, smooth, (0, 0, 0)


def glow(*color, power=.7):
    return color, 0.0, .4, tuple(int(v * power) for v in color)


PALETTE = {
    # Rocks
    "rock": solid(112, 110, 136), "rock_light": solid(150, 148, 176), "rock_dark": solid(74, 72, 96),
    "dust": solid(164, 108, 92), "dust_light": solid(204, 146, 116), "dust_dark": solid(112, 70, 68),
    "ash": solid(70, 58, 66), "ash_light": solid(104, 86, 92), "obsidian": solid(38, 32, 52, smooth=.8),
    "cliff": solid(56, 54, 80), "cliff_top": solid(82, 80, 112),
    # Ice
    "snow": solid(236, 246, 255), "ice": solid(140, 212, 250, smooth=.8), "ice_light": solid(208, 242, 255, smooth=.8), "ice_dark": solid(74, 150, 214, smooth=.8),
    # Plants
    "bark": solid(110, 70, 52), "bark_dark": solid(70, 44, 40), "leaf": solid(62, 170, 96), "leaf_dark": solid(34, 112, 84),
    "cap": solid(226, 74, 92), "cap_dark": solid(160, 44, 84), "stem": solid(238, 222, 190), "teal": glow(60, 240, 200, power=.55),
    "cactus": solid(98, 160, 74), "flower": solid(255, 140, 190), "dry": solid(190, 150, 92),
    # Metal
    "hull": solid(206, 210, 222, smooth=.4), "hull_dark": solid(120, 126, 146, smooth=.4), "metal": solid(80, 84, 102, smooth=.4), "rust": solid(176, 88, 46),
    "orange": solid(255, 116, 24), "yellow": solid(248, 188, 40), "black": solid(26, 24, 36), "window": glow(70, 200, 240, power=.4),
    "red_light": glow(255, 60, 50), "green_light": glow(70, 255, 130), "stripe": solid(222, 60, 52),
    # Life
    "bone": solid(236, 226, 200), "bone_dark": solid(176, 160, 140), "flesh": solid(190, 50, 84), "flesh_dark": solid(120, 26, 66),
    "egg": solid(240, 168, 150), "pus": glow(230, 230, 70, power=.35), "vein": glow(255, 70, 120, power=.45), "tent": solid(222, 108, 48), "tent_dark": solid(152, 66, 40),
    # Resources
    "coal": solid(30, 30, 40, smooth=.5), "coal_light": solid(66, 68, 88, smooth=.5), "copper": solid(240, 128, 60, smooth=.5), "iron": solid(204, 142, 122, smooth=.5), "gold": solid(255, 206, 52, smooth=.6),
    "titanium": solid(176, 216, 232, smooth=.7), "uranium": glow(120, 255, 70, power=.6), "sulfur": solid(250, 232, 70), "sand": solid(232, 200, 136), "sand_light": solid(250, 226, 170),
    "diamond": glow(110, 230, 255, power=.35), "diamond_light": solid(224, 252, 255, smooth=.9),
    "nebula": glow(210, 90, 255, power=.5), "nebula_light": glow(255, 170, 255, power=.45), "nebula_dark": glow(120, 50, 200, power=.35),
    "fire": glow(255, 130, 30, power=.9), "lava": glow(255, 90, 20, power=.8), "acid": glow(190, 255, 60, power=.55), "spore": glow(150, 255, 170, power=.5),
    "circuit": solid(40, 170, 96), "steel": solid(164, 172, 190, smooth=.6), "mark": glow(255, 60, 40, power=.9),
}

MODELS = {}


def model(function):
    MODELS["".join(word.capitalize() for word in function.__name__.split("_"))] = function
    return function


def dice(name):
    return random.Random(name)


# Shapes

def spike(item, color, x, z, height, radius, lean=(0, 0), sides=5, top=0.0, y=0):
    """Point that leans to a side"""
    import bpy
    from mathutils import Matrix
    bpy.ops.mesh.primitive_cone_add(vertices=sides, radius1=radius, radius2=top, depth=height)
    bpy.context.object.data.transform(Matrix.Translation((0, 0, height / 2)))
    turn = Matrix.Rotation(math.radians(lean[0]), 4, "X") @ Matrix.Rotation(math.radians(lean[1]), 4, "Y")
    return item._add(color, (x, y, z), turn, 0, angle=10)


def crystal(item, color, x, z, height, radius, lean=(0, 0), light=None):
    """Column with a point"""
    import bpy
    from mathutils import Matrix
    turn = Matrix.Rotation(math.radians(lean[0]), 4, "X") @ Matrix.Rotation(math.radians(lean[1]), 4, "Y")
    for tone, r1, r2, start, size in ((color, radius * .8, radius, 0, height * .7), (light or color, radius, 0, height * .7, height * .3)):
        bpy.ops.mesh.primitive_cone_add(vertices=6, radius1=r1, radius2=r2, depth=size)
        bpy.context.object.data.transform(Matrix.Translation((0, 0, start + size / 2)))
        item._add(tone, (x, -.03, z), turn, 0, angle=10)


def rocks(item, name, colors, places):
    """Group of rocks: x, y, z and radius of each one"""
    random_ = dice(name)
    for i, (x, y, z, radius) in enumerate(places):
        item.rock(colors[i % len(colors)], (x, y, z), radius, random_.randrange(10 ** 6))


def ore(name, rock, light, colors, seed):
    """Rock with big pieces of the resource"""
    item = Model(name)
    item.rock(rock, (0, .22, 0), .44, seed)
    item.rock(light, (-.22, .16, .22), .26, seed + 1)
    item.rock(rock, (.28, .14, -.2), .26, seed + 2)
    random_ = dice(name)
    for i in range(9):
        angle = i * 2.4 + random_.uniform(-.3, .3)
        distance = .12 + .36 * (i % 3) / 2
        height = .56 - distance * .75 + random_.uniform(-.03, .05)
        item.rock(colors[i % len(colors)], (math.sin(angle) * distance, height, math.cos(angle) * distance), random_.uniform(.10, .16), seed + 10 + i)
    return item


# Decoration

@model
def rock_small():
    item = Model("RockSmall")
    rocks(item, "RockSmall", ("rock", "rock_light", "rock_dark"), ((0, .10, 0, .22), (.22, .06, .10, .13), (-.18, .05, .16, .11)))
    return item


@model
def rock_big():
    item = Model("RockBig")
    rocks(item, "RockBig", ("rock", "rock_light", "rock_dark", "rock"), ((0, .42, 0, .72), (-.38, .3, .36, .42), (.46, .25, -.3, .42), (.1, .95, -.1, .36)))
    return item


@model
def pebbles():
    item = Model("Pebbles")
    random_ = dice("Pebbles")
    rocks(item, "Pebbles", ("rock_dark", "rock", "rock_light"), [(random_.uniform(-.4, .4), .02, random_.uniform(-.4, .4), random_.uniform(.05, .10)) for _ in range(7)])
    return item


@model
def dry_bush():
    item = Model("DryBush")
    for i in range(9):
        angle = i * 40
        spike(item, "dry" if i % 2 else "bark", 0, 0, .45 + i % 3 * .08, .035, (35 * math.cos(math.radians(angle)), 35 * math.sin(math.radians(angle))), 4)
    return item


@model
def cactus():
    item = Model("Cactus")
    item.cylinder("cactus", (0, .45, 0), .17, .9, sides=8)
    item.sphere("cactus", (0, .9, 0), .17, sides=8)
    for x, y, h in ((-1, .42, .34), (1, .58, .28)):
        item.cylinder("cactus", (x * .22, y, 0), .09, .24, SIDE, sides=8)
        item.cylinder("cactus", (x * .33, y + h / 2, 0), .10, h, sides=8)
        item.sphere("flower", (x * .33, y + h, 0), .11, sides=8)
    item.sphere("flower", (0, 1.04, 0), .11, sides=8)
    return item


@model
def bones():
    item = Model("Bones")
    for x, z, turn in ((-.12, .1, 30), (.15, -.05, -50), (0, -.24, 80)):
        item.box("bone", (x, .05, z), (.07, .07, .42), 0, (0, 0, turn))
    item.sphere("bone", (.22, .13, .24), .15, sides=8)
    item.box("bone_dark", (.22, .06, .36), (.14, .08, .1), 0)
    for x in (.16, .28):
        item.sphere("black", (x, .15, .36), .04, sides=6)
    return item


@model
def snow_pile():
    item = Model("SnowPile")
    item.sphere("snow", (0, 0, 0), .42, (1.1, .5, .9), 10)
    item.sphere("snow", (.32, 0, .16), .26, (1, .5, 1), 8)
    item.sphere("ice_light", (-.3, 0, -.14), .22, (1, .5, 1), 8)
    return item


@model
def ice_spike():
    item = Model("IceSpike")
    for i, (x, z, h) in enumerate(((0, 0, .75), (.2, .1, .5), (-.18, .12, .42), (.04, -.2, .36))):
        spike(item, ("ice", "ice_light", "ice_dark")[i % 3], x, z, h, .13, (-z * 70, x * 70))
    return item


@model
def ice_spike_big():
    item = Model("IceSpikeBig")
    for i, (x, z, h, r) in enumerate(((0, 0, 1.9, .34), (.36, .16, 1.25, .25), (-.34, .2, 1.1, .24), (.1, -.36, .9, .22), (-.25, -.25, .7, .18))):
        spike(item, ("ice", "ice_light", "ice_dark")[i % 3], x, z, h, r, (-z * 35, x * 35))
    item.sphere("snow", (0, 0, 0), .62, (1, .25, 1), 10)
    return item


@model
def frozen_tree():
    item = Model("FrozenTree")
    item.cylinder("bark_dark", (0, .6, 0), .13, 1.2, sides=6, top=.07)
    for y, r in ((.7, .55), (1.05, .42), (1.38, .28)):
        item.cylinder("ice_dark", (0, y, 0), r, .36, sides=7, top=.05)
        item.cylinder("snow", (0, y + .08, 0), r * .78, .30, sides=7, top=.03)
    return item


@model
def mushroom_small():
    item = Model("MushroomSmall")
    for x, z, h, r in ((0, 0, .34, .2), (.24, .12, .22, .14), (-.18, .16, .17, .11)):
        item.cylinder("stem", (x, h / 2, z), r * .35, h, sides=7)
        item.sphere("cap", (x, h, z), r, (1, .7, 1), 10)
        item.sphere("stem", (x + r * .4, h + r * .5, z), r * .25, sides=6)
        item.sphere("stem", (x - r * .35, h + r * .5, z + r * .3), r * .22, sides=6)
    return item


@model
def mushroom_big():
    item = Model("MushroomBig")
    item.cylinder("stem", (0, .7, 0), .22, 1.4, sides=8, top=.15)
    item.sphere("cap_dark", (0, 1.36, 0), .74, (1, .3, 1), 14)
    item.sphere("cap", (0, 1.44, 0), .76, (1, .55, 1), 14)
    for i in range(7):
        angle = i * .9
        distance = .3 if i % 2 else .55
        item.sphere("teal", (math.sin(angle) * distance, 1.84 - distance * .36, math.cos(angle) * distance), .11, sides=7)
    return item


@model
def fern():
    item = Model("Fern")
    for i in range(8):
        angle = i * 45
        spike(item, "leaf" if i % 2 else "leaf_dark", 0, 0, .55, .09, (55 * math.cos(math.radians(angle)), 55 * math.sin(math.radians(angle))), 3)
    spike(item, "leaf", 0, 0, .4, .07, sides=4)
    return item


@model
def glow_plant():
    item = Model("GlowPlant")
    for x, z, h in ((0, 0, .6), (.17, .1, .42), (-.15, .12, .36)):
        spike(item, "leaf_dark", x, z, h, .05, (z * 30, x * 30), 4, .03)
        item.sphere("teal", (x * 1.3, h, z * 1.3), .10, sides=8)
    return item


@model
def log():
    item = Model("Log")
    item.cylinder("bark", (0, .17, 0), .18, 1.1, FRONT, sides=8)
    item.cylinder("stem", (0, .17, .56), .14, .02, FRONT, sides=8)
    item.cylinder("stem", (0, .17, -.56), .14, .02, FRONT, sides=8)
    item.sphere("cap", (.1, .34, .2), .12, (1, .7, 1), 8)
    item.sphere("leaf", (-.05, .33, -.2), .16, (1, .4, 1.3), 8)
    return item


@model
def hull_panel():
    item = Model("HullPanel")
    item.box("hull", (0, .16, 0), (1.0, .07, .7), 0, (18, 8, 0))
    item.box("stripe", (.1, .21, .02), (.18, .05, .71), 0, (18, 8, 0))
    item.box("hull_dark", (-.42, .10, .1), (.3, .06, .5), 0, (-12, 20, 25))
    item.box("metal", (.3, .05, -.35), (.5, .08, .12), 0, (0, 0, 20))
    return item


@model
def debris():
    item = Model("Debris")
    random_ = dice("Debris")
    for i, color in enumerate(("hull_dark", "metal", "rust", "hull", "orange", "metal")):
        size = random_.uniform(.12, .28)
        item.box(color, (random_.uniform(-.35, .35), .05, random_.uniform(-.35, .35)), (size, .08, size * .7), 0,
                 (random_.uniform(-20, 20), random_.uniform(-20, 20), random_.uniform(0, 90)))
    return item


def barrel_shape(name, color, stripe, light=None):
    item = Model(name)
    item.cylinder(color, (0, .36, 0), .27, .72, sides=10)
    for y in (.06, .36, .66):
        item.cylinder(stripe, (0, y, 0), .29, .07, sides=10)
    item.cylinder("metal", (0, .73, 0), .23, .03, sides=10)
    if light:
        item.cylinder(light, (0, .745, 0), .16, .03, sides=8)
        item.box(light, (0, .5, .26), (.2, .14, .05), 0)
        item.sphere(light, (.28, .0, .24), .22, (1.2, .2, 1), 8)
    return item


@model
def barrel():
    return barrel_shape("Barrel", "orange", "metal")


@model
def toxic_barrel():
    return barrel_shape("ToxicBarrel", "yellow", "black", "acid")


@model
def broken_antenna():
    item = Model("BrokenAntenna")
    item.box("metal", (0, .1, 0), (.5, .2, .5), 0)
    spike(item, "hull_dark", 0, 0, 1.3, .09, (0, 18), 6, .05)
    item.cylinder("hull", (.42, 1.25, 0), .36, .12, SIDE, sides=10, top=.1)
    item.sphere("red_light", (.55, 1.25, 0), .08, sides=6)
    return item


@model
def engine():
    item = Model("Engine")
    item.cylinder("hull_dark", (0, .46, -.1), .42, .9, FRONT, sides=10)
    item.cylinder("stripe", (0, .46, .15), .44, .14, FRONT, sides=10)
    item.cylinder("metal", (0, .46, .5), .36, .4, FRONT, sides=10, top=.52)
    item.cylinder("black", (0, .46, .69), .38, .04, FRONT, sides=10)
    item.box("metal", (.3, .1, -.2), (.3, .2, .5), 0)
    return item


@model
def ash_rock():
    item = Model("AshRock")
    rocks(item, "AshRock", ("ash", "ash_light", "ash"), ((0, .25, 0, .45), (.32, .14, .2, .25), (-.3, .15, -.12, .26)))
    item.box("lava", (.02, .3, .38), (.06, .3, .1), 0, (-30, 20, 0))
    item.box("lava", (-.2, .42, .2), (.3, .06, .1), 0, (-30, 25, 0))
    return item


@model
def obsidian_spire():
    item = Model("ObsidianSpire")
    for x, z, h, r in ((0, 0, 1.8, .32), (.3, .15, 1.1, .24), (-.28, .1, .9, .22), (0, -.3, .7, .2)):
        spike(item, "obsidian", x, z, h, r, (-z * 40, x * 40), 4)
    item.rock("ash", (0, .05, 0), .45, 9)
    return item


@model
def vent():
    item = Model("Vent")
    item.cylinder("ash", (0, .25, 0), .62, .5, sides=9, top=.32)
    item.cylinder("ash_light", (0, .5, 0), .34, .08, sides=9)
    item.cylinder("fire", (0, .53, 0), .24, .06, sides=9)
    for angle in (0, 2, 4):
        item.box("lava", (math.sin(angle) * .43, .28, math.cos(angle) * .43), (.1, .4, .1), 0, (-30 * math.cos(angle), 30 * math.sin(angle), 0))
    return item


@model
def burnt_tree():
    item = Model("BurntTree")
    spike(item, "black", 0, 0, 1.5, .16, (4, 6), 6, .04)
    for y, lean in ((.6, (45, 20)), (.85, (-40, 35)), (1.05, (10, -50))):
        spike(item, "ash", .05, 0, .6, .06, lean, 4, 0, y)
    item.sphere("fire", (.02, .1, .12), .07, sides=6)
    return item


@model
def tentacle():
    item = Model("Tentacle")
    for i in range(9):
        part = i / 8
        item.sphere("flesh" if i % 2 else "flesh_dark", (math.sin(part * 3.4) * .34, .08 + part * 1.25, part * part * .3), .23 - part * .15, sides=8)
    item.sphere("flesh_dark", (0, 0, 0), .4, (1, .3, 1), 10)
    item.sphere("pus", (-.08, 1.36, .34), .10, sides=7)
    return item


@model
def acid_pod():
    item = Model("AcidPod")
    for x, z, r in ((0, 0, .26), (.3, .12, .17), (-.24, .18, .15)):
        item.sphere("leaf_dark", (x, r * .5, z), r, (1, .9, 1), 9)
        item.sphere("acid", (x, r * 1.05, z), r * .72, sides=9)
    return item


@model
def crystal_small():
    item = Model("CrystalSmall")
    for i, (x, z, h) in enumerate(((0, 0, .6), (.17, .08, .4), (-.15, .1, .34), (.02, -.17, .3))):
        crystal(item, ("nebula", "nebula_dark")[i % 2], x, z, h, .09, (-z * 90, x * 90), "nebula_light")
    return item


@model
def crystal_spire():
    item = Model("CrystalSpire")
    for i, (x, z, h, r) in enumerate(((0, 0, 2.3, .28), (.34, .12, 1.5, .2), (-.32, .18, 1.2, .19), (.08, -.34, 1.0, .18), (-.2, -.22, .7, .14))):
        crystal(item, ("nebula", "nebula_dark")[i % 2], x, z, h, r, (-z * 40, x * 40), "nebula_light")
    item.rock("rock_dark", (0, .02, 0), .5, 4)
    return item


@model
def crystal_plant():
    item = Model("CrystalPlant")
    for i in range(6):
        angle = i * 60
        spike(item, "nebula_dark" if i % 2 else "nebula", 0, 0, .42, .08, (50 * math.cos(math.radians(angle)), 50 * math.sin(math.radians(angle))), 4)
    item.sphere("nebula_light", (0, .28, 0), .13, sides=8)
    return item


@model
def hive_growth():
    item = Model("HiveGrowth")
    for x, z, r in ((0, 0, .32), (.3, .16, .2), (-.26, .2, .18), (.1, -.3, .2)):
        item.sphere("flesh", (x, 0, z), r, (1.1, .7, 1.1), 9)
        item.sphere("vein", (x, r * .5, z), r * .4, (1, .8, 1), 7)
    return item


@model
def hive_egg():
    item = Model("HiveEgg")
    item.sphere("egg", (0, .4, 0), .32, (1, 1.35, 1), 12)
    item.sphere("vein", (.1, .5, .2), .16, (1, 1.2, .8), 8)
    for i in range(5):
        angle = i * 72
        spike(item, "flesh_dark", math.sin(math.radians(angle)) * .3, math.cos(math.radians(angle)) * .3, .42, .11, (12 * math.cos(math.radians(angle)), -12 * math.sin(math.radians(angle))), 5)
    return item


@model
def hive_spire():
    item = Model("HiveSpire")
    for i in range(7):
        item.sphere("flesh_dark" if i % 2 else "flesh", (math.sin(i * .9) * .08, .1 + i * .28, math.cos(i * .9) * .08), .46 - i * .05, (1, .7, 1), 9)
    for i in range(5):
        item.sphere("pus", (math.sin(i * 1.7) * (.38 - i * .04), .3 + i * .3, math.cos(i * 1.7) * (.38 - i * .04)), .09, sides=7)
    spike(item, "bone", 0, 0, .6, .12, y=1.85)
    return item


@model
def cliff():
    item = Model("Cliff")
    rocks(item, "Cliff", ("cliff", "cliff_top", "cliff", "cliff_top"), ((0, .8, 0, 1.75), (.8, 1.7, .5, 1.0), (-1.1, .6, .9, 1.1), (.4, .5, -1.2, 1.15)))
    return item


# Resources

@model
def ore_stone():
    item = Model("OreStone")
    rocks(item, "OreStone", ("rock_light", "rock", "rock_light", "rock_dark"), ((0, .3, 0, .46), (.3, .18, .2, .28), (-.28, .2, .18, .28), (.02, .2, -.34, .26)))
    return item


@model
def ore_coal():
    return ore("OreCoal", "rock_dark", "rock", ("coal", "coal", "coal_light"), 100)


@model
def ore_copper():
    return ore("OreCopper", "rock", "rock_light", ("copper",), 200)


@model
def ore_iron():
    return ore("OreIron", "rock_dark", "rock", ("iron",), 300)


@model
def ore_gold():
    return ore("OreGold", "rock_dark", "rock", ("gold",), 400)


@model
def ore_titanium():
    return ore("OreTitanium", "rock", "rock_light", ("titanium", "titanium", "hull"), 500)


@model
def ore_uranium():
    return ore("OreUranium", "rock_dark", "rock", ("uranium",), 600)


@model
def ore_sulfur():
    return ore("OreSulfur", "ash", "ash_light", ("sulfur",), 700)


@model
def ore_sand():
    item = Model("OreSand")
    item.cylinder("sand", (0, .16, 0), .55, .32, sides=9, top=.1)
    item.cylinder("sand_light", (.3, .1, .24), .3, .2, sides=8, top=.06)
    item.cylinder("sand", (-.3, .08, .2), .26, .16, sides=8, top=.05)
    return item


@model
def ore_diamond():
    item = ore("OreDiamond", "rock_dark", "rock", ("rock",), 800)
    for i, (x, z, h) in enumerate(((0, 0, .85), (.24, .12, .62), (-.24, .1, .55), (.05, -.24, .5))):
        crystal(item, "diamond", x, z, h, .11, (-z * 60, x * 60), "diamond_light")
    return item


@model
def ore_nebula_crystal():
    item = Model("OreNebulaCrystal")
    item.rock("rock_dark", (0, .05, 0), .46, 5)
    for i, (x, z, h) in enumerate(((0, 0, 1.1), (.22, .12, .8), (-.24, .1, .7), (.05, -.25, .62), (-.12, .28, .5))):
        crystal(item, ("nebula", "nebula_dark")[i % 2], x, z, h, .14, (-z * 55, x * 55), "nebula_light")
    return item


@model
def ore_ice():
    item = Model("OreIce")
    for i, (x, y, z, s, turn) in enumerate(((0, .25, 0, .52, 15), (.34, .16, .2, .32, 50), (-.3, .17, .22, .34, -20), (.06, .62, .0, .3, 40))):
        item.box(("ice", "ice_light", "ice_dark", "ice_light")[i], (x, y, z), (s, s, s), 0, (8, 6, turn))
    return item


@model
def ore_wood():
    item = Model("OreWood")
    item.cylinder("bark", (0, .7, 0), .2, 1.4, sides=7, top=.13)
    for angle in (0, 2.1, 4.2):
        spike(item, "bark_dark", math.sin(angle) * .16, math.cos(angle) * .16, .3, .1, (20 * math.cos(angle), 20 * math.sin(angle)), 4)
    for x, y, z, r in ((0, 1.6, 0, .55), (.35, 1.35, .15, .36), (-.34, 1.4, .1, .36), (0, 1.35, -.36, .34)):
        item.sphere("leaf" if y > 1.38 else "leaf_dark", (x, y, z), r, (1, .8, 1), 9)
    for x, y, z in ((.3, 1.75, .3), (-.25, 1.85, .2), (.1, 1.5, .52)):
        item.sphere("teal", (x, y, z), .08, sides=6)
    return item


@model
def ore_biomass():
    item = Model("OreBiomass")
    item.sphere("leaf_dark", (0, .06, 0), .5, (1, .3, 1), 10)
    for x, z, r in ((0, 0, .32), (.3, .1, .2), (-.26, .18, .22), (.02, -.3, .2)):
        item.sphere("leaf", (x, r, z), r, sides=9)
        item.sphere("spore", (x, r * 1.75, z), r * .45, sides=7)
    return item


@model
def ore_scrap():
    item = Model("OreScrap")
    random_ = dice("OreScrap")
    colors = ("hull_dark", "rust", "metal", "hull", "orange", "hull_dark", "rust", "steel", "metal", "hull")
    for i, color in enumerate(colors):
        distance = .08 + .4 * (1 - i / len(colors))
        item.box(color, (math.sin(i * 2.2) * distance, .08 + i * .055, math.cos(i * 2.2) * distance), (random_.uniform(.2, .45), .1, random_.uniform(.18, .32)), 0,
                 (random_.uniform(-25, 25), random_.uniform(-25, 25), random_.uniform(0, 180)))
    item.cylinder("yellow", (.12, .66, .05), .12, .08, sides=8)
    return item


@model
def ore_steel():
    item = Model("OreSteel")
    for i, (x, y, turn) in enumerate(((-.2, .09, 0), (.2, .09, 0), (0, .27, 90), (0, .44, 20))):
        item.box("steel" if i % 2 else "hull_dark", (x, y, 0), (.3, .16, .8), 0, (0, 0, turn))
        item.box("orange", (x, y, 0), (.31, .17, .1), 0, (0, 0, turn))
    return item


@model
def ore_eletronic_parts():
    item = Model("OreEletronicParts")
    item.box("metal", (0, .22, 0), (.6, .44, .45), 0, (0, 0, 12))
    item.box("circuit", (0, .47, 0), (.5, .06, .36), 0, (0, 0, 12))
    for x, z in ((-.12, .06), (.12, -.05), (.05, .12)):
        item.box("black", (x, .52, z), (.12, .06, .1), 0, (0, 0, 12))
    item.box("circuit", (.36, .12, .3), (.4, .05, .3), 0, (30, 10, 40))
    item.sphere("red_light", (-.2, .52, -.1), .06, sides=6)
    return item


# Places

def crate_shape(name, is_open):
    item = Model(name)
    item.box("metal", (0, .24, 0), (.74, .48, .54), 0)
    for x in (-.33, .33):
        item.box("orange", (x, .25, 0), (.12, .52, .58), 0)
    if is_open:
        item.box("black", (0, .49, 0), (.54, .02, .44), 0)
        item.box("orange", (0, .72, -.3), (.78, .1, .5), 0, (-75, 0, 0))
    else:
        item.box("hull_dark", (0, .53, 0), (.78, .12, .58), 0)
        item.box("green_light", (0, .42, .29), (.14, .12, .05), 0)
        item.box("yellow", (0, .6, 0), (.3, .04, .2), 0)
    return item


@model
def crate():
    return crate_shape("Crate", False)


@model
def crate_open():
    return crate_shape("CrateOpen", True)


def beacon_shape(name, light):
    item = Model(name)
    item.cylinder("rock_dark", (0, .1, 0), .8, .2, sides=8)
    item.cylinder("hull_dark", (0, .28, 0), .55, .2, sides=8)
    for angle in (0, 2.1, 4.2):
        spike(item, "metal", math.sin(angle) * .42, math.cos(angle) * .42, 2.1, .09, (12 * math.cos(angle), -12 * math.sin(angle)), 5, .05, .2)
    for y, r in ((.9, .42), (1.5, .32)):
        item.cylinder(light, (0, y, 0), r, .09, sides=10)
        item.cylinder("metal", (0, y - .08, 0), r + .04, .08, sides=10)
    item.cylinder("hull", (0, 2.2, 0), .12, .28, sides=8, top=.5)
    item.cylinder("metal", (0, 2.36, 0), .5, .05, sides=8)
    item.sphere(light, (0, 2.6, 0), .24, sides=10)
    return item


@model
def beacon():
    return beacon_shape("Beacon", "red_light")


@model
def beacon_on():
    return beacon_shape("BeaconOn", "green_light")


@model
def monolith():
    item = Model("Monolith")
    item.cylinder("rock_dark", (0, .1, 0), 1.2, .2, sides=8)
    item.cylinder("rock", (0, .25, 0), .95, .14, sides=8)
    item.box("obsidian", (0, 1.75, 0), (.95, 2.9, .5), .04, segments=1)
    for y, w in ((.9, .5), (1.4, .3), (1.9, .56), (2.4, .24), (2.8, .44)):
        for side in (1, -1):
            item.box("nebula", (0, y, side * .25), (w, .09, .04), 0)
    item.box("nebula_light", (0, 3.22, 0), (.6, .06, .3), 0)
    for x in (-1, 1):
        crystal(item, "nebula", x * .75, .3, .9, .13, (0, x * 14), "nebula_light")
    return item


def black_box_shape(name, light):
    item = Model(name)
    item.box("orange", (0, .16, 0), (.46, .28, .32), 0)
    item.box("black", (0, .17, 0), (.14, .3, .34), 0)
    item.box(light, (.14, .32, 0), (.08, .05, .08), 0)
    spike(item, "metal", -.16, -.08, .5, .025, (0, 0), 4, .02)
    return item


@model
def black_box():
    return black_box_shape("BlackBox", "red_light")


@model
def black_box_off():
    return black_box_shape("BlackBoxOff", "green_light")


@model
def ship_nose():
    item = Model("ShipNose")
    item.cylinder("hull", (0, .8, -.4), 1.05, 1.4, FRONT, sides=10)
    item.cylinder("hull", (0, .75, .75), 1.05, 1.0, FRONT, sides=10, top=.45)
    item.cylinder("stripe", (0, .8, -.2), 1.08, .3, FRONT, sides=10)
    item.box("window", (0, 1.42, .55), (.8, .3, .7), .03, (24, 0, 0), 1)
    item.box("metal", (0, 1.38, .5), (.95, .2, .85), 0, (24, 0, 0))
    item.box("black", (.7, .5, -.9), (.5, .6, .3), 0, (10, 20, 30))
    return item


@model
def ship_body():
    item = Model("ShipBody")
    item.cylinder("hull", (0, .8, 0), 1.1, 2.6, FRONT, sides=10)
    item.cylinder("hull_dark", (0, .8, .9), 1.14, .24, FRONT, sides=10)
    item.cylinder("hull_dark", (0, .8, -.9), 1.14, .24, FRONT, sides=10)
    item.cylinder("black", (0, .8, 1.31), .92, .02, FRONT, sides=10)
    item.cylinder("black", (0, .8, -1.31), .92, .02, FRONT, sides=10)
    item.box("black", (.25, 1.84, .1), (.8, .14, .7), 0, (0, 12, 20))
    item.box("metal", (.25, 1.82, .1), (.12, .18, .8), 0, (0, 12, 50))
    for z in (-.4, .4):
        item.box("window", (-1.0, 1.15, z), (.2, .24, .3), 0, (0, 20, 0))
        item.box("window", (1.0, 1.15, z), (.2, .24, .3), 0, (0, -20, 0))
    return item


@model
def ship_tail():
    item = Model("ShipTail")
    item.cylinder("hull", (0, .8, .4), .8, 1.4, FRONT, sides=10, top=1.05)
    item.box("stripe", (0, 1.95, -.4), (.14, 1.4, .8), 0, (-18, 0, 0))
    item.box("hull_dark", (0, .7, -.5), (1.7, .16, .7), 0)
    for x in (-.5, .5):
        item.cylinder("metal", (x, .75, -.6), .42, .5, FRONT, sides=9, top=.3)
        item.cylinder("rust", (x, .75, -.86), .34, .04, FRONT, sides=9)
    return item


@model
def ship_wing():
    item = Model("ShipWing")
    item.box("hull", (0, .22, 0), (1.9, .16, 1.1), 0, (4, 10, 12))
    item.box("stripe", (.5, .33, .05), (.3, .1, 1.12), 0, (4, 10, 12))
    item.box("hull_dark", (-.7, .1, -.3), (.8, .12, .6), 0, (-8, -6, 30))
    item.cylinder("metal", (.85, .42, .1), .14, .9, FRONT, sides=8)
    return item


@model
def drop_pod():
    item = Model("DropPod")
    item.rock("dust_dark", (0, -.1, 0), .95, 3)
    spike(item, "hull", 0, 0, 1.5, .62, (14, 10), 8, .38, .05)
    spike(item, "stripe", 0, .02, .3, .64, (14, 10), 8, .6, .35)
    spike(item, "hull_dark", .27, -.36, .3, .4, (14, 10), 8, .16, 1.48)
    item.box("window", (.1, 1.0, .42), (.34, .3, .12), 0, (14, 10, 0))
    item.box("metal", (-.1, .15, .95), (.55, .08, .7), 0, (10, 0, 8))
    for angle in (1, 3, 5):
        item.box("orange", (math.sin(angle) * .62, .5, math.cos(angle) * .62), (.14, .8, .14), 0, (20 * math.cos(angle), -20 * math.sin(angle), 0))
    return item


# Ship of the player. The center of the deck is the origin, the nose goes to -x, and the floor is y = 0

DECK_X, DECK_Z = 6.5, 4.5


@model
def deck():
    """One plate for each cell where the player can build"""
    item = Model("Deck")
    item.box("metal", (0, -.03, 0), (DECK_X * 2 + .7, .07, DECK_Z * 2 + .7), 0)

    # Only seen when it flies
    item.box("hull_dark", (0, -.45, 0), (DECK_X * 2 + .3, .8, DECK_Z * 2 + .3), 0)
    item.box("metal", (0, -1.05, 0), (DECK_X * 2 - 2, .5, DECK_Z * 2 - 2), 0)
    for x in range(-6, 7):
        for z in range(-4, 5):
            item.box("rock_dark" if (x + z) % 2 else "cliff_top", (x, .012, z), (.95, .03, .95), 0)

    # The border is low, and open on the ramps
    for side in (-1, 1):
        z = side * (DECK_Z + .2)
        for x, size in ((-5.35, 2.7), (0, 4), (5.35, 2.7)):
            item.box("hull", (x, .06, z), (size, .2, .3), 0)
            item.box("stripe", (x, .17, z), (size - .4, .03, .12), 0)
        for x in (-3, 3):
            item.box("yellow", (x, .015, z), (1.9, .04, .4), 0)
            for i in (-.6, 0, .6):
                item.box("black", (x + i, .02, z), (.22, .045, .42), 0)
            item.box("metal", (x, -.02, side * (DECK_Z + .7)), (1.9, .08, 1.1), 0, (side * 3, 0, 0))
        for x in (-6.6, -2, 2, 6.6):
            item.box("metal", (x, .12, z), (.34, .32, .36), 0)
            item.box("green_light" if side > 0 else "red_light", (x, .31, z), (.18, .1, .18), 0)
    return item


@model
def cockpit():
    item = Model("Cockpit")
    for x, width, height in ((-6.95, 9.6, .5), (-7.75, 8.2, .62), (-8.55, 6.4, .62), (-9.3, 4.4, .5), (-9.95, 2.4, .34)):
        item.box("hull", (x, height / 2 - .1, 0), (.86, height, width), 0)
        item.box("hull_dark", (x, -.5, 0), (.84, .9, width - .3), 0)
        for side in (-1, 1):
            item.box("stripe", (x, height - .08, side * (width / 2 - .35)), (.87, .06, .3), 0)
    item.box("metal", (-7.9, .62, 0), (2.0, .3, 3.0), 0)
    item.box("window", (-8.1, .74, 0), (1.5, .34, 2.4), 0)
    item.box("window", (-9.0, .56, 0), (.7, .22, 1.9), 0, (0, 0, 18))
    for z in (-.8, 0, .8):
        item.box("hull", (-8.1, .78, z), (1.56, .32, .1), 0)
    for side in (-1, 1):
        item.cylinder("metal", (-7.4, .75, side * 3.1), .3, .5, sides=8)
        item.box("orange", (-7.4, 1.0, side * 3.1), (.24, .1, .24), 0)
        item.box("green_light" if side > 0 else "red_light", (-9.3, .46, side * 1.9), (.2, .1, .2), 0)
    return item


@model
def thrusters():
    item = Model("Thrusters")
    item.box("hull_dark", (7.2, -.1, 0), (1.1, 1.0, 9.6), 0)
    item.box("metal", (7.2, .42, 0), (.7, .08, 9.0), 0)
    for side in (-1, 1):
        z = side * 3.05
        item.cylinder("hull", (7.9, .35, z), .85, 1.9, SIDE, sides=10)
        item.cylinder("stripe", (7.7, .35, z), .88, .3, SIDE, sides=10)
        item.cylinder("metal", (9.05, .35, z), .8, .6, SIDE, sides=10)
        item.cylinder("black", (9.37, .35, z), .66, .04, SIDE, sides=10)
        item.cylinder("orange", (9.4, .35, z), .42, .04, SIDE, sides=8)

        # Fins
        item.box("hull", (6.1, -.07, side * 5.6), (2.6, .14, 3.0), 0, (0, side * -14, 0))
        item.box("stripe", (6.4, .07, side * 6.4), (.5, .05, 1.9), 0, (0, side * -14, 0))
        item.box("metal", (6.7, .1, side * 7.05), (2.2, .3, .3), 0)
        item.box("red_light", (7.7, .2, side * 7.05), (.16, .16, .16), 0)
    return item


@model
def reactor():
    """Heart of the ship, that the enemies want"""
    item = Model("Reactor")
    item.box("metal", (0, .15, 0), (2.0, .5, 2.4), 0)
    item.cylinder("hull", (0, .5, 0), .85, .4, sides=10)
    item.cylinder("window", (0, .74, 0), .62, .2, sides=10)
    item.cylinder("nebula_light", (0, .86, 0), .3, .1, sides=8)
    for x, z in ((1, 1), (1, -1), (-1, 1), (-1, -1)):
        item.box("orange", (x * .72, .55, z * .82), (.24, .5, .24), 0)
    return item


@model
def ship_console():
    item = Model("ShipConsole")
    item.box("metal", (0, .2, 0), (.4, .4, .9), 0)
    item.box("hull", (-.02, .48, 0), (.5, .2, 1.1), 0, (0, 0, -20))
    item.box("window", (.02, .58, 0), (.4, .06, .8), 0, (0, 0, -20))
    item.box("yellow", (.1, .6, .3), (.12, .08, .12), 0, (0, 0, -20))
    item.box("red_light", (.1, .6, -.3), (.12, .08, .12), 0, (0, 0, -20))
    return item


@model
def ruin_wall():
    item = Model("RuinWall")
    item.box("metal", (0, .1, 0), (1.0, .2, .3), 0)
    item.box("hull_dark", (0, .55, 0), (.96, .8, .2), 0)
    item.box("orange", (0, .78, 0), (.97, .1, .22), 0)
    item.box("hull_dark", (-.24, 1.05, 0), (.46, .3, .2), 0)
    item.box("metal", (.3, .98, 0), (.2, .1, .22), 0, (0, 25, 0))
    return item


@model
def ruin_pillar():
    item = Model("RuinPillar")
    item.box("metal", (0, .12, 0), (.52, .24, .52), 0)
    item.box("hull_dark", (0, .75, 0), (.34, 1.2, .34), 0)
    item.box("yellow", (0, 1.1, 0), (.36, .12, .36), 0)
    item.box("metal", (.02, 1.4, 0), (.42, .16, .42), 0, (0, 12, 10))
    return item


@model
def tent():
    item = Model("Tent")
    for side in (1, -1):
        item.box("tent", (side * .42, .52, 0), (.09, 1.25, 1.5), 0, (0, side * -40, 0))
        item.box("tent_dark", (side * .43, .53, .4), (.10, 1.26, .2), 0, (0, side * -40, 0))
    item.box("black", (0, .4, -.68), (.8, .7, .05), 0)
    item.cylinder("metal", (0, 1.0, 0), .05, 1.6, FRONT, sides=5)
    item.box("snow", (0, .05, .3), (.45, .1, .9), 0)
    return item


@model
def meteor():
    item = Model("Meteor")
    item.rock("ash", (0, .45, 0), .85, 12)
    rocks(item, "Meteor", ("obsidian", "ash_light"), ((.4, .7, .3, .34), (-.42, .5, .35, .32), (.1, .8, -.45, .36)))
    for i in range(7):
        item.rock("lava", (math.sin(i * .9) * .7, .35 + i % 3 * .25, math.cos(i * .9) * .7), .15, i)
    return item


@model
def skull():
    item = Model("Skull")
    item.sphere("bone", (0, .85, -.2), .85, (1, .9, 1.1), 14)
    item.box("bone", (0, .5, .75), (.9, .55, .9), .08, segments=1)
    item.box("bone_dark", (0, .16, .7), (.8, .2, .95), .04, (-8, 0, 0), 1)
    for x in (-1, 1):
        item.sphere("black", (x * .4, .95, .5), .25, sides=9)
        spike(item, "bone_dark", x * .6, -.4, 1.1, .2, (-25, x * 40), 7, y=1.2)
        item.sphere("black", (x * .13, .68, 1.2), .08, sides=6)
    for i in range(5):
        spike(item, "bone", -.32 + i * .16, 1.16, -.24, .07, y=.32)
    return item


@model
def rib():
    """Goes out by the front and comes back at the top"""
    item = Model("Rib")
    points = [(.05 + math.sin(i / 7 * math.pi * .95) * .55, .02 + i * .27) for i in range(8)]
    for i, (z, y) in enumerate(points):
        item.sphere("bone" if i % 3 else "bone_dark", (0, y, z), .16 - i * .012, sides=8)
    for (z1, y1), (z2, y2) in zip(points, points[1:]):
        turn = math.degrees(math.atan2(z2 - z1, y2 - y1))
        item.box("bone", (0, (y1 + y2) / 2, (z1 + z2) / 2), (.17, .32, .17), 0, (-turn, 0, 0))
    return item


@model
def nest():
    item = Model("Nest")
    item.cylinder("flesh_dark", (0, .3, 0), 1.35, .6, sides=11, top=.85)
    item.cylinder("flesh", (0, .62, 0), .9, .14, sides=11)
    item.cylinder("black", (0, .69, 0), .66, .04, sides=11)
    item.sphere("vein", (0, .58, 0), .42, (1, .5, 1), 9)
    for i in range(8):
        angle = i * math.pi / 4
        spike(item, "bone", math.sin(angle) * .82, math.cos(angle) * .82, .75, .12, (-24 * math.cos(angle), 24 * math.sin(angle)), 5, 0, .5)
        item.sphere("pus" if i % 2 else "vein", (math.sin(angle + .4) * 1.05, .38, math.cos(angle + .4) * 1.05), .14, sides=7)
    return item


@model
def impact_mark():
    item = Model("ImpactMark")
    for i in range(12):
        angle = i * 30
        x, z = math.sin(math.radians(angle)), math.cos(math.radians(angle))
        item.box("mark", (x, .03, z), (.3, .03, .12), 0, (0, 0, -angle))
    item.box("mark", (0, .03, 0), (.5, .03, .1), 0, (0, 0, 45))
    item.box("mark", (0, .03, 0), (.5, .03, .1), 0, (0, 0, -45))
    return item


# Small pieces: what jumps from the resources, and what floats on the air

CHIPS = {
    "Stone": "rock_light", "Ice": "ice", "Wood": "bark", "Coal": "coal_light", "Copper": "copper", "Iron": "iron", "Gold": "gold", "Titanium": "titanium",
    "Uranium": "uranium", "Sulfur": "sulfur", "Sand": "sand", "Diamond": "diamond", "NebulaCrystal": "nebula", "Biomass": "leaf", "Scrap": "rust", "Steel": "steel",
    "EletronicParts": "circuit",
}
AIR = {"Mote": ("rock_light", .035), "Snow": ("snow", .06), "Spore": ("spore", .055), "Ember": ("fire", .055), "Bubble": ("acid", .07), "Star": ("snow", .05), "Spark": ("nebula_light", .05)}


def pieces():
    for name, color in CHIPS.items():
        item = Model(f"Chip{name}")
        item.box(color, (0, 0, 0), (.11, .08, .09), 0)
        yield item
    for name, (color, size) in AIR.items():
        item = Model(name)
        item.box(color, (0, 0, 0), (size, size, size), 0)
        yield item


@model
def planet():
    """World seen from the orbit, with a radius of 1"""
    item = Model("Planet")
    item.sphere("dust", (0, 0, 0), 1, sides=28)
    random_ = dice("Planet")
    for i in range(30):
        height = random_.uniform(-.8, .8)
        angle = random_.uniform(0, math.tau)
        side = math.sqrt(1 - height * height)
        radius = random_.uniform(.5, .85)
        distance = 1.02 - radius
        # Only the top of each sphere is out, as a flat stain
        item.sphere(("dust_dark", "dust_light", "nebula_dark", "ash_light", "leaf_dark")[i % 5],
                    (math.sin(angle) * side * distance, height * distance, math.cos(angle) * side * distance), radius, sides=24)
    for side in (-1, 1):
        item.sphere("snow", (0, side * .24, 0), .78, sides=24)
    for i in range(48):
        angle = i * 7.5
        x, z = math.sin(math.radians(angle)), math.cos(math.radians(angle))
        item.box("dust_light" if i % 3 else "rock_light", (x * 1.6, 0, z * 1.6), (.24, .02, .22), 0, (0, 0, angle))
    return item


# Files

def guid(name):
    return hashlib.md5(f"nebula-world/{name}".encode()).hexdigest()


def write_meta(name, source=None, text=None):
    """Unity completes the file on the first import, so it's only written once"""
    path = os.path.join(OUTPUT, f"{name}.meta") if name else f"{os.path.abspath(OUTPUT)}.meta"
    if os.path.exists(path):
        return
    if source:
        with open(os.path.join(ROOT, "Assets", "Models", source), encoding="utf-8") as file:
            text = file.read()
    with open(path, "w", newline="\n", encoding="utf-8") as file:
        file.write(re.sub(r"guid: \w+", f"guid: {guid(name)}", text, count=1))


def write_materials():
    with open(os.path.join(ROOT, "Assets", "Models", "Palette.mat"), encoding="utf-8") as file:
        text = file.read()
    for old, new in (("Palette", "WorldPalette.png"), ("PaletteMetallic", "WorldPaletteMetallic.png"), ("PaletteEmission", "WorldPaletteEmission.png")):
        with open(os.path.join(ROOT, "Assets", "Models", f"{old}.png.meta"), encoding="utf-8") as file:
            text = text.replace(re.search(r"guid: (\w+)", file.read())[1], guid(new))
    text = text.replace("m_Name: Palette", "m_Name: WorldPalette").replace("m_EnableInstancingVariants: 0", "m_EnableInstancingVariants: 1")
    with open(os.path.join(OUTPUT, "WorldPalette.mat"), "w", newline="\n", encoding="utf-8") as file:
        file.write(text)
    write_meta("WorldPalette.mat", "Palette.mat.meta")


def prepare():
    base.bpy.ops.wm.read_factory_settings(use_empty=True)
    base.PALETTE = PALETTE
    base.OUTPUT = OUTPUT
    save = base.save_texture
    base.save_texture = lambda name, get_pixel: save(f"World{name}", get_pixel)
    os.makedirs(OUTPUT, exist_ok=True)
    base.create_palette()
    base.save_texture = save


if __name__ == "__main__":
    prepare()
    write_meta("", text="fileFormatVersion: 2\nguid: 0\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n")
    for texture in ("Palette", "PaletteMetallic", "PaletteEmission"):
        write_meta(f"World{texture}.png", f"{texture}.png.meta")
    write_materials()
    total = 0
    for item in [create() for create in MODELS.values()] + list(pieces()):
        total += item.export()
        write_meta(f"{item.name}.obj", "WireNode.obj.meta")
    print(f"{len(MODELS)} models, {total} triangles")
