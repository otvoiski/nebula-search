using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;

namespace Assets.Data.Combat
{
    /// <summary>
    /// Vertex of the meshes that change on each frame. All together, so only what changed goes to the video card
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct GoreVertex
    {
        public Vector3 Position;
        public Vector3 Normal;
        public Vector2 Uv;

        public const MeshUpdateFlags Fast = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontNotifyMeshUsers;

        /// <summary>
        /// Mesh that is never out of the camera, with all its triangles already there
        /// </summary>
        public static Mesh CreateMesh(string name, GoreVertex[] vertices, int[] triangles)
        {
            var mesh = new Mesh { name = name };
            mesh.MarkDynamic();
            mesh.SetVertexBufferParams(vertices.Length,
                new VertexAttributeDescriptor(VertexAttribute.Position),
                new VertexAttributeDescriptor(VertexAttribute.Normal),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 2));
            mesh.SetVertexBufferData(vertices, 0, 0, vertices.Length);

            mesh.SetIndexBufferParams(triangles.Length, IndexFormat.UInt32);
            mesh.SetIndexBufferData(triangles, 0, 0, triangles.Length);
            mesh.subMeshCount = 1;
            mesh.SetSubMesh(0, new SubMeshDescriptor(0, triangles.Length) { vertexCount = vertices.Length }, Fast);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 10000);
            return mesh;
        }
    }
}
