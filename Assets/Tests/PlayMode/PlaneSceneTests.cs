using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace SimulationCourse.Tests
{
    /// <summary>Задание №3: взлёт с полосы, полёт без рук, срыв и выход, модули и HUD.</summary>
    public sealed class PlaneSceneTests : SceneTestBase
    {
        private const string ScenePath = "Assets/Practice03_Plane/Plane.unity";

        private Rigidbody _plane;
        private Component _controller;
        private Component _leftWing;
        private Component _rightWing;
        private Component _engine;

        private float Speed => _plane.linearVelocity.magnitude;
        private float Altitude => _plane.position.y;
        private float Pitch => Mathf.Asin(Mathf.Clamp(_plane.transform.forward.y, -1f, 1f)) * Mathf.Rad2Deg;
        private float Roll => Mathf.Atan2(-_plane.transform.right.y, _plane.transform.up.y) * Mathf.Rad2Deg;
        private float Heading => Vector3.SignedAngle(Vector3.forward, Vector3.ProjectOnPlane(_plane.transform.forward, Vector3.up), Vector3.up);
        private bool Stalled => Get<float>(_leftWing, "StallDepth") > 0f || Get<float>(_rightWing, "StallDepth") > 0f;

        private float Aoa
        {
            get
            {
                Vector3 local = _plane.transform.InverseTransformDirection(_plane.linearVelocity);
                return Mathf.Atan2(-local.y, local.z) * Mathf.Rad2Deg;
            }
        }

        private IEnumerator Load()
        {
            yield return LoadScene(ScenePath);
            GameObject plane = Find("Plane");
            _plane = plane.GetComponent<Rigidbody>();
            _controller = Comp(plane, "PlaneController");
            AssertReferencesAssigned(_controller, "_pitch", "_roll", "_yaw", "_throttle", "_body",
                "_leftWing", "_rightWing", "_elevator", "_rudder", "_engine");
            _leftWing = Get<Component>(_controller, "_leftWing");
            _rightWing = Get<Component>(_controller, "_rightWing");
            _engine = Get<Component>(_controller, "_engine");
            Component hud = Comp(plane, "PlaneHud");
            AssertReferencesAssigned(hud, "_controller", "_engine", "_wings");
            Assert.AreEqual(4, plane.GetComponentsInChildren<Component>().Count(c => c.GetType().Name == "AeroSurface"), "Четыре AeroSurface");
        }

        /// <summary>Клавиши, удерживающие тангаж в коридоре и крыло горизонтально (как это делает пилот).</summary>
        private void Fly(List<Key> keys, float pitchMin, float pitchMax)
        {
            if (Pitch < pitchMin) keys.Add(Key.S);
            else if (Pitch > pitchMax) keys.Add(Key.W);
            if (Roll > 3f) keys.Add(Key.A);
            else if (Roll < -3f) keys.Add(Key.D);
        }

        [UnityTest]
        public IEnumerator TakeOff_Climb_HandsOff_Stall_Recover()
        {
            yield return Load();
            Time.timeScale = 3f;

            // 1. Газ 100 % и разбег; курс держим рулём направления.
            float maxSideOffset = 0f;
            float timeout = Time.time + 60f;
            float throttleUntil = Time.time + 2.5f;
            float liftOffSpeed = 0f;
            while (Time.time < timeout && Altitude < 3f)
            {
                var keys = new List<Key>();
                if (Time.time < throttleUntil) keys.Add(Key.LeftShift);
                if (Heading > 1f) keys.Add(Key.Q);
                else if (Heading < -1f) keys.Add(Key.E);
                if (Speed >= 30f) Fly(keys, 6f, 9f);
                SetKeys(keys.ToArray());
                maxSideOffset = Mathf.Max(maxSideOffset, Mathf.Abs(_plane.position.x));
                if (liftOffSpeed == 0f && Altitude > 2f) liftOffSpeed = Speed;
                yield return null;
            }

            float throttle = Get<float>(_controller, "ThrottleLevel");
            Debug.Log($"[Check] Takeoff: throttle={throttle:0.00}, lift-off speed={liftOffSpeed:0.0} m/s, alt={Altitude:0.0} m, max |x| on runway={maxSideOffset:0.0} m, thrust={Get<float>(_engine, "Thrust"):0} N");
            Assert.Greater(throttle, 0.99f);
            Assert.Greater(Altitude, 3f, "Самолёт не оторвался");
            Assert.Less(maxSideOffset, 15f, "На разбеге самолёт ушёл с полосы");

            // 2. Набор высоты: нос 8–10° над горизонтом.
            timeout = Time.time + 90f;
            while (Time.time < timeout && Altitude < 120f)
            {
                var keys = new List<Key>();
                Fly(keys, 8f, 10f);
                SetKeys(keys.ToArray());
                yield return null;
            }

            Debug.Log($"[Check] Climb: alt={Altitude:0} m, speed={Speed:0.0} m/s");
            Assert.Greater(Altitude, 120f, "Самолёт не набрал высоту");

            // 3. Отпустили органы управления — не кувыркается и не уходит в крен.
            ReleaseAll();
            float maxRoll = 0f, maxPitch = 0f, minAlt = Altitude;
            float end = Time.time + 15f;
            while (Time.time < end)
            {
                maxRoll = Mathf.Max(maxRoll, Mathf.Abs(Roll));
                maxPitch = Mathf.Max(maxPitch, Mathf.Abs(Pitch));
                minAlt = Mathf.Min(minAlt, Altitude);
                yield return null;
            }

            float gForce = Get<float>(Comp(_plane.gameObject, "PlaneHud"), "GForce");
            Debug.Log($"[Check] Hands-off 15 s: max |roll|={maxRoll:0.0}°, max |pitch|={maxPitch:0.0}°, min alt={minAlt:0} m, speed={Speed:0.0} m/s, g={gForce:0.00}");
            Assert.Less(maxRoll, 60f);
            Assert.Less(maxPitch, 45f);
            Assert.That(gForce, Is.InRange(0.7f, 1.3f), "Перегрузка близка к 1 g в ровном полёте");

            // 4. Срыв: газ ~25 %, штурвал на себя до упора.
            Hold(Key.LeftCtrl);
            yield return Seconds(1.5f);
            ReleaseAll();
            timeout = Time.time + 30f;
            float maxAoa = 0f;
            bool stalled = false;
            while (Time.time < timeout && !stalled)
            {
                var keys = new List<Key> { Key.S };
                if (Roll > 3f) keys.Add(Key.A);
                else if (Roll < -3f) keys.Add(Key.D);
                SetKeys(keys.ToArray());
                maxAoa = Mathf.Max(maxAoa, Aoa);
                stalled = Stalled;
                yield return null;
            }

            float stallSpeed = Speed;
            float stallAlt = Altitude;
            float sink = float.MaxValue;
            float sinkEnd = Time.time + 3f;
            while (Time.time < sinkEnd)
            {
                sink = Mathf.Min(sink, _plane.linearVelocity.y);
                maxAoa = Mathf.Max(maxAoa, Aoa);
                yield return null;
            }

            Debug.Log($"[Check] Stall: stalled={stalled}, AoA max={maxAoa:0.0}°, speed at stall={stallSpeed:0.0} m/s, min vertical speed in 3 s={sink:0.0} m/s, alt={stallAlt:0}→{Altitude:0} m");
            Assert.IsTrue(stalled, "Срыв при большом угле атаки не наступил");
            Assert.Less(sink, 0f, "В срыве самолёт должен проваливаться");

            // 5. Выход: штурвал от себя + газ.
            timeout = Time.time + 20f;
            float recoveredAt = -1f;
            while (Time.time < timeout)
            {
                var keys = new List<Key> { Key.LeftShift };
                if (Stalled || Pitch > 0f) keys.Add(Key.W);
                if (Roll > 3f) keys.Add(Key.A);
                else if (Roll < -3f) keys.Add(Key.D);
                SetKeys(keys.ToArray());
                if (!Stalled && Pitch < 5f && Speed > 30f)
                {
                    recoveredAt = Time.time;
                    break;
                }

                yield return null;
            }

            ReleaseAll();
            Debug.Log($"[Check] Recovery: recovered={recoveredAt > 0f}, speed={Speed:0.0} m/s, alt={Altitude:0} m, stalled={Stalled}");
            Assert.Greater(recoveredAt, 0f, "Самолёт не вышел из срыва");
            Assert.Greater(Altitude, 5f, "Самолёт упал при выходе из срыва");
        }
    }
}
