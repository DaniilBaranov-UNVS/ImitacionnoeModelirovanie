using UnityEngine;
using UnityEngine.InputSystem;

namespace SimulationCourse
{
    /// <summary>Телеметрия самолёта: скорость, угол атаки, тяга, вертикальная скорость, углы, перегрузка, срыв.</summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class PlaneHud : MonoBehaviour
    {
        [SerializeField] private PlaneController _controller;
        [SerializeField] private PlaneEngine _engine;
        [SerializeField] private AeroSurface[] _wings;
        [SerializeField] private GateCourse _course;

        [SerializeField] private Camera _chaseCamera;
        [SerializeField] private Camera _cockpitCamera;
        private Rigidbody _body;

        private void Update()
        {
            if (_cockpitCamera == null || _chaseCamera == null ||
                Keyboard.current?.cKey.wasPressedThisFrame != true) return;
            _cockpitCamera.enabled = !_cockpitCamera.enabled;
            _chaseCamera.enabled = !_cockpitCamera.enabled;
        }
        private Vector3 _previousVelocity;
        private float _gForce = 1f;

        public float GForce => _gForce;

        private void Awake() => _body = GetComponent<Rigidbody>();

        private void FixedUpdate()
        {
            Vector3 acceleration = (_body.linearVelocity - _previousVelocity) / Time.fixedDeltaTime;
            _previousVelocity = _body.linearVelocity;
            _gForce = Vector3.Dot(acceleration - Physics.gravity, transform.up) / -Physics.gravity.y;
        }

        private void OnGUI()
        {
            Vector3 v = _body.linearVelocity;
            float aoa = AeroMath.AngleOfAttack(transform.InverseTransformDirection(v - _controller.Wind)) * Mathf.Rad2Deg;
            float pitch = Mathf.Asin(Mathf.Clamp(transform.forward.y, -1f, 1f)) * Mathf.Rad2Deg;
            float roll = Mathf.Atan2(-transform.right.y, transform.up.y) * Mathf.Rad2Deg;
            bool stalled = false;
            foreach (AeroSurface wing in _wings) stalled |= wing.StallDepth > 0f;
            string course = _course != null ? $"\nКольца: {_course.Passed}/{_course.Total}   Время: {_course.Elapsed:0.0} с" : "";

            HudDrawer.Draw(
                $"Скорость: {v.magnitude:0.0} м/с ({v.magnitude * 3.6f:0} км/ч)   Высота: {transform.position.y:0} м\n" +
                $"Угол атаки: {aoa:0.0} °   Вертикальная: {v.y:0.0} м/с\n" +
                $"Газ: {_controller.ThrottleLevel * 100f:0} %   Тяга: {_engine.Thrust / 1000f:0.00} кН\n" +
                $"Крен {roll:0} °   Тангаж {pitch:0} °   Курс {transform.eulerAngles.y:0} °\n" +
                $"Перегрузка: {_gForce:0.0} g" + (stalled ? "   <b><color=red>СВАЛИВАНИЕ</color></b>" : "") + course +
                (_controller.Airbrake ? "\nВоздушный тормоз: вкл" : ""));
        }
    }
}
