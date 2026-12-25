"""
Builds the enemies, weapons and pieces of the combat, with their own palette.

    pip install bpy
    python Tools/Models/build_combat.py

Each enemy is made of parts, that move on their own and come off when it is torn apart. The points are
relative to the floor under the enemy, that looks to +z, and the origin of each mesh is the joint of the part.
Combat.json tells the game where each part goes and how it moves.
"""
import hashlib
import json
import math
import os
import random
import re

import bpy
from mathutils import Matrix, Vector

import build_models as base
from build_models import FRONT, SIDE, UP, vector

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..")
OUTPUT = os.path.join(ROOT, "Assets", "Resources", "Combat")
META = os.path.join(ROOT, "Assets", "Models")

NONE = (0, 0, 0)
# name: (color, metallic, smoothness, emission)
PALETTE = {
    "blood": ((158, 10, 22), 0, .55, (14, 0, 1)),
    "gore": ((92, 5, 16), 0, .5, NONE),
    "meat": ((206, 58, 66), 0, .5, (12, 2, 3)),
    "guts": ((226, 112, 138), 0, .55, (24, 6, 10)),
    "bone": ((242, 230, 198), 0, .3, NONE),
    "acid": ((168, 240, 44), 0, .6, (70, 120, 10)),
    "acid_dark": ((84, 140, 24), 0, .5, (14, 30, 2)),
    "purple": ((124, 70, 178), 0, .5, NONE),
    "purple_dark": ((66, 36, 104), 0, .5, NONE),
    "purple_light": ((186, 124, 232), 0, .5, NONE),
    "green": ((112, 164, 62), 0, .4, NONE),
    "green_dark": ((58, 92, 40), 0, .4, NONE),
    "tan": ((222, 154, 96), 0, .4, NONE),
    "tan_dark": ((150, 90, 62), 0, .4, NONE),
    "hide": ((172, 62, 48), 0, .4, NONE),
    "hide_dark": ((98, 34, 36), 0, .4, NONE),
    "plate": ((92, 98, 118), 0, .6, NONE),
    "plate_light": ((152, 160, 184), 0, .6, NONE),
    "yellow": ((244, 188, 40), 0, .4, NONE),
    "shadow": ((36, 32, 46), 0, .4, NONE),
    "wing": ((178, 226, 240), 0, .7, (20, 32, 38)),
    "teal": ((38, 138, 136), 0, .5, NONE),
    "teal_dark": ((20, 74, 84), 0, .5, NONE),
    "teal_light": ((96, 214, 188), 0, .5, NONE),
    "eye": ((255, 226, 70), 0, .8, (210, 150, 20)),
    "eye_red": ((255, 70, 44), 0, .8, (220, 30, 12)),
    "flash": ((255, 248, 214), 0, .2, (255, 244, 200)),
    "fire_light": ((255, 214, 84), 0, .2, (255, 190, 50)),
    "fire": ((255, 128, 24), 0, .2, (240, 100, 10)),
    "fire_dark": ((206, 46, 20), 0, .2, (160, 26, 8)),
    "smoke": ((78, 74, 86), 0, .1, NONE),
    "smoke_dark": ((44, 41, 52), 0, .1, NONE),
    "scorch": ((24, 20, 28), 0, .1, NONE),
    "char": ((40, 30, 32), 0, .2, NONE),
    "brass": ((226, 176, 66), .2, .6, NONE),
    "plasma": ((84, 214, 255), 0, .6, (40, 160, 230)),
    "plasma_light": ((220, 250, 255), 0, .6, (180, 235, 255)),
    "steel": ((156, 162, 178), .2, .6, NONE),
    "dark": ((66, 68, 80), 0, .5, NONE),
    "black": ((32, 32, 40), 0, .4, NONE),
    "orange": ((255, 102, 0), 0, .45, NONE),
    "suit": ((236, 236, 240), 0, .3, NONE),
    "visor": ((40, 150, 215), 0, .9, (10, 60, 95)),
    "red": ((222, 44, 44), 0, .5, (60, 4, 4)),
    "light": ((60, 230, 90), 0, .5, (40, 200, 70)),
}


class Part(base.Model):
    """One mesh. Everything is drawn on the place of the enemy, and the export moves it to the joint"""

    def __init__(self, name, joint=(0, 0, 0)):
        super().__init__(name)
        self.offset = Matrix.Translation(-vector(*joint))

    def limb(self, color, start, end, radius, top=None, sides=10):
        """Cylinder between two points"""
        a, b = vector(*start), vector(*end)
        turn = (b - a).to_track_quat("Z", "Y").to_matrix().to_4x4()
        bpy.ops.mesh.primitive_cone_add(vertices=sides, radius1=radius, radius2=radius if top is None else top, depth=(b - a).length)
        middle = (Vector(start) + Vector(end)) / 2
        return self._add(color, middle, turn, 0)

    def spike(self, color, start, end, radius):
        return self.limb(color, start, end, radius, 0, 8)

    def ball(self, color, position, radius, scale=(1, 1, 1), sides=14):
        return self.sphere(color, position, radius, scale, sides)

    def wound(self, position, radius):
        """Meat and bone, only seen after the part comes off"""
        self.ball("meat", position, radius, sides=8)
        self.limb("bone", (position[0], position[1] - radius * .7, position[2]), (position[0], position[1] + radius * .7, position[2]), radius * .5, sides=6)


BODIES = []


class Body:
    def __init__(self, name):
        self.name = name
        self.parts = []
        BODIES.append(self)

    def part(self, name, joint, moves="Body", phase=0.0, loose=True, wound=.07):
        """loose: it can come off while the enemy is alive"""
        part = Part(f"{self.name}{name}", joint)
        if wound:
            part.wound(joint, wound)
        self.parts.append((part, {"Name": name, "Mesh": part.name, "Position": dict(zip("xyz", joint)),
                                  "Moves": moves, "Phase": phase, "Loose": loose and moves != "Body"}))
        return part

    def insect_legs(self, color, dark, count, x, y, length, reach, radius, height=None):
        """Pairs of legs, that go up to the knee and then down to the floor"""
        height = height or y * 1.7
        for i in range(count):
            z = (i - (count - 1) / 2) * length / max(1, count - 1)
            for side in (-1, 1):
                joint = (side * x, y, z)
                leg = self.part(f"Leg{i}{'L' if side < 0 else 'R'}", joint, "Leg", (i % 2) * .5 + (.5 if side > 0 else 0), wound=radius * 1.3)
                knee = (side * (x + reach * .5), height, z * 1.35)
                leg.limb(color, joint, knee, radius, radius * .8)
                leg.ball(dark, knee, radius * 1.05, sides=8)
                leg.spike(dark, knee, (side * (x + reach), 0, z * 1.7), radius * .85)


def eyes(part, points, radius, color="eye"):
    for point in points:
        part.ball(color, point, radius, sides=8)


def both(points):
    return [(side * x, y, z) for x, y, z in points for side in (-1, 1)]


# Enemies

def larva():
    body = Body("Larva")
    main = body.part("Body", (0, .09, 0), wound=0)
    main.ball("guts", (0, .10, .0), .11, (1, .9, 1))
    main.ball("meat", (0, .09, -.12), .085)
    tail = body.part("Tail", (0, .08, -.16), "Tail", wound=.04)
    tail.ball("guts", (0, .07, -.20), .06)
    tail.spike("meat", (0, .06, -.22), (0, .05, -.32), .04)
    head = body.part("Head", (0, .11, .07), "Head", wound=.05)
    head.ball("meat", (0, .12, .12), .085)
    for angle in range(0, 360, 90):
        x, y = math.cos(math.radians(angle + 45)), math.sin(math.radians(angle + 45))
        head.spike("bone", (x * .05, .12 + y * .05, .17), (x * .035, .12 + y * .035, .235), .018)
    eyes(head, both([(.05, .18, .11)]), .022, "eye_red")


def crawler():
    """Rastejador: fast and weak, and always in packs"""
    body = Body("Crawler")
    main = body.part("Body", (0, .22, 0), wound=0)
    main.ball("purple_dark", (0, .22, -.02), .17, (1, .75, 1.15))
    main.ball("purple", (0, .27, -.02), .15, (.95, .65, 1.15))
    main.ball("meat", (0, .20, .15), .075, sides=8)
    for z in (-.12, .0, .10):
        main.spike("purple_light", (0, .33, z), (0, .47, z - .07), .045)
    tail = body.part("Abdomen", (0, .23, -.17), "Tail", wound=.09)
    tail.ball("purple", (0, .26, -.31), .16, (.95, .85, 1.2))
    tail.ball("purple_light", (0, .33, -.31), .10, (.9, .7, 1.2))
    tail.spike("bone", (0, .27, -.46), (0, .36, -.62), .045)
    head = body.part("Head", (0, .23, .15), "Head", wound=.08)
    head.ball("purple", (0, .25, .26), .13, (1.05, .8, 1))
    head.ball("purple_dark", (0, .20, .28), .10, (1, .6, 1.05))
    eyes(head, both([(.07, .32, .30), (.035, .345, .33)]), .032)
    for side in (-1, 1):
        head.spike("bone", (side * .07, .20, .35), (side * .02, .17, .48), .035)
    body.insect_legs("purple_light", "purple_dark", 3, .12, .20, .26, .30, .038)


def leaper():
    """Saltador: long back legs, jumps over the player"""
    body = Body("Leaper")
    main = body.part("Body", (0, .38, 0), wound=0)
    main.ball("green", (0, .40, -.05), .17, (.85, .9, 1.4))
    main.ball("green_dark", (0, .47, -.08), .13, (.8, .7, 1.5))
    for z in (-.22, -.10, .02):
        main.spike("bone", (0, .52, z), (0, .66, z - .10), .035)
    main.ball("meat", (0, .40, .15), .08, sides=8)
    head = body.part("Head", (0, .42, .16), "Head", wound=.08)
    head.ball("green", (0, .45, .27), .125, (.9, .85, 1.25))
    head.box("green_dark", (0, .50, .25), (.14, .05, .24), .02)
    eyes(head, both([(.085, .50, .32)]), .04, "eye_red")
    jaw = body.part("Jaw", (0, .38, .22), "Jaw", wound=.05)
    jaw.box("green_dark", (0, .355, .32), (.15, .05, .20), .02)
    for side in (-1, 1):
        for z in (.28, .34, .40):
            jaw.spike("bone", (side * .055, .37, z), (side * .055, .45, z + .01), .018)
    for side in (-1, 1):
        name = "L" if side < 0 else "R"
        leg = body.part(f"Thigh{name}", (side * .13, .38, -.10), "Leg", .5 * (side > 0), wound=.07)
        leg.limb("green", (side * .13, .38, -.10), (side * .24, .56, -.28), .075, .055)
        leg.limb("green_dark", (side * .24, .56, -.28), (side * .22, .16, -.36), .05, .035)
        leg.limb("green", (side * .22, .16, -.36), (side * .23, .02, -.12), .035, .03)
        leg.spike("bone", (side * .23, .03, -.13), (side * .23, .015, .02), .03)
        arm = body.part(f"Claw{name}", (side * .11, .36, .10), "Arm", .5 * (side > 0), wound=.055)
        arm.limb("green", (side * .11, .36, .10), (side * .22, .22, .20), .045)
        arm.spike("bone", (side * .22, .23, .19), (side * .16, .02, .40), .045)


def spitter():
    """Cuspidor: throws acid from far"""
    body = Body("Spitter")
    main = body.part("Body", (0, .34, 0), wound=0)
    main.ball("green_dark", (0, .34, 0), .20, (1, .85, 1.1))
    main.ball("green", (0, .40, .02), .17, (1, .8, 1.1))
    main.ball("meat", (0, .44, .16), .08, sides=8)
    sac = body.part("Sac", (0, .42, -.14), "Sac", wound=.10)
    sac.ball("acid", (0, .56, -.24), .22, (1, .95, 1))
    for x, y, z in ((-.12, .70, -.24), (.13, .66, -.18), (.02, .76, -.30), (.10, .60, -.42), (-.11, .58, -.40)):
        sac.ball("acid_dark", (x, y, z), .06, sides=8)
    neck = body.part("Head", (0, .44, .14), "Head", wound=.08)
    neck.limb("green", (0, .44, .14), (0, .62, .26), .085, .07)
    neck.ball("green", (0, .66, .30), .13, (1, .8, 1.1))
    neck.cylinder("green_dark", (0, .65, .42), .085, .12, FRONT, top=.06, sides=10)
    neck.cylinder("acid", (0, .65, .485), .055, .02, FRONT, sides=10)
    eyes(neck, both([(.08, .73, .33), (.11, .67, .28)]), .03)
    body.insect_legs("green", "green_dark", 2, .16, .30, .28, .30, .05, .46)


def bloater():
    """Inchado: slow, and explodes in acid"""
    body = Body("Bloater")
    main = body.part("Body", (0, .52, 0), wound=0)
    main.ball("tan", (0, .56, 0), .36, (1, .95, .95), 18)
    main.ball("tan_dark", (0, .40, 0), .32, (1, .75, .95), 16)
    for x, y, z, r in ((.20, .74, .20, .10), (-.22, .66, .22, .12), (0, .88, .06, .11), (-.16, .82, -.14, .09),
                       (.27, .56, -.08, .10), (.10, .56, .32, .08), (-.08, .46, .31, .07)):
        main.ball("acid", (x, y, z), r, sides=10)
    head = body.part("Head", (0, .82, .18), "Head", wound=.07)
    head.ball("tan", (0, .90, .25), .115)
    head.box("gore", (0, .86, .345), (.11, .05, .05), .015)
    for x in (-.035, 0, .035):
        head.spike("bone", (x, .89, .37), (x, .845, .375), .015)
    eyes(head, both([(.05, .95, .33)]), .028, "eye_red")
    for side in (-1, 1):
        name = "L" if side < 0 else "R"
        leg = body.part(f"Leg{name}", (side * .16, .26, 0), "Stride", .5 * (side > 0), wound=.09)
        leg.limb("tan_dark", (side * .16, .26, 0), (side * .19, .05, .02), .10, .11)
        leg.box("tan", (side * .19, .04, .06), (.20, .08, .26), .03)
        arm = body.part(f"Arm{name}", (side * .33, .62, .05), "Arm", .5 * (side > 0), wound=.07)
        arm.limb("tan", (side * .33, .62, .05), (side * .46, .44, .14), .07)
        arm.ball("tan_dark", (side * .47, .41, .17), .085, sides=10)


def wasp():
    """Ferrão: flies over everything and shoots stings"""
    body = Body("Wasp")
    main = body.part("Body", (0, .10, 0), wound=0)
    main.ball("shadow", (0, .10, 0), .14, (1, .95, 1.15))
    main.ball("yellow", (0, .16, 0), .11, (1, .8, 1.1))
    head = body.part("Head", (0, .10, .13), "Head", wound=.06)
    head.ball("shadow", (0, .11, .20), .10)
    eyes(head, both([(.065, .14, .23)]), .05, "eye_red")
    for side in (-1, 1):
        head.spike("bone", (side * .04, .06, .27), (side * .015, .01, .35), .025)
    tail = body.part("Abdomen", (0, .09, -.13), "Tail", wound=.07)
    for i, color in enumerate(("yellow", "shadow", "yellow", "shadow")):
        tail.ball(color, (0, .07 - i * .035, -.20 - i * .075), .125 - i * .02, sides=12)
    tail.spike("bone", (0, -.05, -.46), (0, -.17, -.62), .035)
    for side in (-1, 1):
        name = "L" if side < 0 else "R"
        for i, (z, length) in enumerate(((.05, .46), (-.07, .34))):
            wing = body.part(f"Wing{i}{name}", (side * .08, .20, z), "Wing", i * .3, wound=.03)
            wing.ball("wing", (side * (.08 + length / 2), .22, z - .06), length / 2, (1, .05, .38), 12)
    for side in (-1, 1):
        legs = body.part(f"Legs{'L' if side < 0 else 'R'}", (side * .07, .04, .02), "Arm", .5 * (side > 0), wound=.03)
        for z in (.08, .0, -.08):
            legs.limb("shadow", (side * .07, .03, z), (side * .15, -.10, z + .02), .02)
            legs.spike("yellow", (side * .15, -.09, z + .02), (side * .11, -.22, z), .02)


def brute():
    """Brutamontes: armor, big fists and a slam"""
    body = Body("Brute")
    main = body.part("Body", (0, .75, 0), wound=0)
    main.ball("hide", (0, .92, 0), .40, (1.1, .85, .85), 18)
    main.ball("hide_dark", (0, .62, .0), .30, (1.05, .85, .85), 14)
    main.ball("meat", (0, 1.12, .16), .12, sides=10)
    for z in (-.2, -.32):
        main.spike("bone", (0, 1.1, z), (0, 1.32, z - .16), .07)
    chest = body.part("ArmorChest", (0, .92, .24), "Armor", wound=.05)
    chest.box("plate", (0, .92, .33), (.52, .40, .10), .04)
    chest.box("plate_light", (0, 1.02, .36), (.40, .09, .08), .025)
    chest.box("plate_light", (0, .84, .36), (.30, .07, .08), .02)
    head = body.part("Head", (0, 1.14, .20), "Head", wound=.10)
    head.ball("hide", (0, 1.17, .34), .17, (1, .9, 1))
    head.box("hide_dark", (0, 1.07, .43), (.24, .09, .17), .03)
    for side in (-1, 1):
        head.spike("bone", (side * .10, 1.08, .50), (side * .12, 1.26, .56), .035)
        head.limb("bone", (side * .13, 1.26, .30), (side * .25, 1.38, .32), .05, .035)
        head.spike("bone", (side * .25, 1.38, .32), (side * .24, 1.54, .42), .037)
    eyes(head, both([(.07, 1.23, .47)]), .035, "eye_red")
    for side in (-1, 1):
        name = "L" if side < 0 else "R"
        arm = body.part(f"Arm{name}", (side * .42, 1.02, .02), "Arm", .5 * (side > 0), wound=.13)
        arm.ball("hide", (side * .50, 1.02, .02), .19, sides=12)
        arm.limb("hide_dark", (side * .52, .98, .02), (side * .64, .62, .12), .12, .13)
        arm.limb("hide", (side * .64, .64, .12), (side * .62, .32, .24), .13, .16)
        arm.ball("hide_dark", (side * .62, .24, .27), .19, sides=12)
        for x in (-.10, 0, .10):
            arm.spike("bone", (side * .62 + x, .22, .42), (side * .62 + x, .16, .54), .035)
        plate = body.part(f"Armor{name}", (side * .52, 1.14, .02), "Armor", wound=.05)
        plate.ball("plate", (side * .54, 1.13, .02), .20, (1, .72, 1.1), 12)
        plate.spike("plate_light", (side * .58, 1.24, .02), (side * .70, 1.46, .0), .06)
        leg = body.part(f"Leg{name}", (side * .19, .50, 0), "Stride", .5 * (side > 0), wound=.12)
        leg.limb("hide_dark", (side * .19, .50, 0), (side * .23, .14, .02), .14, .12)
        leg.box("plate", (side * .23, .08, .06), (.27, .16, .36), .04)


def breeder():
    """Matriarca: gives birth to larvae while it lives, and to more when it dies"""
    body = Body("Breeder")
    main = body.part("Body", (0, .50, .1), wound=0)
    main.ball("teal_dark", (0, .50, .12), .28, (1, .85, 1.1), 14)
    main.ball("teal", (0, .59, .12), .24, (1, .75, 1.1), 14)
    main.ball("meat", (0, .55, .36), .11, sides=10)
    for side in (-1, 1):
        main.spike("teal_light", (side * .16, .70, .10), (side * .26, .92, .0), .06)
    sac = body.part("Sac", (0, .50, -.14), "Sac", wound=.16)
    sac.ball("guts", (0, .56, -.50), .42, (1, .85, 1.1), 18)
    for x, y, z, r in ((.22, .74, -.40, .12), (-.20, .76, -.52, .13), (.05, .86, -.62, .12), (.30, .56, -.66, .11),
                       (-.30, .54, -.38, .11), (-.12, .66, -.86, .12), (.14, .50, -.90, .10)):
        sac.ball("acid", (x, y, z), r, sides=10)
    head = body.part("Head", (0, .55, .36), "Head", wound=.10)
    head.ball("teal", (0, .59, .50), .19, (1.1, .75, 1))
    head.box("teal_light", (0, .72, .44), (.36, .05, .22), .02, (12, 0, 0))
    eyes(head, both([(.08, .66, .64), (.14, .62, .60), (.04, .60, .68)]), .032, "eye_red")
    for side in (-1, 1):
        head.limb("teal_dark", (side * .12, .52, .60), (side * .20, .46, .76), .045)
        head.spike("bone", (side * .20, .47, .75), (side * .05, .42, .92), .045)
    body.insect_legs("teal", "teal_dark", 3, .22, .46, .40, .52, .065, .82)


def devourer():
    """Devorador: the boss. A big mouth with arms, that also throws acid and calls the others"""
    body = Body("Devourer")
    main = body.part("Body", (0, 1.1, 0), wound=0)
    main.ball("purple_dark", (0, 1.05, -.05), .72, (1, .95, 1.05), 22)
    main.ball("hide", (0, 1.25, -.10), .66, (1, .85, 1.05), 22)
    main.ball("meat", (0, 1.15, .46), .36, (1.1, .9, .6), 14)
    main.cylinder("gore", (0, 1.12, .60), .36, .16, FRONT, sides=18)
    for i in range(12):
        x, y = math.cos(i * math.pi / 6), math.sin(i * math.pi / 6)
        main.spike("bone", (x * .36, 1.12 + y * .34, .64), (x * .17, 1.12 + y * .16, .80), .07)
    for x, z in ((0, -.05), (0, -.4), (-.28, -.2), (.28, -.2), (0, .25)):
        main.spike("bone", (x, 1.72, z), (x * 1.5, 2.12, z - .20), .10)
    top = body.part("Head", (0, 1.62, .30), "Head", wound=.16)
    top.ball("hide", (0, 1.70, .42), .30, (1.2, .8, 1), 16)
    top.box("plate", (0, 1.90, .34), (.46, .10, .36), .04, (16, 0, 0))
    top.ball("eye", (0, 1.73, .64), .13, sides=14)
    top.ball("black", (0, 1.73, .745), .055, sides=8)
    eyes(top, both([(.21, 1.76, .60), (.29, 1.68, .54)]), .055, "eye_red")
    for side in (-1, 1):
        name = "L" if side < 0 else "R"
        jaw = body.part(f"Jaw{name}", (side * .44, .92, .46), "Jaw", .5 * (side > 0), wound=.12)
        jaw.limb("plate", (side * .44, .92, .46), (side * .58, .80, .82), .12, .10)
        jaw.spike("bone", (side * .58, .82, .80), (side * .14, .74, 1.16), .11)
        arm = body.part(f"Arm{name}", (side * .66, 1.28, .10), "Arm", .5 * (side > 0), wound=.19)
        arm.ball("hide", (side * .78, 1.30, .10), .26, sides=14)
        arm.limb("purple_dark", (side * .80, 1.24, .12), (side * 1.12, .78, .34), .17, .15)
        arm.limb("hide", (side * 1.12, .80, .34), (side * 1.02, .34, .74), .16, .13)
        for x in (-.12, 0, .12):
            arm.spike("bone", (side * 1.02 + x, .32, .74), (side * .96 + x, .06, 1.04), .06)
        plate = body.part(f"Armor{name}", (side * .74, 1.48, .08), "Armor", wound=.08)
        plate.ball("plate", (side * .78, 1.46, .08), .29, (1, .62, 1.1), 14)
        plate.spike("plate_light", (side * .84, 1.60, .08), (side * 1.04, 1.94, .0), .09)
        sac = body.part(f"Sac{name}", (side * .40, 1.40, -.50), "Sac", .5 * (side > 0), wound=.12)
        sac.ball("acid", (side * .44, 1.46, -.62), .26, sides=14)
        sac.ball("acid_dark", (side * .52, 1.62, -.62), .10, sides=8)
        sac.ball("acid_dark", (side * .34, 1.52, -.82), .09, sides=8)
    body.insect_legs("purple", "purple_dark", 3, .52, .70, .80, .72, .13, 1.12)


def nest():
    """Ninho: doesn't move, and gives birth to crawlers when someone comes close"""
    body = Body("Nest")
    main = body.part("Body", (0, .3, 0), wound=0)
    main.ball("gore", (0, .10, 0), .82, (1, .45, 1), 20)
    main.ball("meat", (0, .30, 0), .60, (1, .75, 1), 18)
    main.ball("hide_dark", (0, .55, -.04), .44, (1, .8, 1), 16)
    main.cylinder("gore", (0, .90, -.02), .27, .14, UP, sides=16)
    main.cylinder("acid", (0, .965, -.02), .19, .03, UP, sides=16)
    for i in range(10):
        x, z = math.cos(i * math.pi / 5), math.sin(i * math.pi / 5)
        main.spike("bone", (x * .27, .90, z * .27 - .02), (x * .17, 1.16, z * .17 - .02), .05)
    for i in range(7):
        a = i * math.pi * 2 / 7 + .3
        x, z = math.cos(a), math.sin(a)
        main.limb("meat", (x * .45, .20, z * .45), (x * .92, .06, z * .92), .11, .07, 8)
        main.spike("meat", (x * .90, .06, z * .90), (math.cos(a + .25) * 1.2, .02, math.sin(a + .25) * 1.2), .075)
    for i in range(6):
        a = i * math.pi / 3
        x, z = math.cos(a), math.sin(a)
        rib = body.part(f"Rib{i}", (x * .52, .30, z * .52), "Tail", i * .3, wound=.09)
        rib.limb("bone", (x * .52, .30, z * .52), (x * .84, .62, z * .84), .07, .05, 8)
        rib.spike("bone", (x * .84, .62, z * .84), (x * .60, 1.10, z * .60), .05)
    for i in range(5):
        a = i * math.pi * 2 / 5 + .5
        x, z = math.cos(a), math.sin(a)
        sac = body.part(f"Sac{i}", (x * .42, .46, z * .42), "Sac", i * .4, wound=.10)
        sac.ball("acid", (x * .50, .52, z * .50), .16, (1, 1.2, 1), 12)
        for turn, up in ((.35, .62), (-.35, .50), (.1, .42)):
            sac.ball("acid_dark", (math.cos(a + turn) * .60, up, math.sin(a + turn) * .60), .045, sides=6)


def astronaut():
    """The player, only for when it is torn apart"""
    body = Body("Astronaut")
    main = body.part("Body", (0, .35, 0), wound=0)
    main.box("suit", (0, .35, 0), (.37, .28, .26), .07)
    main.box("orange", (0, .235, 0), (.35, .05, .25), .015)
    main.ball("meat", (0, .49, 0), .11, sides=8)
    main.ball("meat", (0, .22, 0), .13, (1.1, .5, 1), 8)
    pack = body.part("Backpack", (0, .37, -.18), "Armor", wound=0)
    pack.box("dark", (0, .37, -.18), (.32, .30, .14), .03)
    for x in (-.085, .085):
        pack.cylinder("orange", (x, .40, -.24), .07, .28, bevel=.02)
    helmet = body.part("Head", (0, .52, 0), "Head", wound=.09)
    helmet.ball("suit", (0, .66, 0), .205, sides=18)
    helmet.ball("visor", (0, .69, .065), .176, (.94, .64, 1), 18)
    helmet.box("orange", (0, .845, -.06), (.075, .06, .22), .02, (-14, 0, 0))
    for side in (-1, 1):
        name = "L" if side < 0 else "R"
        arm = body.part(f"Arm{name}", (side * .20, .44, 0), "Arm", wound=.06)
        arm.ball("orange", (side * .235, .44, 0), .085, sides=10)
        arm.box("suit", (side * .265, .35, .03), (.12, .19, .13), .04)
        arm.ball("black", (side * .285, .235, .08), .072, sides=10)
        leg = body.part(f"Leg{name}", (side * .10, .23, 0), "Stride", wound=.06)
        leg.box("suit", (side * .10, .17, 0), (.14, .16, .15), .03)
        leg.box("black", (side * .10, .05, .02), (.15, .10, .22), .03)


# Weapons: the origin is the hand, and they shoot to +z

def weapons():
    pistol = Part("Pulsar")
    pistol.box("steel", (0, .05, .08), (.07, .09, .28), .015)
    pistol.box("plasma", (0, .05, .10), (.08, .035, .16), .008)
    pistol.box("black", (0, -.04, 0), (.055, .12, .08), .015)
    pistol.cylinder("dark", (0, .05, .25), .03, .08, FRONT)

    shotgun = Part("Grinder")
    for x in (-.035, .035):
        shotgun.cylinder("steel", (x, .06, .30), .038, .46, FRONT, sides=10)
    shotgun.box("orange", (0, .03, .26), (.13, .07, .18), .02)
    shotgun.box("dark", (0, .04, .02), (.12, .13, .18), .02)
    shotgun.box("tan_dark", (0, -.01, -.14), (.07, .10, .20), .025)

    rifle = Part("Shredder")
    rifle.box("dark", (0, .05, .10), (.11, .14, .36), .02)
    rifle.box("yellow", (0, .125, .08), (.06, .03, .26), .01)
    rifle.cylinder("steel", (0, .05, .40), .045, .28, FRONT, sides=8)
    rifle.cylinder("black", (0, .05, .53), .06, .05, FRONT, sides=8)
    rifle.cylinder("brass", (0, -.07, .13), .085, .10, SIDE, sides=12)
    rifle.box("black", (0, .02, -.16), (.06, .10, .18), .02)

    launcher = Part("Boomer")
    launcher.cylinder("green_dark", (0, .06, .20), .095, .50, FRONT, .01, 12)
    launcher.cylinder("orange", (0, .06, .42), .11, .07, FRONT, .01, 12)
    launcher.cylinder("black", (0, .06, .458), .075, .01, FRONT, sides=12)
    launcher.cylinder("steel", (0, -.03, .10), .10, .16, FRONT, .01, 8)
    launcher.box("black", (0, -.02, -.10), (.07, .13, .14), .02)

    flamer = Part("Forge")
    flamer.cylinder("red", (0, .02, -.04), .10, .30, FRONT, .03, 12)
    flamer.cylinder("steel", (0, .08, .24), .04, .36, FRONT, sides=10)
    flamer.cylinder("dark", (0, .08, .42), .065, .08, FRONT, .01, 10, .05)
    flamer.ball("fire_light", (0, .08, .47), .035, sides=8)
    flamer.box("black", (0, -.08, .10), (.05, .10, .07), .015)

    rail = Part("Lance")
    for x in (-.055, .055):
        rail.box("suit", (x, .06, .30), (.04, .09, .66), .012)
    rail.box("plasma", (0, .06, .28), (.05, .045, .62), .005)
    for z in (.10, .30, .50):
        rail.box("dark", (0, .06, z), (.17, .12, .05), .012)
    rail.box("dark", (0, .03, -.08), (.11, .15, .20), .02)
    rail.ball("plasma_light", (0, .13, -.06), .05, sides=8)

    saw = Part("Saw")
    saw.box("orange", (0, .04, .02), (.14, .17, .24), .03)
    saw.box("dark", (0, .04, .36), (.035, .12, .48), .015)
    for i in range(7):
        for y, way in ((.10, 1), (-.02, -1)):
            saw.spike("steel", (0, y, .16 + i * .065), (0, y + .05 * way, .18 + i * .065), .028)
    saw.spike("steel", (0, .04, .58), (0, .04, .67), .05)
    saw.box("black", (0, .15, .02), (.05, .04, .20), .015)
    return [pistol, shotgun, rifle, launcher, flamer, rail, saw]


# Loose things

def pieces():
    dice = random.Random(3)
    parts = []

    def new(name):
        parts.append(Part(name))
        return parts[-1]

    for i in range(3):
        meat = new(f"Meat{i}")
        meat.rock("meat", (0, 0, 0), .10, i + 1)
        meat.rock("gore", (dice.uniform(-.05, .05), .05, dice.uniform(-.05, .05)), .075, i + 10)
        meat.rock("guts", (dice.uniform(-.06, .06), -.03, .05), .05, i + 20)
    bone = new("Bone")
    bone.limb("bone", (0, 0, -.11), (0, 0, .11), .025, sides=6)
    for z in (-.12, .12):
        for x in (-.025, .025):
            bone.ball("bone", (x, 0, z), .032, sides=6)
    bone.ball("meat", (0, 0, .07), .045, sides=6)
    ribs = new("Ribs")
    ribs.limb("bone", (0, .03, -.15), (0, .03, .15), .025, sides=6)
    for z in (-.11, -.03, .05, .12):
        for side in (-1, 1):
            ribs.limb("bone", (0, .03, z), (side * .10, .02, z), .016, sides=5)
            ribs.spike("bone", (side * .10, .025, z), (side * .11, -.09, z + .01), .018)
    ribs.ball("gore", (0, -.01, 0), .07, (1, .6, 1.7), 8)
    guts = new("Guts")
    for i in range(7):
        a = i * 1.1
        guts.ball("guts" if i % 2 else "meat", (math.cos(a) * .07, (i % 3) * .03, i * .045 - .13), .05, sides=8)
    eye = new("Eye")
    eye.ball("suit", (0, 0, 0), .055, sides=10)
    eye.ball("red", (0, 0, .032), .032, sides=8)
    eye.limb("blood", (0, 0, -.04), (.02, -.02, -.12), .015, sides=5)
    brain = new("Brain")
    for x in (-.035, .035):
        for z in (-.04, .02, .07):
            brain.ball("guts", (x, .0, z), .05, sides=8)
    heart = new("Heart")
    heart.ball("red", (-.025, .03, 0), .06, sides=8)
    heart.ball("red", (.035, .03, 0), .055, sides=8)
    heart.spike("red", (0, .02, 0), (0, -.10, 0), .075)
    heart.limb("guts", (.01, .06, 0), (.02, .14, 0), .022, sides=6)

    grenade = new("Grenade")
    grenade.ball("green_dark", (0, 0, 0), .08, (1, 1, 1.3), 10)
    grenade.cylinder("orange", (0, 0, 0), .085, .035, FRONT, sides=10)
    glob = new("Glob")
    glob.ball("acid", (0, 0, 0), .11, (1, 1, 1.25), 10)
    glob.ball("acid_dark", (.05, .05, -.07), .055, sides=8)
    sting = new("Sting")
    sting.spike("bone", (0, 0, -.05), (0, 0, .18), .035)
    sting.ball("acid", (0, 0, -.06), .045, sides=8)

    medkit = new("PickupHealth")
    medkit.box("suit", (0, .13, 0), (.34, .24, .20), .03)
    medkit.box("red", (0, .13, 0), (.07, .17, .215), .005)
    medkit.box("red", (0, .13, 0), (.19, .06, .215), .005)
    medkit.box("red", (0, .25, 0), (.07, .02, .16), .005)
    medkit.box("red", (0, .25, 0), (.18, .02, .06), .005)
    ammo = new("PickupAmmo")
    ammo.box("green_dark", (0, .10, 0), (.34, .18, .24), .02)
    ammo.box("yellow", (0, .10, 0), (.35, .05, .25), .005)
    for x in (-.10, -.03, .04, .11):
        ammo.cylinder("brass", (x, .20, 0), .03, .10, sides=8, top=.018)
    crate = new("PickupWeapon")
    crate.box("dark", (0, .16, 0), (.56, .28, .36), .03)
    crate.box("orange", (0, .31, 0), (.58, .05, .38), .015)
    crate.box("plasma", (0, .16, .18), (.30, .06, .03), .005)
    crate.box("plasma", (0, .16, -.18), (.30, .06, .03), .005)
    loot = new("PickupMaterial")
    loot.box("steel", (0, .11, 0), (.24, .20, .24), .02)
    loot.box("plasma", (0, .11, 0), (.25, .05, .25), .005)
    loot.box("dark", (0, .215, 0), (.18, .02, .18), .005)

    # Eggs that hatch on the floor of the breeder and of the boss
    egg = new("Egg")
    egg.ball("guts", (0, .13, 0), .15, (1, 1.1, 1), 12)
    egg.ball("acid", (.05, .22, .05), .07, sides=8)
    egg.ball("gore", (0, .02, 0), .17, (1.1, .2, 1.1), 10)
    return parts


# Files

def guid(name):
    return hashlib.md5(f"nebula-combat/{name}".encode()).hexdigest()


def write(path, text):
    with open(path, "w", newline="\n") as file:
        file.write(text)


def write_meta(name, source):
    """Unity completes the file on the first import, so it's only written once"""
    path = os.path.join(OUTPUT, f"{name}.meta")
    if os.path.exists(path):
        return
    with open(os.path.join(META, f"{source}.meta")) as file:
        write(path, re.sub(r"guid: \w+", f"guid: {guid(name)}", file.read(), count=1))


def write_material():
    path = os.path.join(OUTPUT, "Combat.mat")
    if os.path.exists(path):
        return
    with open(os.path.join(META, "Palette.mat")) as file:
        text = file.read().replace("m_Name: Palette", "m_Name: Combat").replace("InstancingVariants: 0", "InstancingVariants: 1")
    for name in ("Palette", "PaletteMetallic", "PaletteEmission"):
        with open(os.path.join(META, f"{name}.png.meta")) as file:
            old = re.search(r"guid: (\w+)", file.read())[1]
        text = text.replace(old, guid(f"{name}.png"))
    write(path, text)
    write_meta("Combat.mat", "Palette.mat")


def build():
    base.PALETTE, base.OUTPUT = PALETTE, OUTPUT
    bpy.ops.wm.read_factory_settings(use_empty=True)
    os.makedirs(OUTPUT, exist_ok=True)
    base.create_palette()

    for create in (larva, crawler, leaper, spitter, bloater, wasp, brute, breeder, devourer, nest, astronaut):
        create()
    parts = [part for body in BODIES for part, _ in body.parts] + weapons() + pieces()
    total = {part.name: part.export() for part in parts}
    return parts, total


if __name__ == "__main__":
    models, triangles = build()
    for title in triangles:
        write_meta(f"{title}.obj", "Player.obj")
    for title in ("Palette", "PaletteMetallic", "PaletteEmission"):
        write_meta(f"{title}.png", f"{title}.png")
    write_material()
    write(os.path.join(OUTPUT, "Combat.json"), json.dumps({
        "Colors": list(PALETTE),
        "Bodies": [{"Name": body.name, "Parts": [data for _, data in body.parts]} for body in BODIES],
    }, indent=1) + "\n")
    for body in BODIES:
        print(body.name, len(body.parts), "parts,", sum(triangles[part.name] for part, _ in body.parts), "triangles")
