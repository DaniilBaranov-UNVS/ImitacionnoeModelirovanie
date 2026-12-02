using UnityEditor;
using UnityEngine;
using U = SimulationCourse.EditorTools.SceneBuilderUtils;

namespace SimulationCourse.EditorTools
{
    /// <summary>Сборка сцены задания №1 «Пушка и мишени» (настройка по занятию 2 и условию задания).</summary>
    public static class CannonSceneBuilder
    {
        private const string Root = "Assets/Practice01_Cannon";

        [MenuItem("Tools/Simulation Course/1. Build Cannon Scene")]
        public static void Build()
        {
            var scene = U.NewScene();

            Material groundMat = U.Material($"{Root}/Materials/Ground.mat", Color.white,
                U.Checker($"{Root}/Materials/GroundChecker.png", new Color(0.45f, 0.6f, 0.4f), new Color(0.38f, 0.52f, 0.34f)),
                new Vector2(30f, 30f));
            Material cannonMat = U.Material($"{Root}/Materials/Cannon.mat", new Color(0.25f, 0.27f, 0.3f));
            Material projectileMat = U.Material($"{Root}/Materials/Projectile.mat", new Color(0.1f, 0.1f, 0.1f));
            Material targetMat = U.Material($"{Root}/Materials/Target.mat", new Color(0.85f, 0.2f, 0.15f));

            // Земля: Plane с коллайдером (линия обрывается на ней). 300 × 300 м, чтобы ядро падало на землю.
            U.Primitive(PrimitiveType.Plane, "Ground", null, Vector3.zero, new Vector3(30f, 1f, 30f), groundMat, true);

            // Префаб ядра: Sphere + Rigidbody + QuadraticDrag, Sphere Collider оставлен.
            GameObject projectile = U.Primitive(PrimitiveType.Sphere, "Projectile", null, Vector3.zero, Vector3.one, projectileMat, true);
            var projectileBody = projectile.AddComponent<Rigidbody>();
            projectileBody.interpolation = RigidbodyInterpolation.Interpolate;
            projectile.AddComponent<QuadraticDrag>();
            GameObject projectilePrefab = U.SavePrefab(projectile, $"{Root}/Prefabs/Projectile.prefab");

            // Префаб мишени: Sphere + Rigidbody, параметры задаёт TargetSpawner.
            GameObject target = U.Primitive(PrimitiveType.Sphere, "Target", null, Vector3.zero, Vector3.one, targetMat, true);
            var targetBody = target.AddComponent<Rigidbody>();
            targetBody.useGravity = false;
            targetBody.interpolation = RigidbodyInterpolation.Interpolate;
            GameObject targetPrefab = U.SavePrefab(target, $"{Root}/Prefabs/Target.prefab");

            // Пушка: корень с LineRenderer, TrajectoryRenderer и CannonController. У модели пушки коллайдеров нет,
            // иначе SphereCast превью сразу упрётся в неё.
            GameObject cannon = U.Empty("Cannon", null, Vector3.zero);
            var line = cannon.AddComponent<LineRenderer>();
            line.startColor = Color.yellow;
            line.endColor = new Color(1f, 0.6f, 0f);
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var trajectory = cannon.AddComponent<TrajectoryRenderer>();
            var controller = cannon.AddComponent<CannonController>();

            U.Primitive(PrimitiveType.Cube, "Base", cannon.transform, new Vector3(0f, 0.4f, 0f), new Vector3(1.2f, 0.8f, 1.6f), cannonMat, false);
            GameObject muzzle = U.Empty("Muzzle", cannon.transform, new Vector3(0f, 1.1f, 0.9f), Quaternion.Euler(-20f, 0f, 0f));
            U.Primitive(PrimitiveType.Cylinder, "Barrel", muzzle.transform, new Vector3(0f, 0f, -0.8f), Quaternion.Euler(90f, 0f, 0f),
                new Vector3(0.3f, 0.8f, 0.3f), cannonMat, false);

            U.Set(controller, "_muzzle", muzzle.transform);
            U.Set(controller, "_trajectory", trajectory);
            U.Set(controller, "_projectilePrefab", projectilePrefab);

            // Зона мишеней: перед пушкой, ~8 м высоты, ~40 м от неё.
            GameObject spawner = U.Empty("TargetSpawner", null, new Vector3(0f, 8f, 40f));
            var targetSpawner = spawner.AddComponent<TargetSpawner>();
            U.Set(targetSpawner, "_targetPrefab", targetPrefab);

            GameObject camera = GameObject.Find("Main Camera");
            camera.transform.position = new Vector3(-16f, 10f, -14f);
            camera.transform.rotation = Quaternion.LookRotation(new Vector3(0f, 4f, 30f) - camera.transform.position);

            U.SaveScene(scene, $"{Root}/Cannon.unity");
        }
    }
}
