using UnityEngine;

namespace SimulationCourse
{
    [RequireComponent(typeof(DroneMixer))]
    public sealed class DroneAutoLevel : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float returnGain = 8f;
        [SerializeField, Min(0f)] private float dampingGain = 3f;

        private DroneMixer _mixer;
        private Rigidbody _body;

        private void Awake()
        {
            _mixer = GetComponent<DroneMixer>();
            _body = GetComponent<Rigidbody>();
        }

        private void FixedUpdate()
        {
            if (Vector3.Dot(transform.up, Vector3.up) <= 0f) return;

            Quaternion error = Quaternion.FromToRotation(transform.up, Vector3.up);
            error = Quaternion.Normalize(error);
            error.ToAngleAxis(out float angleDegrees, out Vector3 axis);
            if (angleDegrees > 180f) angleDegrees -= 360f;
            float angleRadians = angleDegrees * Mathf.Deg2Rad;

            Vector3 tiltVelocity = Vector3.ProjectOnPlane(
                _body.angularVelocity, transform.up);

            Vector3 correction = axis * (angleRadians * returnGain)
                - tiltVelocity * dampingGain;

            // Контроллер больше не крутит корпус сам: он заказывает
            // угловое ускорение, а моторы выполняют заказ через микшер.
            _mixer.AddAngularAcceleration(transform.InverseTransformDirection(correction));
        }
    }
}
