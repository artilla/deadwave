using DarkTonic.PoolBoss;
using ARZombieShooter;
using DeadWave;
using UnityEngine;
using Random = UnityEngine.Random;
using System.Collections;

namespace ARFPS
{
    public class EnemyHandler : Agent
    {
        public      GameObject[]    hitEffect;
        public      EnemySFX        sfx;

        protected   Animator        _animator;
        protected   AudioSource     _audioSource;
        protected   Health          _health;

        protected   float           AttackDistance = 1.5f;
        protected   float           attackTolerance = 0.5f;
        public      bool            _deathHandled = false;

        protected   PlayerHandler   m_TargetHandler;
        protected   GameManager     gameManager;
        private     LootManager     _lootManager;

        #region Monobehavior
        protected override void Awake()
        {
            base.Awake();
            _animator       = GetComponent<Animator>();
            _audioSource    = GetComponent<AudioSource>();
            _health         = GetComponent<Health>();
            _lootManager    = GetComponent<LootManager>();
        }
        #endregion

        public void HandleDead(bool destory = true)
        {
            //Debug.Log("[hit] HandleDead");
            _deathHandled = true;
            Uninitialize();
            if(_lootManager ) {
                _lootManager.OnLoot();
            }
            //Destroy(transform.root.gameObject, 5f);
            if( destory ) {
                StartCoroutine(RoutineDespawn());
            }
        }

        IEnumerator RoutineDespawn()
        {
            yield return new WaitForSeconds(3f);
            PoolBoss.Despawn(transform.root);
        }

        protected virtual void HitEffect(Transform hitBodyPart, Transform hitParent, Vector3 hitPoint, Vector3 hitNormal, Vector3 origin, Quaternion rot, Vector3 direction)
        {
            BloodEffect(hitBodyPart, hitParent, hitPoint, hitNormal, origin, rot, direction, false);
        }

        protected virtual void BloodEffect(Transform hitBodyPart, Transform hitParent, Vector3 hitPoint, Vector3 hitNormal, Vector3 origin, Quaternion rot, Vector3 direction, bool onlyBodby)
        {
            //Debug.Log("[BloodEffect]");
            if( hitEffect != null && hitEffect.Length > 0 )
            {
                GameObject prefab = hitEffect[Random.Range(0, hitEffect.Length)];
                if (prefab != null)
                {
                    GameObject effect = Instantiate(prefab, hitPoint, new Quaternion()) as GameObject;
                    effect.transform.rotation = Quaternion.LookRotation(hitNormal);
                    effect.transform.parent = hitParent;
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
                        AudioManager.instance.PlayOneShotSound(sfx.Dead.audioGroup,
                                                                sfx.Dead.audioClip,
                                                                transform.position,
                                                                sfx.Dead.volume,
                                                                sfx.Dead.spatialBlend,
                                                                sfx.Dead.priority);
                        break;
                }
                if( clip != null )
                {
                    AudioManager.instance.PlayOneShotSound("Zombies",
                        clip,
                        transform.position,
                        0.5f,
                        1,
                        128);
                }
            }
        }
    }
}
