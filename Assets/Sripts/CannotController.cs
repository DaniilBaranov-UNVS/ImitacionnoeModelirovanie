using UnityEngine;

[RequireComponent(typeof(TrajectoryRenderer))]
public class CannotController : MonoBehaviour
{
    [SerializeField] private Transform _muzzle;
    [SerializeField] private TrajectoryRenderer _trajectoryRenderer;

    [SerializeField] private float _launchspeed = 40f;
    private void Awake()
    {
        if (_trajectoryRenderer == null)
            _trajectoryRenderer = GetComponent<TrajectoryRenderer>();
    }

    // Update is called once per frame
    void Update()
    {
        if (_muzzle == null || _trajectoryRenderer == null) return;
    }
}
