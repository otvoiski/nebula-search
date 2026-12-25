using System.Collections.Generic;
using UnityEngine;
using Material = Assets.Data.Enum.Material;

namespace Assets.Data.World
{
    public enum Region
    {
        Crater,
        Dust,
        Frost,
        Spore,
        Graveyard,
        Ash,
        Toxic,
        Crystal,
        Hive,
        Edge
    }

    /// <summary>
    /// What covers the ground. The first ones have the same names of the regions
    /// </summary>
    public enum Ground
    {
        Crater,
        Dust,
        Frost,
        Spore,
        Graveyard,
        Ash,
        Toxic,
        Crystal,
        Hive,
        Edge,
        Ice,
        Lava,
        Acid
    }

    /// <summary>
    /// What is different on each region of the map
    /// </summary>
    public class RegionInfo
    {
        public struct Weight<T>
        {
            public T Item;
            public float Value;
        }

        /// <summary>
        /// From 0 (safe) to 5
        /// </summary>
        public int Danger;

        /// <summary>
        /// Color on the map
        /// </summary>
        public Color32 Color;

        /// <summary>
        /// Multiplies the light of the ambient
        /// </summary>
        public Color Light = UnityEngine.Color.white;

        /// <summary>
        /// Model that floats on the air
        /// </summary>
        public string Particle;

        /// <summary>
        /// Speed of the particle on the vertical: snow falls and embers rise
        /// </summary>
        public float ParticleSpeed;

        /// <summary>
        /// Chance of a cell to have a decoration, and to have a resource
        /// </summary>
        public float Decor, Resource;

        public Weight<string>[] Models = { };
        public Weight<Material>[] Materials = { };
        public PointKind[] Points = { };

        private static Weight<T> W<T>(T item, float value) => new Weight<T> { Item = item, Value = value };

        public static RegionInfo Get(Region region) => All[region];

        public static readonly IReadOnlyDictionary<Region, RegionInfo> All = new Dictionary<Region, RegionInfo>
        {
            [Region.Crater] = new RegionInfo
            {
                Danger = 0,
                Color = new Color32(62, 62, 96, 255),
                Particle = "Mote", ParticleSpeed = .1f,
                Decor = .02f, Resource = .008f,
                Models = new[] { W("Pebbles", 3f), W("RockSmall", 1f) },
                Materials = new[] { W(Material.Stone, 2f), W(Material.Copper, 1f) }
            },
            [Region.Dust] = new RegionInfo
            {
                Danger = 1,
                Color = new Color32(124, 84, 78, 255),
                Light = new Color(1.05f, .98f, .92f),
                Particle = "Mote", ParticleSpeed = .15f,
                Decor = .07f, Resource = .016f,
                Models = new[] { W("Pebbles", 5f), W("RockSmall", 3f), W("RockBig", 1f), W("DryBush", 2f), W("Bones", .4f), W("Cactus", 1f) },
                Materials = new[] { W(Material.Stone, 3f), W(Material.Copper, 3f), W(Material.Coal, 3f), W(Material.Iron, 2.5f), W(Material.Sand, 2f) },
                Points = new[] { PointKind.Camp, PointKind.SmallWreck, PointKind.Skeleton, PointKind.Meteor, PointKind.Ruins }
            },
            [Region.Frost] = new RegionInfo
            {
                Danger = 2,
                Color = new Color32(150, 200, 232, 255),
                Light = new Color(.85f, 1f, 1.25f),
                Particle = "Snow", ParticleSpeed = -1.4f,
                Decor = .08f, Resource = .017f,
                Models = new[] { W("SnowPile", 4f), W("IceSpike", 3f), W("IceSpikeBig", 1f), W("FrozenTree", 1.5f), W("RockSmall", 1f) },
                Materials = new[] { W(Material.Ice, 5f), W(Material.Iron, 2f), W(Material.Titanium, 2f), W(Material.Diamond, .5f) },
                Points = new[] { PointKind.Camp, PointKind.SmallWreck, PointKind.Skeleton, PointKind.Nest, PointKind.Ruins }
            },
            [Region.Spore] = new RegionInfo
            {
                Danger = 2,
                Color = new Color32(70, 146, 110, 255),
                Light = new Color(.85f, 1.15f, 1.05f),
                Particle = "Spore", ParticleSpeed = .45f,
                Decor = .16f, Resource = .02f,
                Models = new[] { W("MushroomSmall", 5f), W("MushroomBig", 2f), W("Fern", 5f), W("GlowPlant", 3f), W("Log", .6f) },
                Materials = new[] { W(Material.Wood, 5f), W(Material.Biomass, 4f), W(Material.Coal, 1f), W(Material.Copper, 1f) },
                Points = new[] { PointKind.MushroomRing, PointKind.Ruins, PointKind.Camp, PointKind.Nest }
            },
            [Region.Graveyard] = new RegionInfo
            {
                Danger = 3,
                Color = new Color32(122, 128, 146, 255),
                Light = new Color(.95f, .95f, 1.02f),
                Particle = "Mote", ParticleSpeed = .1f,
                Decor = .09f, Resource = .02f,
                Models = new[] { W("HullPanel", 3f), W("Debris", 5f), W("Barrel", 2f), W("BrokenAntenna", 1f), W("Engine", .7f), W("RockSmall", 1f) },
                Materials = new[] { W(Material.Scrap, 6f), W(Material.Steel, 2f), W(Material.EletronicParts, 1.5f), W(Material.Iron, 1f) },
                Points = new[] { PointKind.BigWreck, PointKind.SmallWreck, PointKind.SmallWreck, PointKind.Camp, PointKind.Nest }
            },
            [Region.Ash] = new RegionInfo
            {
                Danger = 3,
                Color = new Color32(150, 62, 44, 255),
                Light = new Color(1.3f, .85f, .7f),
                Particle = "Ember", ParticleSpeed = .9f,
                Decor = .08f, Resource = .019f,
                Models = new[] { W("AshRock", 4f), W("ObsidianSpire", 2f), W("Vent", 1.2f), W("BurntTree", 2f), W("Bones", .6f) },
                Materials = new[] { W(Material.Coal, 4f), W(Material.Sulfur, 4f), W(Material.Gold, 1.6f), W(Material.Iron, 2f) },
                Points = new[] { PointKind.Meteor, PointKind.Ruins, PointKind.Skeleton, PointKind.Nest }
            },
            [Region.Toxic] = new RegionInfo
            {
                Danger = 4,
                Color = new Color32(150, 178, 48, 255),
                Light = new Color(1f, 1.15f, .75f),
                Particle = "Bubble", ParticleSpeed = .7f,
                Decor = .09f, Resource = .018f,
                Models = new[] { W("ToxicBarrel", 2f), W("Tentacle", 2f), W("AcidPod", 3f), W("Pebbles", 2f), W("RockBig", 1f) },
                Materials = new[] { W(Material.Uranium, 2.5f), W(Material.Sulfur, 2f), W(Material.Gold, 1.5f), W(Material.Biomass, 1.5f) },
                Points = new[] { PointKind.Ruins, PointKind.Nest, PointKind.SmallWreck, PointKind.Meteor }
            },
            [Region.Crystal] = new RegionInfo
            {
                Danger = 4,
                Color = new Color32(176, 96, 220, 255),
                Light = new Color(1.1f, .88f, 1.3f),
                Particle = "Spark", ParticleSpeed = .3f,
                Decor = .10f, Resource = .018f,
                Models = new[] { W("CrystalSmall", 5f), W("CrystalSpire", 2f), W("RockSmall", 2f), W("CrystalPlant", 2f) },
                Materials = new[] { W(Material.NebulaCrystal, 3f), W(Material.Diamond, 1.6f), W(Material.Titanium, 2f), W(Material.Stone, 1f) },
                Points = new[] { PointKind.CrystalGarden, PointKind.Meteor, PointKind.Nest, PointKind.Ruins }
            },
            [Region.Hive] = new RegionInfo
            {
                Danger = 5,
                Color = new Color32(158, 44, 84, 255),
                Light = new Color(1.25f, .8f, .9f),
                Particle = "Spore", ParticleSpeed = .3f,
                Decor = .12f, Resource = .017f,
                Models = new[] { W("HiveGrowth", 4f), W("HiveEgg", 2f), W("HiveSpire", 1.6f), W("Tentacle", 2f), W("Bones", 1.5f) },
                Materials = new[] { W(Material.Biomass, 5f), W(Material.Gold, 1.5f), W(Material.Uranium, 1f), W(Material.NebulaCrystal, 1f) },
                Points = new[] { PointKind.Nest, PointKind.Nest, PointKind.Skeleton, PointKind.SmallWreck }
            },
            [Region.Edge] = new RegionInfo { Danger = 5, Color = new Color32(20, 20, 32, 255), Particle = "Mote" }
        };
    }
}
