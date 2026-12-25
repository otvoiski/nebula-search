using System.Linq;
using Assets.Data.Util;
using UnityEngine;
using UnityEngine.UI;

namespace Assets.Data.Service
{
    /// <summary>
    /// Bar with the keys and the materials of the player, hidden while a window is open
    /// </summary>
    public class HudService : MonoBehaviour
    {
        private const float KeysWidth = 400f;
        private const float VersionWidth = 110f;

        private GameObject _bar;
        private Text _materials;

        private void Start()
        {
            _bar = transform.Find("Bottom").gameObject;

            var locale = Locale.Translate["Hud"];
            var keys = Utilities.CreateText(_bar.transform, 14);
            keys.name = "Keys";
            keys.text = $"B: {locale["Build"]}     Tab: {locale["Inventory"]}";
            keys.alignment = TextAnchor.MiddleLeft;
            keys.rectTransform.offsetMin = new Vector2(20, 0);
            keys.rectTransform.anchorMax = new Vector2(0, 1);
            keys.rectTransform.offsetMax = new Vector2(KeysWidth, 0);

            // The materials use all the space between the keys and the version
            _materials = Utilities.CreateText(_bar.transform, 14);
            _materials.name = "Materials";
            _materials.rectTransform.offsetMin = new Vector2(KeysWidth, 0);
            _materials.rectTransform.offsetMax = new Vector2(-VersionWidth, 0);
            _materials.resizeTextForBestFit = true;
            _materials.resizeTextMinSize = 8;
            _materials.resizeTextMaxSize = 14;

            GameHandler.Inventory.Changed += ShowMaterials;
            ShowMaterials();
        }

        private void OnDestroy()
        {
            GameHandler.Inventory.Changed -= ShowMaterials;
        }

        private void Update()
        {
            if (_bar.activeSelf == ViewHandler.IsOpen)
                _bar.SetActive(!ViewHandler.IsOpen);
        }

        private void ShowMaterials()
        {
            _materials.text = string.Join("     ", GameHandler.Inventory.Items.Select(x => $"{x.Key} {x.Value}"));
        }
    }
}
