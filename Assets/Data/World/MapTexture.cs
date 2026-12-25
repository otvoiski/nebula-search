using UnityEngine;

namespace Assets.Data.World
{
    /// <summary>
    /// The map as an image, where the north is up and the parts that nobody saw are dark
    /// </summary>
    public class MapTexture
    {
        /// <summary>
        /// Units of the world on each pixel
        /// </summary>
        private const int Scale = 2;

        private const int Side = WorldMap.Size * 2 / Scale;

        private static readonly Color32 _unknown = new Color32(14, 16, 26, 255);
        private static readonly Color32 _unknownLine = new Color32(20, 23, 36, 255);

        private readonly WorldDiscovery _discovery;
        private readonly Color32[] _colors = new Color32[Side * Side];
        private readonly Color32[] _pixels = new Color32[Side * Side];
        private bool _isOld = true;

        public Texture2D Texture { get; }

        public MapTexture(WorldMap map, WorldDiscovery discovery)
        {
            _discovery = discovery;
            _discovery.Changed += SetOld;
            Texture = new Texture2D(Side, Side, TextureFormat.RGBA32, false)
            {
                name = "Map",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };

            for (var y = 0; y < Side; y++)
            for (var x = 0; x < Side; x++)
            {
                var position = GetPosition(x, y);
                _colors[y * Side + x] = GetColor(map, position.x, position.y);
            }

            Update();
        }

        public void Destroy()
        {
            _discovery.Changed -= SetOld;
            Object.Destroy(Texture);
        }

        /// <summary>
        /// Draw what was discovered since the last time
        /// </summary>
        public void Update()
        {
            if (!_isOld) return;
            _isOld = false;

            for (var y = 0; y < Side; y++)
            for (var x = 0; x < Side; x++)
            {
                var position = GetPosition(x, y);
                _pixels[y * Side + x] = _discovery.IsSeen(position.x, position.y)
                    ? _colors[y * Side + x]
                    : (x + y) % 6 == 0 ? _unknownLine : _unknown;
            }

            Texture.SetPixels32(_pixels);
            Texture.Apply(false);
        }

        /// <summary>
        /// From 0 to 1 on the image
        /// </summary>
        public static Vector2 GetPoint(Vector3 position)
        {
            return new Vector2(.5f - position.x / (WorldMap.Size * 2), .5f - position.z / (WorldMap.Size * 2));
        }

        private void SetOld() => _isOld = true;

        private static Vector2 GetPosition(int x, int y)
        {
            return new Vector2(WorldMap.Size - (x + .5f) * Scale, WorldMap.Size - (y + .5f) * Scale);
        }

        private static Color32 GetColor(WorldMap map, float x, float z)
        {
            Color color = RegionInfo.Get(map.GetRegion(x, z)).Color;
            switch (map.GetGround(x, z))
            {
                case Ground.Ice: return new Color32(206, 238, 252, 255);
                case Ground.Lava: return new Color32(255, 140, 30, 255);
                case Ground.Acid: return new Color32(200, 255, 60, 255);
            }

            // Two tones, like the ground
            return color * (Noise.Get(map.Seed + 31, x, z, 7) > .5f ? 1 : .88f) + new Color(0, 0, 0, 1);
        }
    }
}
