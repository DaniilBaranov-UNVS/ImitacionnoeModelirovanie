using System.Collections.Generic;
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

        private readonly HashSet<Collider> _inside = new HashSet<Collider>();
        private float _enteredAt;
        private float _lastContact = float.NegativeInfinity;
        private bool _enteredForward;
        private bool _pending;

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
            if (_course == null || other.attachedRigidbody != _course.Vehicle) return;
            if (!_course.RequiresCleanPass)
            {
                _course.OnGateEntered(this, other.attachedRigidbody);
                return;
            }

            if (_inside.Count == 0)
            {
                _enteredAt = Time.fixedTime;
                _enteredForward = SideOfVehicle() < 0f;
            }
            _inside.Add(other);
        }

        private void OnTriggerExit(Collider other)
        {
            if (!_inside.Remove(other) || _inside.Count != 0) return;
            _pending = _enteredForward && SideOfVehicle() > 0f;
        }

        internal void MarkContact() => _lastContact = Time.fixedTime;

        private void FixedUpdate()
        {
            if (!_pending) return;
            _pending = false;
            // Ждём окончания шага физики: выход из триггера и касание могут прийти в любом порядке.
            if (_lastContact < _enteredAt - Time.fixedDeltaTime)
                _course.OnGateEntered(this, _course.Vehicle);
        }

        private float SideOfVehicle() =>
            Vector3.Dot(_course.Vehicle.worldCenterOfMass - transform.position, transform.forward);
    }
}
