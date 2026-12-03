using System.Collections.Generic;
using UnityEngine;

namespace SimulationCourse
{
    public class TargetSpawner : MonoBehaviour
    {
        [SerializeField] private GameObject _targetPrefab;

        [Header("Появление")]
        [SerializeField, Min(1)] private int _maxTargets = 4;
        [SerializeField, Min(0.1f)] private float _spawnInterval = 2f;
        [SerializeField] private Vector3 _spawnArea = new Vector3(20f, 4f, 10f);
        [SerializeField, Min(0f)] private float _lifetime = 15f;

        [Header("Параметры мишени")]
        [SerializeField] private Vector2 _massRange = new Vector2(1f, 5f);
        [SerializeField] private Vector2 _radiusRange = new Vector2(0.4f, 1f);
        [SerializeField] private Vector2 _speedRange = new Vector2(2f, 5f);

        private readonly List<GameObject> _targets = new List<GameObject>();
        private readonly HashSet<GameObject> _hitTargets = new HashSet<GameObject>();
        private float _timer;

        public bool TryMarkHit(GameObject target)
        {
            if (!_targets.Contains(target) || !_hitTargets.Add(target)) return false;
            Renderer renderer = target.GetComponentInChildren<Renderer>();
            if (renderer != null)
            {
                var properties = new MaterialPropertyBlock();
                renderer.GetPropertyBlock(properties);
                properties.SetColor("_BaseColor", Color.green);
                properties.SetColor("_Color", Color.green);
                renderer.SetPropertyBlock(properties);
            }
            return true;
        }

        private void Update()
        {
            _targets.RemoveAll(t => t == null);
            _hitTargets.RemoveWhere(t => t == null);

            _timer += Time.deltaTime;
            if (_timer < _spawnInterval || _targets.Count >= _maxTargets) return;
            _timer = 0f;
            Spawn();
        }

        private void Spawn()
        {
            Vector3 offset = Vector3.Scale(new Vector3(Random.value - 0.5f, Random.value - 0.5f, Random.value - 0.5f), _spawnArea);
            GameObject target = Instantiate(_targetPrefab, transform.position + offset, Quaternion.identity);

            float mass = Random.Range(_massRange.x, _massRange.y);
            float radius = Random.Range(_radiusRange.x, _radiusRange.y);
            float speed = Random.Range(_speedRange.x, _speedRange.y);

            // у сферы диаметр 1, поэтому масштаб 2r
            target.transform.localScale = Vector3.one * (2f * radius);

            Rigidbody rb = target.GetComponent<Rigidbody>();
            rb.mass = mass;
            rb.useGravity = false;
            float angle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
            rb.linearVelocity = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * speed;

            target.name = $"Target m={mass:F1} r={radius:F2}";
            _targets.Add(target);
            Destroy(target, _lifetime);
        }
    }
}
