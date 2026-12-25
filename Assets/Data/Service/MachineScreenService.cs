using Assets.Data.Enum;
using Assets.Data.Model;
using Assets.Data.Util;
using Assets.Data.Util.Toast;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using Material = Assets.Data.Enum.Material;

namespace Assets.Data.Service
{
    /// <summary>
    /// Window of a machine: its energy, what it makes, and what is inside
    /// </summary>
    public class MachineScreenService : MonoBehaviour
    {
        public bool IsOpen;

        private const float Width = 364f;
        private const float Height = 516f;
        private const float MiddleHeight = 356f;
        private const float SmallHeight = 156f;
        private const float Side = 16f;
        private const float ContentWidth = Width - Side * 2 - 4;
        private const float SlotSpace = 2f;
        private const int SlotsPerLine = 4;
        private const float SlotWidth = (ContentWidth - SlotSpace * (SlotsPerLine - 1)) / SlotsPerLine;
        private const float SlotHeight = 34f;

        // A click moves this much, or the whole need of the recipe when it is more
        private const int MinMove = 10;

        private InputMaster _input;
        private RectTransform _panel;
        private MachineService _machine;
        private Text _title;
        private Text _subtitle;
        private Image _icon;
        private RectTransform _status;
        private Text _energyText;
        private Text _processText;
        private Text _powerLabel;
        private Text _power;
        private PixelBar _energyBar;
        private PixelBar _processBar;
        private Button _fuelButton;
        private Image _fuelIcon;
        private Text _fuelText;
        private RectTransform _recipe;
        private Text _recipeText;
        private RectTransform _slots;
        private RectTransform _footer;
        private Button _storeButton;
        private string _shown;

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

            _status = PixelUi.Place(PixelUi.Create(_panel, "Status"), 0, 0, Width, Height);

            _energyText = CreateStatus("Energy", locale["Energy"], PixelUi.GetIcon(Material.Energy), 96, out _);
            _energyBar = PixelUi.Place(PixelBar.Create(_status, "EnergyBar", "BarGreen"), Side, 130, ContentWidth, PixelBar.Height);

            _processText = CreateStatus("ProcessTime", locale["ProcessTime"], PixelUi.GetSprite("Time"), 154, out _);
            _processBar = PixelUi.Place(PixelBar.Create(_status, "ProcessBar", "BarBlue"), Side, 188, ContentWidth, PixelBar.Height);

            _power = CreateStatus("Power", "", PixelUi.GetSprite("Categories/Generator"), 212, out _powerLabel);

            CreateRecipe();
            CreateFuelButton();

            _slots = PixelUi.Create(_panel, "Slots");

            _footer = PixelUi.Create(_panel, "Footer");
            _storeButton = CreateButton("Store", locale["StoreAll"], 0, Side, ContentWidth, StoreAll);
            CreateButton("Dismantle", locale["Dismantle"], 42, Side, ContentWidth / 2 - 2, Dismantle);
            CreateButton("Close", $"{locale["Close"]}  (Esc)", 42, Side + ContentWidth / 2 + 2, ContentWidth / 2 - 2, CloseScreen);
        }

        private Button CreateButton(string buttonName, string title, float y, float x, float width, UnityEngine.Events.UnityAction action)
        {
            var button = PixelUi.Place(PixelUi.CreateButton(_footer, buttonName), x, y, width, 36);
            button.onClick.AddListener(action);
            PixelUi.CreateText(button.transform, "Text", alignment: TextAnchor.MiddleCenter).text = title;
            return button;
        }

        /// <summary>
        /// Line with an icon, a name and the value on the right
        /// </summary>
        private Text CreateStatus(string statusName, string title, Sprite icon, float y, out Text label)
        {
            PixelUi.Place(PixelUi.CreateIcon(_status, $"{statusName}Icon", icon), Side, y, PixelUi.IconSize, PixelUi.IconSize);

            label = PixelUi.CreateText(_status, $"{statusName}Label");
            label.text = title;
            PixelUi.Place(label, Side + 40, y, 196, PixelUi.IconSize);

            var value = PixelUi.CreateText(_status, statusName, alignment: TextAnchor.MiddleRight);
            return PixelUi.Place(value, Side + 236, y, ContentWidth - 236, PixelUi.IconSize);
        }

        /// <summary>
        /// What the machine makes, with a button on each side to change it
        /// </summary>
        private void CreateRecipe()
        {
            _recipe = PixelUi.Place(PixelUi.Create(_panel, "Recipe"), Side, 250, ContentWidth, 36);

            foreach (var (buttonName, text, x, step) in new[] { ("Previous", "<", 0f, -1), ("Next", ">", ContentWidth - 36, 1) })
            {
                var button = PixelUi.Place(PixelUi.CreateButton(_recipe, buttonName), x, 0, 36, 36);
                button.onClick.AddListener(delegate { _machine.SetRecipe(_machine.RecipeIndex + step); });
                PixelUi.CreateText(button.transform, "Text", alignment: TextAnchor.MiddleCenter).text = text;
            }

            var frame = PixelUi.Place(PixelUi.CreateFrame(_recipe, "Name", "Slot"), 40, 0, ContentWidth - 80, 36);
            _recipeText = PixelUi.CreateText(frame.transform, "Text", alignment: TextAnchor.MiddleCenter);
            _recipeText.color = PixelUi.TitleColor;
        }

        /// <summary>
        /// Button to move fuel from the inventory to the generator
        /// </summary>
        private void CreateFuelButton()
        {
            _fuelButton = PixelUi.Place(PixelUi.CreateButton(_panel, "Fuel"), Side, 250, ContentWidth, 40);
            _fuelButton.onClick.AddListener(InsertFuel);

            _fuelIcon = PixelUi.CreateIcon(_fuelButton.transform, "Image", null);
            PixelUi.Place(_fuelIcon, 8, 4, PixelUi.IconSize, PixelUi.IconSize);

            _fuelText = PixelUi.CreateText(_fuelButton.transform, "Text");
            PixelUi.Place(_fuelText, 48, 0, 210, 40);

            var add = PixelUi.CreateText(_fuelButton.transform, "Add", alignment: TextAnchor.MiddleRight);
            add.text = "+1";
            add.color = PixelUi.GoodColor;
            PixelUi.Place(add, 258, 0, ContentWidth - 272, 40);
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

        private void StoreAll()
        {
            foreach (var item in GameHandler.Inventory.Items.ToList())
                _machine.MoveFromInventory(item.Key, item.Value);
        }

        private void Dismantle()
        {
            var machine = _machine;
            CloseScreen();
            machine.Dismantle();
        }

        private void Update()
        {
            IsOpen = ViewHandler.IsOpen;

            if (_machine != null)
                UpdateScreen(_machine);
            else if (_panel.gameObject.activeSelf)
                CloseScreen();
        }

        private void UpdateScreen(MachineService machine)
        {
            var isGenerator = machine.Type.Category == CategoryItemEnum.Generator;
            var isStorage = machine.Type.Category == CategoryItemEnum.Storage;
            var isDefense = machine.Type.Category == CategoryItemEnum.Defense;
            var usesEnergy = machine.Type.MaxBuffer > 0;

            _title.text = machine.Type.Name.ToUpper();
            _subtitle.text = Locale.Translate["BuildScreen"][$"{machine.Type.Category}"];
            if (machine.Health != null)
                _subtitle.text += $"   {Locale.Translate["WindowsMachine"]["Health"]} {Mathf.CeilToInt(machine.Health.Current)}/{machine.Health.Max}";
            _icon.sprite = machine.Type.Icon;

            _status.gameObject.SetActive(usesEnergy);
            _energyText.text = $"{machine.Buffer}/{machine.Type.MaxBuffer}";
            _energyBar.Show(machine.Buffer, machine.Type.MaxBuffer);

            var time = isGenerator ? machine.Type.MaxProcessTime : machine.Recipe.Time;
            _processText.text = $"{Mathf.FloorToInt(machine.ProcessTime)}/{time}";
            _processBar.Show(machine.ProcessTime, time);

            // Generators give this energy and the others use it
            _powerLabel.text = Locale.Translate["WindowsMachine"][isGenerator ? "PowerGenerated" : isDefense ? "PowerAttack" : "PowerConsume"];
            _power.text = $"{(isGenerator ? "+" : "-")}{machine.Type.Power}\u00B5{(isDefense ? "" : "/s")}";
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

            // Recipe
            var recipe = machine.Recipe;
            _recipe.gameObject.SetActive(machine.Type.GetRecipes().Count > 1);
            _recipeText.text = string.Join(" + ", recipe.Outputs.Select(x => PixelUi.GetName(x.Material)));

            _storeButton.gameObject.SetActive(isStorage && machine.Type.Capacity > 0);

            // Pipes and walls have nothing inside
            var height = isStorage || recipe.Outputs.Any() || recipe.Inputs.Any() && !isGenerator ? Height : usesEnergy ? MiddleHeight : SmallHeight;
            _panel.sizeDelta = new Vector2(Width, height);
            PixelUi.Place(_footer, 0, height - 98, Width, 78);

            UpdateSlots(machine, isStorage);
        }

        /// <summary>
        /// The slots are created again only when what they show changes, or the clicks would be lost
        /// </summary>
        private void UpdateSlots(MachineService machine, bool isStorage)
        {
            var shown = $"{machine.GetInstanceID()} {machine.RecipeIndex} {string.Join(" ", machine.Stored.Select(x => $"{x.Key}{x.Value}"))}";
            if (shown == _shown) return;
            _shown = shown;

            PixelUi.Clear(_slots);
            var locale = Locale.Translate["WindowsMachine"];

            if (isStorage)
            {
                if (machine.Type.Capacity > 0)
                    AddLine("Inside", locale["Inside"], machine.Type.MaxBuffer > 0 ? 250 : 98, machine.Stored
                        .Select(x => (x.Key, $"{x.Value}", Color.white)).ToList(), x => machine.MoveToInventory(x, int.MaxValue));
                return;
            }

            // The fuel of the generators has its own button
            var inputs = machine.Type.Category == CategoryItemEnum.Generator
                ? new List<MachineModel.ResourcesToBuildObject>()
                : machine.Recipe.Inputs;

            AddLine("Inputs", locale["Inputs"], 290, inputs.Select(x =>
            {
                var amount = machine.GetStored(x.Material);
                return (x.Material, $"{amount}/{x.Amount}", amount < x.Amount ? PixelUi.BadColor : PixelUi.GoodColor);
            }).ToList(), x => machine.MoveFromInventory(x, Mathf.Max(MinMove, inputs.First(y => y.Material == x).Amount)));

            AddLine("Outputs", locale["Outputs"], 350, machine.Recipe.Outputs
                .Select(x => (x.Material, $"{machine.GetStored(x.Material)}", Color.white))
                .ToList(), x => machine.MoveToInventory(x, int.MaxValue));
        }

        private void AddLine(string lineName, string title, float y, IList<(Material Material, string Amount, Color Color)> items, System.Action<Material> click)
        {
            if (items.Count == 0) return;

            var label = PixelUi.CreateText(_slots, $"{lineName}Title");
            label.text = title;
            label.color = PixelUi.SubtitleColor;
            PixelUi.Place(label, Side, y, ContentWidth, 20);

            for (var i = 0; i < items.Count; i++)
            {
                var item = items[i];
                var slot = PixelUi.CreateButton(_slots, $"{lineName}/{item.Material}");
                PixelUi.Place(slot, Side + i % SlotsPerLine * (SlotWidth + SlotSpace), y + 22 + i / SlotsPerLine * (SlotHeight + SlotSpace), SlotWidth, SlotHeight);
                slot.onClick.AddListener(delegate { click(item.Material); });

                PixelUi.Place(PixelUi.CreateIcon(slot.transform, "Image", PixelUi.GetIcon(item.Material)), 2, 1, PixelUi.IconSize, PixelUi.IconSize);
                var amount = PixelUi.CreateText(slot.transform, "Amount", alignment: TextAnchor.MiddleRight);
                amount.text = item.Amount;
                amount.color = item.Color;
                PixelUi.Place(amount, 32, 0, SlotWidth - 36, SlotHeight);
            }
        }

        private void OpenScreen()
        {
            // Get Component in parent, because the collider is in the child.
            var target = Utilities.GetGameObjectFromMousePosition();
            var machine = target == null ? null : target.GetComponentInParent<MachineService>();

            if (machine != null) Open(machine);
        }

        public void Open(MachineService machine)
        {
            if (_panel.gameObject.activeSelf || ViewHandler.IsOpen) return;

            _machine = machine;
            _shown = null;
            _panel.gameObject.SetActive(true);
            UpdateScreen(machine);

            ViewHandler.IsOpen = true;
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
