using System;
using Assets.Data.Enum;
using Assets.Data.Service;
using Assets.Data.Util;
using Assets.Data.World;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Assets.Data.Combat
{
    /// <summary>
    /// Health, weapons and dodge of the player. When it dies it's torn apart, and comes back some seconds later
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerCombatService : MonoBehaviour
    {
        public const float MaxHealth = 100f;
        public const float RespawnTime = 4f;

        private const float SafeTime = 6f;
        private const float HealBySecond = 3f;
        private const float DodgeTime = .17f;
        private const float DodgeSpeed = 19f;
        private const float DodgeDelay = .9f;
        private const float SafeRespawn = 3.5f;

        public static PlayerCombatService Instance { get; private set; }

        private PlayerHandler _player;
        private CharacterController _controller;
        private Vector3 _home;
        private Vector3 _lastPosition;
        private Vector3 _walk;
        private Vector3 _dodge;
        private float _dodgeTimer;
        private float _dodgeDelay;
        private float _safe;
        private bool _isClickOnMachine;

        public HealthService Health { get; private set; }
        public WeaponService Weapon { get; private set; }

        /// <summary>
        /// Seconds until the player comes back
        /// </summary>
        public float Respawn { get; private set; }

        /// <summary>
        /// Where the player comes back
        /// </summary>
        public Vector3 Home
        {
            get => _home;
            set => _home = value;
        }

        public event Action<Damage> Hurt;

        private void Awake()
        {
            Instance = this;
            _player = GetComponent<PlayerHandler>();
            _controller = GetComponent<CharacterController>();
            _home = _lastPosition = transform.position;

            Health = HealthService.Add(gameObject, MaxHealth, TeamEnum.Player);
            Health.Radius = .28f;
            Health.CenterHeight = .15f;
            Health.Damaged += OnDamaged;
            Health.Died += OnDied;
            Weapon = gameObject.AddComponent<WeaponService>();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (Health.IsDead)
            {
                Respawn -= Time.deltaTime;
                if (Respawn <= 0) ComeBack();
                return;
            }

            var step = transform.position - _lastPosition;
            step.y = 0;
            _lastPosition = transform.position;
            if (step.sqrMagnitude > .000001f) _walk = step.normalized;
            else if (_dodgeTimer <= 0) _walk = Vector3.zero;

            _safe += Time.deltaTime;
            if (_safe > SafeTime) Health.Heal(HealBySecond * FoodService.Instance.Healing * Time.deltaTime);

            UpdateDodge();
            if (!ViewHandler.IsOpen) ReadInput();
        }

        private void ReadInput()
        {
            if (Input.GetMouseButtonDown(0)) _isClickOnMachine = IsMachineUnderMouse();

            // The left button also opens the machines, so over them only the right one shoots
            if (Input.GetMouseButton(0) && !_isClickOnMachine || Input.GetMouseButton(1))
                Weapon.Shoot(GetMousePoint());

            for (var i = 0; i < WeaponModel.All.Count; i++)
            {
                if (Input.GetKeyDown(KeyCode.Alpha1 + i)) Weapon.Select(WeaponModel.All[i].Id);
            }

            var wheel = Input.mouseScrollDelta.y;
            if (Mathf.Abs(wheel) > .01f) Weapon.SelectNext(wheel > 0 ? -1 : 1);
            if (Input.GetKeyDown(KeyCode.R)) Weapon.Reload();
            if (Input.GetKeyDown(KeyCode.Space)) Dodge(_walk != Vector3.zero ? _walk : transform.forward);
        }

        private static bool IsMachineUnderMouse()
        {
            var target = Utilities.GetGameObjectFromMousePosition();
            return target != null && target.GetComponentInParent<MachineService>() != null;
        }

        private static Vector3 GetMousePoint()
        {
            var ray = Camera.main.ScreenPointToRay(Input.mousePosition);
            var plane = new Plane(Vector3.up, Vector3.up * (CombatService.FloorHeight + WeaponService.ShotHeight));
            return plane.Raycast(ray, out var distance) ? ray.GetPoint(distance) : Vector3.zero;
        }

        #region Dodge

        /// <summary>
        /// Fast step, and nothing hurts during it
        /// </summary>
        public bool Dodge(Vector3 direction)
        {
            if (_dodgeDelay > 0 || Health.IsDead) return false;

            _dodge = direction.normalized;
            _dodgeTimer = DodgeTime;
            _dodgeDelay = DodgeDelay;
            Health.DamageTaken = 0;
            CombatSound.Play("dash", .6f);
            return true;
        }

        private void UpdateDodge()
        {
            _dodgeDelay -= Time.deltaTime;
            if (_dodgeTimer <= 0) return;

            _dodgeTimer -= Time.deltaTime;
            _controller.Move((_dodge * DodgeSpeed + Vector3.down * .5f) * Time.deltaTime);
            EffectService.Smoke(transform.position + Vector3.down * .2f, .16f);
            if (_dodgeTimer <= 0) Health.DamageTaken = 1;
        }

        #endregion Dodge

        #region Death

        private void OnDamaged(Damage damage)
        {
            _safe = 0;
            GoreService.Spray(Health.Center, damage.Direction, Mathf.Clamp(Mathf.RoundToInt(damage.Amount * .6f), 3, 18), 2.5f);
            CombatCamera.Shake(transform.position, Mathf.Min(.2f, damage.Amount * .008f));
            CombatSound.Play("hurt", .8f);
            Hurt?.Invoke(damage);
        }

        private void OnDied(Damage damage)
        {
            Respawn = RespawnTime;

            var body = EnemyBody.Create(CombatHandler.Root, "Astronaut", 1.1f);
            var floor = transform.position;
            floor.y = CombatService.FloorHeight;
            body.transform.SetPositionAndRotation(floor, transform.rotation);
            GoreService.TearApart(body, damage, 14, "blood");
            Destroy(body.gameObject);

            CombatCamera.Shake(transform.position, .4f);
            CombatSound.Play("gib");
            SetAlive(false);
        }

        private void ComeBack()
        {
            var world = WorldService.Instance;
            if (world != null && world.Player != null)
            {
                _home = world.SpawnPosition;
                world.MovePlayer(_home);
            }
            else transform.position = _home;

            _lastPosition = _home;
            SetAlive(true);
            Health.DamageTaken = 1;
            Health.Restore();

            // Nobody waits for the player beside the place of the return
            CombatService.Explode(_home, SafeRespawn, 60, TeamEnum.Player, DamageType.Electric, 7);
        }

        /// <summary>
        /// Continue a saved game with this part of the health
        /// </summary>
        public void Restore(float health)
        {
            SetAlive(true);
            Health.DamageTaken = 1;
            Health.Restore(health);
            _dodgeTimer = 0;
            _lastPosition = transform.position;
        }

        private void SetAlive(bool isAlive)
        {
            _player.enabled = isAlive;
            _controller.enabled = isAlive;
            foreach (var item in GetComponentsInChildren<Renderer>(true)) item.enabled = isAlive;
            foreach (var item in GetComponents<BoxCollider>()) item.enabled = isAlive;
        }

        #endregion Death
    }
}
