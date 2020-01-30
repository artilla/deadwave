using System;
using UnityEngine;

namespace ARFPS
{
    [CreateAssetMenu(fileName = "EnemySFX.asset", menuName = "ARFPS/EnemySFX", order = 1)]
    [Serializable]
    public class EnemySFX : ScriptableObject
    {

        [SerializeField] private AudioClip[] idle;
        [SerializeField] private AudioClip[] attack;
        [SerializeField] private AudioClip[] hit;
        [SerializeField] private AudioClip[] dead;

        public AudioClip[] Idle
        {
            get
            {
                return idle;
            }
        }

        public AudioClip[] Attack
        {
            get
            {
                return attack;
            }
        }

        public AudioClip[] Hit
        {
            get
            {
                return hit;
            }
        }
        public AudioClip[] Dead
        {
            get
            {
                return dead;
            }
        }
    }

}