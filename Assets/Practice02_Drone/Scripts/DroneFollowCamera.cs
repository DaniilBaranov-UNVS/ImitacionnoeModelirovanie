using UnityEngine;

namespace SimulationCourse
{
    public sealed class DroneFollowCamera : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private float distance = 6f;
        [SerializeField] private float height = 2.5f;
        [SerializeField, Min(0.01f)] private float positionSmoothTime = 0.25f;
        [SerializeField, Min(0.1f)] private float rotationSharpness = 6f;

        private Vector3 _velocity;
        private Vector3 _lastFlatForward = Vector3.forward;

        private void LateUpdate()
        {
            if (target == null) return;

            // Берём только курс дрона: крен и тангаж камеру не качают.
            Vector3 flatForward = Vector3.ProjectOnPlane(target.forward, Vector3.up);
            if (flatForward.sqrMagnitude > 0.0001f) _lastFlatForward = flatForward.normalized;

            Quaternion heading = Quaternion.LookRotation(_lastFlatForward, Vector3.up);
            Vector3 desiredPosition = target.position
                + heading * new Vector3(0f, height, -distance);
            transform.position = Vector3.SmoothDamp(
                transform.position, desiredPosition, ref _velocity, positionSmoothTime);

            Quaternion desiredRotation = Quaternion.LookRotation(
                target.position - transform.position, Vector3.up);
            // Доля шага, не зависящая от частоты кадров.
            float t = 1f - Mathf.Exp(-rotationSharpness * Time.deltaTime);
            transform.rotation = Quaternion.Slerp(transform.rotation, desiredRotation, t);
        }
    }
}
