using System;
using UnityEngine;

namespace ARFPS
{
	public abstract class Singleton<T> : MonoBehaviour where T : Singleton<T>
	{
		public static T instance { get; protected set; }
		private Type instanceType;

		public static bool instanceExists
		{
			get { return instance != null; }
		}

		protected virtual void Awake()
		{
			if (instanceExists) {
				Destroy(gameObject);
			} else {
				instance = (T) this;
				instance.instanceType = this.GetType();
			}
		}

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