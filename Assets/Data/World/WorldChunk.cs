using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Assets.Data.World
{
    /// <summary>
    /// Ground and objects of one part of the map
    /// </summary>
    public class WorldChunk : MonoBehaviour
    {
        private const float Tile = .5f;
        private const int Tiles = (int)(WorldMap.ChunkSize / Tile);

        /// <summary>
        /// Cells of the ground texture
        /// </summary>
        private const float TextureSize = 16;

        private readonly Dictionary<int, WorldObjectView> _views = new Dictionary<int, WorldObjectView>();
        private Mesh _ground;

        public static WorldChunk Create(WorldMap map, Vector2Int position, Transform parent)
        {
            var chunk = new GameObject($"Chunk {position.x} {position.y}").AddComponent<WorldChunk>();
            chunk.transform.SetParent(parent, false);
            chunk.CreateGround(map, position);
            foreach (var item in map.GetObjects(position)) chunk.AddView(item);
            return chunk;
        }

        public WorldObjectView GetView(WorldObject item) => _views.TryGetValue(item.Id, out var view) ? view : null;

        public WorldObjectView AddView(WorldObject item)
        {
            return _views[item.Id] = WorldObjectView.Create(item, transform);
        }

        private void OnDestroy()
        {
            Destroy(_ground);
        }

        /// <summary>
        /// Each kind of ground is a part of the mesh, made of small squares that look like pixels
        /// </summary>
        private void CreateGround(WorldMap map, Vector2Int position)
        {
            var left = position.x * WorldMap.ChunkSize;
            var bottom = position.y * WorldMap.ChunkSize;
            var vertices = new List<Vector3>();
            var parts = new SortedDictionary<Ground, List<int>>();

            for (var z = 0; z < Tiles; z++)
            {
                // Equal squares of the same line are only one
                var start = 0;
                var kind = GetKind(0, z);
                for (var x = 1; x <= Tiles; x++)
                {
                    var next = x < Tiles ? GetKind(x, z) : (Ground)(-1);
                    if (next == kind) continue;

                    if (!parts.TryGetValue(kind, out var part)) parts[kind] = part = new List<int>();
                    var first = vertices.Count;
                    vertices.Add(new Vector3(left + start * Tile, WorldMap.FloorHeight, bottom + z * Tile));
                    vertices.Add(new Vector3(left + start * Tile, WorldMap.FloorHeight, bottom + (z + 1) * Tile));
                    vertices.Add(new Vector3(left + x * Tile, WorldMap.FloorHeight, bottom + (z + 1) * Tile));
                    vertices.Add(new Vector3(left + x * Tile, WorldMap.FloorHeight, bottom + z * Tile));
                    part.AddRange(new[] { first, first + 1, first + 2, first, first + 2, first + 3 });

                    start = x;
                    kind = next;
                }
            }

            Ground GetKind(int x, int z) => map.GetGround(left + (x + .5f) * Tile, bottom + (z + .5f) * Tile);

            _ground = new Mesh { name = name };
            _ground.SetVertices(vertices);

            // The lines of the texture are around the cells, whose center is a whole number
            _ground.SetUVs(0, vertices.Select(x => new Vector2((x.x + .5f) / TextureSize, (x.z + .5f) / TextureSize)).ToList());
            _ground.SetNormals(Enumerable.Repeat(Vector3.up, vertices.Count).ToList());
            _ground.subMeshCount = parts.Count;
            var index = 0;
            foreach (var part in parts.Values) _ground.SetTriangles(part, index++);

            var ground = new GameObject("Ground");
            ground.transform.SetParent(transform, false);
            ground.AddComponent<MeshFilter>().sharedMesh = _ground;
            var meshRenderer = ground.AddComponent<MeshRenderer>();
            meshRenderer.sharedMaterials = parts.Keys.Select(WorldModels.GetGround).ToArray();
            meshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }
}
