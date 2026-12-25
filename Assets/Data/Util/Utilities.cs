using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Assets.Data.Util
{
    public class Utilities : MonoBehaviour
    {
        public static Vector3 GetMousePositionToVector3(LayerMask mask, bool debug = false)
        {
            Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
            if (Physics.Raycast(ray, out RaycastHit hit, float.MaxValue, mask))
            {
                if (debug)
                    GameObject.Find("MousePointerInWorld").transform.position = hit.point;

                return hit.point;
            }
            else
            {
                return Vector3.zero;
            }
        }

        public static Vector3 GetMousePositionToVector3Grid(float height, LayerMask mask, bool debug = false)
        {
            var v3 = GetMousePositionToVector3(mask, debug);

            return new Vector3(
                Mathf.CeilToInt(v3.x - .5f),
                height,
                Mathf.CeilToInt(v3.z - .5f));
        }

        public static Vector3 GetMousePositionInGridPosition(float height, bool debug = false)
        {
            Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
            if (Physics.Raycast(ray, out RaycastHit hit, float.MaxValue))
            {
                if (debug)
                    GameObject.Find("MousePointerInWorld").transform.position = hit.point;

                return new Vector3(
                    Mathf.CeilToInt(hit.point.x - .5f),
                    height,
                    Mathf.CeilToInt(hit.point.z - .5f));
            }
            else
            {
                return Vector3.zero;
            }
        }

        public static RaycastHit? GetMousePositionInRaycastHit(bool debug = false)
        {
            var ray = Camera.main.ScreenPointToRay(Input.mousePosition);
            if (Physics.Raycast(ray, out RaycastHit hit, float.MaxValue))
            {
                if (debug)
                    GameObject.Find("MousePointerInWorld").transform.position = hit.point;

                return hit;
            }
            else
            {
                return null;
            }
        }

        private static IList<Vector3> GetWindRoseDirection()
        {
            #region Position Raycast Start

            /*
                  +z

                 x x x
            -x   x x x   +x
                 x x x

                  -z
             */

            return new List<Vector3>
            {
                // North
                new Vector3(0, 0, +1),

                // North East
                new Vector3(+1,0,+1),

                // East
                new Vector3(+1,0,0),

                // South East
                new Vector3(+1,0,-1),

                // South
                new Vector3(0,0,-1),

                // South West
                new Vector3(-1,0,-1),

                // West
                new Vector3(-1,0,0),

                // North West
                new Vector3(-1,0,+1)
            };

            #endregion Position Raycast Start
        }

        public static IList<T> GetItemsFromRayCast<T>(Transform transform, float distance = 1) where T : Component
        {
            var list = new List<T>();

            foreach (var coord in GetCrossDirection())
            {
                Debug.DrawRay(transform.position, coord, Color.white, distance);

                // Colliders can be on children, so look for the closest item that isn't the origin itself
                var hits = Physics.RaycastAll(new Vector3(transform.position.x, 1, transform.position.z), coord, distance);
                foreach (var hit in hits.OrderBy(x => x.distance))
                {
                    if (hit.transform.IsChildOf(transform)) continue;

                    var t = hit.collider.GetComponentInParent<T>();
                    if (t != null)
                    {
                        list.Add(t);
                        break;
                    }
                }
            }

            return list;
        }

        private static IList<Vector3> GetCrossDirection()
        {
            #region Position Raycast Start

            /*
                  +z

                   x
            -x   x x x   +x
                   x

                  -z
             */

            return new List<Vector3>
            {
                // North
                new Vector3(0, 0, +1),

                // East
                new Vector3(+1 , 0, 0),

                // South
                new Vector3(0, 0, -1),

                // West
                new Vector3(-1, 0, 0),
            };

            #endregion Position Raycast Start
        }

        /// <summary>
        /// Create a centered text that fills the parent and doesn't block clicks
        /// </summary>
        public static Text CreateText(Transform parent, int fontSize)
        {
            var text = new GameObject("Text", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            text.transform.SetParent(parent, false);
            text.rectTransform.anchorMin = Vector2.zero;
            text.rectTransform.anchorMax = Vector2.one;
            text.rectTransform.offsetMin = Vector2.zero;
            text.rectTransform.offsetMax = Vector2.zero;

            text.font = Resources.Load<Font>("Font/Orbitron-Regular");
            text.fontSize = fontSize;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;
            text.raycastTarget = false;

            return text;
        }

        /// <summary>
        /// This Reset all children's of transform
        /// </summary>
        public static void ResetChildTransform(Transform transform)
        {
            // reset child
            foreach (Transform child in transform)
            {
                if (child != null)
                    Destroy(child.gameObject);
            }
        }
    }
}