using UnityEngine;

namespace Assets.Data.Combat
{
    /// <summary>
    /// Stains of blood, acid and fire on the floor, all in one mesh. The oldest ones give place to the new ones
    /// </summary>
    public class FloorStains
    {
        public const int Max = 1600;

        private const int Rim = 9;
        private const int Drops = 3;
        private const int VerticesByStain = Rim + 1 + Drops * 4;
        private const int IndicesByStain = Rim * 3 + Drops * 6;

        // Each one a bit higher than the last one, so they don't fight for the same pixel
        private const int Layers = 40;
        private const float LayerHeight = .0007f;

        private readonly Mesh _mesh;
        private readonly GoreVertex[] _vertices = new GoreVertex[Max * VerticesByStain];
        private int _uploaded;

        public int Total { get; private set; }

        public FloorStains(Transform parent)
        {
            for (var i = 0; i < _vertices.Length; i++) _vertices[i].Normal = Vector3.up;
            _mesh = GoreVertex.CreateMesh("Stains", _vertices, CreateTriangles());
            CombatArt.Create(parent, "Stains", _mesh, false);
        }

        private static int[] CreateTriangles()
        {
            var triangles = new int[Max * IndicesByStain];
            var next = 0;
            for (var stain = 0; stain < Max; stain++)
            {
                var first = stain * VerticesByStain;
                for (var i = 0; i < Rim; i++)
                {
                    triangles[next++] = first;
                    triangles[next++] = first + 1 + (i + 1) % Rim;
                    triangles[next++] = first + 1 + i;
                }

                for (var drop = 0; drop < Drops; drop++)
                {
                    var corner = first + Rim + 1 + drop * 4;
                    foreach (var i in new[] { 0, 2, 1, 0, 3, 2 })
                        triangles[next++] = corner + i;
                }
            }
            return triangles;
        }

        public void Add(Vector3 point, float size, Vector2 uv)
        {
            var first = Total % Max * VerticesByStain;
            point.y = CombatService.FloorHeight + .004f + Total % Layers * LayerHeight;
            Total++;

            for (var i = 0; i < VerticesByStain; i++) _vertices[first + i].Uv = uv;

            _vertices[first].Position = point;
            for (var i = 0; i < Rim; i++)
                _vertices[first + 1 + i].Position = point + GetSide(i * Mathf.PI * 2 / Rim) * (size * Random.Range(.55f, 1.1f));

            for (var drop = 0; drop < Drops; drop++)
            {
                var center = point + GetSide(Random.value * Mathf.PI * 2) * (size * Random.Range(1.1f, 1.9f));
                var side = size * Random.Range(.08f, .28f);
                for (var i = 0; i < 4; i++)
                    _vertices[first + Rim + 1 + drop * 4 + i].Position = center + GetSide(i * Mathf.PI / 2) * side;
            }
        }

        private static Vector3 GetSide(float angle)
        {
            return new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
        }

        /// <summary>
        /// Send only the new stains
        /// </summary>
        public void Upload()
        {
            _uploaded = Mathf.Max(_uploaded, Total - Max);
            while (_uploaded < Total)
            {
                var first = _uploaded % Max;
                var count = Mathf.Min(Total - _uploaded, Max - first);
                _mesh.SetVertexBufferData(_vertices, first * VerticesByStain, first * VerticesByStain, count * VerticesByStain, 0, GoreVertex.Fast);
                _uploaded += count;
            }
        }

        public void Destroy()
        {
            Object.Destroy(_mesh);
        }
    }
}
