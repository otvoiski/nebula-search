using UnityEngine;
using UnityEngine.Rendering;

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
        private readonly Vector3[] _vertices = new Vector3[Max * VerticesByStain];
        private readonly Vector2[] _uvs = new Vector2[Max * VerticesByStain];
        private bool _isChanged;

        public int Total { get; private set; }

        public FloorStains(Transform parent)
        {
            var normals = new Vector3[_vertices.Length];
            for (var i = 0; i < normals.Length; i++) normals[i] = Vector3.up;

            _mesh = new Mesh { name = "Stains", indexFormat = IndexFormat.UInt32 };
            _mesh.MarkDynamic();
            _mesh.vertices = _vertices;
            _mesh.normals = normals;
            _mesh.uv = _uvs;
            _mesh.triangles = CreateTriangles();
            _mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 10000);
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
            _isChanged = true;

            for (var i = 0; i < VerticesByStain; i++) _uvs[first + i] = uv;

            _vertices[first] = point;
            for (var i = 0; i < Rim; i++)
                _vertices[first + 1 + i] = point + GetSide(i * Mathf.PI * 2 / Rim) * (size * Random.Range(.55f, 1.1f));

            for (var drop = 0; drop < Drops; drop++)
            {
                var center = point + GetSide(Random.value * Mathf.PI * 2) * (size * Random.Range(1.1f, 1.9f));
                var side = size * Random.Range(.08f, .28f);
                for (var i = 0; i < 4; i++)
                    _vertices[first + Rim + 1 + drop * 4 + i] = center + GetSide(i * Mathf.PI / 2) * side;
            }
        }

        private static Vector3 GetSide(float angle)
        {
            return new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
        }

        public void Upload()
        {
            if (!_isChanged) return;
            _isChanged = false;

            const MeshUpdateFlags flags = MeshUpdateFlags.DontRecalculateBounds;
            _mesh.SetVertices(_vertices, 0, _vertices.Length, flags);
            _mesh.SetUVs(0, _uvs, 0, _uvs.Length, flags);
        }

        public void Destroy()
        {
            Object.Destroy(_mesh);
        }
    }
}
