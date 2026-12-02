using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace SimulationCourse.EditorTools
{
    /// <summary>
    /// Помощник editor-сборщиков сцен практических: то же, что делается руками в Hierarchy и Inspector
    /// (примитивы без лишних коллайдеров, материалы, ссылки в полях компонентов).
    /// </summary>
    public static class SceneBuilderUtils
    {
        public static Scene NewScene()
        {
            return EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        }

        public static void SaveScene(Scene scene, string path)
        {
            EnsureFolder(Path.GetDirectoryName(path));
            EditorSceneManager.SaveScene(scene, path);
            AssetDatabase.SaveAssets();
            Debug.Log($"[SceneBuilder] Saved {path}");
        }

        public static GameObject Empty(string name, Transform parent, Vector3 localPosition)
        {
            return Empty(name, parent, localPosition, Quaternion.identity);
        }

        public static GameObject Empty(string name, Transform parent, Vector3 localPosition, Quaternion localRotation)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localRotation = localRotation;
            return go;
        }

        /// <summary>Примитив; keepCollider = false удаляет коллайдер (визуальная деталь).</summary>
        public static GameObject Primitive(PrimitiveType type, string name, Transform parent, Vector3 localPosition,
            Vector3 localScale, Material material, bool keepCollider)
        {
            return Primitive(type, name, parent, localPosition, Quaternion.identity, localScale, material, keepCollider);
        }

        public static GameObject Primitive(PrimitiveType type, string name, Transform parent, Vector3 localPosition,
            Quaternion localRotation, Vector3 localScale, Material material, bool keepCollider)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localRotation = localRotation;
            go.transform.localScale = localScale;
            if (material != null) go.GetComponent<Renderer>().sharedMaterial = material;
            if (!keepCollider) Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        public static Material Material(string path, Color color, Texture texture = null, Vector2? tiling = null)
        {
            EnsureFolder(Path.GetDirectoryName(path));
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }

            material.color = color;
            if (texture != null)
            {
                material.mainTexture = texture;
                material.mainTextureScale = tiling ?? Vector2.one;
            }

            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>Клетчатая текстура для земли: видно движение и масштаб.</summary>
        public static Texture2D Checker(string path, Color a, Color b)
        {
            EnsureFolder(Path.GetDirectoryName(path));
            if (!File.Exists(path))
            {
                const int size = 64;
                var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    texture.SetPixel(x, y, ((x / 32) + (y / 32)) % 2 == 0 ? a : b);
                File.WriteAllBytes(path, texture.EncodeToPNG());
                Object.DestroyImmediate(texture);
                AssetDatabase.ImportAsset(path);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.filterMode = FilterMode.Point;
                importer.mipmapEnabled = true;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        public static PhysicsMaterial PhysicsMaterial(string path, float staticFriction, float dynamicFriction,
            PhysicsMaterialCombine frictionCombine)
        {
            EnsureFolder(Path.GetDirectoryName(path));
            var material = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(path);
            if (material == null)
            {
                material = new PhysicsMaterial(Path.GetFileNameWithoutExtension(path));
                AssetDatabase.CreateAsset(material, path);
            }

            material.staticFriction = staticFriction;
            material.dynamicFriction = dynamicFriction;
            material.frictionCombine = frictionCombine;
            material.bounciness = 0f;
            material.bounceCombine = PhysicsMaterialCombine.Minimum;
            EditorUtility.SetDirty(material);
            return material;
        }

        public static GameObject SavePrefab(GameObject source, string path)
        {
            EnsureFolder(Path.GetDirectoryName(path));
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(source, path);
            Object.DestroyImmediate(source);
            return prefab;
        }

        /// <summary>Ссылка на действие из .inputactions (вложенный ассет InputActionReference «Map/Action»).</summary>
        public static InputActionReference ActionReference(string assetPath, string mapName, string actionName)
        {
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            InputActionReference reference = AssetDatabase.LoadAllAssetsAtPath(assetPath)
                .OfType<InputActionReference>()
                .FirstOrDefault(r => r.action != null && r.action.name == actionName &&
                                     r.action.actionMap != null && r.action.actionMap.name == mapName);
            if (reference == null)
                throw new System.InvalidOperationException($"InputActionReference {mapName}/{actionName} not found in {assetPath}");
            return reference;
        }

        /// <summary>Заполняет сериализованное поле компонента — как перетаскивание в Inspector.</summary>
        public static void Set(Object target, string field, object value)
        {
            var so = new SerializedObject(target);
            SerializedProperty property = so.FindProperty(field);
            if (property == null)
                throw new System.ArgumentException($"{target.GetType().Name} has no serialized field {field}");

            switch (value)
            {
                case Object reference:
                    property.objectReferenceValue = reference;
                    break;
                case Object[] references:
                    property.arraySize = references.Length;
                    for (int i = 0; i < references.Length; i++)
                        property.GetArrayElementAtIndex(i).objectReferenceValue = references[i];
                    break;
                case float f:
                    property.floatValue = f;
                    break;
                case int i:
                    property.intValue = i;
                    break;
                case bool b:
                    property.boolValue = b;
                    break;
                case Vector2 v2:
                    property.vector2Value = v2;
                    break;
                case Vector3 v3:
                    property.vector3Value = v3;
                    break;
                default:
                    throw new System.ArgumentException($"Unsupported value type for {field}");
            }

            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void EnsureFolder(string folder)
        {
            folder = folder.Replace('\\', '/');
            if (AssetDatabase.IsValidFolder(folder)) return;
            string parent = Path.GetDirectoryName(folder).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        }
    }
}
