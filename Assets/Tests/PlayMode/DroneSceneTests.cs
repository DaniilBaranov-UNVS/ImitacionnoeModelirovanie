using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace SimulationCourse.Tests
{
    [TestFixture("Drone")]
    [TestFixture("DroneMotors")]
    public sealed class DroneSceneTests : SceneTestBase
    {
        private readonly string _scene;
        private Rigidbody _drone;

        public DroneSceneTests(string scene) => _scene = scene;

        private IEnumerator Load()
        {
            yield return LoadScene($"Assets/Practice02_Drone/{_scene}.unity");
            GameObject drone = Find("Drone");
            _drone = drone.GetComponent<Rigidbody>();
            string[] parts = _scene == "DroneMotors"
                ? new[] { "DroneMixer", "DroneThrottle", "DroneMotorAttitude", "DroneAutoLevel" }
                : new[] { "DroneLift", "DroneManualAttitude", "DroneAutoLevel" };
            foreach (string part in parts) Comp(drone, part);
            if (_scene == "DroneMotors")
            {
                Assert.AreEqual(4, drone.GetComponentsInChildren<Component>().Count(c => c.GetType().Name == "DroneMotor"), "Четыре мотора");
                Assert.IsFalse(drone.GetComponents<Component>().Any(c => c.GetType().Name == "DroneLift"), "Без DroneLift");
            }

            Assert.AreEqual(1, drone.GetComponentsInChildren<Rigidbody>().Length, "Дрон на одном Rigidbody");
        }

        [UnityTest]
        public IEnumerator Hover_WithoutInput()
        {
            yield return Load();
            float y0 = _drone.position.y;
            float maxTilt = 0f;
            float end = Time.time + 4f;
            while (Time.time < end)
            {
                yield return new WaitForFixedUpdate();
                maxTilt = Mathf.Max(maxTilt, Tilt(_drone.transform));
            }

            float dy = Mathf.Abs(_drone.position.y - y0);
            Debug.Log($"[Check] {_scene}: Hover 4 s: dy={dy:0.000} m, max tilt={maxTilt:0.00}°");
            Assert.Less(dy, 0.3f);
            Assert.Less(maxTilt, 3f);
        }

        [UnityTest]
        public IEnumerator Space_Climbs()
        {
            yield return Load();
            float y0 = _drone.position.y;
            Hold(Key.Space);
            yield return Seconds(1f);
            ReleaseAll();
            float dy = _drone.position.y - y0;
            Debug.Log($"[Check] {_scene}: Space 1 s: climb={dy:0.00} m");
            Assert.Greater(dy, 1f);
        }

        [UnityTest]
        public IEnumerator W_MovesForward()
        {
            yield return Load();
            float z0 = _drone.position.z;
            Hold(Key.W);
            yield return Seconds(0.6f);
            ReleaseAll();
            yield return Seconds(1.5f);
            float dz = _drone.position.z - z0;
            Debug.Log($"[Check] {_scene}: W: forward={dz:0.00} m");
            Assert.Greater(dz, 0.5f);
        }

        [UnityTest]
        public IEnumerator AutoLevel_ReturnsToHorizon()
        {
            yield return Load();
            Hold(Key.A);
            yield return Seconds(0.6f);
            ReleaseAll();
            float tiltAfterA = Tilt(_drone.transform);
            yield return Seconds(4f);
            float tiltLater = Tilt(_drone.transform);
            Debug.Log($"[Check] {_scene}: Stabilizer: tilt after A={tiltAfterA:0.0}°, after 4 s={tiltLater:0.00}°");
            Assert.Greater(tiltAfterA, 5f);
            Assert.Less(tiltLater, 3f);
        }

        [UnityTest]
        public IEnumerator Corridor_DoesNotCountTouchedGate()
        {
            yield return Load();
            Component course = Comp(Find("GateCourse"), "GateCourse");
            Transform gate = Get<object[]>(course, "_gates").Cast<Component>().First().transform;
            var recorder = _drone.gameObject.AddComponent<CollisionRecorder>();
            _drone.constraints = RigidbodyConstraints.FreezeRotation | RigidbodyConstraints.FreezePositionY;
            _drone.position = gate.position + gate.right * 2.45f - gate.forward * 1.5f;
            yield return new WaitForFixedUpdate();

            for (int i = 0; i < 50 && !recorder.Hits.Contains("Right"); i++)
            {
                _drone.linearVelocity = gate.forward * 4f;
                yield return new WaitForFixedUpdate();
            }
            Assert.Contains("Right", recorder.Hits, "Сценарий должен физически задеть правую стойку");

            for (int i = 0; i < 80 && _drone.position.z < gate.position.z + 1.5f; i++)
            {
                float steer = Mathf.Abs(_drone.position.x - gate.position.x) > 0.1f ? -4f : 0f;
                _drone.linearVelocity = gate.forward * 3f + gate.right * steer;
                yield return new WaitForFixedUpdate();
            }
            Assert.Greater(_drone.position.z, gate.position.z + 0.8f);
            Assert.AreEqual(0, Get<int>(course, "Passed"), "Рамка с касанием не засчитывается");
        }

        [UnityTest]
        public IEnumerator Corridor_AllGatesInOrder_WithoutTouching()
        {
            yield return Load();
            Component course = Comp(Find("GateCourse"), "GateCourse");
            var gates = Get<object[]>(course, "_gates").Cast<Component>().ToArray();
            Assert.GreaterOrEqual(gates.Length, 5, "Минимум 5 рамок");
            Assert.Greater(gates.Select(g => g.transform.position.y).Distinct().Count(), 4, "Рамки разной высоты");

            var recorder = _drone.gameObject.AddComponent<CollisionRecorder>();
            Time.timeScale = 2f;
            float timeout = Time.time + 90f;

            while (!Get<bool>(course, "Finished") && Time.time < timeout)
            {
                Transform gate = gates[Get<int>(course, "Passed")].transform;
                Vector3 p = _drone.position;
                Vector3 v = _drone.linearVelocity;
                var keys = new List<Key>();

                float ey = gate.position.y - p.y - 0.6f * v.y;
                if (ey > 0.15f) keys.Add(Key.Space);
                else if (ey < -0.15f) keys.Add(Key.LeftCtrl);

                float pitch = Vector3.SignedAngle(Vector3.up, Vector3.ProjectOnPlane(_drone.transform.up, Vector3.right), Vector3.right);
                if (v.z < 2.5f && pitch < 12f) keys.Add(Key.W);
                else if (v.z > 4f && pitch > -12f) keys.Add(Key.S);

                float ex = gate.position.x - p.x - 0.8f * v.x;
                float roll = Vector3.SignedAngle(Vector3.up, Vector3.ProjectOnPlane(_drone.transform.up, Vector3.forward), Vector3.forward);
                if (ex > 0.3f && roll > -10f) keys.Add(Key.D);
                else if (ex < -0.3f && roll < 10f) keys.Add(Key.A);

                float heading = Vector3.SignedAngle(Vector3.forward, Vector3.ProjectOnPlane(_drone.transform.forward, Vector3.up), Vector3.up);
                if (heading > 3f) keys.Add(Key.Q);
                else if (heading < -3f) keys.Add(Key.E);

                SetKeys(keys.ToArray());
                yield return null;
            }

            ReleaseAll();
            int passed = Get<int>(course, "Passed");
            float elapsed = Get<float>(course, "Elapsed");
            Debug.Log($"[Check] {_scene}: Corridor: passed {passed}/{gates.Length}, time {elapsed:0.0} s, touches: {string.Join(", ", recorder.Hits)}");
            Assert.AreEqual(gates.Length, passed, "Пройдены все рамки по порядку");
            Assert.IsFalse(recorder.Hits.Any(h => h == "Left" || h == "Right" || h == "Top" || h == "Bottom"), "Касание перекладины");
        }
    }
}
