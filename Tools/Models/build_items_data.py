"""
Writes the prefab, the item and the names of everything on items.py, without opening the editor.

    pip install bpy
    python Tools/Models/build_machines.py
    python Tools/UI/build_items.py
    python Tools/Models/build_items_data.py
"""
import hashlib
import json
import re
from pathlib import Path

import build_machines
from items import GAS, ITEMS, TRANSPORT, WIRE

ROOT = Path(__file__).resolve().parents[2] / "Assets"
MODELS = ROOT / "Models"
MACHINES = MODELS / "Machines"
RESOURCES = ROOT / "Resources"
FOLDERS = ("Generator", "Machine", "Pipe", "Pipe", "Pipe", "Storage", "Defense")
MESH = -2432090755550338912
HEADER = "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n"


def guid(name):
    return hashlib.md5(f"nebula-machines/{name}".encode()).hexdigest()


def file_id(*names):
    return int(hashlib.md5("/".join(names).encode()).hexdigest()[:15], 16) + 1


def read_guid(path):
    return re.search(r"guid: (\w+)", Path(f"{path}.meta").read_text())[1]


def write_meta(path, text):
    # Unity completes the file on the first import, so it's only written once
    meta = Path(f"{path}.meta")
    if not meta.exists():
        meta.write_text(re.sub(r"guid: \w+", f"guid: {guid(path.relative_to(ROOT).as_posix())}", text, count=1))


def write_folder(path):
    path.mkdir(parents=True, exist_ok=True)
    write_meta(path, "fileFormatVersion: 2\nguid: 0\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n"
                     "  userData: \n  assetBundleName: \n  assetBundleVariant: \n")


def number(value):
    return f"{value:g}" if isinstance(value, float) else str(value)


def xyz(values):
    return "{" + ", ".join(f"{axis}: {round(value, 4):g}" for axis, value in zip("xyz", values)) + "}"


def script(name):
    return f"{{fileID: 11500000, guid: {read_guid(ROOT / f'Data/Service/{name}.cs')}, type: 3}}"


MATERIALS = {}
for line in (ROOT / "Data/Enum/Material.cs").read_text(encoding="utf-8-sig").splitlines():
    found = re.fullmatch(r"\s+(\w+)(?: = (\d+))?,?", line)
    if found:
        MATERIALS[found[1]] = int(found[2]) if found[2] else max(MATERIALS.values(), default=-1) + 1


def materials(text, indent="  "):
    if not text:
        return " []"
    return "".join(f"\n{indent}- Material: {MATERIALS[item.split()[0]]}\n{indent}  Amount: {item.split()[1]}" for item in text.split(", "))


class Prefab:
    """Text of a prefab, with one object for each part"""

    def __init__(self, title, item_guid):
        self.title, self.blocks, self.children = title, [], []
        self.root, self.transform = file_id(title, "root"), file_id(title, "transform")
        self.components = [self.transform]
        self.behaviour(self.root, self.components, "MachineService",
                       f"  Type: {{fileID: 11400000, guid: {item_guid}, type: 2}}\n  ProcessTime: 0\n  Buffer: 0\n  Amount: 0\n  RecipeIndex: 0\n")

    def behaviour(self, owner, components, name, fields=""):
        id_ = file_id(self.title, str(owner), name)
        components.append(id_)
        self.blocks.append(f"--- !u!114 &{id_}\nMonoBehaviour:\n  m_ObjectHideFlags: 0\n  m_CorrespondingSourceObject: {{fileID: 0}}\n"
                           f"  m_PrefabInstance: {{fileID: 0}}\n  m_PrefabAsset: {{fileID: 0}}\n  m_GameObject: {{fileID: {owner}}}\n"
                           f"  m_Enabled: 1\n  m_EditorHideFlags: 0\n  m_Script: {script(name)}\n  m_Name: \n  m_EditorClassIdentifier: \n{fields}")

    def collider(self, size, center, trigger):
        id_ = file_id(self.title, "collider")
        self.components.append(id_)
        self.blocks.append(f"--- !u!65 &{id_}\nBoxCollider:\n  m_ObjectHideFlags: 0\n  m_CorrespondingSourceObject: {{fileID: 0}}\n"
                           f"  m_PrefabInstance: {{fileID: 0}}\n  m_PrefabAsset: {{fileID: 0}}\n  m_GameObject: {{fileID: {self.root}}}\n"
                           f"  m_Material: {{fileID: 0}}\n  m_IsTrigger: {int(trigger)}\n  m_Enabled: 1\n  serializedVersion: 2\n"
                           f"  m_Size: {xyz(size)}\n  m_Center: {xyz(center)}\n")

    def game_object(self, id_, name, components):
        rows = "".join(f"  - component: {{fileID: {x}}}\n" for x in components)
        return (f"--- !u!1 &{id_}\nGameObject:\n  m_ObjectHideFlags: 0\n  m_CorrespondingSourceObject: {{fileID: 0}}\n"
                f"  m_PrefabInstance: {{fileID: 0}}\n  m_PrefabAsset: {{fileID: 0}}\n  serializedVersion: 6\n  m_Component:\n{rows}"
                f"  m_Layer: 0\n  m_Name: {name}\n  m_TagString: Untagged\n  m_Icon: {{fileID: 0}}\n  m_NavMeshLayer: 0\n"
                f"  m_StaticEditorFlags: 0\n  m_IsActive: 1\n")

    def transform_block(self, id_, owner, position, father, children=()):
        rows = "".join(f"\n  - {{fileID: {x}}}" for x in children) or " []"
        return (f"--- !u!4 &{id_}\nTransform:\n  m_ObjectHideFlags: 0\n  m_CorrespondingSourceObject: {{fileID: 0}}\n"
                f"  m_PrefabInstance: {{fileID: 0}}\n  m_PrefabAsset: {{fileID: 0}}\n  m_GameObject: {{fileID: {owner}}}\n"
                f"  m_LocalRotation: {{x: 0, y: 0, z: 0, w: 1}}\n  m_LocalPosition: {xyz(position)}\n  m_LocalScale: {{x: 1, y: 1, z: 1}}\n"
                f"  m_Children:{rows}\n  m_Father: {{fileID: {father}}}\n  m_LocalEulerAnglesHint: {{x: 0, y: 0, z: 0}}\n")

    def part(self, name, model, material, position=(0, 0, 0)):
        """Returns the object and the components, to add more of them"""
        owner, transform, mesh, renderer = (file_id(self.title, name, x) for x in ("object", "transform", "mesh", "renderer"))
        self.children.append(transform)
        components = [transform, mesh, renderer]
        common = (f"  m_ObjectHideFlags: 0\n  m_CorrespondingSourceObject: {{fileID: 0}}\n  m_PrefabInstance: {{fileID: 0}}\n"
                  f"  m_PrefabAsset: {{fileID: 0}}\n  m_GameObject: {{fileID: {owner}}}\n")
        self.blocks.append(self.transform_block(transform, owner, position, self.transform))
        self.blocks.append(f"--- !u!33 &{mesh}\nMeshFilter:\n{common}  m_Mesh: {{fileID: {MESH}, guid: {read_guid(MACHINES / f'{model}.obj')}, type: 3}}\n")
        self.blocks.append(f"--- !u!23 &{renderer}\nMeshRenderer:\n{common}  m_Enabled: 1\n  m_CastShadows: {int(material != 'Glass')}\n  m_ReceiveShadows: 1\n"
                           f"  m_LightProbeUsage: 1\n  m_ReflectionProbeUsage: 1\n  m_Materials:\n"
                           f"  - {{fileID: 2100000, guid: {read_guid(get_material(material))}, type: 2}}\n")
        return owner, transform, components, name

    def close(self, part):
        owner, _, components, name = part
        self.blocks.append(self.game_object(owner, name, components))

    def save(self, path):
        text = (HEADER + self.game_object(self.root, self.title, self.components)
                + self.transform_block(self.transform, self.root, (0, 0, 0), 0, self.children) + "".join(self.blocks))
        path.write_text(text)
        write_meta(path, "fileFormatVersion: 2\nguid: 0\nPrefabImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n")
        return self.root


def get_material(name):
    return MACHINES / "MachinesPalette.mat" if name == "Palette" else MODELS / f"{name}.mat"


def write_models():
    """Metas of the meshes and of the palette, and its material"""
    write_folder(MACHINES)
    mesh_meta = (MODELS / "Electrolyte.obj.meta").read_text()
    for path in MACHINES.glob("*.obj"):
        write_meta(path, mesh_meta)

    material = (MODELS / "Palette.mat").read_text().replace("m_Name: Palette", "m_Name: MachinesPalette")
    for name in ("Palette", "PaletteMetallic", "PaletteEmission"):
        write_meta(MACHINES / f"{name}.png", (MODELS / f"{name}.png.meta").read_text())
        material = material.replace(read_guid(MODELS / f"{name}.png"), read_guid(MACHINES / f"{name}.png"))
    path = MACHINES / "MachinesPalette.mat"
    path.write_text(material)
    write_meta(path, (MODELS / "Palette.mat.meta").read_text())


def write_prefab(title, item, parts, item_guid, path):
    prefab = Prefab(title, item_guid)
    prefab.collider((.95, 1, .95), (0, .5, 0), title == "Land Mine")
    head = 0
    for part in parts:
        kind = next((x for x in ("Light", "Glass", "Move", "Head") if part.name.endswith(x) and part.name != title.replace(" ", "")), "Model")
        added = prefab.part(kind, part.name, {"Light": "StatusLight", "Glass": "Glass"}.get(kind, "Palette"), part.pivot)
        owner, transform, components, _ = added
        if kind == "Light":
            prefab.behaviour(owner, components, "StatusLightService")
        elif kind == "Move":
            prefab.behaviour(owner, components, "MotionService",
                             f"  _turn: {xyz(part.turn)}\n  _slide: {xyz(part.slide)}\n  _slideSpeed: {part.speed}\n")
        elif kind == "Head":
            head = transform
        prefab.close(added)

    extra = item.get("extra")
    if extra == "turret":
        attack, attack_range, damage, reload_time, muzzle = item["turret"]
        prefab.behaviour(prefab.root, prefab.components, "TurretService",
                         f"  _attack: {attack}\n  _range: {attack_range}\n  _damage: {damage}\n  _reload: {reload_time}\n"
                         f"  _head: {{fileID: {head}}}\n  _muzzle: {xyz(muzzle)}\n")
    elif extra:
        prefab.behaviour(prefab.root, prefab.components, {"lamp": "LampService", "repair": "RepairService", "mine": "LandMineService"}[extra])
    return prefab.save(path)


def write_tube(path, item_guid):
    """Same as the gas pipe, with other meshes"""
    gas = RESOURCES / "Prefabs/Items/Pipe/Gas.prefab"
    text = gas.read_text()
    for name in ("Node", "NodeLight", "Arm", "ArmLight"):
        text = text.replace(read_guid(MODELS / f"Gas{name}.obj"), read_guid(MACHINES / f"Tube{name}.obj"))
    text = text.replace(read_guid(MODELS / "Palette.mat"), read_guid(MACHINES / "MachinesPalette.mat"))
    text = text.replace(read_guid(RESOURCES / "Items/Pipe/GasPipe.asset"), item_guid).replace("m_Name: Gas\n", "m_Name: Item Tube\n")
    path.write_text(text)
    write_meta(path, Path(f"{gas}.meta").read_text())
    return 1081364468383137165


def write_item(title, item, order, parts):
    folder = FOLDERS[item["category"]]
    name = item.get("old", f"{folder}/{title}")
    path = RESOURCES / f"Items/{name}.asset"
    write_folder(path.parent)
    write_meta(path, "fileFormatVersion: 2\nguid: 0\nNativeFormatImporter:\n  externalObjects: {}\n  mainObjectFileID: 11400000\n"
                     "  userData: \n  assetBundleName: \n  assetBundleVariant: \n")

    if "old" in item:
        prefab = re.search(r"Prefab: (.*)", path.read_text())[1]
        icon = re.search(r"Icon: (.*)", path.read_text())[1]
    else:
        prefab_path = RESOURCES / f"Prefabs/Items/{folder}/{title}.prefab"
        write_folder(prefab_path.parent)
        root = write_tube(prefab_path, read_guid(path)) if title == "Item Tube" else write_prefab(title, item, parts, read_guid(path), prefab_path)
        prefab = f"{{fileID: {root}, guid: {read_guid(prefab_path)}, type: 3}}"
        icon = f"{{fileID: 21300000, guid: {read_guid(RESOURCES / ('UI/Items/' + title.replace(' ', '') + '.png'))}, type: 3}}"

    recipes = "".join(f"\n  - Time: {time}\n    Inputs:{materials(inputs, '    ')}\n    Outputs:{materials(outputs, '    ')}"
                      for time, inputs, outputs in item.get("recipes", ())) or " []"
    values = dict(Order=order, Capacity="capacity", StoresSolids="solids", NeedsSun="sun", Mines="mines", ExplosionRadius="explosion")
    path.write_text(HEADER + f"""--- !u!114 &11400000
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: 0}}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {{fileID: 11500000, guid: {read_guid(ROOT / 'Data/Model/MachineModel.cs')}, type: 3}}
  m_Name: {path.stem}
  m_EditorClassIdentifier: 
  MaxBuffer: {item.get('buffer', 0)}
  Power: {item.get('power', 0)}
  MaxProcessTime: {item.get('time', 0)}
  Title: {title}
  Category: {item['category']}
  Order: {order}
  Icon: {icon}
  Prefab: {prefab}
  Description: {json.dumps(item['en_text'])}
  ResourcesToBuild:{materials(item['cost'])}
  Inputs:{materials(item.get('inputs'))}
  Outputs:{materials(item.get('outputs'))}
  Recipes:{recipes}
""" + "".join(f"  {key}: {item.get(value, 0)}\n" for key, value in values.items() if key != "Order")
        + f"  Health: {item.get('health', 100)}\n  IsTarget: {item.get('target', 1)}\n")


def write_names():
    for language in ("pt-br", "en-us"):
        path = RESOURCES / f"Locale/{language}.txt"
        text = path.read_text(encoding="utf-8")
        text = re.sub(r"\n*\[Item\].*?(?=\n\n\[(?!Item)|\Z)", "", text, flags=re.S).rstrip()
        names = {title: item["pt"] if language == "pt-br" else title for title, item in ITEMS.items()}
        texts = {title: item["pt_text" if language == "pt-br" else "en_text"] for title, item in ITEMS.items()}
        for section, values in (("Item", names), ("ItemDescription", texts)):
            text += f"\n\n[{section}]\n" + "\n".join(f"{key} = {value}" for key, value in values.items())
        path.write_text(text + "\n", encoding="utf-8")


def main():
    write_models()
    parts = build_machines.build()
    for order, (title, item) in enumerate(ITEMS.items()):
        write_item(title, item, order, parts.get(title))
    write_names()


if __name__ == "__main__":
    main()
