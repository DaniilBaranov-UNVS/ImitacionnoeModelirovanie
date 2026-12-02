using UnityEngine;

namespace SimulationCourse
{
    public sealed class DroneMotor : MonoBehaviour
    {
        [SerializeField, Min(0.1f)] private float maxThrust = 6f;
        [SerializeField] private bool spinsClockwise;
        [SerializeField, Min(0f)] private float torqueCoefficient = 0.05f;
        [SerializeField, Min(0.001f)] private float responseTime = 0.05f;

        [Header("Визуал")]
        [SerializeField] private Transform propellerVisual;
        [SerializeField, Min(0f)] private float visualDegreesPerNewton = 600f;

        public float Command { get; set; }
        public float Thrust { get; private set; }
        public bool Failed { get; set; }
        public float MaxThrust => maxThrust;
        public float TorqueCoefficient => torqueCoefficient;

        // Реактивный момент корпуса направлен против вращения винта.
        // В Unity положительный поворот вокруг +Y виден сверху как по часовой.
        public float YawSign => spinsClockwise ? -1f : 1f;

        public void Apply(Rigidbody body, float deltaTime)
        {
            float target = Failed ? 0f : Mathf.Clamp(Command, 0f, maxThrust);

            // Мотор не меняет обороты мгновенно: простое запаздывание.
            float blend = Mathf.Clamp01(deltaTime / responseTime);
            Thrust += (target - Thrust) * blend;

            Vector3 force = transform.up * Thrust;
            body.AddForceAtPosition(force, transform.position, ForceMode.Force);

            Vector3 reaction = transform.up * (YawSign * torqueCoefficient * Thrust);
            body.AddTorque(reaction, ForceMode.Force);

            Debug.DrawRay(transform.position, force * 0.1f, Failed ? Color.red : Color.green);
        }

        private void Update()
        {
            if (propellerVisual == null) return;
            float direction = spinsClockwise ? 1f : -1f;
            float step = direction * Thrust * visualDegreesPerNewton * Time.deltaTime;
            propellerVisual.Rotate(Vector3.up, step, Space.Self);
        }
    }
}
