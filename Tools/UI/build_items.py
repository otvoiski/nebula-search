"""
Draws the icon of each item from its 3D model.

pip install bpy pillow
python Tools/UI/build_items.py
"""
import math
import sys
import tempfile
from pathlib import Path

import bpy
from mathutils import Matrix, Vector
from PIL import Image

sys.path += [str(Path(__file__).resolve().parents[1] / 'Models'), str(Path(__file__).resolve().parent)]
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


def main():
    models = build_models.build()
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

    parts = {title: [(part.name, item) for part in found for item in part.objects] for title, found in models.items()}
    bpy.context.view_layer.update()
    for _, item in sum(parts.values(), []):
        item.hide_render = True

    for name, title, turns, height, size in ITEMS:
        copies = []
        for prefix, turn in turns:
            for part, item in parts[title]:
                if not part.startswith(prefix):
                    continue
                copy = item.copy()
                copy.hide_render = False
                copy.matrix_world = Matrix.Rotation(math.radians(turn), 4, 'Z') @ item.matrix_world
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


main()
