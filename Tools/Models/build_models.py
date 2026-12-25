"""
Builds the 3D models of the game (OBJ meshes and the shared palette textures).

    pip install bpy
    python Tools/Models/build_models.py

Everything is in Unity units and axes (x right, y up, z front) and one cell of the grid is 1x1.
Each part has one color of the PALETTE. Meshes that end with "Light" get the color of the
energy inside of the game, and the ones that end with "Glass" are transparent.
"""
import math
import os
import random

import bpy
from mathutils import Matrix, Vector

OUTPUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Assets", "Models")

# name: (color, metallic, smoothness, emission)
PALETTE = {
    "panel": ((221, 221, 221), 0.0, 0.45, (0, 0, 0)),
    "steel": ((150, 156, 166), 0.2, 0.55, (0, 0, 0)),
    "dark": ((68, 70, 76), 0.0, 0.40, (0, 0, 0)),
    "black": ((34, 34, 38), 0.0, 0.35, (0, 0, 0)),
    "orange": ((255, 102, 0), 0.0, 0.45, (0, 0, 0)),
    "copper": ((205, 120, 70), 0.3, 0.60, (0, 0, 0)),
    "blue": ((90, 160, 225), 0.0, 0.50, (0, 0, 0)),
    "water": ((70, 165, 235), 0.0, 0.80, (12, 45, 75)),
    "bubble": ((225, 242, 255), 0.0, 0.80, (60, 75, 85)),
    "coal": ((20, 20, 23), 0.0, 0.55, (0, 0, 0)),
    "fire": ((255, 140, 30), 0.0, 0.20, (255, 105, 15)),
    "screen": ((60, 190, 230), 0.0, 0.80, (25, 130, 170)),
    "visor": ((30, 62, 98), 0.0, 0.92, (6, 24, 42)),
    "suit": ((236, 236, 240), 0.0, 0.30, (0, 0, 0)),
    "light": ((60, 230, 90), 0.0, 0.50, (40, 200, 70)),
    "glass": ((153, 204, 255), 0.0, 0.90, (0, 0, 0)),
}
SWATCH = 8

UP, SIDE, FRONT = "up", "side", "front"
AXIS = {
    UP: Matrix(),
    SIDE: Matrix.Rotation(math.pi / 2, 4, "Y"),
    FRONT: Matrix.Rotation(-math.pi / 2, 4, "X"),
}


def vector(x, y, z):
    """Unity axes to Blender axes"""
    return Vector((x, z, y))


class Model:
    """Parts that become one mesh"""

    def __init__(self, name):
        self.name = name
        self.objects = []
        self.offset = Matrix()

    def _add(self, color, position, matrix, bevel, segments=2, angle=40):
        item = bpy.context.object
        item.matrix_world = self.offset @ Matrix.Translation(vector(*position)) @ matrix
        item.data.materials.append(bpy.data.materials[color])
        bpy.ops.object.shade_smooth()
        if bevel:
            modifier = item.modifiers.new("Bevel", "BEVEL")
            modifier.width = bevel
            modifier.segments = segments
            modifier.limit_method = "ANGLE"
            modifier.angle_limit = math.radians(angle)
            modifier.harden_normals = True
        else:
            bpy.ops.object.shade_smooth_by_angle(angle=math.radians(angle))
        self.objects.append(item)
        return item

    def box(self, color, position, size, bevel=.01, turn=(0, 0, 0), segments=2):
        bpy.ops.mesh.primitive_cube_add(size=1)
        rotation = (Matrix.Rotation(math.radians(turn[1]), 4, "Z")
                    @ Matrix.Rotation(math.radians(turn[0]), 4, "X")
                    @ Matrix.Rotation(math.radians(turn[2]), 4, "Y"))
        bpy.context.object.data.transform(Matrix.Diagonal((size[0], size[2], size[1], 1)))
        return self._add(color, position, rotation, bevel, segments)

    def cylinder(self, color, position, radius, length, axis=UP, bevel=0.0, sides=20, top=None):
        bpy.ops.mesh.primitive_cone_add(
            vertices=sides, radius1=radius, radius2=radius if top is None else top, depth=length)
        return self._add(color, position, AXIS[axis], bevel)

    def ring(self, color, position, radius, thickness, axis=UP, sides=24):
        bpy.ops.mesh.primitive_torus_add(
            major_radius=radius, minor_radius=thickness, major_segments=sides, minor_segments=8)
        return self._add(color, position, AXIS[axis], 0, angle=80)

    def sphere(self, color, position, radius, scale=(1, 1, 1), sides=20):
        bpy.ops.mesh.primitive_uv_sphere_add(segments=sides, ring_count=sides // 2, radius=radius)
        return self._add(color, position, Matrix.Diagonal((scale[0], scale[2], scale[1], 1)), 0, angle=80)

    def rock(self, color, position, radius, seed):
        dice = random.Random(seed)
        bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=1, radius=radius)
        for vertex in bpy.context.object.data.vertices:
            vertex.co *= dice.uniform(.75, 1.15)
        item = self._add(color, position, Matrix.Rotation(dice.uniform(0, 6), 4, "Z"), 0, angle=10)
        return item

    def export(self):
        """Write a single object, so Unity always gives it the same id"""
        positions, uvs, normals, faces = {}, {}, {}, []
        graph = bpy.context.evaluated_depsgraph_get()
        names = list(PALETTE)

        def index(table, value):
            return table.setdefault(value, len(table) + 1)

        for item in self.objects:
            evaluated = item.evaluated_get(graph)
            mesh = evaluated.to_mesh()
            matrix = evaluated.matrix_world
            turn = matrix.to_3x3().inverted().transposed()
            uv = index(uvs, ((names.index(item.data.materials[0].name) + .5) / len(names), .5))
            for polygon in mesh.polygons:
                face = []
                for loop in polygon.loop_indices:
                    point = matrix @ mesh.vertices[mesh.loops[loop].vertex_index].co
                    normal = (turn @ mesh.corner_normals[loop].vector).normalized()
                    # Unity mirrors the x axis of OBJ files
                    face.append((
                        index(positions, tuple(round(v, 5) + 0. for v in (-point.x, point.z, point.y))),
                        uv,
                        index(normals, tuple(round(v, 4) + 0. for v in (-normal.x, normal.z, normal.y)))))
                faces.append(face)
            evaluated.to_mesh_clear()

        with open(os.path.join(OUTPUT, f"{self.name}.obj"), "w", newline="\n") as file:
            file.write("# Made by Tools/Models/build_models.py\no \n")
            for prefix, table in (("v", positions), ("vt", uvs), ("vn", normals)):
                for value in table:
                    file.write(f"{prefix} {' '.join(f'{v:g}' for v in value)}\n")
            file.write("usemtl palette\n")
            for face in faces:
                file.write("f " + " ".join("/".join(map(str, corner)) for corner in face) + "\n")
        return sum(len(face) - 2 for face in faces)


def create_palette():
    for name, (color, metallic, smoothness, emission) in PALETTE.items():
        material = bpy.data.materials.new(name)
        material.use_nodes = True
        shader = material.node_tree.nodes["Principled BSDF"]

        def linear(rgb):
            return [(v / 255) ** 2.2 for v in rgb] + [1]

        shader.inputs["Base Color"].default_value = linear(color)
        shader.inputs["Metallic"].default_value = metallic
        shader.inputs["Roughness"].default_value = 1 - smoothness
        shader.inputs["Emission Color"].default_value = linear(emission)
        shader.inputs["Emission Strength"].default_value = 1.5 if any(emission) else 0
        if name == "glass":
            shader.inputs["Alpha"].default_value = .25

    save_texture("Palette", lambda item: [v / 255 for v in item[0]] + [1])
    save_texture("PaletteMetallic", lambda item: [item[1], item[1], item[1], item[2]])
    save_texture("PaletteEmission", lambda item: [v / 255 for v in item[3]] + [1])


def save_texture(name, get_pixel):
    image = bpy.data.images.new(name, SWATCH * len(PALETTE), SWATCH, alpha=True)
    image.alpha_mode = "CHANNEL_PACKED"
    row = [v for item in PALETTE.values() for _ in range(SWATCH) for v in get_pixel(item)]
    image.pixels = row * SWATCH
    image.file_format = "PNG"
    image.filepath_raw = os.path.join(OUTPUT, f"{name}.png")
    image.save()


def machine_base(model):
    """Same base for all machines, with one plug for the pipes on each side"""
    model.box("dark", (0, .06, 0), (.86, .12, .86), .025)
    for x in (-1, 1):
        for z in (-1, 1):
            model.box("orange", (x * .39, .05, z * .39), (.14, .10, .14), .02)
    for x, z in ((0, 1), (0, -1), (1, 0), (-1, 0)):
        size = (.30, .24, .10) if z else (.10, .24, .30)
        model.box("steel", (x * .43, .12, z * .43), size, .02)
        model.cylinder("black", (x * .478, .12, z * .478), .10, .02, FRONT if z else SIDE)


def coal_generator():
    body, light = Model("CoalGenerator"), Model("CoalGeneratorLight")
    machine_base(body)

    # Boiler
    body.box("panel", (0, .37, 0), (.74, .52, .70), .04)
    body.box("dark", (0, .30, 0), (.76, .05, .72), .01)
    body.box("dark", (0, .645, 0), (.78, .05, .74), .015)

    # Furnace door on the front
    body.box("dark", (-.06, .44, .355), (.40, .28, .06), .02)
    body.box("fire", (-.06, .44, .375), (.31, .19, .04), .005)
    for i in range(4):
        body.box("black", (-.06 - .12 + i * .08, .44, .395), (.025, .20, .02), .004)
    body.box("orange", (-.06, .595, .37), (.40, .03, .07), .008)
    body.box("black", (.245, .47, .355), (.12, .16, .03), .008)
    body.box("screen", (.245, .50, .37), (.085, .06, .015), .003)
    for i, color in enumerate(("orange", "panel", "blue")):
        body.cylinder(color, (.215 + i * .03, .43, .372), .010, .015, FRONT, sides=10)

    # Copper coil on the right side
    body.cylinder("dark", (.385, .44, 0), .15, .04, SIDE, .01)
    for i in range(3):
        body.ring("copper", (.405 + i * .014, .44, 0), .115 - i * .03, .017, SIDE)
    body.sphere("steel", (.415, .44, 0), .035)
    for y in (.37, .43, .49):
        body.box("dark", (-.372, y + .02, .0), (.015, .025, .42), .004)

    # Coal box on the top
    for x, z, w, d in ((.13, .27, .42, .04), (.13, -.09, .42, .04), (-.06, .09, .04, .38), (.32, .09, .04, .38)):
        body.box("steel", (x, .74, z), (w, .17, d), .01)
    body.box("coal", (.13, .72, .09), (.36, .10, .34), 0)
    dice = random.Random(7)
    for i in range(5):
        for j in range(5):
            body.rock("coal", (.13 - .13 + i * .065, .785 + dice.uniform(0, .035), .09 - .12 + j * .06),
                      dice.uniform(.038, .055), i * 10 + j)

    # Chimneys at the back
    for x, height in ((-.24, .40), (-.02, .30)):
        body.cylinder("steel", (x, .66 + height / 2, -.23), .085, height, bevel=.008)
        body.cylinder("dark", (x, .68, -.23), .11, .05, bevel=.01)
        body.cylinder("orange", (x, .66 + height - .10, -.23), .09, .045, bevel=.006)
        body.ring("dark", (x, .66 + height, -.23), .078, .018)
        body.cylinder("black", (x, .662 + height, -.23), .068, .01)

    light.box("light", (0, .205, .354), (.50, .035, .025), .008)
    light.box("light", (0, .205, -.354), (.50, .035, .025), .008)
    light.box("light", (.374, .205, 0), (.025, .035, .50), .008)
    light.box("light", (-.374, .205, 0), (.025, .035, .50), .008)
    body.cylinder("dark", (-.24, .69, .22), .06, .05, bevel=.01)
    light.sphere("light", (-.24, .715, .22), .042)
    return [body, light]


def electrolyte():
    body, light, glass = Model("Electrolyte"), Model("ElectrolyteLight"), Model("ElectrolyteGlass")
    machine_base(body)
    body.box("panel", (0, .20, 0), (.76, .18, .74), .035)

    # One tank for each gas, there is two times more hydrogen than oxygen
    dice = random.Random(3)
    for x, color, level in ((-.20, "orange", .19), (.20, "blue", .30)):
        body.cylinder("dark", (x, .305, .10), .175, .05, bevel=.012)
        body.cylinder("water", (x, .32 + level / 2, .10), .130, level, sides=24)
        glass.cylinder("glass", (x, .53, .10), .150, .42, sides=24)
        body.cylinder("steel", (x, .32 + .15, .10), .022, .30, sides=12)
        for _ in range(9):
            angle = dice.uniform(0, 2 * math.pi)
            body.sphere("bubble", (x + .128 * math.cos(angle), .34 + dice.uniform(0, level - .04),
                                   .10 + .128 * math.sin(angle)), dice.uniform(.009, .018), sides=8)
        body.cylinder("dark", (x, .74, .10), .175, .045, bevel=.012)
        body.cylinder(color, (x, .785, .10), .150, .06, bevel=.02, top=.115)
        body.cylinder("steel", (x, .84, .10), .035, .07, bevel=.005, sides=14)
        for i in range(3):
            angle = math.radians(90 + i * 120)
            body.cylinder("steel", (x + .165 * math.cos(angle), .53, .10 + .165 * math.sin(angle)), .010, .40, sides=8)

        # Pipe from the tank to the tower
        body.sphere("steel", (x, .87, .10), .037, sides=14)
        body.cylinder("steel", (x, .87, -.08), .032, .36, FRONT, sides=14)
        body.ring(color, (x, .87, -.04), .034, .012, FRONT, 16)
        body.sphere("steel", (x, .87, -.26), .034, sides=14)
        body.cylinder("steel", (x, .80, -.26), .032, .14, sides=14)

    # Power tower at the back
    body.box("panel", (0, .53, -.25), (.70, .50, .20), .03)
    body.box("dark", (0, .76, -.25), (.72, .04, .22), .01)
    body.box("dark", (0, .40, -.25), (.72, .03, .22), .006)
    for x in (-.075, 0, .075):
        body.cylinder("copper", (x, .83, -.25), .026, .13, sides=12, bevel=.005)
        body.cylinder("dark", (x, .80, -.25), .036, .025, sides=12)
    for z in (-.30, -.25, -.20):
        for x in (-1, 1):
            body.box("dark", (x * .352, .57, z), (.012, .22, .022), .003)

    # Control panel on the front
    body.box("dark", (0, .235, .40), (.30, .10, .08), .015, (-25, 0, 0))
    body.box("screen", (-.05, .25, .44), (.14, .055, .012), .003, (-25, 0, 0))
    body.cylinder("orange", (.09, .25, .442), .018, .03, FRONT, sides=12)

    light.box("light", (-.25, .20, .374), (.16, .035, .02), .007)
    light.box("light", (.25, .20, .374), (.16, .035, .02), .007)
    light.box("light", (.384, .20, 0), (.02, .035, .50), .007)
    light.box("light", (-.384, .20, 0), (.02, .035, .50), .007)
    light.box("light", (0, .20, -.374), (.50, .035, .02), .007)
    light.box("light", (0, .53, .10), (.035, .36, .035), .008)
    body.box("dark", (0, .53, .075), (.06, .42, .04), .01)
    return [body, light, glass]


def wire():
    node, node_light = Model("WireNode"), Model("WireNodeLight")
    node.cylinder("dark", (0, .035, 0), .155, .07, sides=8, bevel=.015)
    node.cylinder("steel", (0, .075, 0), .115, .05, sides=8, bevel=.012)
    node_light.cylinder("light", (0, .10, 0), .065, .025, sides=16, bevel=.008)

    # The arm goes to the front, until the border of the cell
    arm, arm_light = Model("WireArm"), Model("WireArmLight")
    for x in (-.055, .055):
        arm.cylinder("black", (x, .045, .30), .034, .40, FRONT, sides=12)
        for z in (.19, .31):
            arm.ring("copper", (x, .045, z), .032, .008, FRONT, 12)
    arm.box("dark", (0, .02, .30), (.10, .03, .40), 0)
    arm.box("steel", (0, .045, .455), (.21, .09, .09), .015)
    arm_light.box("light", (0, .045, .28), (.034, .05, .34), .008)
    arm_light.box("light", (0, .088, .455), (.05, .02, .07), .006)
    return [node, node_light, arm, arm_light]


def gas():
    height = .12
    node, node_light = Model("GasNode"), Model("GasNodeLight")
    node.box("dark", (0, .02, 0), (.26, .04, .26), .012)
    node.sphere("panel", (0, height, 0), .125, sides=24)
    node.cylinder("steel", (0, .245, 0), .022, .07, sides=10)
    node.ring("orange", (0, .275, 0), .062, .013)
    node.box("orange", (0, .275, 0), (.12, .014, .02), .004)
    node.box("orange", (0, .275, 0), (.02, .014, .12), .004)
    node_light.ring("light", (0, .218, 0), .062, .014)

    arm, arm_light = Model("GasArm"), Model("GasArmLight")
    arm.cylinder("panel", (0, height, .29), .078, .42, FRONT, sides=20)
    arm.cylinder("blue", (0, height, .24), .083, .05, FRONT, .006)
    arm.cylinder("steel", (0, height, .465), .108, .07, FRONT, .012)
    for i in range(6):
        angle = math.radians(30 + i * 60)
        arm.cylinder("dark", (.092 * math.cos(angle), height + .092 * math.sin(angle), .428), .010, .016, FRONT, sides=6)
    arm.box("dark", (0, .03, .34), (.10, .06, .05), .008)
    arm_light.cylinder("light", (0, height, .345), .084, .035, FRONT, .006)
    return [node, node_light, arm, arm_light]


def player():
    body = Model("Player")

    for x in (-1, 1):
        # Legs
        body.box("black", (x * .085, .035, .02), (.125, .07, .19), .025, segments=3)
        body.box("orange", (x * .085, .078, .005), (.118, .022, .135), .008)
        body.box("suit", (x * .085, .15, 0), (.115, .15, .125), .03, segments=3)
        body.box("dark", (x * .085, .155, .06), (.075, .06, .025), .01)

        # Arms
        body.sphere("suit", (x * .195, .405, 0), .068, sides=18)
        body.box("suit", (x * .222, .335, .015), (.095, .16, .105), .035, (-12, 0, x * 10), 3)
        body.box("orange", (x * .238, .268, .032), (.104, .034, .114), .010, (-12, 0, x * 10))
        body.sphere("black", (x * .245, .222, .045), .047, sides=16)

    # Chest
    body.box("suit", (0, .32, 0), (.31, .24, .215), .06, segments=4)
    body.box("dark", (0, .222, 0), (.285, .045, .205), .015)
    body.box("orange", (0, .222, .10), (.06, .035, .02), .006)
    body.box("dark", (0, .345, .105), (.165, .10, .03), .012)
    body.box("screen", (-.03, .355, .121), (.075, .045, .01), .003)
    body.cylinder("orange", (.05, .365, .122), .012, .015, FRONT, sides=10)
    body.cylinder("panel", (.05, .33, .122), .012, .015, FRONT, sides=10)

    # Backpack
    body.box("steel", (0, .335, -.145), (.23, .25, .10), .03, segments=3)
    for x in (-.065, .065):
        body.cylinder("orange", (x, .335, -.20), .045, .19, bevel=.02)
        body.cylinder("dark", (x, .44, -.20), .02, .035, sides=10)
    body.box("dark", (0, .335, -.205), (.25, .03, .085), .006)

    # Helmet
    body.cylinder("dark", (0, .445, 0), .115, .035, bevel=.01)
    body.sphere("suit", (0, .595, 0), .165, (1.06, .98, 1), 40)
    body.sphere("dark", (0, .595, .040), .150, (1.0, .76, 1), 48)
    body.sphere("visor", (0, .595, .056), .143, (.95, .69, 1), 48)
    for x in (-1, 1):
        body.cylinder("orange", (x * .17, .595, 0), .055, .04, SIDE, .012)
    body.cylinder("dark", (.168, .70, -.03), .007, .16, sides=8)
    body.sphere("fire", (.168, .785, -.03), .017, sides=12)
    return [body]


MODELS = {
    "Coal Generator": coal_generator,
    "Electrolyte": electrolyte,
    "Wire": wire,
    "Gas": gas,
    "Player": player,
}


def build():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    os.makedirs(OUTPUT, exist_ok=True)
    create_palette()
    return {name: create() for name, create in MODELS.items()}


if __name__ == "__main__":
    for title, parts in build().items():
        for part in parts:
            print(f"{title}: {part.name}, {part.export()} triangles")
