using UnityEngine;
[RequireComponent(typeof(LineRenderer))]
public class TrajectoryRenderer : MonoBehaviour
{
    [Header("Отрисовка")]
    [SerializeField] private int _pointsCount = 30;
    [SerializeField] private float _timeStep = 0.1f;
    [SerializeField] private float _width = 0.02f;

    private LineRenderer _lineRenderer;

    private void Awake()
    {
        _lineRenderer = GetComponent<LineRenderer>();

        _lineRenderer.useWorldSpace = true;
        _lineRenderer.startWidth = _width;
    }

    private void Start()
    {
        DrawVacuum(transform.position, Vector3.one);
    }

    public void DrawVacuum(Vector3 startPosition, Vector3 startVelocity)
    {
        if (_pointsCount < 2) _pointsCount = 2;
        _lineRenderer.positionCount = _pointsCount;

        for (int i = 0; i < _pointsCount; i++)
        {
            float t = i * _timeStep;
            Vector3 position = startPosition + t * startVelocity + 0.5f * Physics.gravity * (t * t);
            _lineRenderer.SetPosition(i,position);
        }
    }


}
