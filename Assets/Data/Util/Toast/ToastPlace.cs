using Assets.Data.Service;
using UnityEngine;
using UnityEngine.UI;

namespace Assets.Data.Util.Toast
{
    /// <summary>
    /// Keeps the two newest messages on the bottom right corner. With a window open there is only one, over its header
    /// </summary>
    [RequireComponent(typeof(GridLayoutGroup))]
    public class ToastPlace : MonoBehaviour
    {
        private const float Width = 380;
        private const int HudLimit = 2;

        /// <summary>
        /// Over the keys of the HUD
        /// </summary>
        private const float KeysHeight = 34;

        /// <summary>
        /// Over what the E key does and what was collected, when they are too close
        /// </summary>
        private const float PromptHeight = 332;

        private GridLayoutGroup _grid;
        private RectTransform _parent;

        private void Awake()
        {
            _grid = GetComponent<GridLayoutGroup>();
            _parent = (RectTransform)transform.parent;

            var rect = (RectTransform)transform;
            rect.anchorMin = Vector2.right;
            rect.anchorMax = Vector2.one;
            rect.pivot = Vector2.right;

            // The buttons under the messages keep working
            gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false;
            LateUpdate();
        }

        private void LateUpdate()
        {
            var isOpen = ViewHandler.IsOpen;
            var bottom = isOpen ? 0 : _parent.rect.width >= HudService.WideScreen ? KeysHeight : PromptHeight;
            var rect = (RectTransform)transform;
            rect.offsetMin = new Vector2(-Width, bottom);
            rect.offsetMax = Vector2.zero;
            _grid.childAlignment = isOpen ? TextAnchor.UpperRight : TextAnchor.LowerRight;

            // The others wait for their turn
            var limit = isOpen ? 1 : HudLimit;
            for (var i = 0; i < transform.childCount; i++)
            {
                var isShown = i >= transform.childCount - limit;
                var toast = transform.GetChild(i).gameObject;
                if (toast.activeSelf != isShown) toast.SetActive(isShown);
            }
        }
    }
}
