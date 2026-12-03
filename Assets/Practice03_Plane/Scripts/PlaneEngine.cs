using UnityEngine;

namespace SimulationCourse
{
    /// <summary>Пропеллерный двигатель: тяга вдоль forward, плавный отклик газа, спад тяги со скоростью.</summary>
    public sealed class PlaneEngine : MonoBehaviour
    {
        [SerializeField] private Rigidbody _body;
        [SerializeField, Min(0f)] private float _maxThrust = 3500f;       // Н
        [SerializeField, Min(1f)] private float _zeroThrustSpeed = 80f;   // м/с, при такой скорости тяга исчезает
        [SerializeField, Min(0f)] private float _response = 2f;           // 1/с

        [SerializeField] private AudioSource _sound;
        private float _smoothedThrottle;

        private void Update()
        {
            if (_sound == null) return;
            _sound.pitch = Mathf.Lerp(0.7f, 1.5f, _smoothedThrottle);
            _sound.volume = Mathf.Lerp(0.08f, 0.3f, _smoothedThrottle);
        }

        /// <summary>Заданный газ 0..1.</summary>
        public float Throttle { get; set; }

        /// <summary>Текущая тяга, Н.</summary>
        public float Thrust { get; private set; }

        private void FixedUpdate()
        {
            _smoothedThrottle = Mathf.MoveTowards(_smoothedThrottle, Mathf.Clamp01(Throttle), _response * Time.fixedDeltaTime);
            float forwardSpeed = Mathf.Max(0f, Vector3.Dot(_body.linearVelocity, transform.forward));
            Thrust = _maxThrust * _smoothedThrottle * Mathf.Clamp01(1f - forwardSpeed / _zeroThrustSpeed);
            _body.AddForceAtPosition(transform.forward * Thrust, transform.position, ForceMode.Force);
        }
    }
}
