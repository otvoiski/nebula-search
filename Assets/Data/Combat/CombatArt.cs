using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Assets.Data.Combat
{
    /// <summary>
    /// Meshes and colors made by Tools/Models/build_combat.py
    /// </summary>
    public static class CombatArt
    {
        private const string Folder = "Combat/";

        [Serializable]
        public class BodyModel
        {
            public string Name;
            public List<PartModel> Parts;
        }

        [Serializable]
        public class PartModel
        {
            public string Name;
            public string Mesh;
            public Vector3 Position;
            public string Moves;
            public float Phase;
            public bool Loose;
        }

        [Serializable]
        private class ArtModel
        {
            public List<string> Colors;
            public List<BodyModel> Bodies;
        }

        private static readonly Dictionary<string, Mesh> _meshes = new Dictionary<string, Mesh>();
        private static readonly Dictionary<string, Mesh> _cubes = new Dictionary<string, Mesh>();
        private static ArtModel _art;
        private static Material _material;
        private static Material _flash;
        private static Material _burnt;
        private static Material _elite;

        private static ArtModel Art => _art ??= JsonUtility.FromJson<ArtModel>(Resources.Load<TextAsset>($"{Folder}Combat").text);

        public static Material Material
        {
            get
            {
                if (_material == null) _material = Resources.Load<Material>($"{Folder}Combat");
                return _material;
            }
        }

        /// <summary>
        /// All white, for who was just hit
        /// </summary>
        public static Material Flash
        {
            get
            {
                if (_flash == null) _flash = CreatePlain(Color.white, Color.white);
                return _flash;
            }
        }

        public static Material Burnt
        {
            get
            {
                if (_burnt == null) _burnt = CreatePlain(new Color(.15f, .11f, .12f), Color.black);
                return _burnt;
            }
        }

        /// <summary>
        /// Same colors, but red and with stronger lights
        /// </summary>
        public static Material Elite
        {
            get
            {
                if (_elite != null) return _elite;
                _elite = new Material(Material) { color = new Color(1, .42f, .38f) };
                _elite.SetColor("_EmissionColor", new Color(2.2f, 1.1f, 1.1f));
                return _elite;
            }
        }

        private static Material CreatePlain(Color color, Color emission)
        {
            var material = new Material(Material) { mainTexture = null, color = color };
            material.SetTexture("_EmissionMap", null);
            material.SetColor("_EmissionColor", emission);
            return material;
        }

        /// <summary>
        /// Read everything at once, or the first enemy of each kind would stop the game for a moment
        /// </summary>
        public static void Preload()
        {
            // The models have no name inside of the files, so the small pieces are only read here and found later
            Resources.LoadAll<Mesh>(Folder);
            foreach (var part in Art.Bodies.SelectMany(x => x.Parts)) GetMesh(part.Mesh);
            foreach (var weapon in WeaponModel.All)
            {
                GetMesh(weapon.Id);
                GetCube(weapon.Color);
            }
            _ = Flash;
            _ = Burnt;
            _ = Elite;
        }

        public static BodyModel GetBody(string name)
        {
            return Art.Bodies.Single(x => x.Name == name);
        }

        public static Mesh GetMesh(string name)
        {
            if (!_meshes.TryGetValue(name, out var mesh) || mesh == null)
                _meshes[name] = mesh = Resources.Load<Mesh>(Folder + name);
            return mesh;
        }

        /// <summary>
        /// Place of the color on the palette
        /// </summary>
        public static Vector2 GetUv(string color)
        {
            return new Vector2((Art.Colors.IndexOf(color) + .5f) / Art.Colors.Count, .5f);
        }

        /// <summary>
        /// Cube of one unit with only one color
        /// </summary>
        public static Mesh GetCube(string color)
        {
            if (_cubes.TryGetValue(color, out var mesh) && mesh != null) return mesh;

            var primitive = GameObject.CreatePrimitive(PrimitiveType.Cube);
            mesh = Object.Instantiate(primitive.GetComponent<MeshFilter>().sharedMesh);
            Object.DestroyImmediate(primitive);
            mesh.uv = Enumerable.Repeat(GetUv(color), mesh.vertexCount).ToArray();
            return _cubes[color] = mesh;
        }

        public static GameObject Create(Transform parent, string name, Mesh mesh, bool castShadows = true)
        {
            var item = new GameObject(name);
            item.transform.SetParent(parent, false);
            item.AddComponent<MeshFilter>().sharedMesh = mesh;

            var renderer = item.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = Material;
            if (!castShadows) renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return item;
        }
    }
}
