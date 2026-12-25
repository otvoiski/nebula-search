using UnityEngine;

namespace Assets.Data.World
{
    /// <summary>
    /// Smooth random values over the map, from 0 to 1
    /// </summary>
    public static class Noise
    {
        public static float Get(int seed, float x, float y, float size)
        {
            x /= size;
            y /= size;
            var left = Mathf.FloorToInt(x);
            var bottom = Mathf.FloorToInt(y);
            var right = Smooth(x - left);
            var top = Smooth(y - bottom);

            return Mathf.Lerp(
                Mathf.Lerp(Corner(seed, left, bottom), Corner(seed, left + 1, bottom), right),
                Mathf.Lerp(Corner(seed, left, bottom + 1), Corner(seed, left + 1, bottom + 1), right),
                top);
        }

        private static float Smooth(float value) => value * value * (3 - 2 * value);

        private static float Corner(int seed, int x, int y)
        {
            unchecked
            {
                var value = (uint)seed * 374761393u + (uint)x * 668265263u + (uint)y * 2246822519u;
                value = (value ^ (value >> 13)) * 1274126177u;
                value = (value ^ (value >> 16)) * 2654435761u;
                return ((value ^ (value >> 15)) & 0xFFFFFF) / 16777216f;
            }
        }
    }
}
