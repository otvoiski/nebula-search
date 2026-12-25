using Assets.Data.Enum;
using Assets.Data.Model;
using Assets.Data.Util;
using Assets.Data.Util.Toast;
using Assets.Data.World;
using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Assets.Data.Service
{
    public class BuildScreenService : MonoBehaviour
    {
        private const string AllItems = "All";

        private const float Width = 700f;
        private const float Height = 500f;
        private const float Side = 16f;
        private const float Top = 74f;
        private const float ContentHeight = Height - Top - Side - 4;
        private const float MenuWidth = 136f;
        private const float ListWidth = 244f;
        private const float InfoWidth = 264f;
        private const float Space = 10f;

        [SerializeField] private bool _isOpen;
        private InputMaster _input;
        private RectTransform _window;
        private RectTransform _menu;
        private RectTransform _list;
        private RectTransform _info;
        private Image _icon;
        private Text _title;
        private Text _category;
        private Text _description;
        private RectTransform _resources;
        private Text _status;
        private Button _buildButton;
        private GameObject _hint;
        private Text _hintTitle;
        private RectTransform _hintCost;
        private GameObject _itemToConstruct;
        private MachineModel _machineToConstruct;
        private Transform _gameHandler;
        private Transform _map;
        private Image _selectedCategory;
        private Image _selectedItem;
        private string _openedCategory = AllItems;

        private void Awake()
        {
            _input = new InputMaster();

            _input.BuildScreen.ToggleBuildScreen.performed += _ => ToggleBuildScreen();
            _input.BuildScreen.EscapeBuildScreen.performed += _ => EscapeBuildScreen();
            _input.BuildScreen.ClickToConstruct.performed += _ => ClickToConstruct();
        }

        private void Start()
        {
            _gameHandler = GameObject.Find("GAME HANDLER").transform;
            _map = GameObject.Find("Map").transform;

            CreateWindow();
            CreateInfo();
            CreateHint();

            _window.gameObject.SetActive(false);
            _hint.SetActive(false);
        }

        /// <summary>
        /// Window with the categories, the items of the category and the information of the item
        /// </summary>
        private void CreateWindow()
        {
            var locale = Locale.Translate["BuildScreen"];

            _window = PixelUi.CreateWindow(transform, "Window", out var title, out var subtitle);
            PixelUi.Anchor(_window, new Vector2(0, .5f), new Vector2(8, 0), new Vector2(Width, Height));
            title.text = locale["BuildMode"].ToUpper();
            subtitle.text = locale["Subtitle"];

            _menu = PixelUi.Place(PixelUi.Create(_window, "Menu"), Side, Top, MenuWidth, ContentHeight);
            var menu = _menu.gameObject.AddComponent<GridLayoutGroup>();
            menu.cellSize = new Vector2(MenuWidth, 44);
            menu.spacing = new Vector2(0, 4);

            // The list can be bigger than the window, then it scrolls
            var view = PixelUi.CreateFrame(_window, "List", "Slot");
            PixelUi.Place(view, Side + MenuWidth + Space, Top, ListWidth, ContentHeight);

            var viewport = PixelUi.Stretch(PixelUi.Create(view.transform, "Viewport"), 6);
            viewport.gameObject.AddComponent<RectMask2D>();

            _list = PixelUi.Create(viewport, "Items");
            _list.anchorMin = new Vector2(0, 1);
            _list.pivot = new Vector2(.5f, 1);
            var list = _list.gameObject.AddComponent<GridLayoutGroup>();
            list.cellSize = new Vector2(114, 112);
            list.spacing = new Vector2(4, 4);
            _list.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = _list;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 30;
        }

        private void CreateInfo()
        {
            var locale = Locale.Translate["BuildScreen"];

            _info = PixelUi.Create(_window, "Info");
            PixelUi.Place(_info, Side + MenuWidth + ListWidth + Space * 2, Top, InfoWidth, ContentHeight);

            var slot = PixelUi.Place(PixelUi.CreateFrame(_info, "Icon", "Slot"), 0, 0, 76, 76);
            _icon = PixelUi.CreateIcon(slot.transform, "Image", null);
            PixelUi.Stretch(_icon.rectTransform, 6);

            _title = PixelUi.CreateText(_info, "Title", alignment: TextAnchor.LowerLeft);
            _title.color = PixelUi.TitleColor;
            PixelUi.Place(_title, 86, 0, InfoWidth - 86, 38);

            _category = PixelUi.CreateText(_info, "Category");
            _category.color = PixelUi.SubtitleColor;
            PixelUi.Place(_category, 86, 40, InfoWidth - 86, 20);

            _description = PixelUi.CreateText(_info, "Description", alignment: TextAnchor.UpperLeft);
            _description.color = PixelUi.MutedColor;
            PixelUi.Place(_description, 0, 86, InfoWidth, 90);

            var resources = PixelUi.CreateText(_info, "ResourcesTitle");
            resources.text = locale["Resources"];
            resources.color = PixelUi.SubtitleColor;
            PixelUi.Place(resources, 0, 180, InfoWidth, 20);

            _resources = PixelUi.Place(PixelUi.Create(_info, "Resources"), 0, 204, InfoWidth, 136);
            var grid = _resources.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(InfoWidth, PixelUi.IconSize);
            grid.spacing = new Vector2(0, 2);

            _status = PixelUi.CreateText(_info, "Status", alignment: TextAnchor.MiddleCenter);
            _status.color = PixelUi.BadColor;
            PixelUi.Place(_status, 0, ContentHeight - 66, InfoWidth, 20);

            _buildButton = PixelUi.Place(PixelUi.CreateButton(_info, "BuildButton"), 0, ContentHeight - 40, InfoWidth, 40);
            PixelUi.CreateText(_buildButton.transform, "Text", alignment: TextAnchor.MiddleCenter).text = locale["Build"].ToUpper();
        }

        /// <summary>
        /// Shown at the bottom while the player chooses the place
        /// </summary>
        private void CreateHint()
        {
            var hint = PixelUi.CreateFrame(transform, "Hint", "Window");
            PixelUi.Anchor(hint, new Vector2(.5f, 0), new Vector2(0, 8), new Vector2(480, 92));

            _hintTitle = PixelUi.CreateText(hint.transform, "Title");
            _hintTitle.color = PixelUi.TitleColor;
            PixelUi.Place(_hintTitle, Side, 10, 220, 20);

            var keys = PixelUi.CreateText(hint.transform, "Keys");
            keys.text = Locale.Translate["BuildScreen"]["Hint"];
            keys.color = PixelUi.SubtitleColor;
            PixelUi.Place(keys, Side, 64, 440, 18);

            _hintCost = PixelUi.Place(PixelUi.Create(hint.transform, "Cost"), Side, 30, 440, PixelUi.IconSize);
            var grid = _hintCost.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(108, PixelUi.IconSize);

            _hint = hint.gameObject;
        }

        private void ToggleBuildScreen()
        {
            try
            {
                switch (IsActive)
                {
                    case false when !ViewHandler.IsOpen:
                        {
                            _window.gameObject.SetActive(true);

                            ViewHandler.IsOpen = true;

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

        private bool IsActive => _window.gameObject.activeSelf || _hint.activeSelf;

        private Image AddCategory(string category)
        {
            var item = PixelUi.CreateButton(_menu, category);
            var image = item.GetComponent<Image>();
            item.onClick.AddListener(delegate { SelectCategory(image, category); });

            PixelUi.Place(PixelUi.CreateIcon(item.transform, "Image", PixelUi.GetSprite($"Categories/{category}")), 8, 6, PixelUi.IconSize, PixelUi.IconSize);
            var text = PixelUi.CreateText(item.transform, "Text");
            text.text = Locale.Translate["BuildScreen"][category];
            PixelUi.Place(text, 46, 0, MenuWidth - 50, 44);

            return image;
        }

        private void SelectCategory(Image image, string category)
        {
            Select(ref _selectedCategory, image);
            OpenList(category);
        }

        private void AddItem(MachineModel machine)
        {
            var item = PixelUi.CreateButton(_list, machine.Title);
            var image = item.GetComponent<Image>();
            item.onClick.AddListener(delegate
            {
                Select(ref _selectedItem, image);
                OpenInfo(machine);
            });

            var icon = PixelUi.CreateIcon(item.transform, "Image", machine.Icon);
            PixelUi.Anchor(icon, new Vector2(.5f, 1), new Vector2(0, -6), new Vector2(PixelUi.ItemIconSize, PixelUi.ItemIconSize));

            var text = PixelUi.CreateText(item.transform, "Text", alignment: TextAnchor.MiddleCenter);
            text.text = machine.Name;
            PixelUi.Place(text, 4, 72, 106, 36);
        }

        /// <summary>
        /// Highlight the button, and only it
        /// </summary>
        private static void Select(ref Image selected, Image image)
        {
            if (selected != null) selected.sprite = PixelUi.GetSprite("Button");

            selected = image;
            selected.sprite = PixelUi.GetSprite("ButtonSelected");
        }

        private void OpenList(string category)
        {
            try
            {
                _openedCategory = category;
                PixelUi.Clear(_list);

                // Set info screen with false case user click again on list
                _info.gameObject.SetActive(false);

                var machines = category == AllItems
                    ? GameHandler.Items.SelectMany(x => x.Value)
                    : GameHandler.Items[category];

                foreach (var machine in machines)
                    AddItem(machine);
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
                _icon.sprite = machine.Icon;
                _title.text = machine.Name.ToUpper();
                _category.text = Locale.Translate["BuildScreen"][$"{machine.Category}"];
                _description.text = machine.Details;

                PixelUi.Clear(_resources);
                foreach (var resource in machine.ResourcesToBuild)
                    AddResource(resource);

                // Forget the items opened before this one
                _buildButton.onClick.RemoveAllListeners();
                _buildButton.onClick.AddListener(delegate { ReadyToConstruct(machine); });

                // Say before the click why it can't be constructed
                var reason = GetReasonToNotConstruct(machine);
                _buildButton.interactable = reason == null;
                _status.text = reason;

                // Show screen
                _info.gameObject.SetActive(true);
            }
            catch (Exception e)
            {
                Toast.Exception(e);
            }
        }

        private void AddResource(MachineModel.ResourcesToBuildObject resource)
        {
            var item = PixelUi.CreateFrame(_resources, $"{resource.Material}", "Slot");
            PixelUi.Place(PixelUi.CreateIcon(item.transform, "Image", PixelUi.GetIcon(resource.Material)), 4, 0, PixelUi.IconSize, PixelUi.IconSize);

            var title = PixelUi.CreateText(item.transform, "Text");
            title.text = PixelUi.GetName(resource.Material);
            PixelUi.Place(title, 42, 0, 140, PixelUi.IconSize);

            PixelUi.Place(CreateAmount(item.transform, resource, TextAnchor.MiddleRight), 182, 0, InfoWidth - 192, PixelUi.IconSize);
        }

        /// <summary>
        /// How much the player has and needs, in red when it isn't enough
        /// </summary>
        private static Text CreateAmount(Transform parent, MachineModel.ResourcesToBuildObject resource, TextAnchor alignment)
        {
            var amount = GameHandler.Inventory.GetAmount(resource.Material);
            var text = PixelUi.CreateText(parent, "Amount", alignment: alignment);
            text.text = $"{amount}/{resource.Amount}";
            text.color = amount < resource.Amount ? PixelUi.BadColor : PixelUi.GoodColor;
            return text;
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

                // instance item
                _itemToConstruct = Instantiate(machine.Prefab, _gameHandler);
                _machineToConstruct = machine;

                var service = _itemToConstruct.GetComponent<MachineService>();
                if (service == null)
                    service = _itemToConstruct.AddComponent<MachineService>();
                service.Type = machine;

                // It's only a preview until the player constructs it
                SetWorking(_itemToConstruct, false);

                _hintTitle.text = machine.Name.ToUpper();
                PixelUi.Clear(_hintCost);
                foreach (var resource in machine.ResourcesToBuild)
                {
                    var item = PixelUi.Create(_hintCost, $"{resource.Material}");
                    PixelUi.Place(PixelUi.CreateIcon(item, "Image", PixelUi.GetIcon(resource.Material)), 0, 0, PixelUi.IconSize, PixelUi.IconSize);
                    PixelUi.Place(CreateAmount(item, resource, TextAnchor.MiddleLeft), 36, 0, 70, PixelUi.IconSize);
                }

                _window.gameObject.SetActive(false);
                _hint.SetActive(true);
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
                if (!ViewHandler.IsOpen || !_itemToConstruct) return;

                var reason = CanConstruct()
                    ? ShipService.Instance.GetReasonToNotBuild(_machineToConstruct, _itemToConstruct.transform.position)
                    : "CannotConstruct";
                if (reason != null)
                {
                    Toast.ShowToast(
                        ToastType.Error,
                        Locale.Translate["BuildScreen"]["CannotConstructTitle"],
                        Locale.Translate["BuildScreen"][reason]);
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
                ObjectiveService.Report("build", _machineToConstruct.Title, 1);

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
            _hint.SetActive(false);

            _window.gameObject.SetActive(true);
            OpenList(_openedCategory);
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
                .Any(x => x.GetComponentInParent<MachineService>() != null || x.GetComponentInParent<WorldObjectView>() != null);
        }

        private void CloseBuildScreen()
        {
            try
            {
                // Escape is shared with other screens, don't release IsOpen for them
                if (!IsActive) return;

                _window.gameObject.SetActive(false);
                _info.gameObject.SetActive(false);
                _hint.SetActive(false);

                PixelUi.Clear(_menu);
                PixelUi.Clear(_list);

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