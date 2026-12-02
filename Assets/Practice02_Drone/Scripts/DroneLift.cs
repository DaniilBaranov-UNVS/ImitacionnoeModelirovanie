using UnityEngine;
using UnityEngine.InputSystem;

namespace SimulationCourse
{
    [RequireComponent(typeof(Rigidbody))]
    public sealed class DroneLift : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float climbAcceleration = 7f;
        [SerializeField] private bool compensateTilt = true;
        [SerializeField, Range(0.3f, 1f)] private float minCosTilt = 0.5f;
        [SerializeField, Min(0f)] private float maxThrust = 25f;

        private Rigidbody _body;

        public float ThrustAcceleration { get; private set; }
        public float HoverAcceleration => -Physics.gravity.y;

        private void Awake()
        {
            _body = GetComponent<Rigidbody>();
        }

        private void FixedUpdate()
        {
            Keyboard keyboard = Keyboard.current;
            float climb = 0f;
            if (keyboard != null)
            {
                if (keyboard.spaceKey.isPressed) climb += 1f;
                if (keyboard.leftCtrlKey.isPressed) climb -= 1f;
            }

            float vertical = HoverAcceleration + climb * climbAcceleration;
            if (compensateTilt)
            {
                // Вертикальная часть тяги = тяга * cos(наклона).
                float cosTilt = Vector3.Dot(transform.up, Vector3.up);
                vertical /= Mathf.Max(cosTilt, minCosTilt);
            }

            ThrustAcceleration = Mathf.Clamp(vertical, 0f, maxThrust);
            _body.AddRelativeForce(Vector3.up * ThrustAcceleration, ForceMode.Acceleration);
        }
    }
}
