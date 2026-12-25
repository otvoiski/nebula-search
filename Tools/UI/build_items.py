"""
Draws the icon of each item from its 3D model.

pip install bpy pillow
python Tools/UI/build_items.py [name of the items, or all]
"""
import math
import sys
import tempfile
from pathlib import Path

import bpy
from mathutils import Matrix, Vector
from PIL import Image

sys.path += [str(Path(__file__).resolve().parents[1] / 'Models'), str(Path(__file__).resolve().parent)]
import build_machines
import build_models
import build_ui

SIZE = 32
TONES = 20

# Item, model, parts of it with their turn, and where the camera looks
ITEMS = (
    ('CoalGenerator', 'Coal Generator', (('', 0),), .55, 1.75),
    ('Electrolyte', 'Electrolyte', (('', 0),), .45, 1.65),
    ('Wire', 'Wire', (('WireNode', 0), ('WireArm', 90), ('WireArm', -90)), .05, 1.1),
    ('GasPipe', 'Gas', (('GasNode', 0), ('GasArm', 90), ('GasArm', -90)), .1, 1.1),
)

# The size of the picture for the machines that aren't as tall as the others
SIZES = {'Item Tube': (.1, 1.1), 'Land Mine': (.05, .9), 'Floodlight': (.55, 1.6), 'Concrete Wall': (.35, 1.7), 'Steel Wall': (.35, 1.7)}


def get_machines():
    for title in build_machines.MODELS:
        parts = (('TubeNode', 0), ('TubeArm', 90), ('TubeArm', -90)) if title == 'Item Tube' else (('', 0),)
        yield (title.replace(' ', ''), title, parts, *SIZES.get(title, (.48, 1.65)))


def draw(models, items):
    scene = bpy.context.scene
    scene.render.engine = 'CYCLES'
    scene.cycles.samples = 32
    scene.cycles.max_bounces = 3
    scene.render.film_transparent = True
    scene.render.resolution_x = scene.render.resolution_y = SIZE
    scene.cycles.filter_width = .4
    scene.view_settings.view_transform = 'Standard'
    scene.world = bpy.data.worlds.new('World')
    scene.world.use_nodes = True
    scene.world.node_tree.nodes['Background'].inputs[0].default_value = (.7, .75, .9, 1)
    scene.world.node_tree.nodes['Background'].inputs[1].default_value = .8

    sun = bpy.data.objects.new('Sun', bpy.data.lights.new('Sun', 'SUN'))
    sun.data.energy = 3
    sun.rotation_euler = [math.radians(x) for x in (40, 25, 20)]
    scene.collection.objects.link(sun)

    camera = bpy.data.objects.new('Camera', bpy.data.cameras.new('Camera'))
    camera.data.type = 'ORTHO'
    scene.collection.objects.link(camera)
    scene.camera = camera

    parts = {title: [(part, item) for part in found for item in part.objects] for title, found in models.items()}
    bpy.context.view_layer.update()
    for _, item in sum(parts.values(), []):
        item.hide_render = True

    for name, title, turns, height, size in items:
        copies = []
        for prefix, turn in turns:
            for part, item in parts[title]:
                if not part.name.startswith(prefix):
                    continue
                copy = item.copy()
                copy.hide_render = False
                copy.matrix_world = (Matrix.Rotation(math.radians(turn), 4, 'Z')
                                     @ Matrix.Translation(build_models.vector(*getattr(part, 'pivot', (0, 0, 0)))) @ item.matrix_world)
                scene.collection.objects.link(copy)
                copies.append(copy)

        target = build_models.vector(0, height, 0)
        camera.location = target + build_models.vector(3, 3.4, 4)
        camera.rotation_euler = (target - camera.location).to_track_quat('-Z', 'Y').to_euler()
        camera.data.ortho_scale = size

        with tempfile.TemporaryDirectory() as folder:
            scene.render.filepath = f'{folder}/icon.png'
            bpy.ops.render.render(write_still=True)
            image = Image.open(scene.render.filepath).convert('RGBA')

        # Unity mirrors the models of Blender
        image = image.transpose(Image.Transpose.FLIP_LEFT_RIGHT)
        color = image.convert('RGB').quantize(TONES, dither=Image.Dither.NONE).convert('RGB')
        color.putalpha(image.getchannel('A').point(lambda x: 255 if x > 110 else 0))
        build_ui.save(build_ui.outline(color), f'Items/{name}')

        for copy in copies:
            bpy.data.objects.remove(copy)


if __name__ == '__main__':
    chosen = sys.argv[1:]
    for build, items in ((build_models.build, ITEMS), (build_machines.build, tuple(get_machines()))):
        items = [item for item in items if not chosen or item[0] in chosen]
        if items:
            draw(build(), items)

