using UnityEngine;
using System;
using System.Reflection;
using System.Collections.Generic;

namespace ARFPS
{
    /// <summary>
    /// Contains a set of utility functions useful for interacting with the Unity Engine.
    /// </summary>
    public class UnityEngineUtility
    {
        private static Dictionary<string, Type> s_TypeLookup = new Dictionary<string, Type>();
        private static List<string> s_LoadedAssemblies = null;
        private static Dictionary<GameObject, UnityEngine.Camera> s_GameObjectCameraMap = new Dictionary<GameObject, UnityEngine.Camera>();
        public static HashSet<object> s_ObjectUpdated = new HashSet<object>();
        private static Dictionary<FieldInfo, Dictionary<Type, bool>> s_FieldAttribeMap;
        private static Dictionary<PropertyInfo, Dictionary<Type, bool>> s_PropertyAttribeMap;

        /// <summary>
        /// Searches through all of the loaded assembies for the specified type.
        /// </summary>
        /// <param name="name">The string value of the type.</param>
        /// <returns>The found Type. Can be null.</returns>
        public static Type GetType(string name)
        {
            if (string.IsNullOrEmpty(name)) {
                return null;
            }

            Type type;
            // Cache the results for quick repeated lookup.
            if (s_TypeLookup.TryGetValue(name, out type)) {
                return type;
            }

            type = Type.GetType(name);
            // Look in the loaded assemblies.
            if (type == null) {
                if (s_LoadedAssemblies == null) {
#if NETFX_CORE && !UNITY_EDITOR
                    s_LoadedAssemblies = GetStorageFileAssemblies(typeName).Result;
#else
                    s_LoadedAssemblies = new List<string>();
                    var assemblies = AppDomain.CurrentDomain.GetAssemblies();
                    for (int i = 0; i < assemblies.Length; ++i) {
                        s_LoadedAssemblies.Add(assemblies[i].FullName);
                    }
#endif
                }
                // Continue until the type is found.
                for (int i = 0; i < s_LoadedAssemblies.Count; ++i) {
                    type = Type.GetType(name + "," + s_LoadedAssemblies[i]);
                    if (type != null) {
                        break;
                    }
                }
            }
            if (type != null) {
                s_TypeLookup.Add(name, type);
            }
            return type;
        }

        /// <summary>
        /// Returns true if the field has the specified attribute.
        /// </summary>
        /// <param name="field">The field to determine if it has the attribute.</param>
        /// <param name="attribute">The attribute to compare against.</param>
        /// <returns>Tue if the field has the specified attribute.</returns>
        public static bool HasAttribute(FieldInfo field, Type attribute)
        {
            if (field == null) {
                return false;
            }

            // Cache the results for quick repeated lookup.
            if (s_FieldAttribeMap == null) {
                s_FieldAttribeMap = new Dictionary<FieldInfo, Dictionary<Type, bool>>();
            }

            Dictionary<Type, bool> typeLookup;
            if (!s_FieldAttribeMap.TryGetValue(field, out typeLookup)) {
                typeLookup = new Dictionary<Type, bool>();
                s_FieldAttribeMap.Add(field, typeLookup);
            }

            // The static field attribute map contains a dictionary of attributes that the specified type has. Add to that dictionary if the current
            // attribute type hasn't been retrieved before.
            var hasAttribute = false;
            if (!typeLookup.TryGetValue(attribute, out hasAttribute)) {
                hasAttribute = field.GetCustomAttributes(attribute, false).Length > 0;
                typeLookup.Add(attribute, hasAttribute);
            }

            return hasAttribute;
        }

        /// <summary>
        /// Returns true if the property has the specified attribute.
        /// </summary>
        /// <param name="property">The property to determine if it has the attribute.</param>
        /// <param name="attribute">The attribute to compare against.</param>
        /// <returns>Tue if the property has the specified attribute.</returns>
        public static bool HasAttribute(PropertyInfo property, Type attribute)
        {
            if (property == null) {
                return false;
            }

            // Cache the results for quick repeated lookup.
            if (s_PropertyAttribeMap == null) {
                s_PropertyAttribeMap = new Dictionary<PropertyInfo, Dictionary<Type, bool>>();
            }

            Dictionary<Type, bool> typeLookup;
            if (!s_PropertyAttribeMap.TryGetValue(property, out typeLookup)) {
                typeLookup = new Dictionary<Type, bool>();
                s_PropertyAttribeMap.Add(property, typeLookup);
            }

            // The static property attribute map contains a dictionary of attributes that the specified type has. Add to that dictionary if the current
            // attribute type hasn't been retrieved before.
            var hasAttribute = false;
            if (!typeLookup.TryGetValue(attribute, out hasAttribute)) {
                hasAttribute = property.GetCustomAttributes(attribute, false).Length > 0;
                typeLookup.Add(attribute, hasAttribute);
            }

            return hasAttribute;
        }

        /// <summary>
        /// Returns true if the specified object has been updated.
        /// </summary>
        /// <param name="obj">The object to check if it has been updated.</param>
        /// <returns>True if the specified object has been updated.</returns>
        public static bool HasUpdatedObject(object obj)
        {
            return s_ObjectUpdated.Contains(obj);
        }

        /// <summary>
        /// Removes all of the objects from the set.
        /// </summary>
        public static void ClearUpdatedObjects()
        {
            s_ObjectUpdated.Clear();
        }

        /// <summary>
        /// Removes all of the objects from the set and sets the event to null.
        /// </summary>
        private static void ClearUpdatedObjectsEvent()
        {
            ClearUpdatedObjects();
        }

        /// <summary>
        /// Change the size of the RectTransform according to the size of the sprite.
        /// </summary>
        /// <param name="sprite">The sprite that the RectTransform should change its size to.</param>
        /// <param name="spriteRectTransform">A reference to the sprite's RectTransform.</param>
        public static void SizeSprite(Sprite sprite, RectTransform spriteRectTransform)
        {
            if (sprite != null) {
                var sizeDelta = spriteRectTransform.sizeDelta;
                sizeDelta.x = sprite.textureRect.width;
                sizeDelta.y = sprite.textureRect.height;
                spriteRectTransform.sizeDelta = sizeDelta;
            }
        }

        /// <summary>
        /// Allows for comparison between RaycastHit objects.
        /// </summary>
        public class RaycastHitComparer : IComparer<RaycastHit>
        {
            /// <summary>
            /// Compare RaycastHit x to RaycastHit y. If x has a smaller distance value compared to y then a negative value will be returned.
            /// If the distance values are equal then 0 will be returned, and if y has a smaller distance value compared to x then a positive value will be returned.
            /// </summary>
            /// <param name="x">The first RaycastHit to compare.</param>
            /// <param name="y">The second RaycastHit to compare.</param>
            /// <returns>The resulting difference between RaycastHit x and y.</returns>
            public int Compare(RaycastHit x, RaycastHit y)
            {
                if (x.transform == null) {
                    return int.MaxValue;
                }
                if (y.transform == null) {
                    return int.MinValue;
                }
                return x.distance.CompareTo(y.distance);
            }
        }

        /// <summary>
        /// Allows for equity comparison checks between RaycastHit objects.
        /// </summary>
        public struct RaycastHitEqualityComparer : IEqualityComparer<RaycastHit>
        {
            /// <summary>
            /// Determines if RaycastHit x is equal to RaycastHit y.
            /// </summary>
            /// <param name="x">The first RaycastHit to compare.</param>
            /// <param name="y">The second RaycastHit to compare.</param>
            /// <returns>True if the raycasts are equal.</returns>
            public bool Equals(RaycastHit x, RaycastHit y)
            {
                if (x.distance != y.distance) {
                    return false;
                }
                if (x.point != y.point) {
                    return false;
                }
                if (x.normal != y.normal) {
                    return false;
                }
                if (x.transform != y.transform) {
                    return false;
                }
                return true;
            }

            /// <summary>
            /// Returns a hash code for the RaycastHit.
            /// </summary>
            /// <param name="hit">The RaycastHit to get the hash code of.</param>
            /// <returns>The hash code for the RaycastHit.</returns>
            public int GetHashCode(RaycastHit hit)
            {
                // Don't use hit.GetHashCode because that has boxing. This hash function won't always prevent duplicates but it's fine for what it's used for.
                return ((int)(hit.distance * 10000)) ^ ((int)(hit.point.x * 10000)) ^ ((int)(hit.point.y * 10000)) ^ ((int)(hit.point.z * 10000)) ^
                        ((int)(hit.normal.x * 10000)) ^ ((int)(hit.normal.y * 10000)) ^ ((int)(hit.normal.z * 10000));
            }
        }
    }

    /// <summary>
    /// A container for a min and max float value.
    /// </summary>
    [Serializable]
    public struct MinMaxFloat
    {
        [Tooltip("The minimum Vector3 value.")]
        [SerializeField] private float m_MinValue;
        [Tooltip("The maximum Vector3 value.")]
        [SerializeField] private float m_MaxValue;

        public float MinValue { get { return m_MinValue; } set { m_MinValue = value; } }
        public float MaxValue { get { return m_MaxValue; } set { m_MaxValue = value; } }

        public float RandomValue
        {
            get
            {
                return UnityEngine.Random.Range(m_MinValue, m_MaxValue);
            }
        }

        /// <summary>
        /// MinMaxFloat constructor which can specify the min and max values.
        /// </summary>
        /// <param name="minValue">The minimum float value.</param>
        /// <param name="maxValue">The maximum float value.</param>
        public MinMaxFloat(float minValue, float maxValue)
        {
            m_MinValue = minValue;
            m_MaxValue = maxValue;
        }
    }

    /// <summary>
    /// A container for a min and max Vector3 value.
    /// </summary>
    [Serializable]
    public struct MinMaxVector3
    {
        [Tooltip("The minimum Vector3 value.")]
        [SerializeField] private Vector3 m_MinValue;
        [Tooltip("The maximum Vector3 value.")]
        [SerializeField] private Vector3 m_MaxValue;
        [Tooltip("The minimum magnitude value when determining a random value.")]
        [SerializeField] private Vector3 m_MinMagnitude;

        public Vector3 MinValue { get { return m_MinValue; } set { m_MinValue = value; } }
        public Vector3 MaxValue { get { return m_MaxValue; } set { m_MaxValue = value; } }
        public Vector3 MinMagnitude { get { return m_MinMagnitude; } set { m_MinMagnitude = value; } }

        public Vector3 RandomValue
        {
            get
            {
                var value = Vector3.zero;
                value.x = GetRandomFloat(m_MinValue.x, m_MaxValue.x, m_MinMagnitude.x);
                value.y = GetRandomFloat(m_MinValue.y, m_MaxValue.y, m_MinMagnitude.y);
                value.z = GetRandomFloat(m_MinValue.z, m_MaxValue.z, m_MinMagnitude.z);
                return value;
            }
        }

        /// <summary>
        /// MinMaxVector3 constructor which can specify the min and max values.
        /// </summary>
        /// <param name="minValue">The minimum Vector3 value.</param>
        /// <param name="maxValue">The maximum Vector3 value.</param>
        public MinMaxVector3(Vector3 minValue, Vector3 maxValue)
        {
            m_MinValue = minValue;
            m_MaxValue = maxValue;
            m_MinMagnitude = Vector3.zero;
        }

        /// <summary>
        /// MinMaxVector3 constructor which can specify the min and max values.
        /// </summary>
        /// <param name="minValue">The minimum Vector3 value.</param>
        /// <param name="maxValue">The maximum Vector3 value.</param>
        /// <param name="minMagnitude">The minimum magnitude of the random value.</param>
        public MinMaxVector3(Vector3 minValue, Vector3 maxValue, Vector3 minMagnitude)
        {
            m_MinValue = minValue;
            m_MaxValue = maxValue;
            m_MinMagnitude = minMagnitude;
        }

        /// <summary>
        /// Returns a random float between the min and max value with the specified minimum magnitude.
        /// </summary>
        /// <param name="minValue">The minimum float value.</param>
        /// <param name="maxValue">The maximum float value.</param>
        /// <param name="minMagnitude">The minimum magnitude of the random value.</param>
        /// <returns>A random float between the min and max value.</returns>
        private float GetRandomFloat(float minValue, float maxValue, float minMagnitude)
        {
            if (minMagnitude != 0 && Mathf.Sign(m_MinValue.x) != Mathf.Sign(m_MaxValue.x)) {
                if (Mathf.Sign(UnityEngine.Random.Range(m_MinValue.x, m_MaxValue.x)) > 0) {
                    return UnityEngine.Random.Range(minMagnitude, Mathf.Max(minMagnitude, maxValue));
                }
                return UnityEngine.Random.Range(-minMagnitude, Mathf.Min(-minMagnitude, minValue));
            } else {
                return UnityEngine.Random.Range(minValue, maxValue);
            }
        }
    }

    /// <summary>
    /// Storage class for determining if an event is triggered based on an animation event or time.
    /// </summary>
    [System.Serializable]
    public class AnimationEventTrigger
    {
        [Tooltip("Is the event triggered with a Unity animation event?")]
        [SerializeField] private bool m_WaitForAnimationEvent;
        [Tooltip("The amount of time it takes to trigger the event if not using an animation event.")]
        [SerializeField] private float m_Duration;

        public bool WaitForAnimationEvent { get { return m_WaitForAnimationEvent; } set { m_WaitForAnimationEvent = value; } }
        public float Duration { get { return m_Duration; } set { m_Duration = value; } }

        /// <summary>
        /// Default constructor.
        /// </summary>
        public AnimationEventTrigger() { }

        /// <summary>
        /// Two parameter constructor for AnimationEventTrigger.
        /// </summary>
        /// <param name="waitForAnimationEvent">Is the event triggered with a Unity animation event?</param>
        /// <param name="duration">The amount of time it takes to trigger the event if not using an animation event.</param>
        public AnimationEventTrigger(bool waitForAnimationEvent, float duration)
        {
            m_WaitForAnimationEvent = waitForAnimationEvent;
            m_Duration = duration;
        }
    }

    /// <summary>
    /// Attribute which allows the inspector to draw a foldout without the need of a custom editor.
    /// </summary>
    [AttributeUsage(AttributeTargets.Field, AllowMultiple = false, Inherited = false)]
    public class InspectorFoldout : Attribute
    {
        private string m_Title;
        public string Title { get { return m_Title; } }
        public InspectorFoldout(string title)
        {
            m_Title = title;
        }
    }
}