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

            // The real mouse would turn the player too, and the camera would move
            _player.enabled = false;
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
        public IEnumerator PlayerFacesTheMouse()
        {
            var directions = new[]
            {
                Vector3.forward, Vector3.right, Vector3.back, Vector3.left,
                new Vector3(1, 0, 1), new Vector3(-1, 0, .3f)
            };

            foreach (var direction in directions)
            {
                yield return LookAt(direction * 2, 20);

                AssertFaces(direction);
            }
        }

        [UnityTest]
        public IEnumerator PlayerFacesTheMouseOutOfTheMap()
        {
            yield return LookAt(new Vector3(-500, 0, -200), 20);

            AssertFaces(new Vector3(-500, 0, -200));
        }

        [UnityTest]
        public IEnumerator PlayerTurnsSmoothly()
        {
            yield return LookAt(Vector3.forward * 2, 20);
            var before = _player.transform.rotation;

            yield return LookAt(Vector3.right * 2, 1);
            var angle = Quaternion.Angle(before, _player.transform.rotation);

            Assert.Greater(angle, 0);
            Assert.Less(angle, 45);
        }

        [UnityTest]
        public IEnumerator PlayerKeepsTheDirectionWithTheMouseOverIt()
        {
            yield return LookAt(Vector3.left * 2, 20);
            yield return LookAt(Vector3.right * .01f, 20);

            AssertFaces(Vector3.left);
        }

        /// <summary>
        /// Keep the mouse over a point of the floor, relative to the player
        /// </summary>
        private IEnumerator LookAt(Vector3 offset, int frames)
        {
            var target = _player.transform.position + offset;
            target.y = _player.GetComponent<CharacterController>().bounds.min.y;
            var mouse = Camera.main.WorldToScreenPoint(target);

            var rotate = typeof(PlayerHandler)
                .GetMethod("PlayerRotate", BindingFlags.Instance | BindingFlags.NonPublic);

            for (var frame = 0; frame < frames; frame++)
            {
                rotate.Invoke(_player, new object[] { mouse });
                yield return null;
            }
        }

        private void AssertFaces(Vector3 direction)
        {
            Assert.Less(Vector3.Angle(direction, _player.transform.forward), 1);
            Assert.Less(Vector3.Angle(Vector3.up, _player.transform.up), 1);
        }
    }
}
