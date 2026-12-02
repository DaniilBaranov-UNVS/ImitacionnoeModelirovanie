using UnityEngine;

namespace SimulationCourse
{
    /// <summary>Чистая аэродинамика профиля без Unity-объектов: удобно проверять в EditMode-тестах.</summary>
    public static class AeroMath
    {
        public const float AirDensity = 1.225f;

        /// <summary>Закритическая зона, в пределах которой CL падает до <see cref="PostStallLift"/>, рад.</summary>
        private const float PostStallRange = 10f * Mathf.Deg2Rad;
        private const float PostStallLift = 0.4f;

        /// <summary>
        /// Угол атаки профиля, рад. <paramref name="localVelocity"/> — скорость профиля относительно воздуха
        /// в осях профиля (z — хорда вперёд, y — «вверх» профиля). Положителен, когда поток бьёт снизу.
        /// </summary>
        public static float AngleOfAttack(Vector3 localVelocity)
        {
            return Mathf.Atan2(-localVelocity.y, localVelocity.z);
        }

        /// <summary>
        /// CL(α): линейно до критического угла, затем срыв потока — падение до 40% и дальше к нулю.
        /// <paramref name="alpha"/> отсчитывается от угла нулевой подъёмной силы. stallDepth: 0 — нет срыва, 1 — глубокий.
        /// </summary>
        public static float LiftCoefficient(float alpha, float slope, float stallAngle, out float stallDepth)
        {
            float abs = Mathf.Abs(alpha);
            float sign = Mathf.Sign(alpha);
            float clMax = slope * stallAngle;

            if (abs <= stallAngle)
            {
                stallDepth = 0f;
                return slope * alpha;
            }

            stallDepth = Mathf.Clamp01((abs - stallAngle) / PostStallRange);
            if (abs <= stallAngle + PostStallRange)
            {
                return sign * clMax * Mathf.Lerp(1f, PostStallLift, stallDepth);
            }

            float fade = Mathf.Clamp01(1f - (abs - stallAngle - PostStallRange) / (60f * Mathf.Deg2Rad));
            return sign * clMax * PostStallLift * fade;
        }

        /// <summary>CD = CD0 + k·CL² плюс форм-драг срыва потока.</summary>
        public static float DragCoefficient(float cd0, float inducedFactor, float cl, float alpha, float stallDepth)
        {
            float sin = Mathf.Sin(alpha);
            return cd0 + inducedFactor * cl * cl + 1.2f * sin * sin * stallDepth;
        }

        /// <summary>Скоростной напор q = ½·ρ·V².</summary>
        public static float DynamicPressure(float speed)
        {
            return 0.5f * AirDensity * speed * speed;
        }
    }
}
