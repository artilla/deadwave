using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public static class CorotuineExtensions
{
	public static IEnumerator WaitForRealSeconds(float delay)
	{
		float start = Time.realtimeSinceStartup;
		while (Time.realtimeSinceStartup < start + delay)
		{
			yield return null;
		}
	}
}
