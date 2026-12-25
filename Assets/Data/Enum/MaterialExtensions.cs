namespace Assets.Data.Enum
{
    public static class MaterialExtensions
    {
        /// <summary>
        /// Gases and water, that go by the same pipe
        /// </summary>
        public static bool IsFluid(this Material material)
        {
            return material == Material.Water || material == Material.Hydrogen ||
                material == Material.Oxygen || material == Material.Carbon;
        }

        /// <summary>
        /// Type of pipe that carries the material
        /// </summary>
        public static CategoryItemEnum GetPipe(this Material material)
        {
            if (material == Material.Energy) return CategoryItemEnum.Wire;

            return material.IsFluid() ? CategoryItemEnum.Gas : CategoryItemEnum.Transport;
        }

        public static bool IsPipe(this CategoryItemEnum category)
        {
            return category == CategoryItemEnum.Wire || category == CategoryItemEnum.Gas || category == CategoryItemEnum.Transport;
        }
    }
}
