using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace Assets.Data.Combat
{
    /// <summary>
    /// Many small cubes or balls with their own physics, all drawn as one mesh: blood, fire, smoke and sparks
    /// </summary>
    public class GrainCloud
    {
        public struct Grain
        {
            public Vector3 Position;
            public Vector3 Velocity;
            public Vector3 Axis;
            public float Angle;
            public float Spin;
            public float Size;
            public float Growth;
            public float Gravity;
            public float Drag;
            public float Age;
            public float Life;
            public Vector2[] Colors;

            /// <summary>
            /// Leaves a stain on the floor with this size
            /// </summary>
            public float Stain;
            public bool Bounces;
        }

        private readonly Grain[] _grains;
        private readonly Mesh _mesh;
        private readonly Vector3[] _shape;
        private readonly Vector3[] _shapeNormals;
        private readonly Vector3[] _vertices;
        private readonly Vector3[] _normals;
        private readonly Vector2[] _uvs;
        private readonly int _indexCount;
        private int _next;

        public int Count { get; private set; }

        public GrainCloud(Transform parent, string name, Mesh shape, int max)
        {
            _grains = new Grain[max];
            _shape = shape.vertices;
            _shapeNormals = shape.normals;
            _indexCount = shape.triangles.Length;

            _vertices = new Vector3[max * _shape.Length];
            _normals = new Vector3[_vertices.Length];
            _uvs = new Vector2[_vertices.Length];

            var triangles = shape.triangles;
            _mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
            _mesh.MarkDynamic();
            _mesh.vertices = _vertices;
            _mesh.triangles = Enumerable.Range(0, max)
                .SelectMany(i => triangles.Select(x => x + i * _shape.Length))
                .ToArray();
            _mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 10000);
            CombatArt.Create(parent, name, _mesh, false);
            Upload();
        }

        /// <summary>
        /// When it's full, the new ones take the place of the others
        /// </summary>
        public void Add(Grain grain)
        {
            if (Count < _grains.Length)
            {
                _grains[Count++] = grain;
                return;
            }

            _next = (_next + 1) % _grains.Length;
            _grains[_next] = grain;
        }

        public void Update(float delta, System.Action<Vector3, float, Vector2> stain)
        {
            var hadGrains = Count > 0;
            for (var i = Count - 1; i >= 0; i--)
            {
                ref var grain = ref _grains[i];
                grain.Age += delta;

                var isOver = grain.Age >= grain.Life;
                if (!isOver)
                {
                    grain.Velocity.y -= grain.Gravity * delta;
                    grain.Velocity *= Mathf.Clamp01(1 - grain.Drag * delta);
                    grain.Position += grain.Velocity * delta;
                    grain.Angle += grain.Spin * delta;
                    grain.Size = Mathf.Max(0, grain.Size + grain.Growth * delta);

                    var floor = CombatService.FloorHeight + grain.Size * .5f;
                    if (grain.Position.y < floor && grain.Velocity.y < 0)
                    {
                        if (grain.Stain > 0) stain(grain.Position, grain.Stain, grain.Colors[0]);
                        isOver = !grain.Bounces;

                        grain.Position.y = floor;
                        grain.Velocity = new Vector3(grain.Velocity.x * .5f, -grain.Velocity.y * .4f, grain.Velocity.z * .5f);
                        grain.Spin *= .4f;
                        grain.Stain = 0;
                    }
                }

                if (isOver) _grains[i] = _grains[--Count];
            }

            if (hadGrains || Count > 0) Upload();
        }

        private void Upload()
        {
            for (var i = 0; i < Count; i++)
            {
                ref var grain = ref _grains[i];
                var turn = Quaternion.AngleAxis(grain.Angle, grain.Axis);
                var x = turn * Vector3.right;
                var y = turn * Vector3.up;
                var z = turn * Vector3.forward;
                var uv = grain.Colors[Mathf.Min((int)(grain.Age / grain.Life * grain.Colors.Length), grain.Colors.Length - 1)];

                var start = i * _shape.Length;
                for (var j = 0; j < _shape.Length; j++)
                {
                    var point = _shape[j] * grain.Size;
                    var normal = _shapeNormals[j];
                    _vertices[start + j] = grain.Position + x * point.x + y * point.y + z * point.z;
                    _normals[start + j] = x * normal.x + y * normal.y + z * normal.z;
                    _uvs[start + j] = uv;
                }
            }

            const MeshUpdateFlags flags = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices;
            _mesh.SetVertices(_vertices, 0, _vertices.Length, flags);
            _mesh.SetNormals(_normals, 0, _normals.Length, flags);
            _mesh.SetUVs(0, _uvs, 0, _uvs.Length, flags);
            _mesh.SetSubMesh(0, new SubMeshDescriptor(0, Count * _indexCount) { vertexCount = Count * _shape.Length }, flags);
        }

        public void Destroy()
        {
            Object.Destroy(_mesh);
        }
    }
}
