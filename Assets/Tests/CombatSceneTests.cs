using System;
using System.Collections;
using System.IO;
using System.Linq;
using Assets.Data;
using Assets.Data.Combat;
using Assets.Data.Enum;
using Assets.Data.Util;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace Assets.Tests
{
    /// <summary>
    /// Fights on the prototype scene. Set NEBULA_SCREENSHOTS with a folder to also save what was drawn
    /// </summary>
    public class CombatSceneTests
    {
        private const string ScenePath = "Assets/Scene/Prototype.unity";

        private static readonly string[] EnemyIds = EnemyModel.All.Select(x => x.Id).ToArray();
        private static readonly string[] WeaponIds = WeaponModel.All.Select(x => x.Id).ToArray();

        private PlayerCombatService _player;
        private WaveService _waves;
        private RenderTexture _screen;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            Random.InitState(5);
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            Time.captureDeltaTime = .02f;
            yield return null;
            yield return null;

            _player = PlayerCombatService.Instance;
            _waves = WaveService.Instance;
            _waves.IsPaused = true;

            // The real mouse would turn the player
            _player.GetComponent<PlayerHandler>().enabled = false;

            // Free place, away from the machines
            Move(new Vector3(12, -.2f, 12));
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.captureDeltaTime = 0;
            foreach (var camera in Camera.allCameras) camera.targetTexture = null;
            if (_screen != null) _screen.Release();

            // They survive the scene, so the next test would have two of each
            Object.Destroy(GameObject.Find(ViewHandler.NAME));
            Object.Destroy(GameObject.Find("GAME HANDLER"));
            yield return null;
        }

        [UnityTest]
        public IEnumerator EnemyIsTornApart([ValueSource(nameof(EnemyIds))] string id)
        {
            var enemy = EnemyService.Create(id, Ahead(4));
            var parts = enemy.Body.Count;
            Assert.AreEqual(CombatArt.GetBody(id).Parts.Count, parts);
            yield return null;

            enemy.Health.Hit(Kill(enemy));
            Assert.GreaterOrEqual(GoreService.Instance.PieceCount, Mathf.Min(parts + enemy.Type.Chunks, GoreService.MaxPieces));
            Assert.Greater(GoreService.Instance.DropCount, 0);
            yield return Wait(1);

            Assert.IsTrue(enemy == null);
            Assert.IsFalse(EnemyService.All.Any(x => x.Type.Id == id));
            Assert.Greater(GoreService.Instance.StainCount, 10);
        }

        [UnityTest]
        public IEnumerator EnemyLosesPartsBeforeTheDeath()
        {
            var enemy = EnemyService.Create("Brute", Ahead(4));
            var parts = enemy.Body.Count;
            Assert.Less(enemy.Health.DamageTaken, 1);

            for (var i = 0; i < 12 && enemy.Body.Has("Armor"); i++)
            {
                enemy.Health.Hit(new Damage(60, DamageType.Bullet, TeamEnum.Player, enemy.Health.Center, Vector3.forward));
                yield return null;
            }

            Assert.IsFalse(enemy.Health.IsDead);
            Assert.Less(enemy.Body.Count, parts);
            Assert.AreEqual(1, enemy.Health.DamageTaken);
        }

        [UnityTest]
        public IEnumerator EnemyReachesAndHurtsThePlayer([ValueSource(nameof(EnemyIds))] string id)
        {
            EnemyService.Create(id, Ahead(6));

            for (var second = 0; second < 25 && _player.Health.Current >= PlayerCombatService.MaxHealth; second++)
                yield return Wait(1);

            Assert.Less(_player.Health.Current, PlayerCombatService.MaxHealth);
        }

        [UnityTest]
        public IEnumerator EnemiesAttackTheBaseOnTheWay()
        {
            Move(new Vector3(40, -.2f, 40));
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.transform.position = new Vector3(20, 0, 20);
            var health = HealthService.Add(wall, 50, TeamEnum.Base);

            EnemyService.Create("Crawler", new Vector3(20, 0, 24));
            yield return Wait(6);

            Assert.Less(health.Current, 50);
            Object.Destroy(wall);
        }

        [UnityTest]
        public IEnumerator BloaterExplodesOnTheOthers()
        {
            var bloater = EnemyService.Create("Bloater", Ahead(8));
            var other = EnemyService.Create("Crawler", Ahead(9));
            yield return null;

            bloater.Health.Hit(Kill(bloater));
            yield return null;

            Assert.IsTrue(other == null || other.Health.IsDead);
        }

        [UnityTest]
        public IEnumerator BreederLeavesLarvas()
        {
            var breeder = EnemyService.Create("Breeder", Ahead(8));
            yield return null;

            breeder.Health.Hit(Kill(breeder));
            yield return null;

            Assert.AreEqual(6, EnemyService.All.Count(x => x.Type.Id == "Larva"));
        }

        [UnityTest]
        public IEnumerator WeaponKills([ValueSource(nameof(WeaponIds))] string id)
        {
            _player.Weapon.Unlock(id);
            Assert.IsTrue(_player.Weapon.Select(id));

            var weapon = WeaponModel.Get(id);
            var enemy = EnemyService.Create("Crawler", Ahead(Mathf.Min(weapon.Range * .8f, 4)));
            _player.Health.DamageTaken = 0;

            for (var frame = 0; frame < 400 && enemy != null && !enemy.Health.IsDead; frame++)
            {
                _player.Weapon.Shoot(enemy.transform.position);
                yield return null;
            }

            Assert.IsTrue(enemy == null || enemy.Health.IsDead);
            if (weapon.MaxAmmo > 0) Assert.Less(_player.Weapon.GetAmmo(id), weapon.MaxAmmo);
        }

        [UnityTest]
        public IEnumerator EmptyWeaponDoesNotShoot()
        {
            _player.Weapon.Select("Grinder");
            _player.Weapon.SetAmmo("Grinder", 1);
            yield return Wait(.3f);

            Assert.IsTrue(_player.Weapon.Shoot(Ahead(3)));
            yield return Wait(1);
            Assert.IsFalse(_player.Weapon.Shoot(Ahead(3)));

            GameHandler.Inventory.Add(Data.Enum.Material.Ammo, 1);
            Assert.IsTrue(_player.Weapon.Reload());
            Assert.AreEqual(12, _player.Weapon.GetAmmo("Grinder"));
            Assert.AreEqual(0, GameHandler.Inventory.GetAmount(Data.Enum.Material.Ammo));
        }

        [UnityTest]
        public IEnumerator FireKeepsBurning()
        {
            var enemy = EnemyService.Create("Brute", Ahead(3));
            enemy.Health.Hit(new Damage(1, DamageType.Fire, TeamEnum.Player, enemy.Health.Center, Vector3.up));
            var before = enemy.Health.Current;
            yield return Wait(1);

            Assert.IsTrue(enemy.IsBurning);
            Assert.Less(enemy.Health.Current, before);
        }

        [UnityTest]
        public IEnumerator PlayerIsTornApartAndComesBack()
        {
            _player.Health.Hit(new Damage(1000, DamageType.Melee, TeamEnum.Enemy, _player.Health.Center, Vector3.right, 3));
            Assert.IsTrue(_player.Health.IsDead);
            Assert.Greater(GoreService.Instance.PieceCount, 10);
            Assert.IsFalse(_player.GetComponentsInChildren<Renderer>().Any(x => x.enabled));

            yield return Wait(PlayerCombatService.RespawnTime + .2f);

            Assert.IsFalse(_player.Health.IsDead);
            Assert.AreEqual(PlayerCombatService.MaxHealth, _player.Health.Current);
            Assert.Less(Vector3.Distance(_player.Home, _player.transform.position), .5f);
            Assert.IsTrue(_player.GetComponentsInChildren<Renderer>().All(x => x.enabled));
        }

        [UnityTest]
        public IEnumerator NothingHurtsDuringTheDodge()
        {
            var start = _player.transform.position;
            Assert.IsTrue(_player.Dodge(Vector3.right));
            Assert.IsFalse(_player.Dodge(Vector3.right));
            Assert.IsFalse(_player.Health.Hit(new Damage(10, DamageType.Melee, TeamEnum.Enemy, start, Vector3.right)));
            yield return Wait(.5f);

            Assert.Greater(_player.transform.position.x, start.x + 2);
            Assert.IsTrue(_player.Health.Hit(new Damage(10, DamageType.Melee, TeamEnum.Enemy, start, Vector3.right)));
        }

        [Test]
        public void WavesGetStronger()
        {
            CollectionAssert.AreEquivalent(new[] { "Crawler" }, WaveService.GetEnemies(1).Distinct());

            for (var wave = 1; wave <= 20; wave++)
            {
                var enemies = WaveService.GetEnemies(wave).Select(EnemyModel.Get).ToList();
                Assert.AreEqual(wave % WaveService.BossWave == 0 ? 1 : 0, enemies.Count(x => x.IsBoss));
                Assert.IsTrue(enemies.All(x => x.FirstWave <= wave));
                Assert.GreaterOrEqual(enemies.Where(x => !x.IsBoss).Sum(x => x.Cost), 8 + wave * 6);
            }
        }

        [UnityTest]
        public IEnumerator WaveEndsAndGivesTheNextWeapon()
        {
            var finished = 0;
            _waves.Finished += x => finished = x;
            _player.Health.DamageTaken = 0;
            _waves.StartWave(1);

            for (var i = 0; i < 40 && finished == 0; i++)
            {
                yield return Wait(.5f);
                foreach (var enemy in EnemyService.All.ToList()) enemy.Health.Hit(Kill(enemy));
            }

            Assert.AreEqual(1, finished);
            Assert.IsFalse(_waves.IsFighting);

            for (var i = 0; i < 20 && !_player.Weapon.Has("Shredder"); i++) yield return Wait(.5f);
            if (_player.Weapon.Has("Shredder")) yield break;

            // It waits on the floor, and the player needs to go there
            var pickup = PickupService.All.First(x => x.name == "PickupWeapon");
            Move(new Vector3(pickup.transform.position.x, -.2f, pickup.transform.position.z));
            yield return Wait(.5f);
            Assert.IsTrue(_player.Weapon.Has("Shredder"));
        }

        [Test]
        public void EverythingHasModelNameIconAndSound()
        {
            foreach (var enemy in EnemyModel.All)
            {
                Assert.IsNotEmpty(Locale.Translate["Enemy"][enemy.Id]);
                foreach (var part in CombatArt.GetBody(enemy.Id).Parts)
                    Assert.IsNotNull(CombatArt.GetMesh(part.Mesh), part.Mesh);
            }

            foreach (var weapon in WeaponModel.All)
            {
                Assert.IsNotEmpty(Locale.Translate["Weapon"][weapon.Id]);
                Assert.IsNotNull(CombatArt.GetMesh(weapon.Id), weapon.Id);
                Assert.IsNotNull(PixelUi.GetSprite($"Weapons/{weapon.Id}"), weapon.Id);
                Assert.IsNotNull(Resources.Load<AudioClip>($"Combat/Sounds/{weapon.Id.ToLower()}"), weapon.Id);
            }

            foreach (var mesh in new[] { "Meat0", "Meat1", "Meat2", "Bone", "Ribs", "Guts", "Eye", "Brain", "Heart", "Grenade", "Glob", "Sting", "PickupHealth", "PickupAmmo", "PickupWeapon", "PickupMaterial" })
                Assert.IsNotNull(CombatArt.GetMesh(mesh), mesh);
        }

        /// <summary>
        /// Many enemies at once, with every weapon. Also takes the pictures of the fight
        /// </summary>
        [UnityTest]
        public IEnumerator BigFight()
        {
            _screen = new RenderTexture(1920, 1080, 24);
            foreach (var camera in Camera.allCameras) camera.targetTexture = _screen;
            _player.GetComponent<PlayerHandler>().enabled = true;
            _player.transform.rotation = Quaternion.LookRotation(Vector3.forward);

            // All the kinds, one beside the other
            var shown = new System.Collections.Generic.List<EnemyService>();
            for (var i = 0; i < EnemyIds.Length; i++)
            {
                var enemy = EnemyService.Create(EnemyIds[i], _player.transform.position + new Vector3(4.2f - i % 5 * 2.1f, 0, -2.4f - i / 5 * -5.4f));
                enemy.enabled = false;
                shown.Add(enemy);
                enemy.transform.rotation = Quaternion.Euler(0, 40, 0);
            }
            yield return Wait(1);
            Save("1 enemies");
            foreach (var enemy in shown) Object.Destroy(enemy.gameObject);
            yield return null;

            _player.Health.DamageTaken = 0;
            foreach (var weapon in WeaponIds)
            {
                _player.Weapon.Unlock(weapon);
                _player.Weapon.Select(weapon);
                for (var i = 0; i < 9; i++)
                {
                    var side = Quaternion.Euler(0, 180 + i * 14 - 56, 0) * Vector3.forward;
                    EnemyService.Create(EnemyIds[i % 7], _player.transform.position + side * (weapon == "Saw" ? 1.6f : 3.6f));
                }

                for (var frame = 0; frame < 75; frame++)
                {
                    var target = EnemyService.All.OrderBy(x => Vector3.Distance(x.transform.position, _player.transform.position)).FirstOrDefault();
                    if (target != null) _player.Weapon.Shoot(target.transform.position);
                    yield return null;
                    if (frame == (weapon == "Boomer" ? 34 : weapon == "Lance" || weapon == "Grinder" ? 7 : 24)) Save($"2 {weapon}");
                }
            }
            Save("3 after");

            _waves.StartWave(10);
            for (var i = 0; i < 5; i++)
            {
                yield return Wait(1.5f);
                Save($"4 wave {i}");
            }

            var clock = System.Diagnostics.Stopwatch.StartNew();
            for (var i = 0; i < 100; i++) yield return null;
            Debug.Log($"Combat frame: {clock.Elapsed.TotalMilliseconds / 100:0.0} ms with {EnemyService.All.Count} enemies and {GoreService.Instance.PieceCount} pieces");

            foreach (var boss in EnemyService.All.Where(x => x.Type.IsBoss).ToList())
            {
                boss.Health.Hit(Kill(boss));
                yield return Wait(.12f);
                Save("5 boss");
            }

            _player.Health.DamageTaken = 1;
            _player.Health.Hit(new Damage(1000, DamageType.Explosion, TeamEnum.Enemy, _player.Health.Center, Vector3.right, 3));
            yield return Wait(.4f);
            Save("6 death");
            Assert.LessOrEqual(GoreService.Instance.PieceCount, GoreService.MaxPieces);
        }

        private void Move(Vector3 position)
        {
            var controller = _player.GetComponent<CharacterController>();
            controller.enabled = false;
            _player.transform.position = position;
            controller.enabled = true;
        }

        private Vector3 Ahead(float distance)
        {
            return _player.transform.position + _player.transform.forward * distance;
        }

        private static Damage Kill(EnemyService enemy)
        {
            return new Damage(enemy.Health.Max * 10, DamageType.Bullet, TeamEnum.Player, enemy.Health.Center, Vector3.forward, 3);
        }

        /// <summary>
        /// The time of each frame is fixed, so it doesn't depend on the computer
        /// </summary>
        private static IEnumerator Wait(float seconds)
        {
            for (var time = 0f; time < seconds; time += .02f) yield return null;
        }

        private void Save(string name)
        {
            var folder = Environment.GetEnvironmentVariable("NEBULA_SCREENSHOTS");
            if (string.IsNullOrEmpty(folder)) return;

            foreach (var camera in Camera.allCameras.OrderBy(x => x.depth)) camera.Render();

            RenderTexture.active = _screen;
            var image = new Texture2D(_screen.width, _screen.height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, _screen.width, _screen.height), 0, 0);
            RenderTexture.active = null;

            Directory.CreateDirectory(folder);
            File.WriteAllBytes(Path.Combine(folder, $"combat {name}.png"), image.EncodeToPNG());
            Object.Destroy(image);
        }
    }
}
