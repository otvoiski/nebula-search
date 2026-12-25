using System;
using System.Collections.Generic;
using System.Linq;
using Assets.Data.World;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Assets.Data.Combat
{
    /// <summary>
    /// Experience and missions given by the enemies, and the part of the combat on the saved game
    /// </summary>
    public class CombatProgress : MonoBehaviour, ISaveable
    {
        private const int XpByCost = 2;

        [Serializable]
        private class SavedWeapon
        {
            public string Id;
            public int Ammo;
        }

        [Serializable]
        private class Saved
        {
            public float Health;
            public string Weapon;
            public List<SavedWeapon> Weapons;
            public int Wave;
            public float Timer;
            public float Alert;
            public int Hordes;
            public bool HasAlert;
            public List<RoamService.SavedPlace> Places;
        }

        public string SaveKey => "combat";

        private void Start()
        {
            EnemyService.Killed += OnKilled;
            SaveService.Register(this);
        }

        private void OnDestroy()
        {
            EnemyService.Killed -= OnKilled;
            SaveService.Unregister(this);
        }

        private static void OnKilled(EnemyService enemy, Damage damage)
        {
            GameHandler.Progress.AddXp(enemy.Type.Cost * XpByCost);
            ObjectiveService.Report("kill", enemy.Type.Id, 1);
        }

        public string Save()
        {
            var player = PlayerCombatService.Instance;
            var waves = WaveService.Instance;
            var alert = AlertService.Instance;
            return JsonUtility.ToJson(new Saved
            {
                Health = player.Health.IsDead ? 1 : player.Health.Current / player.Health.Max,
                Weapon = player.Weapon.Current.Id,
                Weapons = player.Weapon.Weapons.Select(x => new SavedWeapon { Id = x.Id, Ammo = player.Weapon.GetAmmo(x.Id) }).ToList(),

                // A wave that wasn't over starts again
                Wave = waves.IsFighting ? waves.Wave - 1 : waves.Wave,
                Timer = waves.IsFighting ? AlertService.FirstWarning : alert.IsComing ? alert.Timer : 0,
                Alert = alert.Level,
                Hordes = alert.Hordes,
                HasAlert = true,
                Places = RoamService.Instance.Save()
            });
        }

        public void Load(string json)
        {
            var saved = JsonUtility.FromJson<Saved>(json);
            var player = PlayerCombatService.Instance;

            foreach (var enemy in EnemyService.All.ToList()) Object.Destroy(enemy.gameObject);
            RoamService.Instance.Load(saved.Places);
            WaveService.Instance.Restore(saved.Wave);

            // Before the ship, the timer was the clock of the waves
            if (saved.HasAlert) AlertService.Instance.Restore(saved.Alert, saved.Hordes, saved.Timer);
            else AlertService.Instance.Reset();

            player.Restore(saved.Health);
            player.Weapon.Clear();
            foreach (var weapon in saved.Weapons.Where(x => WeaponModel.All.Any(y => y.Id == x.Id)))
                player.Weapon.SetAmmo(weapon.Id, weapon.Ammo);
            if (!player.Weapon.Select(saved.Weapon)) player.Weapon.Select(WeaponModel.All[0].Id);
        }
    }
}
