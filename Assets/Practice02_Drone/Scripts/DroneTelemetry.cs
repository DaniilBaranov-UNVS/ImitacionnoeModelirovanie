using UnityEngine;

namespace SimulationCourse
{
    [RequireComponent(typeof(Rigidbody), typeof(DroneLift))]
    public sealed class DroneTelemetry : MonoBehaviour
    {
        [SerializeField, Min(0.01f)] private float arrowScale = 0.2f;

        private Rigidbody _body;
        private DroneLift _lift;
        private GUIStyle _style;

        private void Awake()
        {
            _body = GetComponent<Rigidbody>();
            _lift = GetComponent<DroneLift>();
        }

        private void FixedUpdate()
        {
            Vector3 origin = _body.worldCenterOfMass;
            Vector3 thrust = transform.up * _lift.ThrustAcceleration;
            Vector3 total = thrust + Physics.gravity;
            Debug.DrawRay(origin, thrust * arrowScale, Color.green);
            Debug.DrawRay(origin, Physics.gravity * arrowScale, Color.red);
            Debug.DrawRay(origin, total * arrowScale, Color.yellow);
            Debug.DrawRay(origin, _body.linearVelocity, Color.cyan);
        }

        private void OnGUI()
        {
            _style ??= new GUIStyle(GUI.skin.label) { fontSize = 20 };
            Vector3 velocity = _body.linearVelocity;
            Vector3 flatVelocity = Vector3.ProjectOnPlane(velocity, Vector3.up);
            float tilt = Vector3.Angle(transform.up, Vector3.up);
            Vector3 flatForward = Vector3.ProjectOnPlane(transform.forward, Vector3.up);
            float heading = Vector3.SignedAngle(Vector3.forward, flatForward, Vector3.up);
            string text =
                $"Высота: {transform.position.y,6:F2} м\n" +
                $"Верт. скорость: {velocity.y,6:F2} м/с\n" +
                $"Гориз. скорость: {flatVelocity.magnitude,6:F2} м/с\n" +
                $"Наклон: {tilt,6:F1}°\n" +
                $"Курс: {heading,6:F1}°\n" +
                $"Тяга: {_lift.ThrustAcceleration,6:F2} м/с² " +
                $"(висение {_lift.HoverAcceleration:F2})";
            GUI.Label(new Rect(16f, 16f, 480f, 220f), text, _style);
        }
    }
}
