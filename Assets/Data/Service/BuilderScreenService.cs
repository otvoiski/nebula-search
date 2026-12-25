using Assets.Data.Util;
using System.Collections.Generic;
using System.Linq;
using Assets.Data.Enum;
using Assets.Data.Model;
using Assets.Data.Util.DeveloperConsole;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Assets.Data.Service
{
    public class BuilderScreenService : MonoBehaviour
    {
        public BuildScreenModel BuildScreen { get; private set; }

        [SerializeField] private bool _isReadyToSelect;
        [SerializeField] private bool _isReadyToAccept;
        [SerializeField] private bool _isReadyToConstruction;
        [SerializeField] private bool _isBuilding;
        [SerializeField] private bool _isOpen;

        private InputMaster _input;
        private MachineModel _selectedMachine;

        public void Awake()
        {
            _input = new InputMaster();

            _input.BuildMode.ClickToContruct.performed += _ => ClickToConstruct();
            _input.BuildMode.EscapeBuildMenu.performed += _ => EscapeFromBuildMode();
            _input.BuildMode.ToggleBuildMenu.performed += _ => ToggleBuildMenu();
        }

        /// <summary>
        /// Setup BuildScreenService
        /// </summary>
        /// <param name="buildScreen"></param>
        public void Setup(BuildScreenModel buildScreen)
        {
            BuildScreen = buildScreen;

            _isReadyToAccept = false;
            _isReadyToConstruction = false;
            _isReadyToSelect = false;
            _isBuilding = false;
            _isOpen = false;

            LoadingMenuList();
        }

        public void Update()
        {
            //BuildList
            BuildScreen.BuildList.gameObject.SetActive(_isBuilding && _isReadyToSelect);

            //InfoScreen
            BuildScreen.InfoScreen.gameObject.SetActive(_isBuilding && _isReadyToSelect && _isReadyToAccept);

            MovementItem();

            _isOpen = ViewHandler.IsOpen;
        }

        /// <summary>
        /// Toggle building variable
        /// </summary>
        public void ToggleBuildMenu()
        {
            if (_isReadyToConstruction)
            {
                _isBuilding = true;
                BuildScreen.BuildMenu.gameObject.SetActive(true);
            }

            if (!BuildScreen.BuildMenu.gameObject.activeSelf && !ViewHandler.IsOpen)
            {
                _isBuilding = true;

                _isReadyToSelect = false;
                _isReadyToAccept = false;
                _isReadyToConstruction = false;

                ViewHandler.IsOpen = true;
                BuildScreen.BuildMenu.gameObject.SetActive(true);

                BuildScreen.BuildList.gameObject.SetActive(false);
                BuildScreen.InfoScreen.gameObject.SetActive(false);
            }
            else
            {
                if (BuildScreen.BuildMenu.gameObject.activeSelf && ViewHandler.IsOpen)
                {
                    ViewHandler.IsOpen = false;
                    EscapeFromBuildMode();
                }
            }
        }

        /// <summary>
        /// Escape of Build mode
        /// </summary>
        private void EscapeFromBuildMode()
        {
            if (BuildScreen.BuildMenu.gameObject.activeSelf)
            {
                if (BuildScreen.SelectedItem != null && _isReadyToConstruction)
                    Destroy(BuildScreen.SelectedItem);

                BuildScreen.SelectedItem = null;

                _isReadyToConstruction = false;
                _isReadyToSelect = false;
                _isReadyToAccept = false;
                _isBuilding = false;
                ViewHandler.IsOpen = false;

                BuildScreen.BuildMenu.gameObject.SetActive(false);
                BuildScreen.BuildList.gameObject.SetActive(false);
                BuildScreen.InfoScreen.gameObject.SetActive(false);
            }
        }

        /// <summary>
        /// Load menu list from resources objects
        /// </summary>
        private void LoadingMenuList()
        {
            foreach (var category in System.Enum.GetValues(typeof(CategoryItemEnum)).Cast<CategoryItemEnum>())
            {
                var itemMenuButton = Instantiate(
                    Resources.Load<GameObject>("Prefabs/UI/MainScreen/BuildScreen/BuildMenu/BuildMenuItem"),
                    BuildScreen.BuildMenu.transform);
                itemMenuButton.transform.GetChild(0)
                    .GetComponentInChildren<Image>().sprite = Resources.Load<Sprite>($"Icons/{category.ToString().ToLower()}");
                itemMenuButton.name = category.ToString();

                itemMenuButton.GetComponent<Button>().onClick.AddListener(delegate { ToggleBuildList(category); });
            }
        }

        /// <summary>
        /// Move item selected
        /// </summary>
        private void MovementItem()
        {
            if (_isReadyToConstruction && BuildScreen.SelectedItem != null)
            {
                BuildScreen.SelectedItem.transform.position = Utilities.GetMousePositionToVector3Grid(1, LayerMask.GetMask("Grid"));
            }
        }

        /// <summary>
        /// When user click for instance item
        /// </summary>
        private void ClickToConstruct()
        {
            if (_isReadyToConstruction)
            {
                if (!CanConstruct())
                {
                    Toast.Message(
                        ToastType.Error,
                        Locale.Translate["BuildMode"]["CantConstructTitle"],
                        Locale.Translate["BuildMode"]["CantConstruct"]);
                    return;
                }

                if (!GameHandler.Inventory.TryConsume(_selectedMachine.ResourcesToBuild))
                {
                    Toast.Message(
                        ToastType.Error,
                        Locale.Translate["BuildMode"]["CantConstructTitle"],
                        Locale.Translate["BuildMode"]["MissingResources"]);
                    return;
                }

                var item = Instantiate(_selectedMachine.Prefab, GameObject.Find("Map").transform);
                item.transform.localPosition = BuildScreen.SelectedItem.transform.position;
                item.SetActive(true);

                var service = item.GetComponent<MachineService>();
                if (service == null)
                    service = item.AddComponent<MachineService>();
                service.Type = _selectedMachine;
            }
        }

        /// <summary>
        /// Check collision, impossibility to construct
        /// </summary>
        /// <returns></returns>
        private bool CanConstruct()
        {
            return !Physics
                .OverlapBox(BuildScreen.SelectedItem.transform.position, Vector3.one * .4f)
                .Any(x => x.GetComponentInParent<MachineService>() != null);
        }

        /// <summary>
        /// When player click the Button on BuildList
        /// </summary>
        public void AcceptToBuildMoveTransformSelectedItem()
        {
            if (_selectedMachine.Prefab == null)
            {
                Toast.Message(
                    ToastType.Warning,
                    Locale.Translate["BuildMode"]["CantConstructTitle"],
                    Locale.Translate["BuildMode"]["NotAvailable"]);
                return;
            }

            BuildScreen.SelectedItem = Instantiate(_selectedMachine.Prefab, GameObject.Find("GAME HANDLER").transform);
            BuildScreen.SelectedItem.SetActive(true);

            // It's only a preview: can't be clicked, collide or work as machine
            foreach (var itemCollider in BuildScreen.SelectedItem.GetComponentsInChildren<Collider>())
                itemCollider.enabled = false;
            foreach (var service in BuildScreen.SelectedItem.GetComponentsInChildren<MachineService>())
                service.enabled = false;

            BuildScreen.BuildMenu.gameObject.SetActive(false);
            BuildScreen.BuildList.gameObject.SetActive(false);
            BuildScreen.InfoScreen.gameObject.SetActive(false);

            _isReadyToConstruction = true;
            _isBuilding = false;
            _isReadyToSelect = false;
            _isReadyToAccept = false;
        }

        /// <summary>
        /// Create item in world later user accept to created
        /// </summary>
        public void ItemSelectedToBuild(MachineModel machine)
        {
            _isReadyToAccept = !_isReadyToAccept;
            _selectedMachine = machine;
            BuildScreen.SelectedItem = machine.Prefab;

            BuildScreen.InfoScreen.Find("Info").GetComponentInChildren<Text>()
                .text = machine.Description;

            // Add resources needed
            BuildScreen.InfoScreen.Find("Top").Find("Resources");

            var resources = BuildScreen.InfoScreen.Find("Top").Find("Resources");
            Utilities.ResetChildTransform(resources);

            var pathItem = "Prefabs/UI/MainScreen/BuildScreen/InfoScreen/Top/Resources/Item";
            var resourceItem = Resources.Load<GameObject>(pathItem);

            if (resourceItem == null)
                ConsoleCommand.PrintOnConsole($"Fail to load to {pathItem}", Color.red);
            if (machine.ResourcesToBuild == null || machine.ResourcesToBuild.Count == 0)
                ConsoleCommand.PrintOnConsole($"Fail to load Resources To Build", Color.red);
            else
                foreach (var material in machine.ResourcesToBuild)
                {
                    var item = Instantiate(resourceItem, resources.transform);
                    item.name = $"{material.Material}";
                    item.transform.Find("Material").GetComponentInChildren<Text>().text = $"{material.Material}";
                    item.transform.Find("Amount").GetComponentInChildren<Text>().text = $"{GameHandler.Inventory.GetAmount(material.Material)}/{material.Amount}";
                }
        }

        /// <summary>
        /// Update screen to build list
        /// </summary>
        /// <param name="enumerator"></param>
        public bool ToggleBuildList(CategoryItemEnum enumerator)
        {
            _isReadyToSelect = !_isReadyToSelect;
            _isReadyToAccept = false;

            var list = BuildScreen.BuildList.transform.GetChild(0); // <-- List
            var buildListItem = Resources.Load<GameObject>("Prefabs/UI/MainScreen/BuildScreen/BuildList/BuildListItem");

            Utilities.ResetChildTransform(list);

            if (_isReadyToSelect)
            {
                foreach (var item in GameHandler.Items[$"{enumerator}"])
                {
                    var button = FillItemBuildList(item, Instantiate(buildListItem, list));
                    button.onClick.AddListener(delegate { ItemSelectedToBuild(item); });
                }
            }

            list.gameObject.SetActive(_isReadyToSelect);

            Button FillItemBuildList(MachineModel item, GameObject i)
            {
                if (item != null)
                {
                    i.name = item.Title;

                    i.transform.GetChild(0).GetComponent<Image>().sprite = item.Icon;
                    i.transform.GetChild(1).GetComponent<TextMeshProUGUI>().text = item.Title;
                    return i.GetComponent<Button>();
                }

                return default;
            }
            return _isReadyToSelect;
        }

        public void OnEnable()
        {
            _input.BuildMode.Enable();
        }

        public void OnDisable()
        {
            _input.BuildMode.Disable();
        }
    }
}