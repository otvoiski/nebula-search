using Assets.Data.Enum;
using Assets.Data.Util;
using Assets.Data.Util.Toast;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using Material = Assets.Data.Enum.Material;

namespace Assets.Data.Service
{
    public class MachineScreenService : MonoBehaviour
    {
        public bool IsOpen;

        private const float Width = 348f;
        private const float Height = 372f;
        private const float Side = 16f;
        private const float ContentWidth = Width - Side * 2 - 4;

        private InputMaster _input;
        private RectTransform _panel;
        private MachineService _machine;
        private Text _title;
        private Text _subtitle;
        private Image _icon;
        private Text _energyText;
        private Text _processText;
        private Text _powerLabel;
        private Text _power;
        private PixelBar _energyBar;
        private PixelBar _processBar;
        private Button _fuelButton;
        private Image _fuelIcon;
        private Text _fuelText;

        private void OnEnable()
        {
            _input.MachineScreen.Enable();
        }

        private void OnDisable()
        {
            _input.MachineScreen.Disable();
        }

        private void Awake()
        {
            _input = new InputMaster();

            _input.MachineScreen.OpenMachineScreen.performed += _ => OpenScreen();
            _input.MachineScreen.EscapeMachineScreen.performed += _ => CloseScreen();
        }

        private void Start()
        {
            var locale = Locale.Translate["WindowsMachine"];

            _panel = PixelUi.CreateWindow(transform, "Panel", out _title, out _subtitle);
            _panel.gameObject.SetActive(false);
            PixelUi.Anchor(_panel, new Vector2(0, .5f), new Vector2(8, 0), new Vector2(Width, Height));

            // The icon takes the place of the title, that goes to the right
            var slot = PixelUi.Place(PixelUi.CreateFrame(_panel, "Icon", "Slot"), Side, 14, 76, 76);
            _icon = PixelUi.CreateIcon(slot.transform, "Image", null);
            PixelUi.Stretch(_icon.rectTransform, 6);
            _title.fontSize = PixelUi.SmallText;
            PixelUi.Place(_title, 104, 28, 0, 20);
            PixelUi.Place(_subtitle, 104, 50, 0, 20);

            _energyText = CreateStatus("Energy", locale["Energy"], PixelUi.GetIcon(Material.Energy), 104, out _);
            _energyBar = PixelUi.Place(PixelBar.Create(_panel, "EnergyBar", "BarGreen"), Side, 138, ContentWidth, PixelBar.Height);

            _processText = CreateStatus("ProcessTime", locale["ProcessTime"], PixelUi.GetSprite("Time"), 168, out _);
            _processBar = PixelUi.Place(PixelBar.Create(_panel, "ProcessBar", "BarBlue"), Side, 202, ContentWidth, PixelBar.Height);

            _power = CreateStatus("Power", "", PixelUi.GetSprite("Categories/Generator"), 232, out _powerLabel);

            CreateFuelButton();

            var close = PixelUi.Place(PixelUi.CreateButton(_panel, "Close"), Side, Height - 56, ContentWidth, 36);
            close.onClick.AddListener(CloseScreen);
            PixelUi.CreateText(close.transform, "Text", alignment: TextAnchor.MiddleCenter).text = $"{locale["Close"]}  (Esc)";
        }

        /// <summary>
        /// Line with an icon, a name and the value on the right
        /// </summary>
        private Text CreateStatus(string statusName, string title, Sprite icon, float y, out Text label)
        {
            PixelUi.Place(PixelUi.CreateIcon(_panel, $"{statusName}Icon", icon), Side, y, PixelUi.IconSize, PixelUi.IconSize);

            label = PixelUi.CreateText(_panel, $"{statusName}Label");
            label.text = title;
            PixelUi.Place(label, Side + 40, y, 196, PixelUi.IconSize);

            var value = PixelUi.CreateText(_panel, statusName, alignment: TextAnchor.MiddleRight);
            return PixelUi.Place(value, Side + 236, y, ContentWidth - 236, PixelUi.IconSize);
        }

        /// <summary>
        /// Button to move fuel from the inventory to the generator
        /// </summary>
        private void CreateFuelButton()
        {
            _fuelButton = PixelUi.Place(PixelUi.CreateButton(_panel, "Fuel"), Side, 270, ContentWidth, 40);
            _fuelButton.onClick.AddListener(InsertFuel);

            _fuelIcon = PixelUi.CreateIcon(_fuelButton.transform, "Image", null);
            PixelUi.Place(_fuelIcon, 8, 4, PixelUi.IconSize, PixelUi.IconSize);

            _fuelText = PixelUi.CreateText(_fuelButton.transform, "Text");
            PixelUi.Place(_fuelText, 48, 0, 180, 40);

            var add = PixelUi.CreateText(_fuelButton.transform, "Add", alignment: TextAnchor.MiddleRight);
            add.text = "+1";
            add.color = PixelUi.GoodColor;
            PixelUi.Place(add, 228, 0, ContentWidth - 242, 40);
        }

        private void InsertFuel()
        {
            if (GameHandler.Inventory.TryConsume(_machine.Type.Inputs))
                _machine.Amount++;
            else
                Toast.ShowToast(
                    ToastType.Error,
                    Locale.Translate["Inventory"]["Title"],
                    Locale.Translate["Inventory"]["MissingFuel"]);
        }

        private void Update()
        {
            IsOpen = ViewHandler.IsOpen;

            if (_machine != null)
            {
                UpdateScreen(_machine);
            }
        }

        private void UpdateScreen(MachineService machine)
        {
            var isGenerator = machine.Type.Category == CategoryItemEnum.Generator;

            _title.text = machine.Type.Title.ToUpper();
            _subtitle.text = Locale.Translate["BuildScreen"][$"{machine.Type.Category}"];
            _icon.sprite = machine.Type.Icon;

            _energyText.text = $"{machine.Buffer}/{machine.Type.MaxBuffer}";
            _energyBar.Show(machine.Buffer, machine.Type.MaxBuffer);

            _processText.text = $"{Mathf.FloorToInt(machine.ProcessTime)}/{machine.Type.MaxProcessTime}";
            _processBar.Show(machine.ProcessTime, machine.Type.MaxProcessTime);

            // Generators give this energy and the others use it
            _powerLabel.text = Locale.Translate["WindowsMachine"][isGenerator ? "PowerGenerated" : "PowerConsume"];
            _power.text = $"{(isGenerator ? "+" : "-")}{machine.Type.Power}\u00B5";
            _power.color = isGenerator ? PixelUi.GoodColor : PixelUi.BadColor;

            // Fuel
            var usesFuel = isGenerator && machine.Type.Inputs.Any();
            _fuelButton.gameObject.SetActive(usesFuel);
            if (usesFuel)
            {
                var fuel = machine.Type.Inputs[0].Material;
                _fuelIcon.sprite = PixelUi.GetIcon(fuel);
                _fuelText.text = $"{PixelUi.GetName(fuel)}: {machine.Amount}";
            }
        }

        private void OpenScreen()
        {
            // Get Component in parent, because the collider is in the child.
            var target = Utilities.GetGameObjectFromMousePosition();
            var machine = target == null ? null : target.GetComponentInParent<MachineService>();

            // Pipes don't have a screen
            if (machine != null && machine.Type.Category != CategoryItemEnum.Generator && machine.Type.Category != CategoryItemEnum.Machine) return;

            if (!_panel.gameObject.activeSelf && !ViewHandler.IsOpen && machine != null)
            {
                _machine = machine;

                _panel.gameObject.SetActive(true);

                ViewHandler.IsOpen = true;
            }
        }

        private void CloseScreen()
        {
            if (_panel.gameObject.activeSelf && ViewHandler.IsOpen)
            {
                _panel.gameObject.SetActive(false);
                ViewHandler.IsOpen = false;
            }
        }
    }
}