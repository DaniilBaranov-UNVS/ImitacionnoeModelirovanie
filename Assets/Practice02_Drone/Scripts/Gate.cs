using UnityEngine;

namespace SimulationCourse
{
    /// <summary>
    /// Ворота: триггер в проёме рамки. Засчитывается, только если техника летит/едет
    /// по направлению ворот (forward) и ворота идут в курсе по порядку.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public sealed class Gate : MonoBehaviour
    {
        [SerializeField] private Renderer[] _frame;

        private GateCourse _course;

        public int Index { get; private set; }

        public void Bind(GateCourse course, int index)
        {
            _course = course;
            Index = index;
            GetComponent<BoxCollider>().isTrigger = true;
        }

        public void SetColor(Color color)
        {
            foreach (Renderer part in _frame) part.material.color = color;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_course == null || other.attachedRigidbody == null) return;
            _course.OnGateEntered(this, other.attachedRigidbody);
        }
    }
}
