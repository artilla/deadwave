using System;
using UnityEngine;

namespace ARFPS
{
    [CreateAssetMenu(fileName = "AnimatorControllers.asset", menuName = "ARFPS/AnimatorControllers", order = 3)]
    [Serializable]
    public class AnimatorControllers : ScriptableObject
    {
        
        [SerializeField] private RuntimeAnimatorController[] controllers;

        public RuntimeAnimatorController[] Controllers
        {
            get
            {
                return controllers;
            }
        }

        public RuntimeAnimatorController GetRandomController()
        {
            return controllers[UnityEngine.Random.Range(0, controllers.Length)];
        }
    }

}