using UnityEngine;
using UnityEngine.UI;

namespace Assets.Data.Util.Toast
{
    /// <summary>
    /// Keeps the messages on the bottom right corner, over the keys, or below what matters on the windows
    /// </summary>
    [RequireComponent(typeof(GridLayoutGroup))]
    public class ToastPlace : MonoBehaviour
    {
        private const float Width = 380;

        /// <summary>
        /// Over the keys of the HUD and what the E key does
        /// </summary>
        private const float HudBottom = 112;

        private void Awake()
        {
            var rect = (RectTransform)transform;
            rect.anchorMin = Vector2.right;
            rect.anchorMax = Vector2.one;
            rect.pivot = Vector2.right;
            GetComponent<GridLayoutGroup>().childAlignment = TextAnchor.LowerRight;

            // The buttons under the messages keep working
            gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false;
            Update();
        }

        private void Update()
        {
            var rect = (RectTransform)transform;
            var bottom = ViewHandler.IsOpen ? 0 : HudBottom;
            rect.offsetMin = new Vector2(-Width, bottom);
            rect.offsetMax = Vector2.zero;
        }
    }
}
