using System.Collections.Generic;
using System.Linq;

namespace Assets.Data.Combat
{
    public enum EnemyAttackEnum
    {
        Bite,
        Leap,
        Spit,
        Burst,
        Sting,
        Slam,
        Birth,
        Boss
    }

    /// <summary>
    /// One kind of enemy
    /// </summary>
    public class EnemyModel
    {
        // Only on the map
        private const int NoWave = int.MaxValue;

        public string Id;
        public EnemyAttackEnum Attack;
        public float Scale = 1f;
        public float Health;
        public float Speed;
        public float Damage;
        public float Range;
        public float Cooldown;

        /// <summary>
        /// Time between the start of the attack and the hit, to run away
        /// </summary>
        public float Windup = .25f;

        public float Radius = .3f;
        public float Height = .6f;

        /// <summary>
        /// Above the floor, for the ones that fly
        /// </summary>
        public float Flight;

        /// <summary>
        /// How hard it is to push
        /// </summary>
        public float Weight = 1f;

        public string Blood = "blood";
        public int Chunks;

        /// <summary>
        /// Part of the budget of a wave, and also the experience
        /// </summary>
        public int Cost;

        public int FirstWave;

        /// <summary>
        /// Bigger, stronger and red
        /// </summary>
        public bool IsElite;

        public static readonly IReadOnlyList<EnemyModel> All = new List<EnemyModel>
        {
            new EnemyModel
            {
                Id = "Larva", Attack = EnemyAttackEnum.Bite, Scale = 1.2f, Health = 8, Speed = 3.4f, Damage = 3, Range = .35f, Cooldown = .8f,
                Radius = .16f, Height = .25f, Weight = .5f, Chunks = 2, Cost = 1, FirstWave = 2
            },
            new EnemyModel
            {
                Id = "Crawler", Attack = EnemyAttackEnum.Bite, Health = 26, Speed = 4f, Damage = 6, Range = .45f, Cooldown = .9f,
                Radius = .28f, Height = .5f, Chunks = 5, Cost = 2, FirstWave = 1
            },
            new EnemyModel
            {
                Id = "Leaper", Attack = EnemyAttackEnum.Leap, Scale = 1.1f, Health = 40, Speed = 4.6f, Damage = 12, Range = 4.5f, Cooldown = 2.2f, Windup = .45f,
                Radius = .28f, Height = .7f, Chunks = 6, Cost = 3, FirstWave = 2
            },
            new EnemyModel
            {
                Id = "Spitter", Attack = EnemyAttackEnum.Spit, Scale = 1.1f, Health = 46, Speed = 2.6f, Damage = 9, Range = 5.5f, Cooldown = 2.4f, Windup = .5f,
                Radius = .32f, Height = .8f, Blood = "acid", Chunks = 6, Cost = 4, FirstWave = 3
            },
            new EnemyModel
            {
                Id = "Bloater", Attack = EnemyAttackEnum.Burst, Scale = 1.1f, Health = 85, Speed = 2f, Damage = 45, Range = .9f, Cooldown = 9, Windup = .9f,
                Radius = .42f, Height = 1f, Weight = 2, Blood = "acid", Chunks = 14, Cost = 5, FirstWave = 4
            },
            new EnemyModel
            {
                Id = "Wasp", Attack = EnemyAttackEnum.Sting, Health = 24, Speed = 5f, Damage = 7, Range = 4.2f, Cooldown = 1.7f, Windup = .3f,
                Radius = .26f, Height = .3f, Flight = .85f, Weight = .6f, Blood = "acid", Chunks = 4, Cost = 3, FirstWave = 3
            },
            new EnemyModel
            {
                Id = "Brute", Attack = EnemyAttackEnum.Slam, Scale = 1.15f, Health = 340, Speed = 2.3f, Damage = 30, Range = 1.2f, Cooldown = 2.4f, Windup = .7f,
                Radius = .6f, Height = 1.5f, Weight = 6, Chunks = 20, Cost = 12, FirstWave = 5
            },
            new EnemyModel
            {
                Id = "Breeder", Attack = EnemyAttackEnum.Birth, Scale = 1.1f, Health = 230, Speed = 1.7f, Damage = 10, Range = 5f, Cooldown = 5f, Windup = .8f,
                Radius = .6f, Height = 1f, Weight = 5, Chunks = 18, Cost = 12, FirstWave = 6
            },
            new EnemyModel
            {
                Id = "Devourer", Attack = EnemyAttackEnum.Boss, Scale = 1.3f, Health = 2200, Speed = 2.2f, Damage = 34, Range = 1.7f, Cooldown = 2.6f, Windup = .8f,
                Radius = 1.05f, Height = 2.2f, Weight = 30, Chunks = 60, Cost = 60, FirstWave = 5
            },
            new EnemyModel
            {
                Id = "Nest", Attack = EnemyAttackEnum.Birth, Scale = 1.3f, Health = 520, Speed = 0, Damage = 0, Range = 8f, Cooldown = 5.5f, Windup = 1f,
                Radius = .95f, Height = 1.1f, Weight = 1000, Chunks = 40, Cost = 30, FirstWave = NoWave
            }
        };

        public bool IsNest => Id == "Nest";
        public bool IsBoss => Attack == EnemyAttackEnum.Boss;

        public EnemyModel CreateElite()
        {
            var elite = (EnemyModel)MemberwiseClone();
            elite.IsElite = true;
            elite.Scale *= 1.35f;
            elite.Radius *= 1.2f;
            elite.Height *= 1.35f;
            elite.Health *= 2.5f;
            elite.Damage *= 1.4f;
            elite.Weight *= 2;
            elite.Chunks *= 2;
            elite.Cost *= 3;
            return elite;
        }

        public static EnemyModel Get(string id)
        {
            return All.Single(x => x.Id == id);
        }
    }
}
