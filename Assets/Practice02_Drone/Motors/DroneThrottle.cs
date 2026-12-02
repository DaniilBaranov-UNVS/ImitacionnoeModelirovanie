using UnityEngine;
using UnityEngine.InputSystem;

namespace SimulationCourse
{
    [RequireComponent(typeof(DroneMixer))]
    public sealed class DroneThrottle : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float climbAcceleration = 5f;
        [SerializeField] private bool compensateTilt = true;
        [SerializeField, Range(0.3f, 1f)] private float minCosTilt = 0.5f;

        private DroneMixer _mixer;

        private void Awake()
        {
            _mixer = GetComponent<DroneMixer>();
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

            float acceleration = -Physics.gravity.y + climb * climbAcceleration;
            if (compensateTilt)
            {
                float cosTilt = Vector3.Dot(transform.up, Vector3.up);
                acceleration /= Mathf.Max(cosTilt, minCosTilt);
            }

            _mixer.SetCollectiveAcceleration(acceleration);
        }
    }
}
