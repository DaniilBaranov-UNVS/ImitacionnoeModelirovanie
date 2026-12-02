using System.Collections.Generic;
using UnityEngine;

namespace SimulationCourse
{
    // Летающие мишени задания №1: случайные масса и радиус, Rigidbody без гравитации,
    // начальная горизонтальная скорость, коллайдер под радиус (масштаб 2r), время жизни.
    public class TargetSpawner : MonoBehaviour
    {
        [SerializeField] private GameObject _targetPrefab;

        [Header("Появление")]
        [SerializeField, Min(1)] private int _maxTargets = 4;
        [SerializeField, Min(0.1f)] private float _spawnInterval = 2f;     // с
        [SerializeField] private Vector3 _spawnArea = new Vector3(20f, 4f, 10f); // размеры зоны вокруг спавнера
        [SerializeField, Min(0f)] private float _lifetime = 15f;           // с

        [Header("Параметры мишени")]
        [SerializeField] private Vector2 _massRange = new Vector2(1f, 5f);    // кг
        [SerializeField] private Vector2 _radiusRange = new Vector2(0.4f, 1f); // м
        [SerializeField] private Vector2 _speedRange = new Vector2(2f, 5f);   // м/с

        private readonly List<GameObject> _targets = new List<GameObject>();
        private float _timer;

        private void Update()
        {
            _targets.RemoveAll(t => t == null);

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

            // Диаметр сферы-примитива равен 1, поэтому масштаб 2r даёт коллайдеру радиус r
            target.transform.localScale = Vector3.one * (2f * radius);

            Rigidbody rb = target.GetComponent<Rigidbody>();
            rb.mass = mass;
            rb.useGravity = false; // мишень «летит»
            float angle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
            rb.linearVelocity = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * speed;

            target.name = $"Target m={mass:F1} r={radius:F2}";
            _targets.Add(target);
            Destroy(target, _lifetime);
        }
    }
}
