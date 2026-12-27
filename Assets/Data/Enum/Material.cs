namespace Assets.Data.Enum
{
    public enum Material
    {
        #region Normal

        Energy,
        Water,
        Ice,
        Stone,
        Wood,

        #endregion Normal

        #region Gases

        Hydrogen,
        Oxygen,
        Carbon,

        #endregion Gases

        #region Mines

        Coal,
        Steel,
        Copper,
        Iron,
        Gold,
        Diamond,

        #endregion Mines

        #region Others

        EletronicParts,
        Cable,
        Pipe,

        #endregion Others

        // The number is saved on the items of the game, so it never changes.
        // 100 to 119: found on the world, 120 to 159: made by machines, 160 to 179: left by enemies

        #region World

        Titanium = 100,
        Uranium = 101,
        Sulfur = 102,
        NebulaCrystal = 103,
        Scrap = 104,
        Biomass = 105,

        #endregion World

        #region Made by machines

        Sand = 120,
        Glass = 121,
        Silicon = 122,
        Circuit = 123,
        Plastic = 124,
        BatteryCell = 125,
        Ammo = 126,
        Concrete = 127,
        Explosive = 128,
        NuclearFuel = 129,
        Rocket = 130,
        Vegetable = 131,
        Soup = 132,
        Stew = 133,

        #endregion Made by machines

        #region Left by enemies

        AlienMeat = 160

        #endregion Left by enemies
    }
}