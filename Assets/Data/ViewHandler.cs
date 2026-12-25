using Assets.Data.Enum;
using Assets.Data.Model;
using Assets.Data.Service;
using Assets.Data.Util;
using Assets.Data.Util.Toast;
using Assets.Data.World;
using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.InputSystem.InputAction;

namespace Assets.Data
{
    public class ViewHandler : MonoBehaviour
    {
        public const string NAME = "VIEW HANDLER";

        public static int LimitTextConsoleItem;
        public InventoryScreenService InventoryScreenService { get; private set; }
        public MainScreenModel MainScreen { get; private set; }

        public InputMaster Input;

        private static bool _isOpen;
        private static int _closedFrame = -1;

        /// <summary>
        /// There is a window on the screen
        /// </summary>
        public static bool IsOpen
        {
            get => _isOpen;
            set
            {
                if (_isOpen && !value) _closedFrame = Time.frameCount;
                _isOpen = value;
            }
        }

        private void Awake()
        {
            gameObject.name = NAME;

            LimitTextConsoleItem = 100;

            #region Input

            Input = new InputMaster();
            Input.Menu.ToggleMenuScreen.performed += ToggleMenuScreen;
            Input.Developer.ToggleConsole.performed += ShowDeveloperConsole;

            #endregion Input

            #region General

            var viewHandler = GameObject.Find(NAME)
                .GetComponent<ViewHandler>();

            var mainScreen = viewHandler.transform.Find("MainScreen");

            // Main Screen
            MainScreen = mainScreen.gameObject
                .AddComponent<MainScreenModel>();
            MainScreen.BottomBar = mainScreen.Find($"{MainScreenEnum.BottomBar}");
            MainScreen.Toast = mainScreen.Find($"{MainScreenEnum.Toast}");

            // Build Screen
            MainScreen.BuildScreen = mainScreen.Find($"{MainScreenEnum.BuildScreen}").gameObject
                .AddComponent<BuildScreenModel>();
            MainScreen.BuildScreen.BuildMenu = MainScreen.BuildScreen.transform.Find($"{BuildMenuEnum.BuildMenu}");
            MainScreen.BuildScreen.BuildList = MainScreen.BuildScreen.transform.Find($"{BuildMenuEnum.BuildList}");
            MainScreen.BuildScreen.InfoScreen = MainScreen.BuildScreen.transform.Find($"{BuildMenuEnum.InfoScreen}");

            // Developer Console
            MainScreen.DeveloperConsole = mainScreen.Find($"{MainScreenEnum.DeveloperConsole}").gameObject
                .AddComponent<DeveloperConsoleModel>();
            MainScreen.DeveloperConsole.Input = MainScreen.DeveloperConsole.transform.Find($"{DeveloperConsoleEnum.Input}");
            MainScreen.DeveloperConsole.ScrollView = MainScreen.DeveloperConsole.transform.Find($"{DeveloperConsoleEnum.ScrollView}");

            // Menu Screen
            MainScreen.MenuScreen = mainScreen.Find($"{MainScreenEnum.MenuScreen}");

            // HUD
            var hud = mainScreen.Find("HUD").gameObject;
            hud.AddComponent<HudService>();
            hud.AddComponent<WorldHudService>();

            // Inventory
            InventoryScreenService = InventoryScreenService.Create(mainScreen);

            // World
            PixelUi.Create(mainScreen, "MapScreen").gameObject.AddComponent<MapScreen>();
            PixelUi.Create(mainScreen, "ObjectiveScreen").gameObject.AddComponent<ObjectiveScreen>();
            PixelUi.Create(mainScreen, "LogScreen").gameObject.AddComponent<LogScreen>();

            PixelUi.Create(mainScreen, "ShipScreen").gameObject.AddComponent<ShipScreen>();

            // The messages stay over the windows
            MainScreen.Toast.SetAsLastSibling();
            MainScreen.Toast.gameObject.AddComponent<ToastPlace>();

            #endregion General
        }

        private void Start()
        {
            IsOpen = false;
            PauseScreen.Create(MainScreen.MenuScreen);

            DontDestroyOnLoad(gameObject);
        }

        private void OnEnable()
        {
            Input.Enable();
        }

        private void OnDisable()
        {
            Input.Disable();
        }

        private void FixedUpdate()
        {
            if (string.IsNullOrEmpty(MainScreen.BottomBar.GetComponentInChildren<Text>().text))
                MainScreen.BottomBar.GetComponentInChildren<Text>().text = Utilities.LoadConfiguration()["Game"]["Version"];
        }

        private void ToggleMenuScreen(CallbackContext obj)
        {
            if (!MainScreen.MenuScreen.gameObject.activeSelf && !IsOpen)
            {
                // The same key just closed another window
                if (_closedFrame == Time.frameCount) return;

                IsOpen = true;
                MainScreen.MenuScreen.gameObject.SetActive(true);
            }
            else
            {
                if (MainScreen.MenuScreen.gameObject.activeSelf && IsOpen)
                {
                    IsOpen = false;
                    MainScreen.MenuScreen.gameObject.SetActive(false);
                }
            }
        }

        private void ShowDeveloperConsole(CallbackContext context)
        {
            if (!context.action.triggered) { return; }

            if (!MainScreen.DeveloperConsole.gameObject.activeSelf && !IsOpen)
            {
                IsOpen = true;

                MainScreen.DeveloperConsole.gameObject.SetActive(true);
                MainScreen.DeveloperConsole.transform.GetChild(0).GetComponent<TMPro.TMP_InputField>().ActivateInputField();
            }
            else
            {
                if (MainScreen.DeveloperConsole.gameObject.activeSelf)
                {
                    MainScreen.DeveloperConsole.gameObject.SetActive(false);
                    IsOpen = false;
                }
            }
        }

        public void ToggleInventory()
        {
            if (!InventoryScreenService.gameObject.activeSelf && !IsOpen)
            {
                IsOpen = true;
                InventoryScreenService.Open();
            }
            else
            {
                if (InventoryScreenService.gameObject.activeSelf)
                {
                    InventoryScreenService.Close();
                    IsOpen = false;
                }
            }
        }
    }
}