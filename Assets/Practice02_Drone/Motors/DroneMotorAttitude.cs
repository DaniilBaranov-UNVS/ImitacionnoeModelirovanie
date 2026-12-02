using UnityEngine;
using UnityEngine.InputSystem;

namespace SimulationCourse
{
    [RequireComponent(typeof(DroneMixer))]
    public sealed class DroneMotorAttitude : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float pitchAcceleration = 4f;
        [SerializeField, Min(0f)] private float rollAcceleration = 4f;
        [SerializeField, Min(0f)] private float yawAcceleration = 2f;

        private DroneMixer _mixer;

        private void Awake()
        {
            _mixer = GetComponent<DroneMixer>();
        }

        private void FixedUpdate()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return;

            float pitch = (keyboard.wKey.isPressed ? 1f : 0f)
                - (keyboard.sKey.isPressed ? 1f : 0f);
            float roll = (keyboard.aKey.isPressed ? 1f : 0f)
                - (keyboard.dKey.isPressed ? 1f : 0f);
            float yaw = (keyboard.eKey.isPressed ? 1f : 0f)
                - (keyboard.qKey.isPressed ? 1f : 0f);

            // Те же коэффициенты, что в DroneManualAttitude, но момент
            // теперь создают моторы через микшер.
            _mixer.AddAngularAcceleration(new Vector3(
                pitch * pitchAcceleration,
                yaw * yawAcceleration,
                roll * rollAcceleration));
        }
    }
}
