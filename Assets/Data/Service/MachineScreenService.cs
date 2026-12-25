using Assets.Data.Enum;
using Assets.Data.Util;
using Assets.Data.Util.Toast;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Assets.Data.Service
{
    public class MachineScreenService : MonoBehaviour
    {
        public bool IsOpen;

        private InputMaster _input;
        private Transform _panel;
        private MachineService _machine;
        private Button _fuelButton;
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

            // Map Panel
            _panel = transform.Find("Panel");

            // Map Button
            _panel.Find("Buttons").Find("Close").GetComponentInChildren<Button>().onClick.AddListener(CloseScreen);

            CreateFuelButton();
        }

        /// <summary>
        /// Button to move fuel from the inventory to the generator
        /// </summary>
        private void CreateFuelButton()
        {
            var fuel = new GameObject("Fuel", typeof(RectTransform), typeof(Image), typeof(Button));
            fuel.transform.SetParent(_panel, false);

            var rect = fuel.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(280, 50);
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, 1);
            rect.anchoredPosition = new Vector2(0, -440);
            fuel.GetComponent<Image>().color = new Color(0, 0, 0, .6f);

            _fuelButton = fuel.GetComponent<Button>();
            _fuelButton.onClick.AddListener(InsertFuel);
            _fuelText = Utilities.CreateText(fuel.transform, 18);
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
            // Update Title
            _panel.Find("Title").Find("Text").GetComponent<TextMeshProUGUI>().text = machine.Type.Title;

            // Update Information
            _panel.Find("Information").Find("Energy").GetComponentInChildren<TextMeshProUGUI>()
                .text = $"{machine.Buffer}/{machine.Type.MaxBuffer}";

            var power = _panel.Find("Information").Find("Power").GetComponentInChildren<TextMeshProUGUI>();
            if (machine.Type.Power > 0)
            {
                power.text = $"+{machine.Type.Power}μ";
                power.color = Color.green;
            }
            else
            {
                power.text = $"-{machine.Type.Power}μ";
                power.color = Color.red;
            }

            _panel.Find("Information").Find("ProcessTime").GetComponentInChildren<TextMeshProUGUI>()
                .text = $"{machine.ProcessTime}/{machine.Type.MaxProcessTime}";

            // Fuel
            var isGenerator = machine.Type.Category == CategoryItemEnum.Generator && machine.Type.Inputs.Any();
            _fuelButton.gameObject.SetActive(isGenerator);
            if (isGenerator)
                _fuelText.text = $"{machine.Type.Inputs[0].Material}: {machine.Amount}   [+1]";

            // Process Sliders
            var energy = _panel.Find("Process").Find("Energy").GetComponentInChildren<Slider>();
            energy.maxValue = machine.Type.MaxBuffer;
            energy.value = machine.Buffer;

            var process = _panel.Find("Process").Find("ProcessTime").GetComponentInChildren<Slider>();
            process.maxValue = machine.Type.MaxProcessTime;
            process.value = machine.ProcessTime;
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