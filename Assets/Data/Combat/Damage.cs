using Assets.Data.Enum;
using UnityEngine;

namespace Assets.Data.Combat
{
    /// <summary>
    /// One hit. The direction and the force say where the blood and the pieces go
    /// </summary>
    public readonly struct Damage
    {
        public readonly float Amount;
        public readonly DamageType Type;
        public readonly TeamEnum From;
        public readonly Vector3 Point;
        public readonly Vector3 Direction;
        public readonly float Force;

        public Damage(float amount, DamageType type, TeamEnum from, Vector3 point, Vector3 direction, float force = 1f)
        {
            Amount = amount;
            Type = type;
            From = from;
            Point = point;
            Direction = direction.sqrMagnitude > 0 ? direction.normalized : Vector3.up;
            Force = force;
        }

        public Damage WithAmount(float amount)
        {
            return new Damage(amount, Type, From, Point, Direction, Force);
        }
    }
}
