using Assets.Data.Enum;
using UnityEngine;

namespace Assets.Data.World
{
    /// <summary>
    /// The lava and the acid burn who stands on them
    /// </summary>
    public class HazardService : MonoBehaviour
    {
        private const float Interval = .5f;
        private const float LavaDamage = 8;
        private const float AcidDamage = 5;

        private float _timer;

        public bool IsBurning { get; private set; }

        private void Update()
        {
            _timer += Time.deltaTime;
            if (_timer < Interval) return;
            _timer = 0;

            var world = WorldService.Instance;
            if (world.Player == null) return;

            var position = world.Player.position;
            var ground = world.Map.GetGround(position.x, position.z);
            IsBurning = WorldMap.IsDangerous(ground);
            if (!IsBurning) return;

            if (ground == Ground.Lava) WorldDamage.Burn(world.Player, LavaDamage, DamageType.Fire);
            else WorldDamage.Burn(world.Player, AcidDamage, DamageType.Acid);
            Chips.Create(ground == Ground.Lava ? "Ember" : "Bubble", position + Vector3.down * .3f, 5);
        }
    }
}
