using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor.SceneManagement;
#endif

namespace SimulationCourse.Tests
{
    /// <summary>
    /// Общая часть проверок: загрузка сцены в Play Mode и виртуальная клавиатура Input System.
    /// Тестовая сборка не видит Assembly-CSharp, поэтому компоненты курса читаются по имени через reflection.
    /// </summary>
    public abstract class SceneTestBase
    {
        protected Keyboard Keyboard;
        private InputSettings _savedSettings;
        private readonly HashSet<Key> _held = new HashSet<Key>();

        [UnitySetUp]
        public IEnumerator BaseSetUp()
        {
            _savedSettings = InputSystem.settings;
            var settings = ScriptableObject.CreateInstance<InputSettings>();
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings = settings;

            Keyboard = InputSystem.AddDevice<Keyboard>("TestKeyboard");
            Keyboard.MakeCurrent();
            _held.Clear();
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator BaseTearDown()
        {
            Time.timeScale = 1f;
            if (Keyboard != null) InputSystem.RemoveDevice(Keyboard);
            if (_savedSettings != null) InputSystem.settings = _savedSettings;
            yield return null;
        }

        protected static IEnumerator LoadScene(string path)
        {
#if UNITY_EDITOR
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(path, new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return null;
            yield return new WaitForFixedUpdate();
        }

        // ---------- ввод ----------

        protected void Hold(params Key[] keys)
        {
            foreach (Key key in keys) _held.Add(key);
            SendKeys();
        }

        protected void Release(params Key[] keys)
        {
            foreach (Key key in keys) _held.Remove(key);
            SendKeys();
        }

        protected void ReleaseAll()
        {
            _held.Clear();
            SendKeys();
        }

        protected void SetKeys(params Key[] keys)
        {
            _held.Clear();
            foreach (Key key in keys) _held.Add(key);
            SendKeys();
        }

        private void SendKeys()
        {
            // Событие обработается в начале следующего кадра — как настоящая клавиатура.
            InputSystem.QueueStateEvent(Keyboard, new KeyboardState(_held.ToArray()));
        }

        protected static IEnumerator Seconds(float seconds)
        {
            float end = Time.time + seconds;
            while (Time.time < end) yield return new WaitForFixedUpdate();
        }

        // ---------- доступ к компонентам курса ----------

        protected static GameObject Find(string name)
        {
            GameObject go = GameObject.Find(name);
            Assert.IsNotNull(go, $"В сцене нет объекта {name}");
            return go;
        }

        protected static Component Comp(GameObject go, string typeName)
        {
            Component component = go.GetComponents<Component>().FirstOrDefault(c => c != null && c.GetType().Name == typeName);
            Assert.IsNotNull(component, $"На {go.name} нет компонента {typeName}");
            return component;
        }

        protected static IEnumerable<Component> All(string typeName)
        {
            return Object.FindObjectsByType<Component>(FindObjectsSortMode.None).Where(c => c != null && c.GetType().Name == typeName);
        }

        protected static T Get<T>(object target, string member)
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            System.Type type = target.GetType();
            FieldInfo field = type.GetField(member, flags);
            if (field != null) return (T)field.GetValue(target);
            PropertyInfo property = type.GetProperty(member, flags);
            Assert.IsNotNull(property, $"{type.Name} не содержит {member}");
            return (T)property.GetValue(target);
        }

        protected static void AssertReferencesAssigned(Component component, params string[] fields)
        {
            foreach (string field in fields)
            {
                object value = Get<object>(component, field);
                Assert.IsTrue(value is Object o ? o != null : value != null, $"{component.GetType().Name}.{field} не назначено");
            }
        }

        protected static float Tilt(Transform t) => Vector3.Angle(t.up, Vector3.up);
    }

    /// <summary>Записывает касания (используется для проверки «пролёт без касаний»).</summary>
    public sealed class CollisionRecorder : MonoBehaviour
    {
        public readonly List<string> Hits = new List<string>();

        private void OnCollisionEnter(Collision collision) => Hits.Add(collision.collider.name);
    }
}
