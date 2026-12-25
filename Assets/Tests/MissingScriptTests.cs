using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Assets.Data;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Assets.Tests
{
    /// <summary>
    /// A component whose script was deleted loads as null, and Unity warns about it on every play
    /// </summary>
    public class MissingScriptTests
    {
        private const string ScenePath = "Assets/Scene/Prototype.unity";

        [Test]
        public void PrefabsHaveAllScripts()
        {
            CollectionAssert.IsEmpty(FindMissing(Resources.LoadAll<GameObject>("")));
        }

        [UnityTest]
        public IEnumerator SceneHasAllScripts()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));

            // The handlers leave the scene when they start
            var roots = SceneManager.GetActiveScene().GetRootGameObjects()
                .Concat(new[] { GameObject.Find(ViewHandler.NAME), GameObject.Find("GAME HANDLER") });

            CollectionAssert.IsEmpty(FindMissing(roots));
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            // They survive the scene, so the next test would have two of each
            Object.Destroy(GameObject.Find(ViewHandler.NAME));
            Object.Destroy(GameObject.Find("GAME HANDLER"));
            yield return null;
        }

        private static List<string> FindMissing(IEnumerable<GameObject> roots)
        {
            return roots
                .SelectMany(root => root.GetComponentsInChildren<Transform>(true)
                    .Where(x => x.GetComponents<Component>().Any(component => component == null))
                    .Select(x => $"{root.name}: {x.name}"))
                .Distinct()
                .ToList();
        }
    }
}
