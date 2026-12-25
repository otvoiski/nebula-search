using UnityEngine;

namespace Assets.Data.Service
{
    /// <summary>
    /// Part of a model that moves while the machine works
    /// </summary>
    public class MotionService : MonoBehaviour
    {
        [SerializeField, Tooltip("Degrees per second on each axis")] private Vector3 _turn;
        [SerializeField, Tooltip("How far it goes")] private Vector3 _slide;
        [SerializeField, Tooltip("Times per second that it goes and comes back")] private float _slideSpeed = 1f;

        private MachineService _machine;
        private Vector3 _start;
        private float _time;
        private float _speed;

        private void Awake()
        {
            _machine = GetComponentInParent<MachineService>();
            _start = transform.localPosition;
        }

        private void Update()
        {
            // It speeds up and slows down, instead of stopping at once
            _speed = Mathf.MoveTowards(_speed, _machine.enabled && _machine.IsWorking ? 1 : 0, Time.deltaTime);
            if (_speed <= 0) return;

            _time += Time.deltaTime * _speed;
            transform.Rotate(_turn * (Time.deltaTime * _speed), Space.Self);
            transform.localPosition = _start + _slide * Mathf.Abs(Mathf.Sin(_time * _slideSpeed * Mathf.PI));
        }
    }
}
