using UnityEngine;

namespace SimulationCourse
{
    internal sealed class GateContact : MonoBehaviour
    {
        private void OnCollisionEnter(Collision collision) => OnCollisionStay(collision);

        private void OnCollisionStay(Collision collision)
        {
            Gate gate = collision.collider.GetComponentInParent<Gate>();
            if (gate != null) gate.MarkContact();
        }
    }
}
