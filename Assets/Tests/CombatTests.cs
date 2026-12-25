using System.Collections;
using System.Linq;
using Assets.Data.Combat;
using Assets.Data.Enum;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Assets.Tests
{
    public class CombatTests
    {
        // Far from what other tests may have left on the scene
        private static readonly Vector3 Center = new Vector3(1000, 0, 1000);

        private GameObject _root;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("Combat test");
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Object.Destroy(_root);
            yield return null;
        }

        [Test]
        public void HitTakesHealthUntilTheDeath()
        {
            var enemy = Create(TeamEnum.Enemy, Vector3.zero, 10);
            var deaths = 0;
            enemy.Died += _ => deaths++;

            Assert.IsTrue(enemy.Hit(HitFrom(TeamEnum.Player, 4)));
            Assert.AreEqual(6, enemy.Current);
            Assert.IsFalse(enemy.IsDead);

            enemy.Hit(HitFrom(TeamEnum.Player, 20));
            Assert.AreEqual(0, enemy.Current);
            Assert.IsTrue(enemy.IsDead);

            Assert.IsFalse(enemy.Hit(HitFrom(TeamEnum.Player, 20)));
            Assert.AreEqual(1, deaths);
        }

        [Test]
        public void PlayerAndBaseAreOnTheSameSide()
        {
            var machine = Create(TeamEnum.Base, Vector3.zero, 10);

            Assert.IsFalse(machine.Hit(HitFrom(TeamEnum.Player, 5)));
            Assert.IsFalse(machine.Hit(HitFrom(TeamEnum.Base, 5)));
            Assert.AreEqual(10, machine.Current);

            Assert.IsTrue(machine.Hit(HitFrom(TeamEnum.Enemy, 5)));
            Assert.AreEqual(5, machine.Current);
        }

        [Test]
        public void HealStopsOnTheMaximum()
        {
            var player = Create(TeamEnum.Player, Vector3.zero, 10);
            player.Hit(HitFrom(TeamEnum.Enemy, 5));
            player.Heal(50);

            Assert.AreEqual(10, player.Current);
        }

        [Test]
        public void FindsTheClosestHostile()
        {
            Create(TeamEnum.Player, Vector3.right, 10);
            Create(TeamEnum.Enemy, Vector3.right * 5, 10);
            var closest = Create(TeamEnum.Enemy, Vector3.right * 3, 10);

            Assert.AreSame(closest, CombatService.FindClosestHostile(TeamEnum.Base, Center, 20));
            Assert.IsNull(CombatService.FindClosestHostile(TeamEnum.Base, Center, 2));
            Assert.AreEqual(2, CombatService.FindHostiles(TeamEnum.Base, Center, 20).Count);
        }

        [Test]
        public void ExplosionHurtsMoreInTheMiddle()
        {
            var close = Create(TeamEnum.Enemy, Vector3.zero, 100);
            var border = Create(TeamEnum.Enemy, Vector3.right * 3, 100);
            var far = Create(TeamEnum.Enemy, Vector3.right * 9, 100);
            var friend = Create(TeamEnum.Player, Vector3.zero, 100);

            Assert.AreEqual(2, CombatService.Explode(Center, 3, 50, TeamEnum.Player));

            Assert.Less(close.Current, border.Current);
            Assert.Less(border.Current, 100);
            Assert.AreEqual(100, far.Current);
            Assert.AreEqual(100, friend.Current);
        }

        [UnityTest]
        public IEnumerator ShotStopsOnTheFirstEnemy()
        {
            var friend = Create(TeamEnum.Base, Vector3.forward * 2, 100);
            var first = Create(TeamEnum.Enemy, Vector3.forward * 4, 100);
            var second = Create(TeamEnum.Enemy, Vector3.forward * 6, 100);
            yield return new WaitForFixedUpdate();

            var end = CombatService.Shoot(Center, Vector3.forward, 20, 10, TeamEnum.Player, out var target);

            Assert.AreSame(first, target);
            Assert.AreEqual(90, first.Current);
            Assert.AreEqual(100, friend.Current);
            Assert.AreEqual(100, second.Current);
            Assert.Less(end.z, Center.z + 4);
        }

        [UnityTest]
        public IEnumerator DestroyedObjectsLeaveTheList()
        {
            var enemy = Create(TeamEnum.Enemy, Vector3.zero, 10);
            CollectionAssert.Contains(HealthService.All, enemy);

            Object.Destroy(enemy.gameObject);
            yield return null;

            Assert.IsFalse(HealthService.All.Any(x => x == null || x == enemy));
        }

        private HealthService Create(TeamEnum team, Vector3 position, float max)
        {
            var item = GameObject.CreatePrimitive(PrimitiveType.Cube);
            item.transform.parent = _root.transform;
            item.transform.position = Center + position;
            return HealthService.Add(item, max, team);
        }

        private static Damage HitFrom(TeamEnum team, float amount)
        {
            return new Damage(amount, DamageType.Bullet, team, Vector3.zero, Vector3.forward);
        }
    }
}
