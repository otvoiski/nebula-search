using UnityEngine;

namespace Assets.Data.Combat
{
    /// <summary>
    /// Shakes the camera, and shows more of the map during the waves
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class CombatCamera : MonoBehaviour
    {
        private const float MaxShake = .45f;
        private const float ShakeDistance = 9f;
        private const float WaveZoom = 1.28f;

        private static CombatCamera _instance;

        private Camera _camera;
        private Vector3 _offset;
        private float _shake;
        private float _size;
        private float _zoom = 1;

        public static bool IsFighting { get; set; }

        /// <summary>
        /// Shows even more, as when the ship flies. 1 is the normal size
        /// </summary>
        public static float Zoom { get; set; } = 1;

        private void Awake()
        {
            _instance = this;
            _camera = GetComponent<Camera>();
            _size = _camera.orthographicSize;
            IsFighting = false;
            Zoom = 1;
        }

        /// <summary>
        /// Weaker when it's far from the center of the screen
        /// </summary>
        public static void Shake(Vector3 point, float power)
        {
            if (_instance == null) return;

            var player = PlayerCombatService.Instance;
            var distance = player == null ? 0 : Vector3.Distance(player.transform.position, point);
            _instance._shake = Mathf.Min(MaxShake, _instance._shake + power * Mathf.Clamp01(1 - distance / ShakeDistance));
        }

        private void Update()
        {
            _shake = Mathf.MoveTowards(_shake, 0, Time.deltaTime * (.25f + _shake * 5));

            var zoom = Mathf.MoveTowards(_zoom, Mathf.Max(Zoom, IsFighting ? WaveZoom : 1), Time.deltaTime * .35f);
            if (Mathf.Approximately(zoom, _zoom)) return;
            _zoom = zoom;
            _camera.orthographicSize = _size * _zoom;
        }

        // Only moved while drawing, so who follows the player and the mouse never see the shake
        private void OnPreCull()
        {
            _offset = _shake <= 0 ? Vector3.zero : transform.rotation * (Vector3)(Random.insideUnitCircle * _shake);
            transform.position += _offset;
        }

        private void OnPostRender()
        {
            transform.position -= _offset;
            _offset = Vector3.zero;
        }
    }
}
