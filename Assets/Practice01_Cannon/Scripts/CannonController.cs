using UnityEngine;
using UnityEngine.InputSystem;

namespace SimulationCourse
{
    public class CannonController : MonoBehaviour
    {
        [SerializeField] private Transform _muzzle;
        [SerializeField] private TrajectoryRenderer _trajectory;
        [SerializeField] private GameObject _projectilePrefab;

        [Header("Выстрел")]
        [SerializeField, Min(0f)] private float _muzzleSpeed = 35f;
        [SerializeField] private Vector2 _massRange = new Vector2(2f, 6f);
        [SerializeField] private Vector2 _radiusRange = new Vector2(0.1f, 0.2f);

        [Header("Следующий снаряд")]
        [SerializeField] private float _mass;
        [SerializeField] private float _radius;

        [Header("Движение")]
        [SerializeField, Min(0f)] private float _moveSpeed = 5f;
        [SerializeField, Min(0f)] private float _turnSpeed = 60f;

        [SerializeField] private TargetSpawner _targets;
        private int _shots;
        private int _hits;

        private void OnGUI() =>
            GUI.Label(new Rect(16, 16, 300, 30), $"Выстрелы: {_shots}   Попадания: {_hits}");

        private void Start()
        {
            RollNextProjectile();
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null) Move(keyboard);

            Vector3 v0 = _muzzle.forward * _muzzleSpeed;
            _trajectory.Draw(_muzzle.position, v0, _mass, _radius);

            if (keyboard != null && keyboard.spaceKey.wasPressedThisFrame)
            {
                Fire(v0);
                RollNextProjectile();
                _trajectory.Draw(_muzzle.position, v0, _mass, _radius);
            }
        }

        private void Move(Keyboard keyboard)
        {
            float x = (keyboard.dKey.isPressed ? 1f : 0f) - (keyboard.aKey.isPressed ? 1f : 0f);
            float z = (keyboard.wKey.isPressed ? 1f : 0f) - (keyboard.sKey.isPressed ? 1f : 0f);
            float yaw = (keyboard.eKey.isPressed ? 1f : 0f) - (keyboard.qKey.isPressed ? 1f : 0f);

            transform.position += new Vector3(x, 0f, z) * (_moveSpeed * Time.deltaTime);
            transform.Rotate(0f, yaw * _turnSpeed * Time.deltaTime, 0f);
        }

        // одна и та же пара для линии и для ядра
        private void RollNextProjectile()
        {
            _mass = Random.Range(_massRange.x, _massRange.y);
            _radius = Random.Range(_radiusRange.x, _radiusRange.y);
        }

        private bool HitTarget(GameObject target)
        {
            if (!_targets.TryMarkHit(target)) return false;
            _hits++;
            return true;
        }

        private void Fire(Vector3 initialVelocity)
        {
            GameObject core = Instantiate(_projectilePrefab, _muzzle.position, Quaternion.identity);
            var drag = core.GetComponent<QuadraticDrag>();
            _shots++;
            if (_targets != null) drag.TryHit = HitTarget;
            // Те же _mass и _radius, что у превью, — параметры воздуха общие и берутся у рендерера
            drag.SetPhysicalParams(_mass, _radius, _trajectory.DragCoefficient, _trajectory.AirDensity,
                _trajectory.Wind, initialVelocity);
        }
    }
}
