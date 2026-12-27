using System.Collections.Generic;
using System.Linq;
using Assets.Data.Util;
using Assets.Data.World;
using UnityEngine;
using UnityEngine.UI;

namespace Assets.Data.Combat
{
    /// <summary>
    /// Health and weapons on the bottom left, and the wave on the top
    /// </summary>
    public class CombatHudService : MonoBehaviour
    {
        private const float SlotSize = 40f;
        private const float SlotSpace = 4f;
        private const float AnnounceTime = 3f;
        private const float ComboTop = -134f;
        private const float BossHeight = 48f;
        private const float ComboTime = 2.2f;
        private const int FirstCombo = 4;

        // Around the player, where there isn't any panel
        private const float ArrowDistance = 118f;

        // With this many enemies this close, the player needs a mark to be found
        private const int CrowdSize = 3;
        private const float CrowdDistance = 1.7f;
        private const float MarkerHeight = 1.05f;

        private static CombatHudService _instance;

        private RectTransform _screen;
        private PixelBar _healthBar;
        private Text _healthText;
        private PixelBar _foodBar;
        private Text _foodText;
        private Text _weaponText;
        private Text _ammoText;
        private Text _waveText;
        private Text _waveHint;
        private PixelBar _alertBar;
        private RectTransform _boss;
        private Text _bossName;
        private PixelBar _bossBar;
        private Image _announceBack;
        private Text _title;
        private Text _subtitle;
        private Text _combo;
        private Image _hurt;
        private RectTransform _arrow;
        private RectTransform _marker;
        private readonly List<Image> _slots = new List<Image>();

        private float _announce;
        private float _comboTimer;
        private float _hurtTimer;
        private int _kills;
        private PlayerCombatService _player;

        public int Combo => _kills;

        public static CombatHudService Create(Transform parent, PlayerCombatService player)
        {
            var hud = PixelUi.Create(parent, "Combat").gameObject.AddComponent<CombatHudService>();

            // Under the windows and the other parts of the screen
            hud.transform.SetAsFirstSibling();
            hud._player = player;
            hud.Build();
            return hud;
        }

        private void Build()
        {
            _instance = this;
            _screen = PixelUi.Create(transform, "Screen");

            _hurt = PixelUi.CreateIcon(_screen, "Hurt", null);
            _hurt.color = Color.clear;

            CreatePlayer();
            CreateWave();
            CreateAnnounce();

            _player.Hurt += OnHurt;
            _player.Weapon.Changed += ShowWeapons;
            EnemyService.Killed += OnKilled;
            ShowWeapons();
        }

        private void OnDestroy()
        {
            EnemyService.Killed -= OnKilled;
            if (_instance == this) _instance = null;
        }

        private void CreatePlayer()
        {
            var count = WeaponModel.All.Count;
            var width = count * (SlotSize + SlotSpace) - SlotSpace + 28;
            var panel = PixelUi.CreateFrame(_screen, "Player", "Window");
            PixelUi.Anchor(panel, Vector2.zero, new Vector2(8, 26), new Vector2(width, 116));

            PixelUi.Place(PixelUi.CreateIcon(panel.transform, "HealthIcon", PixelUi.GetSprite("Weapons/Health")), 10, 8, PixelUi.IconSize, PixelUi.IconSize);
            _healthBar = PixelUi.Place(PixelBar.Create(panel.transform, "HealthBar", "BarRed"), 44, 14, 88, PixelBar.Height);
            _healthText = PixelUi.CreateText(panel.transform, "Health", alignment: TextAnchor.MiddleRight);
            PixelUi.Place(_healthText, 132, 14, 28, PixelBar.Height);

            PixelUi.Place(PixelUi.CreateIcon(panel.transform, "FoodIcon", PixelUi.GetSprite("Food")), 168, 8, PixelUi.IconSize, PixelUi.IconSize);
            var foodKey = PixelUi.AddShadow(PixelUi.CreateText(panel.transform, "FoodKey"));
            foodKey.text = "F";
            foodKey.color = PixelUi.MutedColor;
            PixelUi.Place(foodKey, 166, 4, 12, 16);
            _foodBar = PixelUi.Place(PixelBar.Create(panel.transform, "FoodBar", "BarYellow"), 202, 14, 88, PixelBar.Height);
            _foodText = PixelUi.CreateText(panel.transform, "Food", alignment: TextAnchor.MiddleRight);
            PixelUi.Place(_foodText, 290, 14, 28, PixelBar.Height);

            for (var i = 0; i < count; i++)
            {
                var weapon = WeaponModel.All[i];
                var slot = PixelUi.CreateFrame(panel.transform, weapon.Id, "Slot");
                PixelUi.Place(slot, 12 + i * (SlotSize + SlotSpace), 42, SlotSize, 34);
                PixelUi.Place(PixelUi.CreateIcon(slot.transform, "Image", PixelUi.GetSprite($"Weapons/{weapon.Id}")), 4, 8, 32, 24);

                var key = PixelUi.AddShadow(PixelUi.CreateText(slot.transform, "Key"));
                key.text = $"{i + 1}";
                key.color = PixelUi.MutedColor;
                PixelUi.Place(key, 4, 0, 12, 16);
                _slots.Add(slot);
            }

            _weaponText = PixelUi.CreateText(panel.transform, "Weapon");
            PixelUi.Place(_weaponText, 14, 80, 200, 20);
            _ammoText = PixelUi.CreateText(panel.transform, "Ammo", alignment: TextAnchor.MiddleRight);
            _ammoText.color = PixelUi.TitleColor;
            PixelUi.Place(_ammoText, 214, 80, width - 214 - 16, 20);
        }

        private void CreateWave()
        {
            var top = new Vector2(.5f, 1);

            var panel = PixelUi.CreateFrame(_screen, "WavePanel", "Window");
            PixelUi.Anchor(panel, top, new Vector2(0, -64), new Vector2(236, 66));

            _waveText = PixelUi.AddShadow(PixelUi.CreateText(_screen, "Wave", PixelUi.BigText, TextAnchor.MiddleCenter));
            _waveText.color = PixelUi.TitleColor;
            PixelUi.Anchor(_waveText, top, new Vector2(0, -68), new Vector2(260, 34));

            _waveHint = PixelUi.AddShadow(PixelUi.CreateText(_screen, "WaveHint", alignment: TextAnchor.MiddleCenter));
            PixelUi.Anchor(_waveHint, top, new Vector2(0, -102), new Vector2(220, 20));

            _alertBar = PixelUi.Anchor(PixelBar.Create(_screen, "AlertBar", "BarRed"), top, new Vector2(0, -102), new Vector2(208, PixelBar.Height));

            _boss = PixelUi.Create(_screen, "Boss");
            PixelUi.Anchor(_boss, top, new Vector2(0, -134), new Vector2(328, 44));
            _bossName = PixelUi.AddShadow(PixelUi.CreateText(_boss, "Name", alignment: TextAnchor.MiddleCenter));
            _bossName.color = PixelUi.BadColor;
            PixelUi.Place(_bossName, 0, 0, 328, 20);
            _bossBar = PixelUi.Place(PixelBar.Create(_boss, "Bar", "BarRed"), 0, 22, 328, PixelBar.Height);
            _boss.gameObject.SetActive(false);

            // Points to the closest enemy that is out of the screen
            var arrow = PixelUi.CreateIcon(_screen, "Arrow", PixelUi.GetSprite("Weapons/Arrow"));
            _arrow = PixelUi.Anchor(arrow, new Vector2(.5f, .5f), Vector2.zero, new Vector2(32, 32)).rectTransform;

            var marker = PixelUi.CreateIcon(_screen, "Marker", PixelUi.GetSprite("Weapons/Marker"));
            _marker = PixelUi.Anchor(marker, new Vector2(.5f, .5f), Vector2.zero, new Vector2(32, 32)).rectTransform;
            _marker.gameObject.SetActive(false);
        }

        private void CreateAnnounce()
        {
            var middle = new Vector2(.5f, .5f);

            // Dark, so the letters can be read over the fight
            _announceBack = PixelUi.CreateIcon(_screen, "TitleBack", null);
            _announceBack.color = new Color(.03f, .03f, .06f, .72f);
            PixelUi.Anchor(_announceBack, middle, new Vector2(0, 86), new Vector2(520, 68));

            _title = PixelUi.AddShadow(PixelUi.CreateText(_screen, "Title", PixelUi.BigText, TextAnchor.MiddleCenter));
            _title.color = PixelUi.TitleColor;
            PixelUi.Anchor(_title, middle, new Vector2(0, 96), new Vector2(600, 36));

            _subtitle = PixelUi.AddShadow(PixelUi.CreateText(_screen, "Subtitle", alignment: TextAnchor.MiddleCenter));
            PixelUi.Anchor(_subtitle, middle, new Vector2(0, 68), new Vector2(600, 20));

            _combo = PixelUi.AddShadow(PixelUi.CreateText(_screen, "Combo", PixelUi.BigText, TextAnchor.MiddleCenter));
            _combo.color = PixelUi.BadColor;
            PixelUi.Anchor(_combo, new Vector2(.5f, 1), new Vector2(0, ComboTop), new Vector2(380, 36));
        }

        /// <summary>
        /// Big message on the middle of the screen for some seconds
        /// </summary>
        public static void Announce(string title, string subtitle)
        {
            if (_instance == null) return;

            _instance._title.text = title;
            _instance._subtitle.text = subtitle;
            _instance._announce = AnnounceTime;
        }

        private void OnHurt(Damage damage)
        {
            _hurtTimer = Mathf.Clamp(_hurtTimer + damage.Amount * .025f, .25f, .8f);
        }

        private void OnKilled(EnemyService enemy, Damage damage)
        {
            _kills = _comboTimer > 0 ? _kills + 1 : 1;
            _comboTimer = ComboTime;
        }

        private void ShowWeapons()
        {
            var weapon = _player.Weapon.Current;
            for (var i = 0; i < _slots.Count; i++)
            {
                var type = WeaponModel.All[i];
                var hasIt = _player.Weapon.Has(type.Id);
                _slots[i].sprite = PixelUi.GetSprite(type == weapon ? "ButtonSelected" : "Slot");
                _slots[i].transform.Find("Image").GetComponent<Image>().color = hasIt ? Color.white : new Color(0, 0, 0, .55f);
            }

            _weaponText.text = Locale.Translate["Weapon"][weapon.Id];
            _ammoText.text = weapon.MaxAmmo > 0 ? $"{_player.Weapon.GetAmmo(weapon.Id)}/{weapon.MaxAmmo}" : Locale.Translate["Combat"]["NoLimit"];
        }

        private void Update()
        {
            if (_screen.gameObject.activeSelf == ViewHandler.IsOpen)
                _screen.gameObject.SetActive(!ViewHandler.IsOpen);

            _healthBar.Show(_player.Health.Current, _player.Health.Max);
            _healthText.text = $"{Mathf.CeilToInt(_player.Health.Current)}";

            var food = FoodService.Instance;
            _foodBar.Show(food.Current, FoodService.Max);
            _foodText.text = $"{Mathf.CeilToInt(food.Current)}";
            _foodText.color = food.IsHungry ? PixelUi.BadColor : Color.white;

            _hurtTimer = Mathf.MoveTowards(_hurtTimer, 0, Time.deltaTime * 1.5f);
            _hurt.color = new Color(.7f, 0, .05f, _hurtTimer * .45f);

            ShowWave();
            ShowBoss();
            ShowArrow();
            ShowMarker();
            ShowAnnounce();
        }

        private void ShowWave()
        {
            var waves = WaveService.Instance;
            var alert = AlertService.Instance;
            var ship = ShipService.Instance;
            if (waves == null || alert == null) return;

            var locale = Locale.Translate["Combat"];
            var texts = Locale.Translate["Alert"];
            var isQuiet = ship.State == ShipState.Landed && !waves.IsFighting && !alert.IsComing;
            _alertBar.gameObject.SetActive(isQuiet);
            _waveHint.gameObject.SetActive(!isQuiet);
            _waveText.color = isQuiet || ship.IsInOrbit ? PixelUi.TitleColor : PixelUi.BadColor;

            // The engines matter more than the horde
            if (ship.State == ShipState.Launching)
            {
                _waveText.text = ship.IsWaiting ? texts["Ready"] : $"{texts["Engines"]} {Mathf.CeilToInt((1 - ship.Engine) * ShipService.WarmTime)}";
                _waveHint.text = ship.IsWaiting ? texts["GoBack"] : waves.IsFighting ? $"{locale["Enemies"]}: {waves.Left}" : texts["HoldOn"];
                return;
            }

            if (!ship.IsOnGround)
            {
                _waveText.text = texts[ship.IsInOrbit ? "Orbit" : "Flying"];
                _waveHint.text = ship.IsInOrbit ? texts["OrbitHint"] : "";
                return;
            }

            if (waves.IsFighting)
            {
                _waveText.text = $"{locale["Wave"]} {waves.Wave}";
                _waveHint.text = $"{locale["Enemies"]}: {waves.Left}";
                return;
            }

            if (alert.IsComing)
            {
                var seconds = Mathf.CeilToInt(alert.Timer);
                _waveText.text = $"{seconds / 60}:{seconds % 60:00}";
                _waveHint.text = string.Format(texts["From"], texts[$"Side{alert.Compass}"]);
                return;
            }

            _waveText.text = $"{texts["Title"]} {Mathf.FloorToInt(alert.Level * 100)}%";
            _alertBar.Show(alert.Level, 1);
        }

        private void ShowBoss()
        {
            var boss = EnemyService.All.FirstOrDefault(x => x.Type.IsBoss);
            _boss.gameObject.SetActive(boss != null);
            if (boss == null) return;

            _bossName.text = Locale.Translate["Enemy"][boss.Type.Id].ToUpper();
            _bossBar.Show(boss.Health.Current, boss.Health.Max);
        }

        private void ShowArrow()
        {
            var target = GetArrowTarget(out var side);
            _arrow.gameObject.SetActive(target);
            if (!target) return;

            _arrow.anchoredPosition = side * ArrowDistance;

            // Only quarters of a turn keep the pixels sharp
            _arrow.localRotation = Quaternion.Euler(0, 0, Mathf.Round(Vector2.SignedAngle(Vector2.right, side) / 90) * 90);
        }

        private void ShowMarker()
        {
            var player = _player.transform.position;
            var camera = Camera.main;
            var isHidden = camera != null && !_player.Health.IsDead &&
                EnemyService.All.Count(x => (x.transform.position - player).magnitude - x.Type.Radius < CrowdDistance) >= CrowdSize;
            _marker.gameObject.SetActive(isHidden);
            if (!isHidden) return;

            var view = camera.WorldToViewportPoint(player + Vector3.up * MarkerHeight);
            var position = new Vector2((view.x - .5f) * _screen.rect.width, (view.y - .5f) * _screen.rect.height);
            position.y += 16 + Mathf.PingPong(Time.time * 14, 6);
            _marker.anchoredPosition = new Vector2(Mathf.Round(position.x), Mathf.Round(position.y));
        }

        private bool GetArrowTarget(out Vector2 side)
        {
            side = Vector2.zero;

            // Before they arrive only the radar sees them
            var alert = AlertService.Instance;
            if (alert != null && alert.IsComing && Camera.main != null)
            {
                var from = Camera.main.WorldToViewportPoint(_player.transform.position + alert.Side * 20);
                side = new Vector2((from.x - .5f) * _screen.rect.width, (from.y - .5f) * _screen.rect.height).normalized;
                return true;
            }

            // The ones that live on the map aren't coming
            var coming = EnemyService.All.Where(x => x.Den == null).ToList();
            if (coming.Count == 0 || Camera.main == null) return false;

            var closest = coming.OrderBy(x => (x.transform.position - _player.transform.position).sqrMagnitude).First();
            var view = Camera.main.WorldToViewportPoint(closest.transform.position);
            if (view.x > 0 && view.x < 1 && view.y > 0 && view.y < 1) return false;

            side = new Vector2((view.x - .5f) * _screen.rect.width, (view.y - .5f) * _screen.rect.height).normalized;
            return true;
        }

        private void ShowAnnounce()
        {
            var locale = Locale.Translate["Combat"];
            if (_player.Health.IsDead)
            {
                _title.text = locale["Died"];
                _subtitle.text = $"{locale["Respawn"]} {Mathf.CeilToInt(_player.Respawn)}";
                _announce = .1f;
            }

            _announce -= Time.deltaTime;
            _announceBack.gameObject.SetActive(_announce > 0);
            _title.gameObject.SetActive(_announce > 0);
            _subtitle.gameObject.SetActive(_announce > 0);

            _comboTimer -= Time.deltaTime;
            _combo.gameObject.SetActive(!_player.Health.IsDead && _announce <= 0 && _comboTimer > 0 && _kills >= FirstCombo);
            _combo.rectTransform.anchoredPosition = new Vector2(0, _boss.gameObject.activeSelf ? ComboTop - BossHeight : ComboTop);
            _combo.text = $"{locale[_kills >= 16 ? "Combo3" : _kills >= 8 ? "Combo2" : "Combo1"]} x{_kills}";
        }
    }
}
