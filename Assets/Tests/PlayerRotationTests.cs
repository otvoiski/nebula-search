using System.Collections;
using System.Reflection;
using Assets.Data;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Assets.Tests
{
    public class PlayerRotationTests
    {
        private const string ScenePath = "Assets/Scene/Prototype.unity";
        private const float FrameTime = .02f;

        private PlayerHandler _player;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));

            // Same time for each frame, so the turn doesn't depend on the computer
            Time.captureDeltaTime = FrameTime;
            yield return null;

            _player = GameObject.FindWithTag("Player").GetComponent<PlayerHandler>();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.captureDeltaTime = 0;

            // They survive the scene, so the next test would have two of each
            Object.Destroy(GameObject.Find(ViewHandler.NAME));
            Object.Destroy(GameObject.Find("GAME HANDLER"));
            yield return null;
        }

        [UnityTest]
        public IEnumerator PlayerFacesWhereItWalks()
        {
            var moves = new[]
            {
                Vector2.up, Vector2.right, Vector2.down, Vector2.left,
                new Vector2(1, 1).normalized, new Vector2(-1, -1).normalized
            };

            foreach (var move in moves)
            {
                yield return Walk(move, 20);

                AssertFaces(new Vector3(-move.x, 0, -move.y));
            }
        }

        [UnityTest]
        public IEnumerator PlayerTurnsSmoothly()
        {
            yield return Walk(Vector2.up, 20);
            var before = _player.transform.rotation;

            yield return Walk(Vector2.right, 1);
            var angle = Quaternion.Angle(before, _player.transform.rotation);

            Assert.Greater(angle, 0);
            Assert.Less(angle, 45);
        }

        [UnityTest]
        public IEnumerator PlayerKeepsTheDirectionWhenItStops()
        {
            yield return Walk(Vector2.right, 20);
            yield return Walk(Vector2.zero, 20);

            AssertFaces(Vector3.left);
        }

        private IEnumerator Walk(Vector2 move, int frames)
        {
            // The same value that the keyboard changes
            typeof(PlayerHandler)
                .GetField("_move", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(_player, move);

            for (var frame = 0; frame < frames; frame++)
                yield return null;
        }

        private void AssertFaces(Vector3 direction)
        {
            Assert.Less(Vector3.Angle(direction, _player.transform.forward), 1);
            Assert.Less(Vector3.Angle(Vector3.up, _player.transform.up), 1);
        }
    }
}
