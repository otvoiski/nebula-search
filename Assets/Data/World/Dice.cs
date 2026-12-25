namespace Assets.Data.World
{
    /// <summary>
    /// Random numbers that are always the same for the same seed, so the map never needs to be saved
    /// </summary>
    public class Dice
    {
        private uint _state;

        public Dice(int seed)
        {
            _state = Mix((uint)seed);
            if (_state == 0) _state = 1;
        }

        public Dice(int seed, int x, int y) : this((int)Mix((uint)seed ^ Mix((uint)x * 0x9E3779B1u ^ Mix((uint)y + 0x85EBCA77u))))
        {
        }

        /// <summary>
        /// From 0 to 1, without the 1
        /// </summary>
        public float Next()
        {
            _state ^= _state << 13;
            _state ^= _state >> 17;
            _state ^= _state << 5;
            return (_state >> 8) / 16777216f;
        }

        public float Range(float min, float max) => min + (max - min) * Next();

        /// <summary>
        /// The maximum isn't included
        /// </summary>
        public int Range(int min, int max) => min + (int)((max - min) * Next());

        public T Pick<T>(T[] items) => items[Range(0, items.Length)];

        private static uint Mix(uint value)
        {
            value = (value ^ (value >> 16)) * 0x7FEB352Du;
            value = (value ^ (value >> 15)) * 0x846CA68Bu;
            return value ^ (value >> 16);
        }
    }
}
