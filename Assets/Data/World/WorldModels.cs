using System.Collections.Generic;
using UnityEngine;
using Material = Assets.Data.Enum.Material;

namespace Assets.Data.World
{
    /// <summary>
    /// Models of Tools/Models/build_world.py, and how much space each one takes
    /// </summary>
    public static class WorldModels
    {
        /// <summary>
        /// Models without a radius don't stop the player
        /// </summary>
        private static readonly Dictionary<string, float> _radius = new Dictionary<string, float>
        {
            ["RockBig"] = .8f, ["Cactus"] = .25f, ["Cliff"] = 2.2f,
            ["IceSpikeBig"] = .6f, ["FrozenTree"] = .25f,
            ["MushroomBig"] = .3f,
            ["Engine"] = .65f, ["Barrel"] = .3f, ["BrokenAntenna"] = .3f, ["ToxicBarrel"] = .3f,
            ["ObsidianSpire"] = .5f, ["Vent"] = .55f, ["BurntTree"] = .25f, ["AshRock"] = .5f,
            ["CrystalSpire"] = .55f, ["HiveSpire"] = .55f, ["HiveEgg"] = .35f, ["Tentacle"] = .3f,
            ["OreStone"] = .5f, ["OreCoal"] = .5f, ["OreCopper"] = .5f, ["OreIron"] = .5f, ["OreGold"] = .5f,
            ["OreTitanium"] = .5f, ["OreUranium"] = .5f, ["OreSulfur"] = .5f,
            ["OreDiamond"] = .5f, ["OreNebulaCrystal"] = .5f, ["OreIce"] = .5f, ["OreWood"] = .35f,
            ["OreBiomass"] = .45f, ["OreScrap"] = .55f, ["OreSteel"] = .5f, ["OreEletronicParts"] = .4f,
            ["Crate"] = .4f, ["Beacon"] = .6f, ["Monolith"] = 1f, ["BlackBox"] = .25f,
            ["ShipNose"] = 1.3f, ["ShipBody"] = 1.4f, ["ShipTail"] = 1.4f, ["ShipWing"] = .9f, ["DropPod"] = .8f,
            ["RuinWall"] = .55f, ["RuinPillar"] = .3f, ["Tent"] = .8f, ["Meteor"] = .9f, ["Skull"] = 1f, ["Rib"] = .3f, ["Nest"] = 1.2f,
            ["ShipConsole"] = .5f
        };

        private static readonly Dictionary<string, Mesh> _meshes = new Dictionary<string, Mesh>();
        private static readonly Dictionary<string, UnityEngine.Material> _materials = new Dictionary<string, UnityEngine.Material>();

        public static float GetRadius(string model) => _radius.TryGetValue(model, out var radius) ? radius : 0;

        public static IEnumerable<string> Solid => _radius.Keys;

        public static string GetOre(Material material) => $"Ore{material}";

        public static Mesh GetMesh(string model)
        {
            if (!_meshes.TryGetValue(model, out var mesh) || mesh == null)
                _meshes[model] = mesh = Resources.Load<Mesh>($"World/{model}");
            return mesh;
        }

        public static UnityEngine.Material Palette => GetMaterial("WorldPalette");

        public static UnityEngine.Material GetGround(Ground ground) => GetMaterial($"Ground{ground}");

        private static UnityEngine.Material GetMaterial(string name)
        {
            if (!_materials.TryGetValue(name, out var material) || material == null)
                _materials[name] = material = Resources.Load<UnityEngine.Material>($"World/{name}");
            return material;
        }

        public static GameObject Create(string model, Transform parent)
        {
            var item = new GameObject(model);
            item.transform.SetParent(parent, false);
            item.AddComponent<MeshFilter>().sharedMesh = GetMesh(model);
            item.AddComponent<MeshRenderer>().sharedMaterial = Palette;
            return item;
        }
    }
}
