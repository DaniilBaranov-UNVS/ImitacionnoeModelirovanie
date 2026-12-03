using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace SimulationCourse.Tests
{
    public sealed class CannonSceneTests : SceneTestBase
    {
        private const string ScenePath = "Assets/Practice01_Cannon/Cannon.unity";

        [UnityTest]
        public IEnumerator Cannon_MovesAndRotates_LineFollowsMuzzle()
        {
            yield return LoadScene(ScenePath);
            GameObject cannon = Find("Cannon");
            Component controller = Comp(cannon, "CannonController");
            AssertReferencesAssigned(controller, "_muzzle", "_trajectory", "_projectilePrefab");
            Transform muzzle = Get<Transform>(controller, "_muzzle");
            var line = cannon.GetComponent<LineRenderer>();

            Vector3 start = cannon.transform.position;
            Hold(Key.W, Key.D);
            yield return Seconds(1f);
            ReleaseAll();
            Assert.Greater(cannon.transform.position.z - start.z, 1f, "W должна двигать пушку по +Z");
            Assert.Greater(cannon.transform.position.x - start.x, 1f, "D должна двигать пушку по +X");

            float yaw = cannon.transform.eulerAngles.y;
            Hold(Key.E);
            yield return Seconds(0.5f);
            ReleaseAll();
            Assert.Greater(Mathf.DeltaAngle(yaw, cannon.transform.eulerAngles.y), 10f, "E должна поворачивать пушку");

            yield return null;
            yield return null;
            Assert.Less(Vector3.Distance(line.GetPosition(0), muzzle.position), 0.01f, "Линия должна начинаться от дула");
            Debug.Log($"[Check] Cannon moved to {cannon.transform.position}, yaw {cannon.transform.eulerAngles.y:0.0}, line points {line.positionCount}");
        }

        [UnityTest]
        public IEnumerator Cannon_PreviewMatchesFlight_AndParamsReroll()
        {
            yield return LoadScene(ScenePath);
            // без мишеней, чтобы не мешали линии
            Comp(Find("TargetSpawner"), "TargetSpawner").gameObject.SetActive(false);
            yield return null;

            GameObject cannon = Find("Cannon");
            Component controller = Comp(cannon, "CannonController");
            var line = cannon.GetComponent<LineRenderer>();

            for (int shot = 0; shot < 3; shot++)
            {
                yield return Seconds(0.2f);
                float mass = Get<float>(controller, "_mass");
                float radius = Get<float>(controller, "_radius");
                Vector3 predicted = line.GetPosition(line.positionCount - 1);

                Hold(Key.Space);
                yield return null;
                yield return null;
                ReleaseAll();

                Component drag = All("QuadraticDrag").OrderBy(c => Vector3.Distance(c.transform.position, cannon.transform.position)).First();
                Assert.AreEqual(mass, Get<float>(drag, "Mass"), 1e-5f, "Ядро должно получить массу превью");
                Assert.AreEqual(radius, Get<float>(drag, "Radius"), 1e-5f, "Ядро должно получить радиус превью");
                Assert.AreEqual(2f * radius, drag.transform.localScale.x, 1e-5f, "Масштаб ядра = 2r");

                float nextMass = Get<float>(controller, "_mass");
                float nextRadius = Get<float>(controller, "_radius");
                Assert.IsTrue(nextMass != mass || nextRadius != radius, "После выстрела масса и радиус выбираются заново");

                var body = drag.GetComponent<Rigidbody>();
                Vector3 landing = Vector3.zero;
                bool landed = false;
                float timeout = Time.time + 12f;
                while (Time.time < timeout)
                {
                    yield return new WaitForFixedUpdate();
                    if (body.position.y <= radius + 0.05f)
                    {
                        landing = body.position;
                        landed = true;
                        break;
                    }
                }

                Assert.IsTrue(landed, "Ядро не упало на землю");
                float error = Vector3.Distance(new Vector3(landing.x, 0f, landing.z), new Vector3(predicted.x, 0f, predicted.z));
                Debug.Log($"[Check] Shot {shot + 1}: m={mass:0.00} r={radius:0.000} predicted={predicted} landed={landing} error={error:0.000} m; next m={nextMass:0.00} r={nextRadius:0.000}");
                Assert.Less(error, 1f, "Ядро должно падать в конец линии (не дальше 1 м)");
                Object.Destroy(drag.gameObject);
            }
        }

        [UnityTest]
        public IEnumerator Cannon_CountsAndColorsAHitOnce()
        {
            yield return LoadScene(ScenePath);
            Component cannon = Comp(Find("Cannon"), "CannonController");
            Transform muzzle = Get<Transform>(cannon, "_muzzle");
            yield return Seconds(2.2f);
            var target = Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None)
                .First(body => body.name.StartsWith("Target m="));
            for (int shot = 0; shot < 2; shot++)
            {
                target.position = muzzle.position + muzzle.forward * 3f;
                target.linearVelocity = Vector3.zero;
                Hold(Key.Space);
                yield return Seconds(0.25f);
                foreach (Component projectile in All("QuadraticDrag")) Object.Destroy(projectile.gameObject);
                ReleaseAll();
                yield return null;
            }

            Assert.AreEqual(2, Get<int>(cannon, "_shots"));
            Assert.AreEqual(1, Get<int>(cannon, "_hits"));
            var properties = new MaterialPropertyBlock();
            target.GetComponentInChildren<Renderer>().GetPropertyBlock(properties);
            Assert.AreEqual(Color.green, properties.GetColor("_BaseColor"));
        }

        [UnityTest]
        public IEnumerator Targets_SpawnWithRandomParams()
        {
            yield return LoadScene(ScenePath);
            Component spawner = Comp(Find("TargetSpawner"), "TargetSpawner");
            AssertReferencesAssigned(spawner, "_targetPrefab");
            Time.timeScale = 3f;
            yield return Seconds(9f);

            var targets = Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None)
                .Where(b => b.name.StartsWith("Target")).ToArray();
            Assert.GreaterOrEqual(targets.Length, 2, "Мишени должны появляться");
            Assert.LessOrEqual(targets.Length, Get<int>(spawner, "_maxTargets"), "Не больше нескольких мишеней одновременно");

            foreach (Rigidbody target in targets)
            {
                float radius = target.transform.localScale.x * 0.5f;
                Vector3 velocity = target.linearVelocity;
                Debug.Log($"[Check] {target.name}: mass={target.mass:0.00} radius={radius:0.00} v={velocity} gravity={target.useGravity}");
                Assert.IsFalse(target.useGravity, "Гравитация на мишень не действует");
                Assert.That(target.mass, Is.InRange(1f, 5f));
                Assert.That(radius, Is.InRange(0.4f, 1f));
                Assert.AreEqual(0f, velocity.y, 1e-3f, "Скорость мишени горизонтальная");
                Assert.That(velocity.magnitude, Is.InRange(1.9f, 5.1f));
                Assert.IsNotNull(target.GetComponent<SphereCollider>(), "У мишени есть коллайдер");
            }

            Assert.Greater(targets.Select(t => t.mass).Distinct().Count(), 1, "Массы мишеней различаются");
        }
    }
}
