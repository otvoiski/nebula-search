using Assets.Data.Util;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Assets.Data
{
    public class PlayerHandler : MonoBehaviour
    {
        private InputMaster _input;
        private ViewHandler _viewHandler;
        private Vector2 _move;
        private Vector3 _cameraOffset;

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
            // The camera sees the map from the other side, so the axes are inverted
            var direction = new Vector3(-_move.x, 0, -_move.y);

            PlayerMovement(direction);
            PlayerRotate(direction);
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
        /// Turn to where the player walks, and keep the last direction when it stops
        /// </summary>
        private void PlayerRotate(Vector3 direction)
        {
            if (direction != Vector3.zero)
            {
                transform.rotation = Quaternion.RotateTowards(
                    transform.rotation,
                    Quaternion.LookRotation(direction),
                    _rotationSpeed * Time.deltaTime);
            }
        }

        private void PlayerMovement(Vector3 direction)
        {
            if (direction != Vector3.zero)
            {
                var controller = GetComponent<CharacterController>();
                controller.Move((direction + Vector3.down * .5f) * Time.deltaTime * _speed);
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