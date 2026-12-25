using Assets.Data.Enum;
using Assets.Data.Util;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Material = Assets.Data.Enum.Material;

namespace Assets.Data.Model
{
    [CreateAssetMenu(fileName = "Machine", menuName = "Items/Machine")]
    public class MachineModel : ScriptableObject
    {
        public int MaxBuffer;
        [Tooltip("Energy for each second of work: made by the generators and used by the others")] public int Power;
        public int MaxProcessTime;
        [Tooltip("Key of the name and of the description on the locale files")] public string Title;
        public CategoryItemEnum Category;
        [Tooltip("Position on the list of its category")] public int Order;
        public Sprite Icon;
        public GameObject Prefab;
        [TextArea] public string Description;
        public List<ResourcesToBuildObject> ResourcesToBuild = new List<ResourcesToBuildObject>();
        public List<ResourcesToBuildObject> Inputs = new List<ResourcesToBuildObject>();
        public List<ResourcesToBuildObject> Outputs = new List<ResourcesToBuildObject>();
        [Tooltip("When there is more than one, the player chooses it")] public List<RecipeModel> Recipes = new List<RecipeModel>();
        [Tooltip("How much of each material fits inside")] public int Capacity;
        [Tooltip("Stores any material that isn't a gas or a liquid")] public bool StoresSolids;
        [Tooltip("The energy follows the light of the sun")] public bool NeedsSun;
        [Tooltip("Works faster over a deposit of the same material")] public bool Mines;

        [Tooltip("Damage until it's destroyed")] public float Health = 100;
        [Tooltip("Enemies come from far to attack it, and don't wait for it to be on the way")] public bool IsTarget = true;
        [Tooltip("Hurts everything around when it's destroyed")] public float ExplosionRadius;

        public string Name => Translate("Item", Title);

        public string Details => Translate("ItemDescription", Description);

        /// <summary>
        /// All recipes, or only the one of the machine when there is nothing to choose
        /// </summary>
        public IReadOnlyList<RecipeModel> GetRecipes()
        {
            if (Recipes.Count > 0) return Recipes;

            return new[] { new RecipeModel { Time = MaxProcessTime, Inputs = WithoutEnergy(Inputs), Outputs = WithoutEnergy(Outputs) } };
        }

        /// <summary>
        /// Check if the machine sends or receives something by this type of pipe
        /// </summary>
        public bool Uses(CategoryItemEnum pipe)
        {
            if (Category == pipe) return true;
            if (pipe == CategoryItemEnum.Wire && Power > 0) return true;
            if (pipe == CategoryItemEnum.Transport && StoresSolids) return true;

            return Inputs.Concat(Outputs)
                .Concat(Recipes.SelectMany(x => x.Inputs.Concat(x.Outputs)))
                .Any(x => x.Material.GetPipe() == pipe);
        }

        private static List<ResourcesToBuildObject> WithoutEnergy(IEnumerable<ResourcesToBuildObject> items)
        {
            return items.Where(x => x.Material != Material.Energy).ToList();
        }

        private string Translate(string section, string other)
        {
            var text = Locale.Translate[section]?[Title];
            return string.IsNullOrEmpty(text) ? other : text;
        }

        [Serializable]
        public class ResourcesToBuildObject
        {
            public Material Material;
            public int Amount;
        }
    }
}
