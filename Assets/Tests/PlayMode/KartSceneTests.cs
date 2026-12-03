using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace SimulationCourse.Tests
{
    public sealed class KartSceneTests : SceneTestBase
    {
        private const string ScenePath = "Assets/Practice04_Kart/Kart.unity";

        private Rigidbody _kart;
        private Component _controller;
        private Component _engine;

        private float Speed => Get<float>(_controller, "ForwardSpeed");
        private float Rpm => Get<float>(_engine, "CurrentRpm");

        private IEnumerator Load()
        {
            yield return LoadScene(ScenePath);
            GameObject kart = Find("Kart");
            _kart = kart.GetComponent<Rigidbody>();
            _controller = Comp(kart, "KartController");
            AssertReferencesAssigned(_controller, "_frontLeftWheel", "_frontRightWheel", "_rearLeftWheel", "_rearRightWheel",
                "_moveActionRef", "_handbrakeActionRef", "_engine");
            _engine = Get<Component>(_controller, "_engine");
            AssertReferencesAssigned(Comp(kart, "KartTelemetry"), "_kart");
            Time.timeScale = 3f;
        }

        private float RearLateralSpeed()
        {
            var wheels = Get<System.Array>(_controller, "Wheels");
            float Lat(int i)
            {
                object w = wheels.GetValue(i);
                return (float)w.GetType().GetField("VLat").GetValue(w);
            }

            return Mathf.Max(Mathf.Abs(Lat(2)), Mathf.Abs(Lat(3)));
        }

        [UnityTest]
        public IEnumerator Lap_UsesOrderedCheckpoints()
        {
            yield return Load();
            Component hud = Comp(_kart.gameObject, "KartTelemetry");
            AssertReferencesAssigned(hud, "_course");
            Component course = Get<Component>(hud, "_course");
            var gates = Get<object[]>(course, "_gates").Cast<Component>().ToArray();
            Assert.GreaterOrEqual(gates.Length, 4);

            yield return Cross(gates[^1].transform);
            Assert.AreEqual(0, Get<int>(course, "Passed"), "Финиш в начале круга не считается");
            for (int i = 0; i < gates.Length; i++)
            {
                yield return Cross(gates[i].transform);
                Assert.AreEqual(i + 1, Get<int>(course, "Passed"));
            }
            Assert.IsTrue(Get<bool>(course, "Finished"));
            Assert.Greater(Get<float>(course, "Elapsed"), 0f);
        }

        private IEnumerator Cross(Transform gate)
        {
            _kart.rotation = gate.rotation;
            _kart.position = new Vector3(gate.position.x, 0.05f, gate.position.z) - gate.forward * 4f;
            for (int i = 0; i < 30; i++)
            {
                _kart.linearVelocity = gate.forward * 10f;
                yield return new WaitForFixedUpdate();
            }
        }

        [UnityTest]
        public IEnumerator FullThrottle_FollowsTorqueCurve_SpeedCapped()
        {
            yield return Load();
            Hold(Key.W);
            float minTorque = float.MaxValue, maxTorque = 0f, maxRpm = 0f;
            float end = Time.time + 12f;
            while (Time.time < end)
            {
                yield return new WaitForFixedUpdate();
                float torque = Get<float>(_controller, "EngineTorque");
                if (Time.time > end - 11.5f) minTorque = Mathf.Min(minTorque, torque);
                maxTorque = Mathf.Max(maxTorque, torque);
                maxRpm = Mathf.Max(maxRpm, Rpm);
            }

            float speed = Speed;
            float rpm = Rpm;
            float limit = Get<float>(_engine, "MaxRpm");
            ReleaseAll();
            Debug.Log($"[Check] 12 s full throttle: speed={speed:0.0} m/s ({speed * 3.6f:0} km/h), rpm={rpm:0} (max seen {maxRpm:0} / {limit:0}), torque range {minTorque:0}..{maxTorque:0} N·m");
            Assert.Greater(speed, 12f);
            Assert.Less(speed, 25f);
            Assert.Greater(rpm, 4000f);
            Assert.LessOrEqual(maxRpm, limit + 0.5f);
            Assert.Greater(maxTorque - minTorque, 5f, "Момент меняется по кривой M(rpm)");
        }

        [UnityTest]
        public IEnumerator Steering_TurnsBody()
        {
            yield return Load();
            Hold(Key.W);
            yield return Seconds(6f);
            float yaw0 = _kart.rotation.eulerAngles.y;
            Hold(Key.D);
            yield return Seconds(1.5f);
            float turned = Mathf.Abs(Mathf.DeltaAngle(yaw0, _kart.rotation.eulerAngles.y));
            ReleaseAll();
            Debug.Log($"[Check] Steering: speed before turn high, yaw change in 1.5 s = {turned:0.0}°");
            Assert.Greater(turned, 15f);
        }

        [UnityTest]
        public IEnumerator Brake_StopsKart()
        {
            yield return Load();
            Hold(Key.W);
            yield return Seconds(8f);
            float before = Speed;
            SetKeys(Key.S);
            yield return Seconds(4f);
            float after = Speed;
            yield return Seconds(1f);
            float later = Speed;
            ReleaseAll();
            Debug.Log($"[Check] Brake: {before:0.0} m/s → {after:0.00} m/s after 4 s, {later:0.00} m/s 1 s later (не едет назад)");
            Assert.Less(Mathf.Abs(after), 1f);
            Assert.Greater(later, -0.5f, "Картинг не должен ехать назад от тормоза");
        }

        [UnityTest]
        public IEnumerator Handbrake_IncreasesRearSlip()
        {
            float withoutHandbrake = 0f;
            float withHandbrake = 0f;
            for (int run = 0; run < 2; run++)
            {
                yield return Load();
                Hold(Key.W);
                yield return Seconds(6f);
                if (run == 1) Hold(Key.Space);
                Hold(Key.A);
                float max = 0f;
                float end = Time.time + 1.5f;
                bool handbrakeSeen = false;
                while (Time.time < end)
                {
                    yield return new WaitForFixedUpdate();
                    max = Mathf.Max(max, RearLateralSpeed());
                    handbrakeSeen |= Get<bool>(_controller, "HandbrakeActive");
                }

                ReleaseAll();
                if (run == 0) withoutHandbrake = max;
                else
                {
                    withHandbrake = max;
                    Assert.IsTrue(handbrakeSeen, "Действие Handbrake не сработало");
                }
            }

            Debug.Log($"[Check] Handbrake: max rear |v_lat| without={withoutHandbrake:0.00} m/s, with={withHandbrake:0.00} m/s");
            Assert.Greater(withHandbrake - withoutHandbrake, 1.5f);
        }
    }
}
