using UnityEngine;

namespace SimulationCourse
{
    [CreateAssetMenu(menuName = "Simulation Course/Kart Config")]
    public sealed class KartConfig : ScriptableObject
    {
        [Min(1f)] public float Mass = 220f;
        [Min(0.01f)] public float Friction = 1f;
        [Min(0f)] public float FrontStiffness = 400f;
        [Min(0f)] public float RearStiffness = 500f;
        [Min(0f)] public float RollingResistance = 2f;
        [Range(0f, 60f)] public float MaxSteerAngle = 30f;
        public AnimationCurve TorqueCurve = new AnimationCurve(
            new Keyframe(1000f, 25f), new Keyframe(3000f, 38f),
            new Keyframe(5000f, 40f), new Keyframe(6500f, 35f), new Keyframe(8000f, 15f));
        [Min(0.01f)] public float FlywheelInertia = 0.2f;
        [Min(2000f)] public float MaxRpm = 8000f;
        [Min(1f)] public float GearRatio = 12f;
        [Min(0.05f)] public float WheelRadius = 0.3f;
    }
}
