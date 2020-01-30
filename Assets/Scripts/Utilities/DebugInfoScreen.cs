using System;
using System.Collections.Generic;
using UnityEngine.UI;
using Core.Utilities;
using UnityEngine;

public class DebugInfoScreen : MonoBehaviour {
    public Text m_InfoText;

    static Dictionary<string, string> infos = new Dictionary<string, string>();

    public static void SetInfo(string key, string value) {
        infos[key] = value;
    }

    public static void SetInfo(string key, object value)
    {
        infos[key] = "" + value;
    }

	// Use this for initialization
	void Start () {
		
	}
	
	// Update is called once per frame
	void Update () {
        string buffer = "";
        foreach (KeyValuePair<string, string> p in infos) {
            buffer += p.Key + " : " + p.Value + Environment.NewLine;
        }
        //Debug.Log("buffer");
        m_InfoText.text = buffer;
	}
}
