using Assets.Data.Enum;
using Assets.Data.Model;
using Assets.Data.Util;
using Assets.Data.Util.Toast;
using System;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Assets.Data.Service
{
    public class BuildScreenService : MonoBehaviour
    {
        private const string AllItems = "All";

        private static readonly Color SelectedColor = new Color(.25f, .53f, .26f);
        private static readonly Color MissingColor = new Color(1f, .45f, .45f);

        [SerializeField] private bool _isOpen;
        private InputMaster _input;
        private Transform _build;
        private Transform _menu;
        private Transform _list;
        private Transform _info;
        private GameObject _menuItem;
        private GameObject _listItem;
        private GameObject _resourceItem;
        private GameObject _itemToConstruct;
        private MachineModel _machineToConstruct;
        private Transform _gameHandler;
        private Transform _map;
        private Text _hint;
        private Text _status;
        private Image _selectedCategory;
        private Image _selectedItem;
        private Color _unselectedColor;
        private string _category = AllItems;

        private void Awake()
        {
            _build = transform.Find("Build");
            _menu = transform.Find("Menu");
            _list = transform.Find("List");
            _info = transform.Find("Info");

            _input = new InputMaster();

            _input.BuildScreen.ToggleBuildScreen.performed += _ => ToggleBuildScreen();
            _input.BuildScreen.EscapeBuildScreen.performed += _ => EscapeBuildScreen();
            _input.BuildScreen.ClickToConstruct.performed += _ => ClickToConstruct();
        }

        private void Start()
        {
            _menuItem = Resources.Load<GameObject>("Prefabs/UI/BuildScreen/Menu/Item/Item Variant");
            _listItem = Resources.Load<GameObject>("Prefabs/UI/BuildScreen/List/Item");
            _unselectedColor = _listItem.GetComponent<Image>().color;
            _resourceItem = Resources.Load<GameObject>("Prefabs/UI/BuildScreen/Info/Top/Item");

            _gameHandler = GameObject.Find("GAME HANDLER").transform;
            _map = GameObject.Find("Map").transform;

            CreateHint();
            CreateStatus();

            CloseBuildScreen();
        }

        /// <summary>
        /// Text at the bottom of the screen, shown while the player chooses the place
        /// </summary>
        private void CreateHint()
        {
            var hint = new GameObject("Hint", typeof(RectTransform), typeof(Image));
            hint.transform.SetParent(_build, false);

            var rect = hint.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, 0);
            rect.anchoredPosition = new Vector2(0, 30);
            rect.sizeDelta = new Vector2(760, 60);
            hint.GetComponent<Image>().color = new Color(0, 0, 0, .7f);

            _hint = Utilities.CreateText(hint.transform, 16);
            hint.SetActive(false);
        }

        /// <summary>
        /// The hint takes the place of the title
        /// </summary>
        private void ShowHint(bool isVisible)
        {
            _hint.transform.parent.gameObject.SetActive(isVisible);
            _build.Find("Text").gameObject.SetActive(!isVisible);
        }

        /// <summary>
        /// Text over the build button, with the reason of why it's disabled
        /// </summary>
        private void CreateStatus()
        {
            _status = Utilities.CreateText(_info.Find("Bot"), 12);
            _status.name = "Status";
            _status.color = MissingColor;
            _status.rectTransform.anchorMin = new Vector2(0, 1);
            _status.rectTransform.offsetMin = new Vector2(10, -36);
            _status.rectTransform.offsetMax = new Vector2(-10, 0);
        }

        private void ToggleBuildScreen()
        {
            try
            {
                switch (_build.gameObject.activeSelf)
                {
                    case false when !ViewHandler.IsOpen:
                        {
                            _build.gameObject.SetActive(true);
                            _menu.gameObject.SetActive(true);

                            ViewHandler.IsOpen = true;

                            Translate();

                            // Load all items and each category in menu
                            var allItems = AddCategory(AllItems);
                            foreach (var item in GameHandler.Items)
                                AddCategory(item.Key);

                            // Start with all items, so nothing needs to be chosen before
                            SelectCategory(allItems, AllItems);

                            break;
                        }
                    case true when ViewHandler.IsOpen:
                        CloseBuildScreen();
                        break;
                }
            }
            catch (Exception e)
            {
                Toast.Exception(e);
            }
        }

        private void Translate()
        {
            var locale = Locale.Translate["BuildScreen"];

            _build.Find("Text").GetComponent<TMP_Text>().text = locale["BuildMode"];
            _info.Find("Top/Resources Title/Text").GetComponent<TMP_Text>().text = locale["Resources"];
            _info.Find("Mid/Description/Title").GetComponent<TMP_Text>().text = locale["Description"];
            _info.Find("Bot/Buttons/Build/Button/Text").GetComponent<Text>().text = locale["Build"];
        }

        private Image AddCategory(string category)
        {
            var item = Instantiate(_menuItem, _menu);
            var image = item.GetComponent<Image>();

            item.GetComponent<Button>().onClick.AddListener(delegate { SelectCategory(image, category); });
            item.transform.Find("Image").GetComponent<Image>().sprite = Resources.Load<Sprite>($"Icons/{category}");
            item.transform.Find("Text").GetComponent<TMP_Text>().text = Locale.Translate["BuildScreen"][category];

            return image;
        }

        private void SelectCategory(Image image, string category)
        {
            Select(ref _selectedCategory, image);
            OpenList(category);
        }

        private void AddItem(MachineModel machine)
        {
            var item = Instantiate(_listItem, _list);
            var image = item.GetComponent<Image>();

            item.GetComponent<Button>().onClick.AddListener(delegate
            {
                Select(ref _selectedItem, image);
                OpenInfo(machine);
            });
            item.transform.Find("Text").GetComponent<TMP_Text>().text = machine.Title;
            item.transform.Find("Image").GetComponent<Image>().sprite = machine.Icon;
        }

        /// <summary>
        /// Highlight the button, and only it
        /// </summary>
        private void Select(ref Image selected, Image image)
        {
            if (selected != null) selected.color = _unselectedColor;

            selected = image;
            selected.color = SelectedColor;
        }

        private void OpenList(string category)
        {
            try
            {
                _category = category;
                Utilities.ResetChildTransform(_list);

                // Set info screen with false case user click again on list
                _info.gameObject.SetActive(false);

                var machines = category == AllItems
                    ? GameHandler.Items.SelectMany(x => x.Value)
                    : GameHandler.Items[category];

                foreach (var machine in machines)
                    AddItem(machine);

                _list.gameObject.SetActive(true);
            }
            catch (Exception e)
            {
                Toast.Exception(e);
            }
        }

        private void OpenInfo(MachineModel machine)
        {
            try
            {
                // Change Title - TOP
                _info
                    .Find("Top")
                    .Find("Title")
                    .Find("Text")
                    .GetComponent<TMP_Text>()
                    .text = machine.Title;

                var resources = _info
                    .Find("Top")
                    .Find("Resources");

                // MID
                Utilities.ResetChildTransform(resources);

                foreach (var resource in machine.ResourcesToBuild)
                {
                    var i = Instantiate(_resourceItem, resources);

                    //i.transform.Find("Image") .GetComponent<Image>().sprite; // Get Icon from Material
                    var text = i.transform.Find("Text").GetComponent<TMP_Text>();
                    var amount = GameHandler.Inventory.GetAmount(resource.Material);
                    text.text = $"{resource.Material}\n{amount}/{resource.Amount}";
                    text.color = amount < resource.Amount ? MissingColor : Color.white;
                }

                // Set the description info menu
                _info
                    .Find("Mid")
                    .Find("Description")
                    .Find("Text")
                    .GetComponent<TMP_Text>()
                    .text = machine.Description;

                // BOT
                // Info/Bot/Buttons/Build/Button
                var build = _info
                    .Find("Bot")
                    .Find("Buttons")
                    .Find("Build")
                    .Find("Button")
                    .GetComponent<Button>();

                // Forget the items opened before this one
                build.onClick.RemoveAllListeners();
                build.onClick.AddListener(delegate { ReadyToConstruct(machine); });

                // Say before the click why it can't be constructed
                var reason = GetReasonToNotConstruct(machine);
                build.interactable = reason == null;
                _status.text = reason;

                // Show screen
                _info.gameObject.SetActive(true);
            }
            catch (Exception e)
            {
                Toast.Exception(e);
            }
        }

        private static string GetReasonToNotConstruct(MachineModel machine)
        {
            if (machine.Prefab == null)
                return Locale.Translate["BuildScreen"]["NotAvailable"];

            if (!GameHandler.Inventory.Has(machine.ResourcesToBuild))
                return Locale.Translate["BuildScreen"]["MissingResources"];

            return null;
        }

        private void ReadyToConstruct(MachineModel machine)
        {
            try
            {
                if (machine.Prefab == null)
                {
                    Toast.ShowToast(
                        ToastType.Warning,
                        Locale.Translate["BuildScreen"]["CannotConstructTitle"],
                        Locale.Translate["BuildScreen"]["NotAvailable"]);
                    return;
                }

                Utilities.ResetChildTransform(_gameHandler);

                // set menu off
                _menu.gameObject.SetActive(false);
                // set list off
                _list.gameObject.SetActive(false);
                // set info off
                _info.gameObject.SetActive(false);

                // instance item
                _itemToConstruct = Instantiate(machine.Prefab, _gameHandler);
                _machineToConstruct = machine;

                var service = _itemToConstruct.GetComponent<MachineService>();
                if (service == null)
                    service = _itemToConstruct.AddComponent<MachineService>();
                service.Type = machine;

                // It's only a preview until the player constructs it
                SetWorking(_itemToConstruct, false);

                var cost = machine.ResourcesToBuild
                    .Select(x => $"{x.Material} {GameHandler.Inventory.GetAmount(x.Material)}/{x.Amount}");
                _hint.text = $"{machine.Title}   {string.Join("   ", cost)}\n{Locale.Translate["BuildScreen"]["Hint"]}";
                ShowHint(true);
            }
            catch (Exception e)
            {
                Toast.Exception(e);
            }
        }

        private void ClickToConstruct()
        {
            try
            {
                if (!_build || !ViewHandler.IsOpen || !_itemToConstruct) return;

                if (!CanConstruct())
                {
                    Toast.ShowToast(
                        ToastType.Error,
                        Locale.Translate["BuildScreen"]["CannotConstructTitle"],
                        Locale.Translate["BuildScreen"]["CannotConstruct"]);
                    return;
                }

                if (!GameHandler.Inventory.TryConsume(_machineToConstruct.ResourcesToBuild))
                {
                    Toast.ShowToast(
                        ToastType.Error,
                        Locale.Translate["BuildScreen"]["CannotConstructTitle"],
                        Locale.Translate["BuildScreen"]["MissingResources"]);
                    return;
                }

                SetWorking(_itemToConstruct, true);
                _itemToConstruct.transform.parent = _map;

                // Keep constructing the same item, like a line of wires, while there are resources
                if (GameHandler.Inventory.Has(_machineToConstruct.ResourcesToBuild))
                    ReadyToConstruct(_machineToConstruct);
                else
                    StopConstructing();
            }
            catch (Exception e)
            {
                Toast.Exception(e);
            }
        }

        /// <summary>
        /// Drop the item that follows the mouse and go back to the lists
        /// </summary>
        private void StopConstructing()
        {
            _itemToConstruct = null;
            Utilities.ResetChildTransform(_gameHandler);
            ShowHint(false);

            _menu.gameObject.SetActive(true);
            OpenList(_category);
        }

        private void EscapeBuildScreen()
        {
            if (_itemToConstruct != null)
                StopConstructing();
            else
                CloseBuildScreen();
        }

        /// <summary>
        /// Turn on or off the machine and its colliders
        /// </summary>
        private static void SetWorking(GameObject item, bool isWorking)
        {
            item.GetComponent<MachineService>().enabled = isWorking;
            foreach (var itemCollider in item.GetComponentsInChildren<Collider>())
                itemCollider.enabled = isWorking;
        }

        /// <summary>
        /// Check if there is no other item on the same place
        /// </summary>
        private bool CanConstruct()
        {
            return !Physics
                .OverlapBox(_itemToConstruct.transform.position + Vector3.up * .5f, Vector3.one * .4f)
                .Any(x => x.GetComponentInParent<MachineService>() != null);
        }

        private void CloseBuildScreen()
        {
            try
            {
                // Escape is shared with other screens, don't release IsOpen for them
                if (!_build.gameObject.activeSelf) return;

                _build.gameObject.SetActive(false);
                _menu.gameObject.SetActive(false);
                _list.gameObject.SetActive(false);
                _info.gameObject.SetActive(false);
                ShowHint(false);

                Utilities.ResetChildTransform(_menu);
                Utilities.ResetChildTransform(_list);

                _itemToConstruct = null;
                Utilities.ResetChildTransform(_gameHandler);

                ViewHandler.IsOpen = false;
            }
            catch (Exception e)
            {
                Toast.Exception(e);
            }
        }

        private void OnEnable()
        {
            _input.BuildScreen.Enable();
        }

        private void OnDisable()
        {
            _input.BuildScreen.Disable();
        }

        private void Update()
        {
            try
            {
                _isOpen = ViewHandler.IsOpen;

                if (_itemToConstruct != null)
                {
                    _itemToConstruct.transform.position = Utilities
                        .GetMousePositionToVector3Grid(-0.5f, LayerMask.GetMask(Utilities.GRID_LAYER), true);
                }
            }
            catch (Exception e)
            {
                Toast.Exception(e);
            }
        }
    }
}