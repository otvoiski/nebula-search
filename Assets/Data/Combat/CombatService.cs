using System;
using System.Collections.Generic;
using Assets.Data.Enum;
using UnityEngine;

namespace Assets.Data.Combat
{
    /// <summary>
    /// Questions and attacks that any weapon, tower or enemy can use
    /// </summary>
    public static class CombatService
    {
        /// <summary>
        /// Height of the floor of the map
        /// </summary>
        public const float FloorHeight = -.5f;

        /// <summary>
        /// Every area attack, so the effects can be drawn: point, radius and hit
        /// </summary>
        public static event Action<Vector3, float, Damage> Exploded;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetAll()
        {
            Exploded = null;
        }

        /// <summary>
        /// Everyone alive that this side can hurt, until the distance on the floor
        /// </summary>
        public static List<HealthService> FindHostiles(TeamEnum from, Vector3 point, float distance)
        {
            var found = new List<HealthService>();
            foreach (var health in HealthService.All)
            {
                if (!health.IsDead && HealthService.IsHostile(from, health.Team) && GetDistance(point, health) <= distance)
                    found.Add(health);
            }
            return found;
        }

        /// <summary>
        /// The closest one alive that this side can hurt, or null
        /// </summary>
        public static HealthService FindClosestHostile(TeamEnum from, Vector3 point, float distance, Predicate<HealthService> filter = null)
        {
            HealthService closest = null;
            foreach (var health in HealthService.All)
            {
                if (health.IsDead || !HealthService.IsHostile(from, health.Team)) continue;

                var current = GetDistance(point, health);
                if (current > distance || filter != null && !filter(health)) continue;

                closest = health;
                distance = current;
            }
            return closest;
        }

        /// <summary>
        /// Distance on the floor to the border of the target
        /// </summary>
        public static float GetDistance(Vector3 point, HealthService health)
        {
            var offset = health.transform.position - point;
            offset.y = 0;
            return Mathf.Max(0, offset.magnitude - health.Radius);
        }

        /// <summary>
        /// Hurt everyone of the other side, less when far from the center. Returns how many were hurt
        /// </summary>
        public static int Explode(Vector3 point, float radius, float damage, TeamEnum from, DamageType type = DamageType.Explosion, float force = 4f)
        {
            var hits = 0;
            foreach (var health in FindHostiles(from, point, radius))
            {
                var power = 1 - .6f * GetDistance(point, health) / radius;
                if (health.Hit(new Damage(damage * power, type, from, health.Center, health.Center - point, force * power)))
                    hits++;
            }

            Exploded?.Invoke(point, radius, new Damage(damage, type, from, point, Vector3.up, force));
            return hits;
        }

        /// <summary>
        /// Something that blows up and hurts both sides, as an acid body
        /// </summary>
        public static void ExplodeAll(Vector3 point, float radius, float damage, DamageType type, float force = 4f)
        {
            foreach (var from in new[] { TeamEnum.Player, TeamEnum.Enemy })
            {
                foreach (var health in FindHostiles(from, point, radius))
                {
                    var power = 1 - .6f * GetDistance(point, health) / radius;
                    health.Hit(new Damage(damage * power, type, from, health.Center, health.Center - point, force * power));
                }
            }

            Exploded?.Invoke(point, radius, new Damage(damage, type, TeamEnum.Enemy, point, Vector3.up, force));
        }

        /// <summary>
        /// Shot that arrives at once, and stops on the first one hurt or on an obstacle.
        /// Returns where it ended, to draw the trail
        /// </summary>
        public static Vector3 Shoot(Vector3 origin, Vector3 direction, float distance, float damage, TeamEnum from, out HealthService target, DamageType type = DamageType.Bullet, float force = 1f, float width = .12f)
        {
            target = null;
            direction.Normalize();

            var hits = Physics.SphereCastAll(origin, width, direction, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

            foreach (var hit in hits)
            {
                var health = hit.collider.GetComponentInParent<HealthService>();

                // The shots pass over the things of the same side, and the floor is only touched because of the width
                if (health == null && hit.normal.y > .7f) continue;
                if (health != null && (health.IsDead || !HealthService.IsHostile(from, health.Team))) continue;

                // What is already touching the origin has no point
                var point = hit.distance > 0 ? origin + direction * hit.distance : origin;
                if (health != null && health.Hit(new Damage(damage, type, from, point, direction, force)))
                    target = health;
                return point;
            }

            return origin + direction * distance;
        }
    }
}
