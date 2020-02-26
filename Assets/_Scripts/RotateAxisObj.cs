using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class RotateAxisObj : MonoBehaviour {
	public float Speed;
	// Use this for initialization
	void Start () {
		
	}
	
	// Update is called once per frame
	void Update () {
		transform.Rotate (0f,Speed*Time.fixedDeltaTime,0f);
	}
}
