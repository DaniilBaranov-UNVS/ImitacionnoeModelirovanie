using UnityEngine;
using UnityEngine.InputSystem;

namespace SimulationCourse
{
    // Основа — итоговая SimpleCannon (занятие 2, «Этап 6»). Добавлено по условию задания №1:
    // движение W/A/S/D и поворот Q/E, случайные масса и радиус следующего снаряда.
    public class CannonController : MonoBehaviour
    {
        [SerializeField] private Transform _muzzle;
        [SerializeField] private TrajectoryRenderer _trajectory;
        [SerializeField] private GameObject _projectilePrefab;

        [Header("Выстрел")]
        [SerializeField, Min(0f)] private float _muzzleSpeed = 35f;
        [SerializeField] private Vector2 _massRange = new Vector2(2f, 6f);     // кг
        [SerializeField] private Vector2 _radiusRange = new Vector2(0.1f, 0.2f); // м

        [Header("Следующий снаряд (только чтение)")]
        [SerializeField] private float _mass;
        [SerializeField] private float _radius;

        [Header("Движение")]
        [SerializeField, Min(0f)] private float _moveSpeed = 5f;  // м/с
        [SerializeField, Min(0f)] private float _turnSpeed = 60f; // град/с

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

        // Масса и радиус выбираются один раз и лежат в полях до выстрела: их получают и линия, и ядро
        private void RollNextProjectile()
        {
            _mass = Random.Range(_massRange.x, _massRange.y);
            _radius = Random.Range(_radiusRange.x, _radiusRange.y);
        }

        private void Fire(Vector3 initialVelocity)
        {
            GameObject core = Instantiate(_projectilePrefab, _muzzle.position, Quaternion.identity);
            var drag = core.GetComponent<QuadraticDrag>();
            // Те же _mass и _radius, что у превью, — параметры воздуха общие и берутся у рендерера
            drag.SetPhysicalParams(_mass, _radius, _trajectory.DragCoefficient, _trajectory.AirDensity,
                _trajectory.Wind, initialVelocity);
        }
    }
}
