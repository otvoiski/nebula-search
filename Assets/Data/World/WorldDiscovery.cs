using System;
using System.Collections;
using UnityEngine;

namespace Assets.Data.World
{
    /// <summary>
    /// Which parts of the map were already seen, in cells of 4 units
    /// </summary>
    public class WorldDiscovery
    {
        public const int CellSize = 4;
        public const int Cells = WorldMap.Size * 2 / CellSize;

        private BitArray _seen = new BitArray(Cells * Cells);

        public event Action Changed;

        public float Percent
        {
            get
            {
                var count = 0;
                for (var i = 0; i < _seen.Length; i++)
                    if (_seen[i]) count++;
                return (float)count / _seen.Length;
            }
        }

        public bool IsSeen(float x, float z)
        {
            var column = GetCell(x);
            var line = GetCell(z);
            return column >= 0 && line >= 0 && column < Cells && line < Cells && _seen[line * Cells + column];
        }

        public void Discover(Vector3 position, float radius)
        {
            var changed = false;
            for (var x = Mathf.Max(0, GetCell(position.x - radius)); x <= Mathf.Min(Cells - 1, GetCell(position.x + radius)); x++)
            for (var y = Mathf.Max(0, GetCell(position.z - radius)); y <= Mathf.Min(Cells - 1, GetCell(position.z + radius)); y++)
            {
                var dx = (x + .5f) * CellSize - WorldMap.Size - position.x;
                var dz = (y + .5f) * CellSize - WorldMap.Size - position.z;
                if (dx * dx + dz * dz > radius * radius || _seen[y * Cells + x]) continue;
                _seen[y * Cells + x] = true;
                changed = true;
            }

            if (changed) Changed?.Invoke();
        }

        public string Save()
        {
            var bytes = new byte[(_seen.Length + 7) / 8];
            _seen.CopyTo(bytes, 0);
            return Convert.ToBase64String(bytes);
        }

        public void Load(string text)
        {
            _seen = string.IsNullOrEmpty(text)
                ? new BitArray(Cells * Cells)
                : new BitArray(Convert.FromBase64String(text)) { Length = Cells * Cells };
            Changed?.Invoke();
        }

        private static int GetCell(float value) => Mathf.FloorToInt((value + WorldMap.Size) / CellSize);
    }
}
