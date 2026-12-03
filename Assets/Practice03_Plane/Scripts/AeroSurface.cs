using UnityEngine;

namespace SimulationCourse
{
    /// <summary>
    /// Аэродинамическая поверхность: крыло, стабилизатор или киль. Сила считается по скорости
    /// <b>самой точки</b> поверхности (с учётом вращения корпуса) и прикладывается в этой точке.
    /// Оси: forward — хорда, right — размах, up — нормаль профиля.
    /// </summary>
    public sealed class AeroSurface : MonoBehaviour
    {
        [SerializeField] private Rigidbody _body;

        [Header("Геометрия")]
        [SerializeField, Min(0f)] private float _area = 8f; // S, м²

        [Header("Профиль")]
        [SerializeField] private float _liftSlope = 5f;      // dCL/dα, 1/рад
        [SerializeField] private float _zeroLiftAoa = -3f;   // °, α при CL = 0
        [SerializeField] private float _stallAoa = 15f;      // ° от нулевой подъёмной силы
        [SerializeField] private float _cd0 = 0.03f;
        [SerializeField] private float _inducedFactor = 0.06f;

        [Header("Рули")]
        [Tooltip("На сколько градусов эквивалентно меняется угол атаки при отклонении руля на 1.")]
        [SerializeField] private float _controlAuthority;

        private float _deflection;
        private PlaneController _plane;
        public float ExtraDrag { get; set; }

        private void Awake() => _plane = _body.GetComponent<PlaneController>();

        public float Deflection
        {
            get => _deflection;
            set => _deflection = Mathf.Clamp(value, -1f, 1f);
        }

        public float StallDepth { get; private set; }

        private void FixedUpdate()
        {
            Vector3 position = transform.position;
            Vector3 velocity = _body.GetPointVelocity(position);
            if (_plane != null) velocity -= _plane.Wind;
            float speed = velocity.magnitude;
            if (speed < 0.5f) return;

            Vector3 flowDir = velocity / speed;
            Vector3 liftAxis = Vector3.Cross(flowDir, transform.right);
            if (liftAxis.sqrMagnitude < 1e-6f) return;
            liftAxis.Normalize();

            float aoa = AeroMath.AngleOfAttack(transform.InverseTransformDirection(velocity));
            float alpha = aoa + _deflection * _controlAuthority * Mathf.Deg2Rad - _zeroLiftAoa * Mathf.Deg2Rad;
            float cl = AeroMath.LiftCoefficient(alpha, _liftSlope, _stallAoa * Mathf.Deg2Rad, out float stallDepth);
            float cd = AeroMath.DragCoefficient(_cd0 + ExtraDrag, _inducedFactor, cl, alpha, stallDepth);
            StallDepth = stallDepth;

            float qS = AeroMath.DynamicPressure(speed) * _area;
            Vector3 force = liftAxis * (qS * cl) - flowDir * (qS * cd);
            _body.AddForceAtPosition(force, position, ForceMode.Force);
        }
    }
}
