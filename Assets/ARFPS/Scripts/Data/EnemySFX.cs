using System;
using UnityEngine;

namespace ARFPS
{
    [CreateAssetMenu(fileName = "EnemySFX.asset", menuName = "ARFPS/EnemySFX", order = 1)]
    [Serializable]
    public class EnemySFX : ScriptableObject
    {

        [SerializeField] private AudioClip[] idle;
        [Space(4)]
        [SerializeField] private AudioClip[] attack;
        [Space(4)]
        [SerializeField] private AudioClip[] hit;
        [Space(4)]
        [SerializeField] private AudioCollection dead;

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

        public AudioCollection Dead
        {
            get
            {
                return dead;
            }
        }

        public AudioClip GetRandomAudio(string name)
        {
            switch(name)
            {
                case "Idle":
                    return idle[UnityEngine.Random.Range(0, idle.Length)];
                case "Attack":
                    return attack[UnityEngine.Random.Range(0, attack.Length)];
                case "Hit":
                    return hit[UnityEngine.Random.Range(0, hit.Length)];
                case "Dead":
                    return dead.audioClip;
            }
            return null;
        }
    }

}