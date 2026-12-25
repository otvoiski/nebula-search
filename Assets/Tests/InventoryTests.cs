using System.Linq;
using Assets.Data.Enum;
using Assets.Data.Model;
using NUnit.Framework;

namespace Assets.Tests
{
    public class InventoryTests
    {
        private InventoryModel _inventory;

        [SetUp]
        public void SetUp()
        {
            _inventory = new InventoryModel();
            _inventory.Add(Material.Copper, 5);
            _inventory.Add(Material.Cable, 2);
        }

        [Test]
        public void SpendsTheWholeCost()
        {
            Assert.IsTrue(_inventory.TryConsume(new[] { Cost(Material.Copper, 3), Cost(Material.Cable, 1) }));

            Assert.AreEqual(2, _inventory.GetAmount(Material.Copper));
            Assert.AreEqual(1, _inventory.GetAmount(Material.Cable));
        }

        [Test]
        public void SpendsNothingWhenAnyMaterialIsMissing()
        {
            Assert.IsFalse(_inventory.TryConsume(new[] { Cost(Material.Copper, 3), Cost(Material.Coal, 1) }));

            Assert.AreEqual(5, _inventory.GetAmount(Material.Copper));
        }

        [Test]
        public void SumsRepeatedMaterials()
        {
            Assert.IsFalse(_inventory.TryConsume(new[] { Cost(Material.Copper, 3), Cost(Material.Copper, 3) }));

            Assert.AreEqual(5, _inventory.GetAmount(Material.Copper));
        }

        [Test]
        public void ForgetsMaterialsThatRunOut()
        {
            Assert.IsTrue(_inventory.TryConsume(new[] { Cost(Material.Cable, 2) }));

            Assert.IsFalse(_inventory.Items.Any(x => x.Key == Material.Cable));
        }

        private static MachineModel.ResourcesToBuildObject Cost(Material material, int amount)
        {
            return new MachineModel.ResourcesToBuildObject { Material = material, Amount = amount };
        }
    }
}
