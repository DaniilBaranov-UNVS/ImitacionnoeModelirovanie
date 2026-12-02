using UnityEngine;
using UnityEngine.InputSystem;

namespace SimulationCourse
{
    [RequireComponent(typeof(DroneMixer))]
    public sealed class DroneMotorHud : MonoBehaviour
    {
        [SerializeField] private int failingMotorIndex;

        private DroneMixer _mixer;
        private GUIStyle _style;

        private void Awake()
        {
            _mixer = GetComponent<DroneMixer>();
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null || !keyboard.fKey.wasPressedThisFrame) return;
            if (failingMotorIndex < 0 || failingMotorIndex >= _mixer.Motors.Count) return;

            DroneMotor motor = _mixer.Motors[failingMotorIndex];
            if (motor == null) return;
            motor.Failed = !motor.Failed;
            Debug.Log($"{motor.name}: {(motor.Failed ? "отказ" : "работает")}");
        }

        private void OnGUI()
        {
            _style ??= new GUIStyle(GUI.skin.label) { fontSize = 18 };
            float tilt = Vector3.Angle(transform.up, Vector3.up);
            GUI.Label(new Rect(16f, 16f, 480f, 28f),
                $"Высота {transform.position.y:F2} м · наклон {tilt:F1}°", _style);

            for (int i = 0; i < _mixer.Motors.Count; i++)
            {
                DroneMotor motor = _mixer.Motors[i];
                if (motor == null) continue;
                float ratio = motor.Thrust / motor.MaxThrust;
                int bars = Mathf.RoundToInt(ratio * 20f);
                string bar = new string('█', bars) + new string('·', 20 - bars);
                string state = motor.Failed ? " ОТКАЗ" : "";
                GUI.Label(new Rect(16f, 48f + i * 26f, 640f, 28f),
                    $"{motor.name,-12} {bar} {motor.Thrust,5:F2} Н{state}", _style);
            }

            if (_mixer.Saturated)
                GUI.Label(new Rect(16f, 158f, 480f, 28f), "Насыщение моторов", _style);
        }
    }
}
