using System.Collections.Generic;
using UnityEngine;

namespace SimulationCourse
{
    // Контроллеры пишут команды в своём FixedUpdate,
    // микшер выполняется после них и раздаёт тягу моторам.
    [DefaultExecutionOrder(100)]
    [RequireComponent(typeof(Rigidbody))]
    public sealed class DroneMixer : MonoBehaviour
    {
        [SerializeField] private DroneMotor[] motors = new DroneMotor[4];
        [SerializeField] private bool preserveAttitude = true;

        private Rigidbody _body;
        private float _collective;
        private Vector3 _torque;
        private readonly Vector3[] _arms = new Vector3[4];
        private readonly float[] _commands = new float[4];

        public IReadOnlyList<DroneMotor> Motors => motors;
        public Rigidbody Body => _body;
        public bool Saturated { get; private set; }

        private void Awake()
        {
            _body = GetComponent<Rigidbody>();
            if (motors == null || motors.Length != 4)
            {
                Debug.LogError("DroneMixer рассчитан ровно на 4 мотора.", this);
                enabled = false;
                return;
            }

            foreach (DroneMotor motor in motors)
            {
                if (motor != null) continue;
                Debug.LogError("Назначьте все 4 мотора в DroneMixer.", this);
                enabled = false;
                return;
            }

            CheckSymmetry();
        }

        // Суммарное ускорение тяги вдоль up корпуса, м/с².
        public void SetCollectiveAcceleration(float acceleration)
        {
            _collective = Mathf.Max(0f, acceleration) * _body.mass;
        }

        // Желаемое угловое ускорение в локальных осях корпуса, рад/с².
        public void AddAngularAcceleration(Vector3 localAcceleration)
        {
            // τ = I·α в главных осях тензора инерции.
            Quaternion principal = _body.inertiaTensorRotation;
            Vector3 inPrincipal = Quaternion.Inverse(principal) * localAcceleration;
            _torque += principal * Vector3.Scale(_body.inertiaTensor, inPrincipal);
        }

        private void FixedUpdate()
        {
            Mix();
            for (int i = 0; i < motors.Length; i++)
            {
                motors[i].Command = _commands[i];
                motors[i].Apply(_body, Time.fixedDeltaTime);
            }

            _torque = Vector3.zero;
        }

        private void Mix()
        {
            float sumX2 = 0f;
            float sumZ2 = 0f;
            for (int i = 0; i < motors.Length; i++)
            {
                _arms[i] = Arm(motors[i]);
                sumX2 += _arms[i].x * _arms[i].x;
                sumZ2 += _arms[i].z * _arms[i].z;
            }

            float quarter = _collective / motors.Length;
            for (int i = 0; i < motors.Length; i++)
            {
                DroneMotor motor = motors[i];
                // τx = −Σ zF, τz = Σ xF, τy = Σ s·k·F — решаем обратную задачу.
                _commands[i] = quarter
                    - _torque.x * _arms[i].z / sumZ2
                    + _torque.z * _arms[i].x / sumX2
                    + _torque.y * motor.YawSign
                        / (motors.Length * Mathf.Max(motor.TorqueCoefficient, 0.0001f));
            }

            Desaturate();
        }

        private void Desaturate()
        {
            float raiseBy = 0f;
            float lowerBy = 0f;
            for (int i = 0; i < motors.Length; i++)
            {
                raiseBy = Mathf.Max(raiseBy, -_commands[i]);
                lowerBy = Mathf.Max(lowerBy, _commands[i] - motors[i].MaxThrust);
            }

            Saturated = raiseBy > 0f || lowerBy > 0f;
            if (!preserveAttitude || !Saturated) return;

            // Сдвигаем все моторы одинаково: разница тяг (момент) сохраняется,
            // жертвуем суммарной тягой.
            float shift = raiseBy > 0f ? raiseBy : -lowerBy;
            for (int i = 0; i < motors.Length; i++) _commands[i] += shift;
        }

        private Vector3 Arm(DroneMotor motor)
        {
            Vector3 local = transform.InverseTransformPoint(motor.transform.position);
            return local - _body.centerOfMass;
        }

        private void CheckSymmetry()
        {
            float sumX = 0f, sumZ = 0f, sumXZ = 0f, sumYaw = 0f;
            foreach (DroneMotor motor in motors)
            {
                Vector3 arm = Arm(motor);
                sumX += arm.x;
                sumZ += arm.z;
                sumXZ += arm.x * arm.z;
                sumYaw += motor.YawSign;
            }

            if (Mathf.Abs(sumX) > 0.01f || Mathf.Abs(sumZ) > 0.01f
                || Mathf.Abs(sumXZ) > 0.01f || Mathf.Abs(sumYaw) > 0.01f)
            {
                Debug.LogWarning(
                    "Моторы расставлены несимметрично или направления вращения " +
                    "не чередуются по диагоналям: формула микшера будет неточной.", this);
            }
        }
    }
}
