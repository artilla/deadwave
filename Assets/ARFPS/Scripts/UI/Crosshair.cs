using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ARFPS {
    /// <summary>
    /// 
    /// </summary>
    [Serializable]
    public struct CrosshairParam
    {
        public string state;
        public float force;
        public float speed;
    }

    /// <summary>
    /// 
    /// </summary>
    public struct CrosshairVectors
    {
        public Vector3 up;
        public Vector3 down;
        public Vector3 left;
        public Vector3 right;
    }

    public class Crosshair : MonoBehaviour
    {
        [SerializeField] private Image up;
        [SerializeField] private Image down;
        [SerializeField] private Image left;
        [SerializeField] private Image right;
        [SerializeField] private List<CrosshairParam> crosshairParam = new List<CrosshairParam>();

        private List<CrosshairVectors> crosshairVectors = new List<CrosshairVectors>();
        // Use this for initialization
        void Start()
        {
            for (int i = 0; i < crosshairParam.Count; i++)
            {
                crosshairVectors.Add(new CrosshairVectors()
                {
                    up = up.rectTransform.localPosition * crosshairParam[i].force,
                    down = down.rectTransform.localPosition * crosshairParam[i].force,
                    left = left.rectTransform.localPosition * crosshairParam[i].force,
                    right = right.rectTransform.localPosition * crosshairParam[i].force
                });
            }
        }

        // Update is called once per frame
        void Update()
        {
            SetActive(true);
        }

        private void SetActive(bool active)
        {
            up.gameObject.SetActive(active);
            down.gameObject.SetActive(active);
            left.gameObject.SetActive(active);
            right.gameObject.SetActive(active);
        }
    }
}



