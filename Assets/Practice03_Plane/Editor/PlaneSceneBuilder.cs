using UnityEditor;
using UnityEngine;
using U = SimulationCourse.EditorTools.SceneBuilderUtils;

namespace SimulationCourse.EditorTools
{
    /// <summary>Сборка сцены задания №3 «Кукурузник» (практики 07–10 Buildin / занятия 6–8).</summary>
    public static class PlaneSceneBuilder
    {
        private const string Root = "Assets/Practice03_Plane";
        private const string Controls = Root + "/PlaneControls.inputactions";

        [MenuItem("Tools/Simulation Course/3. Build Plane Scene")]
        public static void Build()
        {
            var scene = U.NewScene();

            Material groundMat = U.Material($"{Root}/Materials/Ground.mat", Color.white,
                U.Checker($"{Root}/Materials/GroundChecker.png", new Color(0.42f, 0.58f, 0.35f), new Color(0.36f, 0.5f, 0.3f)),
                new Vector2(600f, 600f));
            Material runwayMat = U.Material($"{Root}/Materials/Runway.mat", new Color(0.18f, 0.18f, 0.2f));
            Material bodyMat = U.Material($"{Root}/Materials/Fuselage.mat", new Color(0.85f, 0.75f, 0.2f));
            Material wingMat = U.Material($"{Root}/Materials/Wing.mat", new Color(0.9f, 0.85f, 0.55f));
            Material wheelMat = U.Material($"{Root}/Materials/Wheel.mat", new Color(0.1f, 0.1f, 0.1f));
            PhysicsMaterial slippery = U.PhysicsMaterial($"{Root}/Slippery.physicMaterial", 0.02f, 0.03f, PhysicsMaterialCombine.Minimum);

            // Земля и полоса.
            GameObject ground = U.Primitive(PrimitiveType.Cube, "Ground", null, new Vector3(0f, -0.5f, 0f), new Vector3(6000f, 1f, 6000f), groundMat, true);
            ground.GetComponent<Collider>().sharedMaterial = slippery;
            U.Primitive(PrimitiveType.Cube, "Runway", null, new Vector3(0f, 0.02f, 380f), new Vector3(30f, 0.05f, 800f), runwayMat, false);

            // Тело самолёта.
            GameObject plane = U.Empty("Plane", null, new Vector3(0f, 1.4f, 0f));
            var body = plane.AddComponent<Rigidbody>();
            body.mass = 500f;
            body.linearDamping = 0.02f;
            body.angularDamping = 0.2f;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

            GameObject fuselage = U.Primitive(PrimitiveType.Cube, "Fuselage", plane.transform, Vector3.zero, new Vector3(1.1f, 1.1f, 4.5f), bodyMat, true);
            fuselage.GetComponent<Collider>().sharedMaterial = slippery;
            U.Primitive(PrimitiveType.Cube, "TailBoom", plane.transform, new Vector3(0f, 0.1f, -3.6f), new Vector3(0.35f, 0.35f, 3.5f), bodyMat, false);
            foreach (Vector3 position in new[] { new Vector3(0f, -1f, 1.8f), new Vector3(-1.2f, -1f, -0.4f), new Vector3(1.2f, -1f, -0.4f) })
            {
                string name = position.x < 0f ? "WheelLeft" : position.x > 0f ? "WheelRight" : "WheelNose";
                GameObject wheel = U.Primitive(PrimitiveType.Sphere, name, plane.transform, position, Vector3.one * 0.7f, wheelMat, true);
                wheel.GetComponent<Collider>().sharedMaterial = slippery;
            }

            U.Primitive(PrimitiveType.Cube, "WingVisual", plane.transform, new Vector3(0f, 0.45f, 0f), new Vector3(10f, 0.08f, 1.6f), wingMat, false);
            U.Primitive(PrimitiveType.Cube, "TailplaneVisual", plane.transform, new Vector3(0f, 0.1f, -5.4f), new Vector3(3.2f, 0.05f, 1f), wingMat, false);
            U.Primitive(PrimitiveType.Cube, "FinVisual", plane.transform, new Vector3(0f, 0.8f, -5.4f), new Vector3(0.05f, 1.4f, 1f), wingMat, false);

            // Четыре аэродинамические поверхности (таблица этапа 3 практики 09).
            AeroSurface wingLeft = Surface(plane, body, "WingLeft", new Vector3(-2.5f, 0f, 0f), Quaternion.Euler(0f, 0f, -4f), 8f, 5f, -3f, 0.03f, 2.5f);
            AeroSurface wingRight = Surface(plane, body, "WingRight", new Vector3(2.5f, 0f, 0f), Quaternion.Euler(0f, 0f, 4f), 8f, 5f, -3f, 0.03f, 2.5f);
            AeroSurface horizontalTail = Surface(plane, body, "HorizontalTail", new Vector3(0f, 0f, -5.5f), Quaternion.identity, 3f, 4.5f, 0f, 0.02f, 8f);
            AeroSurface verticalTail = Surface(plane, body, "VerticalTail", new Vector3(0f, 1f, -5.5f),
                Quaternion.LookRotation(Vector3.forward, Vector3.left), 1.5f, 4f, 0f, 0.02f, 10f);

            // Двигатель в носу.
            GameObject engineObject = U.Empty("Engine", plane.transform, new Vector3(0f, 0f, 2.2f));
            var engine = engineObject.AddComponent<PlaneEngine>();
            U.Set(engine, "_body", body);

            // PlaneController: ввод из карты Plane → модули.
            var controller = plane.AddComponent<PlaneController>();
            U.Set(controller, "_pitch", U.ActionReference(Controls, "Plane", "Pitch"));
            U.Set(controller, "_roll", U.ActionReference(Controls, "Plane", "Roll"));
            U.Set(controller, "_yaw", U.ActionReference(Controls, "Plane", "Yaw"));
            U.Set(controller, "_throttle", U.ActionReference(Controls, "Plane", "Throttle"));
            U.Set(controller, "_body", body);
            U.Set(controller, "_leftWing", wingLeft);
            U.Set(controller, "_rightWing", wingRight);
            U.Set(controller, "_elevator", horizontalTail);
            U.Set(controller, "_rudder", verticalTail);
            U.Set(controller, "_engine", engine);

            var hud = plane.AddComponent<PlaneHud>();
            U.Set(hud, "_controller", controller);
            U.Set(hud, "_engine", engine);
            U.Set(hud, "_wings", new Object[] { wingLeft, wingRight });

            // Камера, следующая за самолётом (DroneFollowCamera из занятия 4: берёт только курс цели).
            GameObject camera = GameObject.Find("Main Camera");
            camera.transform.position = new Vector3(0f, 6f, -16f);
            camera.transform.rotation = Quaternion.LookRotation(plane.transform.position - camera.transform.position);
            camera.GetComponent<Camera>().farClipPlane = 3000f;
            var follow = camera.AddComponent<DroneFollowCamera>();
            U.Set(follow, "target", plane.transform);
            U.Set(follow, "distance", 16f);
            U.Set(follow, "height", 5f);
            U.Set(follow, "positionSmoothTime", 0.15f);

            U.SaveScene(scene, $"{Root}/Plane.unity");
        }

        private static AeroSurface Surface(GameObject plane, Rigidbody body, string name, Vector3 position, Quaternion rotation,
            float area, float liftSlope, float zeroLiftAoa, float cd0, float controlAuthority)
        {
            GameObject go = U.Empty(name, plane.transform, position, rotation);
            var surface = go.AddComponent<AeroSurface>();
            U.Set(surface, "_body", body);
            U.Set(surface, "_area", area);
            U.Set(surface, "_liftSlope", liftSlope);
            U.Set(surface, "_zeroLiftAoa", zeroLiftAoa);
            U.Set(surface, "_cd0", cd0);
            U.Set(surface, "_controlAuthority", controlAuthority);
            return surface;
        }
    }
}
