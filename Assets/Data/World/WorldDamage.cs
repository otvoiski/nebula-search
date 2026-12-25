using Assets.Data.Combat;
using Assets.Data.Enum;
using UnityEngine;

namespace Assets.Data.World
{
    /// <summary>
    /// Damage made by the map, that hurts both sides
    /// </summary>
    public static class WorldDamage
    {
        /// <summary>
        /// Something that fell from the sky
        /// </summary>
        public static void Explode(Vector3 point, float radius, float amount)
        {
            // Only one of the sides draws the explosion
            CombatService.Explode(point, radius, amount, TeamEnum.Enemy);
            foreach (var enemy in CombatService.FindHostiles(TeamEnum.Player, point, radius))
                enemy.Hit(new Damage(amount, DamageType.Explosion, TeamEnum.Player, enemy.Center, enemy.Center - point, 4));
        }

        /// <summary>
        /// The ground hurts the player
        /// </summary>
        public static void Burn(Transform player, float amount, DamageType type)
        {
            var health = player.GetComponent<HealthService>();
            if (health != null) health.Hit(new Damage(amount, type, TeamEnum.Enemy, player.position, Vector3.up));
        }
    }
}
