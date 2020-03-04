using System;
using UnityEngine;

namespace ARFPS
{
	/// <summary>
	/// Singleton class
	/// </summary>
	/// <typeparam name="T">Type of the singleton</typeparam>
	public abstract class Singleton<T> : MonoBehaviour where T : Singleton<T>
	{
		/// <summary>
		/// The static reference to the instance
		/// </summary>
		public static T instance { get; protected set; }
		private Type instanceType;

		/// <summary>
		/// Gets whether an instance of this singleton exists
		/// </summary>
		public static bool instanceExists
		{
			get { return instance != null; }
		}

		/// <summary>
		/// Awake method to associate singleton with instance
		/// </summary>
		protected virtual void Awake()
		{
			if (instanceExists)
			{
				Destroy(gameObject);
			}
			else
			{
				instance = (T) this;
				instance.instanceType = this.GetType();
			}
            //Debug.Log("Awake: " + instance);
		}

		/// <summary>
		/// OnDestroy method to clear singleton association
		/// </summary>
		protected virtual void OnDestroy()
		{
			if (instance == this)
			{
				instance = null;
			}
		}

		public static P Get<P>(string propName)
		{
			return (P)instance.instanceType.GetProperty(propName).GetValue(instance, null);
		}
	}
}