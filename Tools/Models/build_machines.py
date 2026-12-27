"""
Builds the 3D models of the machines, storages and defenses.

    pip install bpy
    python Tools/Models/build_machines.py

It has the parts and the rules of build_models.py, with its own palette, so a new color here
doesn't change the other models. A mesh that ends with "Move" turns or slides inside of the game.
"""
import math
import os
import random

import bpy
from mathutils import Matrix

import build_models
from build_models import FRONT, SIDE, machine_base, vector

NONE = (0, 0, 0)

# name: (color, metallic, smoothness, emission). There is place for more until 48, then all models change
PALETTE = {
    "panel": ((221, 221, 221), 0.0, 0.45, NONE),
    "steel": ((150, 156, 166), 0.2, 0.55, NONE),
    "dark": ((68, 70, 76), 0.0, 0.40, NONE),
    "black": ((34, 34, 38), 0.0, 0.35, NONE),
    "orange": ((255, 102, 0), 0.0, 0.45, NONE),
    "yellow": ((245, 182, 32), 0.0, 0.30, NONE),
    "copper": ((205, 120, 70), 0.3, 0.60, NONE),
    "blue": ((60, 130, 225), 0.0, 0.50, NONE),
    "navy": ((30, 48, 120), 0.0, 0.70, (4, 8, 30)),
    "sky": ((120, 200, 245), 0.0, 0.60, NONE),
    "water": ((70, 165, 235), 0.0, 0.80, (12, 45, 75)),
    "green": ((60, 170, 80), 0.0, 0.40, NONE),
    "leaf": ((90, 200, 60), 0.0, 0.30, (8, 30, 4)),
    "soil": ((92, 56, 32), 0.0, 0.10, NONE),
    "brick": ((168, 72, 48), 0.0, 0.20, NONE),
    "stone": ((120, 126, 142), 0.0, 0.20, NONE),
    "concrete": ((160, 165, 178), 0.0, 0.20, NONE),
    "sand": ((225, 185, 105), 0.0, 0.10, NONE),
    "coal": ((20, 20, 23), 0.0, 0.55, NONE),
    "red": ((205, 45, 45), 0.0, 0.45, NONE),
    "flesh": ((190, 40, 65), 0.0, 0.60, (40, 4, 10)),
    "pink": ((240, 110, 170), 0.0, 0.60, (40, 8, 24)),
    "purple": ((110, 55, 170), 0.0, 0.50, NONE),
    "crystal": ((190, 80, 250), 0.0, 0.90, (140, 40, 200)),
    "acid": ((150, 240, 50), 0.0, 0.60, (95, 200, 20)),
    "fire": ((255, 140, 30), 0.0, 0.20, (255, 105, 15)),
    "screen": ((60, 190, 230), 0.0, 0.80, (25, 130, 170)),
    "laser": ((255, 60, 60), 0.0, 0.60, (255, 30, 30)),
    "spark": ((150, 220, 255), 0.0, 0.90, (110, 200, 255)),
    "lamp": ((255, 245, 200), 0.0, 0.90, (255, 235, 170)),
    "wood": ((150, 90, 45), 0.0, 0.20, NONE),
    "light": ((60, 230, 90), 0.0, 0.50, (40, 200, 70)),
    "glass": ((153, 204, 255), 0.0, 0.90, NONE),
}
SLOTS = 48
for number in range(len(PALETTE), SLOTS):
    PALETTE[f"free{number}"] = ((255, 0, 255), 0.0, 0.0, NONE)


class Model(build_models.Model):
    def __init__(self, name, pivot=(0, 0, 0), turn=(0, 0, 0), slide=(0, 0, 0), speed=1):
        """The pivot is where the part turns, and the parts keep the position of the whole machine"""
        super().__init__(name)
        self.pivot, self.turn, self.slide, self.speed = pivot, turn, slide, speed
        self.offset = Matrix.Translation(-vector(*pivot))


def start(name, color=None, height=.3):
    """Body with the base of all machines, and lights around it"""
    body, light = Model(name), Model(name + "Light")
    machine_base(body)
    if color:
        body.box(color, (0, .12 + height / 2, 0), (.78, height, .76), .04)
    for x, z in ((0, 1), (0, -1), (1, 0), (-1, 0)):
        size = (.60, .06, .03) if z else (.03, .06, .60)
        light.box("light", (x * .395, .18, z * .385), size, .01)
    return body, light


def stripes(model, y, z, width=.6, height=.08):
    """Yellow and black, for the dangerous ones"""
    model.box("yellow", (0, y, z), (width, height, .03), 0)
    for i in range(4):
        model.box("black", (-width / 2 + width * (i + .5) / 4, y, z + .01), (width / 9, height, .03), 0, (0, 25, 0))


def blades(model, color, center, radius, count=4, width=.12, axis="up"):
    for i in range(count):
        angle = 360 / count * i
        r = math.radians(angle)
        if axis == "up":
            model.box(color, (center[0] + math.cos(r) * radius / 2, center[1], center[2] - math.sin(r) * radius / 2),
                      (radius, .03, width), .005, (0, 0, angle))
        else:
            model.box(color, (center[0] + math.cos(r) * radius / 2, center[1] + math.sin(r) * radius / 2, center[2]),
                      (radius, width, .03), .005, (0, -angle, 0))


def crystal(model, color, position, radius, height, tilt=0):
    x, y, z = position
    model.cylinder(color, (x, y + height * .3, z), radius, height * .6, sides=6)
    model.cylinder(color, (x, y + height * .8, z), radius, height * .4, sides=6, top=.01)
    model.cylinder(color, (x, y - height * .1, z), .01, height * .2, sides=6, top=radius)


# Generators

def hydrogen_generator():
    body, light = start("HydrogenGenerator", "blue", .34)
    body.box("panel", (0, .49, 0), (.72, .07, .70), .02)
    for x in (-.22, .22):
        body.sphere("sky", (x, .58, -.17), .17)
        body.cylinder("panel", (x, .75, -.17), .05, .06, bevel=.01)
    body.cylinder("dark", (0, .56, .16), .23, .10, bevel=.02)
    body.box("screen", (.20, .33, .385), (.22, .12, .02), .005)
    body.cylinder("orange", (-.20, .33, .385), .08, .04, FRONT, .01)
    fan = Model("HydrogenGeneratorMove", (0, .63, .16), (0, 540, 0))
    blades(fan, "panel", (0, .63, .16), .20, 5, .09)
    fan.cylinder("orange", (0, .65, .16), .06, .07, bevel=.015)
    return [body, light, fan]


def solar_panel():
    body, light = Model("SolarPanel"), Model("SolarPanelLight")
    machine_base(body)
    body.cylinder("steel", (0, .30, -.02), .07, .40)
    body.box("panel", (0, .52, 0), (.94, .05, .82), .015, (-28, 0, 0))
    for i in range(3):
        for j in range(2):
            z = -.20 + j * .40
            body.box("navy", (-.30 + i * .30, .545 - z * .53, z * .9), (.26, .03, .34), .005, (-28, 0, 0))
    light.box("light", (0, .19, .40), (.5, .06, .03), .01)
    return [body, light]


def biomass_generator():
    body, light = start("BiomassGenerator", "green", .28)
    glass = Model("BiomassGeneratorGlass")
    body.cylinder("dark", (-.10, .43, .06), .29, .06, bevel=.015)
    body.cylinder("flesh", (-.10, .55, .06), .24, .20, sides=24)
    dice = random.Random(3)
    for i in range(6):
        a = i * math.pi / 3
        body.sphere("flesh", (-.10 + math.cos(a) * .13, .66 + dice.uniform(0, .05), .06 + math.sin(a) * .13), .08, sides=10)
    glass.cylinder("glass", (-.10, .60, .06), .27, .32, sides=24)
    for y in (0, 120, 240):
        a = math.radians(y)
        body.cylinder("steel", (-.10 + math.cos(a) * .27, .60, .06 + math.sin(a) * .27), .025, .32)
    body.cylinder("steel", (.27, .64, -.24), .09, .52, bevel=.01)
    body.cylinder("red", (.27, .82, -.24), .10, .08, bevel=.01)
    body.cylinder("black", (.27, .905, -.24), .07, .02)
    return [body, light, glass]


def crystal_core():
    body, light = start("CrystalCore", "purple", .22)
    body.cylinder("dark", (0, .37, 0), .26, .08, bevel=.02)
    body.cylinder("crystal", (0, .415, 0), .18, .02)
    for x in (-1, 1):
        for z in (-1, 1):
            body.box("panel", (x * .30, .50, z * .30), (.12, .40, .12), .02)
            body.box("orange", (x * .28, .74, z * .28), (.12, .12, .12), .02)
            body.sphere("crystal", (x * .24, .74, z * .24), .045, sides=8)
    core = Model("CrystalCoreMove", (0, .5, 0), (0, 120, 0), (0, .10, 0), .4)
    crystal(core, "crystal", (0, .52, 0), .16, .56)
    return [body, light, core]


def nuclear_reactor():
    body, light = start("NuclearReactor", "concrete", .26)
    body.cylinder("concrete", (0, .56, -.02), .34, .40, sides=28, top=.24)
    body.cylinder("stone", (0, .78, -.02), .27, .06, sides=28, bevel=.015)
    body.cylinder("acid", (0, .805, -.02), .20, .02, sides=24)
    body.cylinder("dark", (0, .46, -.02), .36, .05, sides=28)
    stripes(body, .28, .385)
    rods = Model("NuclearReactorMove", (0, .8, -.02), (0, 40, 0), (0, .12, 0), .25)
    for i in range(4):
        a = i * math.pi / 2
        rods.cylinder("steel", (math.cos(a) * .10, .84, -.02 + math.sin(a) * .10), .035, .16)
        rods.cylinder("red", (math.cos(a) * .10, .93, -.02 + math.sin(a) * .10), .045, .05)
    return [body, light, rods]


# Machines

def water_extractor():
    body, light = start("WaterExtractor", "sky", .22)
    glass = Model("WaterExtractorGlass")
    body.cylinder("water", (-.16, .46, .04), .17, .24, sides=24)
    glass.cylinder("glass", (-.16, .50, .04), .20, .34, sides=24)
    body.cylinder("blue", (-.16, .69, .04), .21, .06, bevel=.02)
    body.cylinder("steel", (.22, .44, .04), .11, .22, bevel=.01)
    body.box("dark", (.05, .56, -.26), (.60, .44, .14), .02)
    piston = Model("WaterExtractorMove", (.22, .6, .04), slide=(0, .16, 0), speed=.8)
    piston.cylinder("steel", (.22, .62, .04), .05, .20)
    piston.box("orange", (.22, .73, .04), (.24, .08, .24), .02)
    return [body, light, glass, piston]


def mining_drill():
    body, light = Model("MiningDrill"), Model("MiningDrillLight")
    machine_base(body)
    body.cylinder("soil", (0, .13, 0), .28, .04)
    for x in (-1, 1):
        for z in (-1, 1):
            body.box("yellow", (x * .30, .46, z * .30), (.10, .72, .10), .015, (z * 6, -x * 6, 0))
    body.box("yellow", (0, .82, 0), (.62, .12, .62), .03)
    body.box("black", (0, .82, .315), (.40, .06, .02), 0)
    body.cylinder("dark", (0, .92, 0), .17, .12, bevel=.02)
    body.cylinder("orange", (0, .99, 0), .10, .05, bevel=.01)
    for x, z in ((0, 1), (0, -1), (1, 0), (-1, 0)):
        light.box("light", (x * .395, .17, z * .395), (.5, .06, .03) if z else (.03, .06, .5), .01)
    drill = Model("MiningDrillMove", (0, .4, 0), (0, 720, 0), (0, .10, 0), .7)
    drill.cylinder("steel", (0, .66, 0), .06, .30)
    drill.cylinder("steel", (0, .36, 0), .02, .36, sides=8, top=.19)
    for i in range(3):
        drill.box("orange", (0, .30 + i * .10, 0), (.24 + i * .11, .035, .07), .005, (0, 0, i * 60))
    return [body, light, drill]


def crusher():
    body, light = start("Crusher", "orange", .30)
    for x, z, w, d in ((0, .32, .78, .10), (0, -.32, .78, .10), (.34, 0, .10, .56), (-.34, 0, .10, .56)):
        body.box("orange", (x, .54, z), (w, .30, d), .02)
    body.box("black", (0, .45, 0), (.60, .04, .56), 0)
    body.box("dark", (0, .28, .385), (.40, .18, .03), .01)
    body.rock("stone", (.12, .62, -.10), .09, 1)
    body.rock("stone", (-.14, .62, .12), .08, 2)
    rollers = Model("CrusherMove", (0, .54, 0), (240, 0, 0))
    rollers.cylinder("steel", (0, .54, 0), .13, .56, SIDE, sides=8)
    for i in range(4):
        for a in range(0, 360, 90):
            r = math.radians(a + i * 45)
            rollers.box("dark", (-.21 + i * .14, .54 + math.sin(r) * .14, math.cos(r) * .14), (.07, .07, .07), .01, (-a - i * 45, 0, 0))
    return [body, light, rollers]


def furnace():
    body, light = start("Furnace", "brick", .50)
    body.box("dark", (0, .64, 0), (.82, .06, .80), .02)
    for y in (.30, .46):
        body.box("dark", (0, y, 0), (.79, .02, .77), 0)
    body.box("black", (0, .38, .38), (.46, .32, .04), .02)
    body.box("fire", (0, .34, .40), (.36, .22, .03), .01)
    body.box("dark", (0, .34, .42), (.38, .03, .02), 0)
    body.cylinder("brick", (.20, .80, -.18), .15, .30, sides=8)
    body.cylinder("dark", (.20, .95, -.18), .17, .06, sides=8, bevel=.01)
    body.cylinder("fire", (.20, .975, -.18), .10, .02)
    body.cylinder("steel", (-.18, .70, .08), .18, .08, bevel=.02)
    body.cylinder("fire", (-.18, .735, .08), .13, .03)
    return [body, light]


def assembler():
    body, light = start("Assembler", "panel", .24)
    body.box("dark", (0, .38, .10), (.70, .04, .46), .01)
    body.box("screen", (-.22, .52, -.27), (.26, .20, .04), .01, (-15, 0, 0))
    body.box("dark", (-.22, .46, -.30), (.32, .28, .05), .015, (-15, 0, 0))
    body.box("copper", (.20, .44, .20), (.14, .08, .14), .01)
    body.box("green", (-.12, .43, .20), (.16, .04, .12), .005)
    arm = Model("AssemblerMove", (.14, .4, -.12), (0, 160, 0))
    arm.cylinder("orange", (.14, .44, -.12), .13, .10, bevel=.02)
    arm.box("orange", (.14, .60, -.12), (.10, .30, .10), .02)
    arm.box("orange", (.02, .74, -.12), (.36, .09, .09), .02)
    arm.sphere("dark", (.14, .74, -.12), .08, sides=12)
    arm.box("steel", (-.15, .66, -.12), (.06, .16, .06), .01)
    return [body, light, arm]


def circuit_factory():
    body, light = start("CircuitFactory", "green", .26)
    body.box("dark", (0, .40, .06), (.62, .04, .50), .01)
    for x, z in ((-.18, -.05), (.18, -.05), (-.18, .18), (.18, .18)):
        body.box("green", (x, .43, z), (.24, .03, .16), .005)
        body.box("black", (x, .455, z), (.08, .03, .08), .005)
        body.box("yellow", (x + .08, .45, z), (.02, .02, .12), 0)
    body.box("panel", (0, .58, -.30), (.74, .36, .12), .03)
    body.box("screen", (0, .60, -.235), (.40, .14, .02), .005)
    head = Model("CircuitFactoryMove", (-.2, .6, .06), slide=(.4, 0, 0), speed=.7)
    head.box("panel", (-.2, .70, -.04), (.12, .08, .40), .02)
    head.box("orange", (-.2, .64, .10), (.12, .10, .12), .02)
    head.cylinder("laser", (-.2, .52, .10), .018, .14)
    return [body, light, head]


def chemical_plant():
    body, light = start("ChemicalPlant", "purple", .24)
    glass = Model("ChemicalPlantGlass")
    for x, z, color, level in ((-.21, .14, "pink", .24), (.21, .14, "acid", .16), (0, -.18, "sky", .30)):
        body.cylinder("dark", (x, .38, z), .17, .05, bevel=.01)
        body.cylinder(color, (x, .40 + level / 2, z), .13, level, sides=20)
        glass.cylinder("glass", (x, .56, z), .155, .34, sides=20)
        body.cylinder("panel", (x, .75, z), .16, .06, bevel=.02)
        body.cylinder("steel", (x, .81, z), .04, .08)
    body.cylinder("steel", (0, .84, .14), .03, .42, SIDE)
    body.cylinder("steel", (0, .84, -.02), .03, .32, FRONT)
    return [body, light, glass]


def ammo_factory():
    body, light = start("AmmoFactory", "red", .28)
    body.box("dark", (0, .42, .10), (.70, .05, .30), .01)
    for i in range(4):
        x = -.24 + i * .16
        body.cylinder("yellow", (x, .53, .10), .055, .18, bevel=.008)
        body.cylinder("copper", (x, .66, .10), .055, .10, top=.015)
    stripes(body, .28, .385)
    body.box("dark", (0, .62, -.24), (.70, .46, .16), .03)
    press = Model("AmmoFactoryMove", (0, .8, .04), slide=(0, -.08, 0), speed=1.5)
    press.box("steel", (0, .88, .04), (.66, .08, .34), .02)
    press.box("orange", (0, .94, .04), (.30, .06, .20), .02)
    return [body, light, press]


def air_collector():
    body, light = start("AirCollector", "panel", .20)
    body.cylinder("sky", (0, .46, 0), .37, .28, sides=28)
    body.cylinder("panel", (0, .61, 0), .38, .06, sides=28, bevel=.02)
    body.cylinder("black", (0, .635, 0), .32, .02, sides=28)
    for i in range(4):
        a = i * math.pi / 2 + math.pi / 4
        body.box("dark", (math.cos(a) * .36, .44, math.sin(a) * .36), (.08, .30, .08), .01)
    fan = Model("AirCollectorMove", (0, .67, 0), (0, 600, 0))
    blades(fan, "steel", (0, .67, 0), .31, 6, .12)
    fan.cylinder("orange", (0, .69, 0), .08, .07, bevel=.02)
    return [body, light, fan]


def crystal_press():
    body, light = start("CrystalPress", "dark", .22)
    body.cylinder("steel", (0, .37, 0), .22, .08, bevel=.02)
    for x in (-1, 1):
        for z in (-1, 1):
            body.cylinder("steel", (x * .30, .62, z * .30), .05, .60)
    body.box("yellow", (0, .95, 0), (.76, .10, .76), .03)
    body.cylinder("dark", (0, 1.03, 0), .16, .08, bevel=.02)
    crystal(body, "spark", (0, .43, 0), .09, .18)
    press = Model("CrystalPressMove", (0, .8, 0), slide=(0, -.10, 0), speed=1)
    press.box("orange", (0, .76, 0), (.70, .08, .70), .02)
    press.cylinder("steel", (0, .69, 0), .15, .08, bevel=.01)
    return [body, light, press]


def centrifuge():
    body, light = start("Centrifuge", "yellow", .26)
    stripes(body, .27, .385)
    body.cylinder("dark", (0, .40, 0), .35, .06, sides=28, bevel=.01)
    drum = Model("CentrifugeMove", (0, .5, 0), (0, 900, 0))
    drum.cylinder("steel", (0, .53, 0), .30, .20, sides=12, bevel=.02)
    for i in range(6):
        a = i * math.pi / 3
        drum.cylinder("acid", (math.cos(a) * .20, .65, math.sin(a) * .20), .06, .08, bevel=.01)
    drum.cylinder("orange", (0, .67, 0), .09, .10, bevel=.02)
    return [body, light, drum]


def greenhouse():
    body, light = start("Greenhouse", "panel", .16)
    glass = Model("GreenhouseGlass")
    body.box("soil", (0, .31, 0), (.70, .08, .68), .01)
    dice = random.Random(5)
    for x in (-.22, 0, .22):
        for z in (-.20, .02, .24):
            h = dice.uniform(.14, .30)
            body.cylinder("green", (x, .35 + h / 2, z), .02, h)
            body.sphere("leaf", (x, .36 + h, z), dice.uniform(.08, .11), (1, .8, 1), 8)
            if dice.random() < .35:
                body.sphere("red", (x + .05, .40 + h, z + .05), .035, sides=8)
    glass.box("glass", (0, .56, 0), (.74, .44, .72), .01)
    for x in (-1, 1):
        for z in (-1, 1):
            body.box("panel", (x * .36, .56, z * .35), (.05, .46, .05), .01)
        body.box("panel", (x * .36, .79, 0), (.05, .05, .74), .01)
        body.box("panel", (0, .79, x * .35), (.74, .05, .05), .01)
    return [body, light, glass]


def garden():
    """Open beds under a purple light, to not look like the greenhouse"""
    body, light = start("Garden", "wood", .18)
    dice = random.Random(9)
    for x in (-.22, .22):
        body.box("soil", (x, .33, .02), (.32, .06, .66), .01)
        for i, z in enumerate((-.22, .02, .26)):
            body.sphere("leaf", (x, .40, z), dice.uniform(.10, .13), (1, .7, 1), 8)
            body.sphere("green", (x + .04, .46, z - .02), .07, (1, .8, 1), 8)
            if i % 2 == 0:
                body.sphere("red" if x < 0 else "orange", (x - .07, .43, z + .07), .05, sides=8)
    for x in (-.36, .36):
        body.box("panel", (x, .60, -.32), (.06, .66, .06), .01)
    body.box("panel", (0, .92, -.16), (.80, .06, .40), .015)
    body.box("crystal", (0, .885, -.14), (.66, .02, .26), 0)
    body.cylinder("blue", (0, .42, .36), .04, .74, SIDE)
    return [body, light]


def kitchen():
    body, light = start("Kitchen", "panel", .34)
    body.box("dark", (0, .48, 0), (.82, .04, .80), .01)
    body.box("black", (-.14, .30, .385), (.36, .22, .02), .01)
    body.box("fire", (-.14, .27, .40), (.26, .10, .02), 0)
    body.box("steel", (-.14, .43, .41), (.34, .03, .04), .01)
    body.cylinder("fire", (-.16, .505, .08), .20, .02)
    body.cylinder("red", (-.16, .62, .08), .20, .22, sides=20, bevel=.015)
    body.cylinder("sand", (-.16, .725, .08), .17, .02, sides=20)
    for x, z, color in ((-.22, .04, "orange"), (-.09, .12, "leaf"), (-.18, .16, "flesh")):
        body.sphere(color, (x, .735, z), .045, sides=8)
    body.box("wood", (.25, .52, .14), (.22, .04, .36), .01)
    body.sphere("leaf", (.25, .57, .06), .07, sides=8)
    body.sphere("flesh", (.25, .56, .22), .07, (1, .6, 1.2), 8)
    body.box("steel", (0, .86, -.28), (.62, .16, .24), .02)
    body.box("dark", (0, .68, -.36), (.74, .40, .06), .01)
    spoon = Model("KitchenMove", (-.16, .72, .08), (0, 120, 0))
    spoon.cylinder("wood", (-.07, .82, .08), .025, .22)
    return [body, light, spoon]


def concrete_mixer():
    body, light = start("ConcreteMixer", "stone", .20)
    for x in (-1, 1):
        body.box("yellow", (x * .32, .48, 0), (.08, .40, .20), .02)
    body.box("concrete", (0, .36, .28), (.40, .08, .18), .02)
    drum = Model("ConcreteMixerMove", (0, .6, 0), (0, 0, 200))
    drum.cylinder("orange", (0, .60, -.08), .26, .30, FRONT, .02, 10)
    drum.cylinder("orange", (0, .60, .15), .26, .18, FRONT, 0, 10, .15)
    drum.cylinder("black", (0, .60, .245), .12, .02, FRONT, 0, 10)
    for i in range(5):
        a = i * math.pi * 2 / 5
        drum.box("panel", (math.cos(a) * .25, .60 + math.sin(a) * .25, -.08), (.06, .06, .28), .01, (0, -math.degrees(a), 0))
    return [body, light, drum]


def floodlight():
    body, light = Model("Floodlight"), Model("FloodlightLight")
    body.box("dark", (0, .05, 0), (.50, .10, .50), .02)
    body.cylinder("steel", (0, .50, 0), .05, .84)
    body.box("yellow", (0, .95, 0), (.60, .10, .16), .02)
    for x in (-.18, .18):
        body.box("dark", (x, 1.0, .08), (.26, .20, .12), .02, (20, 0, 0))
        body.box("lamp", (x, .99, .145), (.20, .15, .03), .01, (20, 0, 0))
    light.box("light", (0, .08, .25), (.30, .05, .03), .01)
    return [body, light]


# Storages

def battery():
    body, light = start("Battery", "dark", .18)
    for x in (-.20, .20):
        for z in (-.18, .18):
            body.cylinder("green", (x, .47, z), .16, .36, sides=20, bevel=.02)
            body.cylinder("yellow", (x, .62, z), .165, .06, sides=20)
            body.cylinder("steel", (x, .68, z), .07, .07, bevel=.01)
    light.box("light", (0, .46, 0), (.06, .36, .06), .01)
    body.box("copper", (0, .71, 0), (.48, .03, .06), .005)
    return [body, light]


def tank(name, color, shape):
    def build():
        body, light = start(name, "dark", .14)
        if shape == "ball":
            body.sphere("panel", (0, .56, 0), .34, sides=28)
            body.cylinder(color, (0, .56, 0), .35, .12, sides=28)
            body.cylinder(color, (0, .90, 0), .08, .08, bevel=.02)
        elif shape == "bottles":
            for x in (-.19, .19):
                body.cylinder(color, (x, .52, 0), .18, .50, sides=20)
                body.sphere(color, (x, .77, 0), .18, (1, .6, 1), 20)
                body.cylinder("panel", (x, .52, 0), .185, .12, sides=20)
                body.cylinder("steel", (x, .90, 0), .05, .08, bevel=.01)
        elif shape == "tower":
            body.cylinder(color, (0, .56, 0), .33, .60, sides=28, bevel=.04)
            for y in (.40, .56, .72):
                body.cylinder("panel", (0, y, 0), .34, .04, sides=28)
            body.cylinder("orange", (0, .89, 0), .12, .06, bevel=.02)
        else:
            glass = Model(name + "Glass")
            body.cylinder(color, (0, .46, 0), .31, .40, sides=28)
            glass.cylinder("glass", (0, .54, 0), .35, .56, sides=28)
            for i in range(4):
                a = i * math.pi / 2 + math.pi / 4
                body.cylinder("steel", (math.cos(a) * .35, .54, math.sin(a) * .35), .03, .56)
            for y in (.27, .82):
                body.cylinder("blue", (0, y, 0), .37, .04, sides=28, bevel=.01) if y < .5 else [
                    body.box("blue", (math.cos(i * math.pi / 4) * .345, y, math.sin(i * math.pi / 4) * .345), (.07, .05, .28), .01,
                             (0, 0, -45 * i)) for i in range(8)]
            return [body, light, glass]
        return [body, light]
    return build


def warehouse():
    body, light = start("Warehouse", "wood", .52)
    for x in (-1, 1):
        for z in (-1, 1):
            body.box("steel", (x * .37, .39, z * .36), (.10, .56, .10), .015)
        body.box("steel", (0, .64, x * .36), (.80, .07, .08), .01)
        body.box("steel", (x * .37, .64, 0), (.08, .07, .76), .01)
    body.box("wood", (0, .67, 0), (.66, .06, .64), .01)
    body.box("yellow", (0, .71, 0), (.30, .03, .30), .01)
    body.box("dark", (0, .40, .385), (.24, .16, .03), .01)
    return [body, light]


# Transport

def item_tube():
    node, node_light = Model("TubeNode"), Model("TubeNodeLight")
    node.box("dark", (0, .06, 0), (.40, .12, .40), .02)
    node.box("yellow", (0, .13, 0), (.34, .04, .34), .015)
    node.box("black", (0, .155, 0), (.22, .02, .22), 0)
    node_light.box("light", (0, .165, 0), (.12, .02, .12), .005)

    arm, arm_light = Model("TubeArm"), Model("TubeArmLight")
    arm.box("dark", (0, .04, .34), (.32, .08, .32), 0)
    for x in (-.15, .15):
        arm.box("yellow", (x, .09, .34), (.05, .14, .32), .008)
    for z in (.26, .36, .46):
        arm.box("steel", (0, .085, z), (.24, .02, .04), 0)
    arm_light.box("light", (0, .09, .31), (.05, .03, .20), .003)
    return [node, node_light, arm, arm_light]


# Defenses. The head looks to the front and turns to the enemy

def turret_base(name, color):
    body, light = start(name, color, .18)
    body.cylinder("dark", (0, .33, 0), .28, .08, sides=20, bevel=.02)
    return body, light, Model(name + "Head", (0, .37, 0))


def gun_turret():
    body, light, head = turret_base("GunTurret", "steel")
    head.box("orange", (0, .53, -.05), (.40, .26, .42), .05)
    head.box("dark", (0, .68, -.08), (.24, .06, .24), .02)
    for x in (-.10, .10):
        head.cylinder("dark", (x, .53, .32), .05, .40, FRONT, sides=12)
        head.cylinder("black", (x, .53, .53), .065, .08, FRONT, sides=12)
    head.box("yellow", (.25, .50, -.06), (.12, .18, .22), .02)
    return [body, light, head]


def laser_turret():
    body, light, head = turret_base("LaserTurret", "panel")
    head.box("panel", (0, .54, -.08), (.30, .28, .40), .06)
    head.cylinder("red", (0, .56, .20), .09, .26, FRONT, .01, 14)
    head.cylinder("laser", (0, .56, .35), .06, .06, FRONT, sides=14)
    for z in (-.14, -.04, .06):
        head.box("laser", (0, .69, z), (.20, .02, .04), 0)
    return [body, light, head]


def tesla_coil():
    body, light = start("TeslaCoil", "navy", .22)
    body.cylinder("copper", (0, .60, 0), .13, .52, sides=16, top=.09)
    for i in range(5):
        body.cylinder("orange", (0, .42 + i * .09, 0), .16 - i * .012, .035, sides=16)
    body.cylinder("steel", (0, .88, 0), .22, .06, bevel=.025)
    body.sphere("spark", (0, 1.0, 0), .14, sides=16)
    for x in (-1, 1):
        for z in (-1, 1):
            body.cylinder("spark", (x * .29, .40, z * .28), .045, .14, bevel=.01)
    return [body, light]


def flame_turret():
    body, light, head = turret_base("FlameTurret", "red")
    head.box("dark", (0, .52, -.04), (.28, .22, .34), .04)
    for x in (-.17, .17):
        head.cylinder("red", (x, .56, -.12), .09, .34, FRONT, .03, 14)
    head.cylinder("steel", (0, .52, .28), .06, .36, FRONT, sides=12)
    head.cylinder("dark", (0, .52, .46), .06, .10, FRONT, 0, 12, .10)
    head.cylinder("fire", (0, .52, .515), .07, .02, FRONT, sides=12)
    return [body, light, head]


def rocket_turret():
    body, light, head = turret_base("RocketTurret", "green")
    head.box("dark", (0, .47, 0), (.18, .16, .24), .02)
    for x in (-.20, .20):
        head.box("green", (x, .60, 0), (.26, .28, .50), .03, (-12, 0, 0))
        for dx in (-.055, .055):
            for y in (.60, .72):
                head.cylinder("black", (x + dx, y, .245), .05, .03, FRONT, sides=10)
                head.sphere("red", (x + dx, y, .255), .036, sides=8)
    return [body, light, head]


def wall(name, color, trim):
    def build():
        body = Model(name)
        body.box(color, (0, .36, 0), (.98, .72, .98), .03)
        body.box(trim, (0, .75, 0), (.90, .10, .90), .03)
        for x in (-1, 1):
            body.box(trim, (x * .25, .36, 0), (.08, .60, 1.0), .01)
            body.box(trim, (0, .36, x * .25), (1.0, .60, .08), .01)
        return [body]
    return build


def land_mine():
    body = Model("LandMine")
    body.cylinder("dark", (0, .04, 0), .30, .08, sides=16, bevel=.02)
    body.cylinder("red", (0, .10, 0), .20, .06, sides=16, bevel=.02)
    body.cylinder("laser", (0, .145, 0), .07, .04, sides=10)
    for i in range(6):
        a = i * math.pi / 3
        body.box("yellow", (math.cos(a) * .25, .09, math.sin(a) * .25), (.07, .03, .07), .005)
    return [body]


def repair_station():
    body, light = start("RepairStation", "panel", .24)
    body.box("green", (0, .39, 0), (.66, .06, .20), .015)
    body.box("green", (0, .39, 0), (.20, .06, .66), .015)
    drone = Model("RepairStationMove", (0, .7, 0), (0, 200, 0), (0, .12, 0), .5)
    drone.box("panel", (0, .70, 0), (.24, .10, .24), .04)
    drone.box("green", (0, .76, 0), (.12, .03, .04), 0)
    drone.box("green", (0, .76, 0), (.04, .03, .12), 0)
    for x in (-1, 1):
        for z in (-1, 1):
            drone.cylinder("dark", (x * .19, .74, z * .19), .09, .02, sides=12)
    return [body, light, drone]


MODELS = {
    "Hydrogen Generator": hydrogen_generator,
    "Solar Panel": solar_panel,
    "Biomass Generator": biomass_generator,
    "Crystal Core": crystal_core,
    "Nuclear Reactor": nuclear_reactor,
    "Water Extractor": water_extractor,
    "Mining Drill": mining_drill,
    "Crusher": crusher,
    "Furnace": furnace,
    "Assembler": assembler,
    "Circuit Factory": circuit_factory,
    "Chemical Plant": chemical_plant,
    "Ammo Factory": ammo_factory,
    "Air Collector": air_collector,
    "Crystal Press": crystal_press,
    "Centrifuge": centrifuge,
    "Greenhouse": greenhouse,
    "Concrete Mixer": concrete_mixer,
    "Floodlight": floodlight,
    "Battery": battery,
    "Hydrogen Tank": tank("HydrogenTank", "blue", "ball"),
    "Oxygen Tank": tank("OxygenTank", "green", "bottles"),
    "Carbon Tank": tank("CarbonTank", "dark", "tower"),
    "Water Tank": tank("WaterTank", "water", "open"),
    "Warehouse": warehouse,
    "Item Tube": item_tube,
    "Gun Turret": gun_turret,
    "Laser Turret": laser_turret,
    "Tesla Coil": tesla_coil,
    "Flame Turret": flame_turret,
    "Rocket Turret": rocket_turret,
    "Concrete Wall": wall("ConcreteWall", "concrete", "stone"),
    "Steel Wall": wall("SteelWall", "steel", "orange"),
    "Land Mine": land_mine,
    "Repair Station": repair_station,
    "Garden": garden,
    "Kitchen": kitchen,
}


def build():
    build_models.PALETTE = PALETTE
    build_models.OUTPUT = os.path.join(build_models.OUTPUT, "Machines")
    build_models.Model, build_models.MODELS = Model, MODELS
    return build_models.build()


if __name__ == "__main__":
    for title, parts in build().items():
        print(f"{title}: {sum(part.export() for part in parts)} triangles")
