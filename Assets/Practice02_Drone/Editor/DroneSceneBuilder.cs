using UnityEditor;
using UnityEngine;
using U = SimulationCourse.EditorTools.SceneBuilderUtils;

namespace SimulationCourse.EditorTools
{
    /// <summary>Сборка сцены задания №2 «Дрон сквозь рамки» (занятия 4–5, базовый вариант условия).</summary>
    public static class DroneSceneBuilder
    {
        private const string Root = "Assets/Practice02_Drone";

        // Центры проёмов: вдоль +Z с шагом 15 м, высоты разные.
        private static readonly Vector3[] GatePositions =
        {
            new Vector3(0f, 2.5f, 12f),
            new Vector3(0f, 3.5f, 27f),
            new Vector3(0f, 4.5f, 42f),
            new Vector3(0f, 3.0f, 57f),
            new Vector3(0f, 4.0f, 72f),
        };

        [MenuItem("Tools/Simulation Course/2. Build Drone Scene")]
        public static void Build()
        {
            var scene = U.NewScene();

            Material groundMat = U.Material($"{Root}/Materials/Ground.mat", Color.white,
                U.Checker($"{Root}/Materials/GroundChecker.png", new Color(0.5f, 0.52f, 0.55f), new Color(0.42f, 0.44f, 0.47f)),
                new Vector2(50f, 50f));
            Material bodyMat = U.Material($"{Root}/Materials/DroneBody.mat", new Color(0.2f, 0.22f, 0.25f));
            Material rotorMat = U.Material($"{Root}/Materials/Rotor.mat", new Color(0.6f, 0.65f, 0.7f));
            Material noseMat = U.Material($"{Root}/Materials/Nose.mat", new Color(0.9f, 0.15f, 0.1f));
            Material frameMat = U.Material($"{Root}/Materials/Frame.mat", new Color(0.9f, 0.9f, 0.9f));

            // Ground — куб (200, 1, 200), верхняя грань на y = 0.
            U.Primitive(PrimitiveType.Cube, "Ground", null, new Vector3(0f, -0.5f, 0f), new Vector3(200f, 1f, 200f), groundMat, true);

            // Drone: один Rigidbody на корне, коллайдер корпуса, визуальные детали без коллайдеров.
            GameObject drone = U.Empty("Drone", null, new Vector3(0f, 2f, 0f));
            var body = drone.AddComponent<Rigidbody>();
            body.mass = 1f;
            body.linearDamping = 0.2f;
            body.angularDamping = 1f;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            body.useGravity = true;
            body.isKinematic = false;
            drone.AddComponent<BoxCollider>().size = new Vector3(0.6f, 0.15f, 0.6f);

            U.Primitive(PrimitiveType.Cube, "Body", drone.transform, Vector3.zero, new Vector3(0.45f, 0.12f, 0.45f), bodyMat, false);
            U.Primitive(PrimitiveType.Cylinder, "RotorFL", drone.transform, new Vector3(-0.3f, 0.08f, 0.3f), new Vector3(0.3f, 0.01f, 0.3f), rotorMat, false);
            U.Primitive(PrimitiveType.Cylinder, "RotorFR", drone.transform, new Vector3(0.3f, 0.08f, 0.3f), new Vector3(0.3f, 0.01f, 0.3f), rotorMat, false);
            U.Primitive(PrimitiveType.Cylinder, "RotorRL", drone.transform, new Vector3(-0.3f, 0.08f, -0.3f), new Vector3(0.3f, 0.01f, 0.3f), rotorMat, false);
            U.Primitive(PrimitiveType.Cylinder, "RotorRR", drone.transform, new Vector3(0.3f, 0.08f, -0.3f), new Vector3(0.3f, 0.01f, 0.3f), rotorMat, false);
            U.Primitive(PrimitiveType.Cube, "Nose", drone.transform, new Vector3(0f, 0f, 0.3f), new Vector3(0.1f, 0.1f, 0.2f), noseMat, false);

            drone.AddComponent<DroneLift>();
            drone.AddComponent<DroneManualAttitude>();
            drone.AddComponent<DroneAutoLevel>();
            drone.AddComponent<DroneTelemetry>();

            // Рамки: проём 5 × 4 м, перекладины 0,25 м с коллайдерами, триггер (5, 4, 0,5) в проёме.
            var gates = new Gate[GatePositions.Length];
            for (int i = 0; i < GatePositions.Length; i++)
            {
                GameObject frame = U.Empty($"Frame{i + 1}", null, GatePositions[i]);
                var trigger = frame.AddComponent<BoxCollider>();
                trigger.isTrigger = true;
                trigger.size = new Vector3(5f, 4f, 0.5f);
                var gate = frame.AddComponent<Gate>();

                Renderer[] bars =
                {
                    U.Primitive(PrimitiveType.Cube, "Left", frame.transform, new Vector3(-2.625f, 0f, 0f), new Vector3(0.25f, 4.5f, 0.25f), frameMat, true).GetComponent<Renderer>(),
                    U.Primitive(PrimitiveType.Cube, "Right", frame.transform, new Vector3(2.625f, 0f, 0f), new Vector3(0.25f, 4.5f, 0.25f), frameMat, true).GetComponent<Renderer>(),
                    U.Primitive(PrimitiveType.Cube, "Top", frame.transform, new Vector3(0f, 2.125f, 0f), new Vector3(5f, 0.25f, 0.25f), frameMat, true).GetComponent<Renderer>(),
                    U.Primitive(PrimitiveType.Cube, "Bottom", frame.transform, new Vector3(0f, -2.125f, 0f), new Vector3(5f, 0.25f, 0.25f), frameMat, true).GetComponent<Renderer>(),
                };
                U.Set(gate, "_frame", bars);
                gates[i] = gate;
            }

            GameObject courseObject = U.Empty("GateCourse", null, Vector3.zero);
            var course = courseObject.AddComponent<GateCourse>();
            U.Set(course, "_vehicle", body);
            U.Set(course, "_gates", gates);

            GameObject camera = GameObject.Find("Main Camera");
            camera.transform.position = new Vector3(0f, 4.5f, -6f);
            camera.transform.rotation = Quaternion.LookRotation(drone.transform.position - camera.transform.position);
            var follow = camera.AddComponent<DroneFollowCamera>();
            U.Set(follow, "target", drone.transform);

            U.SaveScene(scene, $"{Root}/Drone.unity");
        }
    }
}
