using System.Collections.Generic;
using System.Linq;
using Assets.Data.Enum;

namespace Assets.Data.Combat
{
    public enum WeaponShotEnum
    {
        Bullet,
        Pierce,
        Grenade,
        Flame,
        Blade
    }

    /// <summary>
    /// One weapon of the player. The Id is also the name of the model, the icon and the sound
    /// </summary>
    public class WeaponModel
    {
        public string Id;
        public WeaponShotEnum Shot;
        public DamageType Type = DamageType.Bullet;
        public float Damage;

        /// <summary>
        /// Seconds between the shots
        /// </summary>
        public float Delay;

        public float Range;
        public int Pellets = 1;

        /// <summary>
        /// Degrees to each side
        /// </summary>
        public float Spread;

        public float Force = 1f;

        /// <summary>
        /// Shots that can be carried. Zero never ends
        /// </summary>
        public int MaxAmmo;

        /// <summary>
        /// The wave that gives it. Zero is with the player since the start
        /// </summary>
        public int Wave;

        public string Color = "fire_light";
        public float Shake = .02f;

        public static readonly IReadOnlyList<WeaponModel> All = new List<WeaponModel>
        {
            new WeaponModel
            {
                Id = "Pulsar", Shot = WeaponShotEnum.Bullet, Damage = 13, Delay = .2f, Range = 13, Spread = 1.5f, Force = 1.2f, Color = "plasma"
            },
            new WeaponModel
            {
                Id = "Saw", Shot = WeaponShotEnum.Blade, Type = DamageType.Blade, Damage = 7, Delay = .08f, Range = 1.05f, Force = .3f, Shake = .012f
            },
            new WeaponModel
            {
                Id = "Grinder", Shot = WeaponShotEnum.Bullet, Damage = 10, Delay = .75f, Range = 7.5f, Pellets = 9, Spread = 13, Force = 3.2f, MaxAmmo = 48, Shake = .11f
            },
            new WeaponModel
            {
                Id = "Shredder", Shot = WeaponShotEnum.Bullet, Damage = 9, Delay = .07f, Range = 12, Spread = 4.5f, MaxAmmo = 320, Wave = 1, Shake = .025f
            },
            new WeaponModel
            {
                Id = "Boomer", Shot = WeaponShotEnum.Grenade, Type = DamageType.Explosion, Damage = 85, Delay = .8f, Range = 8, Force = 6, MaxAmmo = 20, Wave = 2, Shake = .06f
            },
            new WeaponModel
            {
                Id = "Forge", Shot = WeaponShotEnum.Flame, Type = DamageType.Fire, Damage = 3.2f, Delay = .06f, Range = 3.6f, Spread = 16, Force = .2f, MaxAmmo = 400, Wave = 3, Shake = .008f
            },
            new WeaponModel
            {
                Id = "Lance", Shot = WeaponShotEnum.Pierce, Type = DamageType.Electric, Damage = 170, Delay = 1.2f, Range = 18, Force = 6, MaxAmmo = 14, Wave = 4, Color = "plasma_light", Shake = .16f
            }
        };

        public static WeaponModel Get(string id)
        {
            return All.Single(x => x.Id == id);
        }
    }
}
