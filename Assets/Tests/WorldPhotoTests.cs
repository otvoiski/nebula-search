using System;
using System.Collections;
using System.IO;
using System.Linq;
using Assets.Data;
using Assets.Data.World;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Assets.Tests
{
    /// <summary>
    /// Saves how each place of the map looks. Only with a folder on NEBULA_SCREENSHOTS
    /// </summary>
    public class WorldPhotoTests
    {
        private const string ScenePath = "Assets/Scene/Prototype.unity";

        private RenderTexture _screen;

        [UnityTest]
        public IEnumerator EveryPlace()
        {
            var folder = Environment.GetEnvironmentVariable("NEBULA_SCREENSHOTS");
            if (string.IsNullOrEmpty(folder)) Assert.Ignore("No folder for the images");

            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;

            _screen = new RenderTexture(1920, 1080, 24);
            foreach (var camera in Camera.allCameras) camera.targetTexture = _screen;

            var world = WorldService.Instance;
            foreach (var beacon in world.Map.Beacons.ToList())
            {
                world.MovePlayer(world.Map.FindFree(beacon.Position + new Vector3(1.5f, 0, 2.5f), .5f));
                yield return Save(folder, $"World {world.Region} beacon");
            }

            foreach (var group in world.Map.Points.Where(x => x.Kind != PointKind.Beacon).GroupBy(x => x.Kind))
            {
                var point = group.First();
                world.MovePlayer(world.Map.FindFree(point.Position + new Vector3(2, 0, 3), .5f));
                yield return Save(folder, $"World point {point.Kind}");
            }

            foreach (var ground in new[] { Ground.Lava, Ground.Acid, Ground.Ice })
            {
                world.MovePlayer(FindGround(world.Map, ground));
                yield return Save(folder, $"World ground {ground}");
            }

            world.MovePlayer(new Vector3(-WorldMap.Size + 4, 0, 30));
            yield return Save(folder, "World edge");

            world.MovePlayer(world.SpawnPosition);
            DayService.Instance.Set(1, .8f);
            yield return Save(folder, "World sunset");
            DayService.Instance.Set(1, .95f);
            yield return Save(folder, "World night");
            DayService.Instance.Set(2, .4f);

            WorldEventService.Instance.Begin(WorldEventKind.MeteorShower);
            WorldEventService.Instance.DropMeteor(world.Player.position + new Vector3(2, 0, 1));
            WorldEventService.Instance.DropMeteor(world.Player.position + new Vector3(-3, 0, 0));
            yield return new WaitForSeconds(.8f);
            yield return Save(folder, "World meteors");
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            foreach (var camera in Camera.allCameras) camera.targetTexture = null;
            if (_screen != null) _screen.Release();

            // They survive the scene, so the next test would have two of each
            Object.Destroy(GameObject.Find(ViewHandler.NAME));
            Object.Destroy(GameObject.Find("GAME HANDLER"));
            yield return null;
        }

        private static Vector3 FindGround(WorldMap map, Ground ground)
        {
            for (var x = -140; x < 140; x += 3)
            for (var z = -140; z < 140; z += 3)
                if (map.GetGround(x, z) == ground && map.GetGround(x + 3, z + 3) == ground)
                    return map.FindFree(new Vector3(x - 1, 0, z - 1), .5f);
            throw new InvalidOperationException($"{ground}");
        }

        private IEnumerator Save(string folder, string name)
        {
            // The camera and the light follow the player slowly
            yield return new WaitForSeconds(.6f);
            yield return null;

            foreach (var camera in Camera.allCameras.OrderBy(x => x.depth)) camera.Render();

            RenderTexture.active = _screen;
            var image = new Texture2D(_screen.width, _screen.height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, _screen.width, _screen.height), 0, 0);
            RenderTexture.active = null;

            Directory.CreateDirectory(folder);
            File.WriteAllBytes(Path.Combine(folder, $"{name}.png"), image.EncodeToPNG());
            Object.Destroy(image);
        }
    }
}
