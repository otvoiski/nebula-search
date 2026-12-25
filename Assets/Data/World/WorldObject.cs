using System;
using System.Collections.Generic;
using UnityEngine;
using Material = Assets.Data.Enum.Material;

namespace Assets.Data.World
{
    public enum WorldObjectKind
    {
        Decor,
        Resource,
        Crate,
        Beacon,
        Log,
        Monolith,
        ShipConsole
    }

    public enum PointKind
    {
        Beacon,
        Monolith,
        Camp,
        SmallWreck,
        BigWreck,
        Ruins,
        Skeleton,
        Meteor,
        MushroomRing,
        CrystalGarden,
        Nest
    }

    /// <summary>
    /// Something that was put on the map. It exists even when the player is far and nothing is drawn
    /// </summary>
    public class WorldObject
    {
        public int Id;
        public WorldObjectKind Kind;
        public string Model;
        public Vector3 Position;
        public float Angle;
        public float Scale = 1;

        /// <summary>
        /// Only on resources
        /// </summary>
        public ResourceNode Node;

        /// <summary>
        /// The crate was opened, the beacon was turned on or the log was read
        /// </summary>
        public bool IsUsed;

        /// <summary>
        /// Number of the log, or danger of the crate
        /// </summary>
        public int Value;

        public float Radius => WorldModels.GetRadius(Model) * Scale;
    }

    /// <summary>
    /// Interesting place of the map, that has many objects
    /// </summary>
    public class WorldPoint
    {
        public PointKind Kind;
        public Region Region;
        public Vector3 Position;
        public float Radius;
        public readonly List<WorldObject> Objects = new List<WorldObject>();
    }

    public enum EnemySpawnKind
    {
        Ambient,
        Wreck,
        Nest
    }

    /// <summary>
    /// Place where the enemies can appear
    /// </summary>
    public class EnemySpawnPoint
    {
        public Vector3 Position;
        public Region Region;
        public EnemySpawnKind Kind;

        /// <summary>
        /// From 1 to 5
        /// </summary>
        public int Danger;
    }

    /// <summary>
    /// Resource that can be collected by the player or by a machine, even far from the player
    /// </summary>
    public class ResourceNode
    {
        /// <summary>
        /// Days until the resource appears again
        /// </summary>
        public const int DaysToGrow = 3;

        public int Id;
        public Material Material;
        public Vector3 Position;
        public int MaxAmount;
        public int DepletedDay;

        /// <summary>
        /// Brought by an event, so it doesn't grow again
        /// </summary>
        public bool IsTemporary;

        public int Amount { get; private set; }

        public event Action Changed;

        public ResourceNode(int id, Material material, Vector3 position, int amount)
        {
            Id = id;
            Material = material;
            Position = position;
            Amount = MaxAmount = amount;
        }

        /// <summary>
        /// Remove from the ground, and return how much was removed
        /// </summary>
        public int Extract(int amount)
        {
            amount = Mathf.Clamp(amount, 0, Amount);
            if (amount == 0) return 0;

            Set(Amount - amount, DayService.Instance != null ? DayService.Instance.Day : 0);
            return amount;
        }

        public void Set(int amount, int day)
        {
            Amount = Mathf.Clamp(amount, 0, MaxAmount);
            DepletedDay = day;
            Changed?.Invoke();
        }

        /// <summary>
        /// The closest one that still has something, of the material or of any, or null
        /// </summary>
        public static ResourceNode FindNearest(Vector3 position, float radius, Material? material = null)
        {
            return WorldService.Instance == null ? null : WorldService.Instance.Map.FindNearest(position, radius, material);
        }
    }
}
