using UnityEditor;
using UnityEngine;
using U = SimulationCourse.EditorTools.SceneBuilderUtils;

namespace SimulationCourse.EditorTools
{
    /// <summary>Сборка сцены задания №4 «Картинг» (практики 9–12: шасси, шины, двигатель, ручник, телеметрия).</summary>
    public static class KartSceneBuilder
    {
        private const string Root = "Assets/Practice04_Kart";
        private const string Controls = Root + "/KartControls.inputactions";

        [MenuItem("Tools/Simulation Course/4. Build Kart Scene")]
        public static void Build()
        {
            var scene = U.NewScene();

            Material groundMat = U.Material($"{Root}/Materials/Ground.mat", Color.white,
                U.Checker($"{Root}/Materials/GroundChecker.png", new Color(0.55f, 0.55f, 0.55f), new Color(0.45f, 0.45f, 0.47f)),
                new Vector2(100f, 100f));
            Material chassisMat = U.Material($"{Root}/Materials/Chassis.mat", new Color(0.15f, 0.4f, 0.85f));
            Material wheelMat = U.Material($"{Root}/Materials/Wheel.mat", new Color(0.08f, 0.08f, 0.08f));
            PhysicsMaterial frictionless = U.PhysicsMaterial($"{Root}/Frictionless.physicMaterial", 0f, 0f, PhysicsMaterialCombine.Minimum);

            // Земля: куб (400, 1, 400), верхняя грань на y = 0.
            U.Primitive(PrimitiveType.Cube, "Ground", null, new Vector3(0f, -0.5f, 0f), new Vector3(400f, 1f, 400f), groundMat, true);

            // Kart: Rigidbody + коллайдер корпуса без трения.
            GameObject kart = U.Empty("Kart", null, Vector3.zero);
            var body = kart.AddComponent<Rigidbody>();
            body.mass = 220f;
            body.linearDamping = 0f;
            body.angularDamping = 0.5f;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            var collider = kart.AddComponent<BoxCollider>();
            collider.center = new Vector3(0f, 0.17f, 0f);
            collider.size = new Vector3(1.1f, 0.3f, 1.8f);
            collider.sharedMaterial = frictionless;

            U.Primitive(PrimitiveType.Cube, "Chassis", kart.transform, new Vector3(0f, 0.17f, 0f), new Vector3(1.1f, 0.3f, 1.8f), chassisMat, false);

            // Точки колёс на уровне земли, визуальные цилиндры — их дочерние объекты.
            Transform frontLeft = WheelPoint(kart, "FrontLeftWheelPoint", new Vector3(-0.55f, 0f, 0.7f), wheelMat);
            Transform frontRight = WheelPoint(kart, "FrontRightWheelPoint", new Vector3(0.55f, 0f, 0.7f), wheelMat);
            Transform rearLeft = WheelPoint(kart, "RearLeftWheelPoint", new Vector3(-0.55f, 0f, -0.7f), wheelMat);
            Transform rearRight = WheelPoint(kart, "RearRightWheelPoint", new Vector3(0.55f, 0f, -0.7f), wheelMat);

            var engine = kart.AddComponent<KartEngine>();
            var controller = kart.AddComponent<KartController>();
            U.Set(controller, "_frontLeftWheel", frontLeft);
            U.Set(controller, "_frontRightWheel", frontRight);
            U.Set(controller, "_rearLeftWheel", rearLeft);
            U.Set(controller, "_rearRightWheel", rearRight);
            U.Set(controller, "_moveActionRef", U.ActionReference(Controls, "Kart", "Move"));
            U.Set(controller, "_handbrakeActionRef", U.ActionReference(Controls, "Kart", "Handbrake"));
            U.Set(controller, "_engine", engine);

            var telemetry = kart.AddComponent<KartTelemetry>();
            U.Set(telemetry, "_kart", controller);

            GameObject camera = GameObject.Find("Main Camera");
            camera.transform.position = new Vector3(0f, 2.5f, -6f);
            camera.transform.rotation = Quaternion.LookRotation(kart.transform.position - camera.transform.position);
            var follow = camera.AddComponent<DroneFollowCamera>();
            U.Set(follow, "target", kart.transform);

            U.SaveScene(scene, $"{Root}/Kart.unity");
        }

        private static Transform WheelPoint(GameObject kart, string name, Vector3 position, Material wheelMat)
        {
            GameObject point = U.Empty(name, kart.transform, position);
            U.Primitive(PrimitiveType.Cylinder, "Wheel", point.transform, new Vector3(0f, 0.3f, 0f), Quaternion.Euler(0f, 0f, 90f),
                new Vector3(0.6f, 0.1f, 0.6f), wheelMat, false);
            return point.transform;
        }
    }
}
