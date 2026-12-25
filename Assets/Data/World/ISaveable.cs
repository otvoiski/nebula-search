namespace Assets.Data.World
{
    /// <summary>
    /// Something with its own data on the saved game. Services use SaveService.Register,
    /// and the components of a machine are found alone
    /// </summary>
    public interface ISaveable
    {
        /// <summary>
        /// Name of the data, that can't change after the game is saved
        /// </summary>
        string SaveKey { get; }

        string Save();

        void Load(string json);
    }
}
