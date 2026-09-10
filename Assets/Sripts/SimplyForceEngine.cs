using UnityEngine;
[RequireComponent(typeof(ForceVisualizer))]
public class SimplyForceEngine : MonoBehaviour
{
    [Header("Физические параметры")]
    [SerializeField] private float _mass = 1.0f;
    [SerializeField] private Vector3 _velocity = Vector3.zero;
    [SerializeField] private bool _useGravity = true;
    [SerializeField] private float _dragCoefficient = 0.1f;

    [Header("Управление")]
    [SerializeField] private float _thrustForce = 10f;

    [SerializeField] private Vector3 _windForce = new Vector3(5, 0, 0);
    [SerializeField] private Vector3 _magnetForce = new Vector3(0,3,0);

    private Vector3 _netForce;
    private ForceVisualizer _visualizer;
    private Vector3 _previousPosition;

    public enum IntegrationMethod {Euler,Verlet}
    public IntegrationMethod Nethod = IntegrationMethod.Euler;

    private void Start()
    {
        _visualizer = GetComponent<ForceVisualizer>();
        _previousPosition = transform.position;
    }
    private void ApplyForce(Vector3 force, Color color, string name)
    {
        _netForce += force;
        _visualizer.AddForce(force, color, name);
    }
    private void FixedUpdate()
    {
        _netForce = Vector3.zero;
        _visualizer.Forces.Clear();

        if (_useGravity)
        {
            Vector3 gravity = Vector3.down * (9.81f * _mass);
            ApplyForce(gravity, Color.green,name:"Gravity");
        }

        if (_velocity.magnitude > 0.01f)
        {
            Vector3 drag =- _velocity.normalized*(_dragCoefficient * _velocity.sqrMagnitude);
            ApplyForce(drag, Color.red, name: "Drag");
        }

        ApplyForce(_windForce, Color.blue, name: "Wind");
        ApplyForce(_magnetForce, Color.yellow, name: "Magnet");

        Vector3 acceleration = _netForce / _mass;

        _visualizer.AddForce(_netForce,Color.cyan,name:"NetForce");
    }
}
