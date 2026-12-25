using System;
using System.Collections.Generic;
using Assets.Data.Enum;
using Assets.Data.World;
using UnityEngine;

namespace Assets.Data.Combat
{
    /// <summary>
    /// Life of the player, of an enemy or of something of the base.
    /// Who adds it decides what happens on the death: this component doesn't destroy the object
    /// </summary>
    public class HealthService : MonoBehaviour, ISaveable
    {
        private static readonly List<HealthService> _all = new List<HealthService>();

        /// <summary>
        /// Everything alive on the map
        /// </summary>
        public static IReadOnlyList<HealthService> All => _all;

        /// <summary>
        /// Any death, with the last hit
        /// </summary>
        public static event Action<HealthService, Damage> AnyDied;

        /// <summary>
        /// The hit with the damage that was really taken
        /// </summary>
        public event Action<Damage> Damaged;

        public event Action<Damage> Died;

        public event Action Changed;

        [SerializeField] private float _max = 100f;
        [SerializeField] private TeamEnum _team = TeamEnum.Base;

        public float Max => _max;
        public float Current { get; private set; }
        public TeamEnum Team => _team;
        public bool IsDead { get; private set; }

        /// <summary>
        /// Multiplies what is taken: 0 ignores everything
        /// </summary>
        public float DamageTaken { get; set; } = 1f;

        /// <summary>
        /// Enemies walk to it and attack. Without this it's only hurt when it's on the way
        /// </summary>
        public bool IsTarget { get; set; } = true;

        /// <summary>
        /// Size on the floor, to know the distance to its border
        /// </summary>
        public float Radius { get; set; } = .5f;

        /// <summary>
        /// Point that is aimed
        /// </summary>
        public Vector3 Center => transform.position + Vector3.up * CenterHeight;

        public float CenterHeight { get; set; } = .4f;

        // The events are static, so they would survive a play without the domain reload
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetAll()
        {
            _all.Clear();
            AnyDied = null;
        }

        /// <summary>
        /// Give health to an object, or change the one that it already has
        /// </summary>
        public static HealthService Add(GameObject target, float max, TeamEnum team)
        {
            var health = target.GetComponent<HealthService>();
            if (health == null) health = target.AddComponent<HealthService>();

            health._max = max;
            health._team = team;
            health.Current = max;
            health.IsDead = false;
            return health;
        }

        private void Awake()
        {
            Current = _max;
        }

        private void OnEnable()
        {
            _all.Add(this);
        }

        private void OnDisable()
        {
            _all.Remove(this);
        }

        /// <summary>
        /// Take a hit. Returns false when it changed nothing, as with a hit of the same side
        /// </summary>
        public bool Hit(Damage damage)
        {
            if (IsDead || !isActiveAndEnabled || !IsHostile(damage.From, _team)) return false;

            var amount = damage.Amount * DamageTaken;
            if (amount <= 0) return false;

            Current = Mathf.Max(0, Current - amount);
            IsDead = Current <= 0;
            damage = damage.WithAmount(amount);

            Damaged?.Invoke(damage);
            Changed?.Invoke();

            if (IsDead)
            {
                Died?.Invoke(damage);
                AnyDied?.Invoke(this, damage);
            }
            return true;
        }

        public void Heal(float amount)
        {
            if (IsDead || amount <= 0 || Current >= _max) return;

            Current = Mathf.Min(_max, Current + amount);
            Changed?.Invoke();
        }

        /// <summary>
        /// Come back to life with this part of the health, also used by the saved game
        /// </summary>
        public void Restore(float part = 1f)
        {
            IsDead = false;
            Current = Mathf.Clamp(_max * part, 1, _max);
            Changed?.Invoke();
        }

        #region Save

        [Serializable]
        private class Saved
        {
            public float Part;
        }

        public string SaveKey => "health";

        public string Save() => JsonUtility.ToJson(new Saved { Part = Current / _max });

        public void Load(string json) => Restore(JsonUtility.FromJson<Saved>(json).Part);

        #endregion Save

        /// <summary>
        /// The player and the base are on the same side
        /// </summary>
        public static bool IsHostile(TeamEnum from, TeamEnum to)
        {
            return (from == TeamEnum.Enemy) != (to == TeamEnum.Enemy);
        }
    }
}
