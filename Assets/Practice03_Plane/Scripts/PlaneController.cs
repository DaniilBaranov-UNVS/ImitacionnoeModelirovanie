using UnityEngine;
using UnityEngine.InputSystem;

namespace SimulationCourse
{
    /// <summary>
    /// Читает Action Map «Plane» и раздаёт сигналы модулям: Pitch → руль высоты, Roll → элероны,
    /// Yaw → руль направления, Throttle → двигатель. Управление аэродинамическое: отклоняем руль, а не прикладываем момент.
    /// </summary>
    public sealed class PlaneController : MonoBehaviour
    {
        [Header("Ввод")]
        [SerializeField] private InputActionReference _pitch;
        [SerializeField] private InputActionReference _roll;
        [SerializeField] private InputActionReference _yaw;
        [SerializeField] private InputActionReference _throttle;

        [Header("Корпус")]
        [SerializeField] private Rigidbody _body;
        [SerializeField] private Vector3 _centerOfMass = Vector3.zero;
        [Tooltip("Моменты инерции (тангаж X, рысканье Y, крен Z), кг·м².")]
        [SerializeField] private Vector3 _inertiaTensor = new Vector3(2000f, 2500f, 1500f);

        [Header("Модули")]
        [SerializeField] private AeroSurface _leftWing;
        [SerializeField] private AeroSurface _rightWing;
        [SerializeField] private AeroSurface _elevator;
        [SerializeField] private AeroSurface _rudder;
        [SerializeField] private PlaneEngine _engine;
        [SerializeField, Min(0f)] private float _throttleRate = 0.5f; // доля газа в секунду

        private float _throttleLevel;

        [SerializeField] private Vector3 _wind;
        public Vector3 Wind => _wind;
        public bool Airbrake { get; private set; }

        private void Update()
        {
            if (Keyboard.current?.bKey.wasPressedThisFrame == true) Airbrake = !Airbrake;
        }

        public float ThrottleLevel => _throttleLevel;

        private void Awake()
        {
            _body.centerOfMass = _centerOfMass;
            _body.inertiaTensor = _inertiaTensor;
            _body.inertiaTensorRotation = Quaternion.identity;
        }

        private void OnEnable()
        {
            _pitch.action.Enable();
            _roll.action.Enable();
            _yaw.action.Enable();
            _throttle.action.Enable();
        }

        private void OnDisable()
        {
            _pitch.action.Disable();
            _roll.action.Disable();
            _yaw.action.Disable();
            _throttle.action.Disable();
        }

        private void FixedUpdate()
        {
            float pitch = _pitch.action.ReadValue<float>();   // +1 — штурвал на себя, нос вверх
            float roll = _roll.action.ReadValue<float>();     // +1 — крен вправо
            float yaw = _yaw.action.ReadValue<float>();       // +1 — нос вправо

            // Положительное отклонение поверхности увеличивает её подъёмную силу.
            _elevator.Deflection = -pitch;                    // подъёмная сила хвоста вниз → нос вверх
            _leftWing.Deflection = roll;                      // левое крыло вверх → крен вправо
            _rightWing.Deflection = -roll;
            _rudder.Deflection = yaw;
            _leftWing.ExtraDrag = _rightWing.ExtraDrag = Airbrake ? 0.12f : 0f;

            _throttleLevel = Mathf.Clamp01(_throttleLevel + _throttle.action.ReadValue<float>() * _throttleRate * Time.fixedDeltaTime);
            _engine.Throttle = _throttleLevel;
        }
    }
}
