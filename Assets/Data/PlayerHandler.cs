using Assets.Data.Util;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Assets.Data
{
    public class PlayerHandler : MonoBehaviour
    {
        private const float MIN_LOOK_DISTANCE = .1f;

        private InputMaster _input;
        private ViewHandler _viewHandler;
        private Vector2 _move;
        private Vector3 _cameraOffset;

        /// <summary>
        /// Multiplies the speed, that is lower with hunger
        /// </summary>
        public float SpeedPart { get; set; } = 1;

        [SerializeField] private float _speed;
        [SerializeField, Tooltip("Degrees per second")] private float _rotationSpeed = 720f;
        [SerializeField] private bool _cameraFollow;
        [SerializeField, Range(.01f, 1f)] private float _SmoothFactorCamera = .5f;
        [SerializeField] private bool _cameraLookAtPlayer;

        public void Awake()
        {
            // Load viewHandler
            _viewHandler = GameObject.Find(ViewHandler.NAME)
                .GetComponent<ViewHandler>();

            // default speed
            _speed = 10f;

            // Load inputSystem
            _input = new InputMaster();
            _input.Player.Inventory.performed += ToggleInventory;
            _input.Player.Movement.performed += _ => _move = _.ReadValue<Vector2>(); // Read Movement
            _input.Player.Movement.canceled += _ => _move = Vector2.zero;
        }

        private void Start()
        {
            _cameraOffset = Camera.main.transform.position - transform.position;
            _cameraFollow = true;
            _cameraLookAtPlayer = true;
        }

        private void Update()
        {
            PlayerMovement(_move);
            PlayerRotate(Input.mousePosition);
            MoveMousePointer();
        }

        private void LateUpdate()
        {
            if (_cameraFollow)
            {
                var pos = transform.position + _cameraOffset;
                var camera = Camera.main.transform;

                camera.position = Vector3.Lerp(camera.position, pos, _SmoothFactorCamera);
                if (_cameraLookAtPlayer)
                    camera.transform.LookAt(transform);
            }
        }

        /// <summary>
        /// Turn to the point of the floor under the mouse, without tilting
        /// </summary>
        private void PlayerRotate(Vector3 mousePosition)
        {
            // A plane has no end, so it also works with the mouse out of the map
            var feet = GetComponent<CharacterController>().bounds.min;
            var ray = Camera.main.ScreenPointToRay(mousePosition);
            if (!new Plane(Vector3.up, feet).Raycast(ray, out var distance)) return;

            var direction = ray.GetPoint(distance) - transform.position;
            direction.y = 0;

            // Too close there is no direction, and the player would shake
            if (direction.magnitude < MIN_LOOK_DISTANCE) return;

            transform.rotation = Quaternion.RotateTowards(
                transform.rotation,
                Quaternion.LookRotation(direction),
                _rotationSpeed * Time.deltaTime);
        }

        private void PlayerMovement(Vector2 move)
        {
            if (move != Vector2.zero)
            {
                var controller = GetComponent<CharacterController>();
                controller.Move(new Vector3(x: -move.x, y: -0.5f, z: -move.y) * Time.deltaTime * _speed * SpeedPart);
            }
        }

        /// <summary>
        /// The debug option moves the light that follows the mouse on the map
        /// </summary>
        private void MoveMousePointer()
        {
            Utilities.GetMousePositionToVector3(LayerMask.GetMask(Utilities.GRID_LAYER), true);
        }

        public void ToggleInventory(InputAction.CallbackContext obj)
        {
            _viewHandler.ToggleInventory();
        }

        public void OnEnable()
        {
            _input.Player.Enable();
        }

        public void OnDisable()
        {
            _input.Player.Disable();
        }
    }
}