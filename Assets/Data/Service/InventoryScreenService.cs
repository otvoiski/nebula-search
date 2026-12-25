using Assets.Data.Util;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Assets.Data.Service
{
    /// <summary>
    /// Window with the materials of the player
    /// </summary>
    public class InventoryScreenService : MonoBehaviour
    {
        private const string PathItem = "Prefabs/UI/MainScreen/BuildScreen/InfoScreen/Top/Resources/Item";
        private const float TitleHeight = 50f;

        private Transform _list;
        private Text _title;

        /// <summary>
        /// Create the window, closed, inside of main screen
        /// </summary>
        public static InventoryScreenService Create(Transform mainScreen)
        {
            var screen = new GameObject("InventoryScreen", typeof(RectTransform), typeof(Image));
            screen.transform.SetParent(mainScreen, false);
            screen.GetComponent<RectTransform>().sizeDelta = new Vector2(600, 450);
            screen.GetComponent<Image>().color = new Color(0, 0, 0, .85f);
            screen.SetActive(false);

            var service = screen.AddComponent<InventoryScreenService>();

            service._title = Utilities.CreateText(screen.transform, 24);
            var title = service._title.rectTransform;
            title.anchorMin = new Vector2(0, 1);
            title.offsetMin = new Vector2(0, -TitleHeight);

            var list = new GameObject("List", typeof(RectTransform), typeof(GridLayoutGroup));
            list.transform.SetParent(screen.transform, false);
            var rect = list.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = new Vector2(0, -TitleHeight);

            var grid = list.GetComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(280, 40);
            grid.childAlignment = TextAnchor.UpperCenter;
            service._list = list.transform;

            return service;
        }

        public void Open()
        {
            Utilities.ResetChildTransform(_list);

            var inventory = GameHandler.Inventory.Items.ToList();
            _title.text = Locale.Translate["Inventory"][inventory.Count == 0 ? "Empty" : "Title"];

            var resource = Resources.Load<GameObject>(PathItem);
            foreach (var material in inventory)
            {
                var item = Instantiate(resource, _list);
                item.name = $"{material.Key}";
                item.transform.Find("Material").GetComponent<Text>().text = $"{material.Key}";
                item.transform.Find("Amount").GetComponent<Text>().text = $"{material.Value}";
            }

            gameObject.SetActive(true);
        }

        public void Close()
        {
            gameObject.SetActive(false);
        }
    }
}
