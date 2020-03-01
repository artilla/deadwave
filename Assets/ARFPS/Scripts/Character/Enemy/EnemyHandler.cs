using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using ARFPS;
using ARZombieShooter;
using DeadWave;
using UnityEngine;
using Random = UnityEngine.Random;

namespace ARFPS
{
    public class EnemyHandler : Agent
    {
        public GameObject[]         hitEffect;
        public EnemySFX             sfx;

        protected Animator      _animator;
        protected AudioSource   _audioSource;
        protected Health        _health;

        private LootManager     _lootManager;

        protected float AttackDistance = 1.5f;
        protected float attackTolerance = 0.5f;

        protected PlayerHandler m_TargetHandler;

        protected GameManager gameManager;


        #region Monobehavior

        protected override void Awake()
        {
            base.Awake();
            _animator       = GetComponent<Animator>();
            _audioSource    = GetComponent<AudioSource>();
            _health         = GetComponent<Health>();
            _lootManager    = GetComponent<LootManager>();
        }

        // Use this for initialization
        protected override void Start()
        {
            base.Start();
            gameManager =  Store.Get<GameManager>(Store.GameManager);
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            gameManager = null;
        }

        #endregion

        protected void HandleDead()
        {
            //Debug.Log("[hit] HandleDead");
            Destroy(transform.root.gameObject, 5f);
            _lootManager.OnLoot();
        }

        protected virtual void HitEffect(RaycastHit hit, Vector3 origin, Quaternion rot, Vector3 direction)
        {
            BloodEffect(hit, origin, rot, direction);
        }

        protected virtual void BloodEffect(RaycastHit hit, Vector3 origin, Quaternion rot, Vector3 direction)
        {
            //Debug.Log("[BloodEffect]");
            if( hitEffect != null && hitEffect.Length > 0 )
            {
                GameObject prefab = hitEffect[Random.Range(0, hitEffect.Length)];
                if (prefab != null)
                {
                    GameObject effect = Instantiate(prefab, hit.point, new Quaternion()) as GameObject;
                    effect.transform.rotation = Quaternion.LookRotation(hit.normal);
                    effect.transform.parent = hit.transform.parent;
                    //effect.transform.Rotate(0, -90, 0);
                    var childs = effect.GetComponentsInChildren<Transform>();
                    foreach (var child in childs)
                    {
                        child.gameObject.SetActive(false);
                        child.gameObject.SetActive(true);
                    }
                    Destroy(effect, 0.5f);
                }
            }
        }
        
        protected void PlaySFX(States soundState)
        {
            //Debug.Log("[PlaySFX] soundState " + soundState);
            if (sfx)
            {
                AudioClip clip = null;
                switch (soundState)
                {
                    case States.idle:
                    case States.walk:
                        clip = sfx.GetRandomAudio("Idle");
                        break;
                    case States.attack:
                        float attack = _animator.GetFloat("AttackBlend");
                        if( attack > 0.5f )
                        {
                            clip = sfx.Attack[1];
                            //clips = new[] { sfx.Attack[1] };
                        } else
                        {
                            clip = sfx.Attack[0];
                            //clips = new[] { sfx.Attack[0] };
                        }
                        break;
                    case States.hit:
                        clip = sfx.GetRandomAudio("Hit");
                        break;
                    case States.dead:
                        clip = sfx.GetRandomAudio("Dead");
                        break;
                }
                if( clip != null )
                {
                    //_audioSource.Stop();
                    //_audioSource.clip = clip;
                    //_audioSource.Play();

                    AudioManager.instance.PlayOneShotSound("Zombies",
                        clip,
                        transform.position,
                        0.486f,
                        1,
                        128);
                }
            }
        }

        protected bool IsDead()
        {
            if (!_health.IsAlive)
            {
                return true;
            }
            return false;
        }
    }
}
