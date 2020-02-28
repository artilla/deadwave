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
    public enum States
    {
        idle,
        walk,
        run,
        attack,
        hit,
        dead,
        arise
    };

    public class CharacterHandler : Agent
    {
        public GameObject       m_Target;
        public States state     = States.idle;
        public float idleTime   = 1.0f;

        public AnimatorControllers  animControllers;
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

        #region Properties

        public float IdleTime
        {
            get { return idleTime; }
            set { idleTime = value; }
        }

        #endregion

        #region Monobehavior

        protected override void Awake()
        {
            base.Awake();
            _animator       = GetComponent<Animator>();
            _audioSource    = GetComponent<AudioSource>();
            _health         = GetComponent<Health>();
            _lootManager    = GetComponent<LootManager>();
            //_animator.runtimeAnimatorController = animControllers.GetRandomController();
        }

        // Use this for initialization
        protected override void Start()
        {
            base.Start();
            gameManager =  Store.Get<GameManager>(Store.GameManager);
            if (m_Target == null)
            {
                if(gameManager.Player) {
                    m_Target = gameManager.Player;
                } else {
                    m_Target = GameObject.FindWithTag("Player");
                }
            }
            if(m_Target)
            {
                transform.LookAt(m_Target.transform.position);
                m_TargetHandler = m_Target.GetComponent<PlayerHandler>();
            }
            ChangeState(state);
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            gameManager = null;
        }

        #endregion

        #region Dispatcher Methods
        public virtual void OnHit(Dispatcher dispatcher, float damage, Vector3 force, RaycastHit hit, Vector3 origin, Quaternion rot, Vector3 direction)
        {
            Debug.Log("[OnHit] damage:" + damage);
            if( _health.IsAlive )
            {
                _health.ApplyDamage(damage);
                HitEffect(hit, origin, rot, direction);
                if (!_health.IsAlive && state != States.dead)
                {
                    Debug.Log("SetTrigger/Dead");
                    this.HandleDead();
                    PlaySFX(state);
                } else
                {
                    _animator.SetTrigger("Hit");
                }
            }
        }

        //public virtual void TakeDamage(float damage)
        //{
        //    throw new System.NotImplementedException();
        //}

        #endregion

        public void ChangeToAttack(bool repeat=false)
        {
            _animator.SetFloat("AttackBlend", Random.Range(0, 2));
            if( repeat )
            {
                _animator.Play("attack", -1, 0f);
            } else
            {
                _animator.SetTrigger("Attack");
            }
        }

        public void ChangeState(States state)
        {
            Debug.Log("[ZombieHandler] ChangeState ");
            //switch (state)
            //{
            //    case States.arise:
            //        //_animator.SetTrigger("Arise");
            //        _animator.SetFloat("AriseBlend", Random.Range(0, 2));
            //        break;
            //    case States.idle:
            //        _animator.SetTrigger("Idle");
            //        break;
            //    case States.walk:
            //        _animator.SetTrigger("Walk");
            //        _animator.SetFloat("WalkBlend", Random.Range(0f, 1f));
            //        break;
            //    case States.run:
            //        _animator.SetTrigger("Run");
            //        break;
            //}
        }

        public void Attack()
        {
            Debug.Log("[ZombieHandler] Attack ");
            //m_TargetCharacterHandler?.TakeDamage(10);
            PlaySFX(States.attack);
            if (m_TargetHandler != null && m_TargetHandler.IsAlive())
            {
                float distanceFromTarget = GetActualDistanceFromTarget();
                float tolerance = Mathf.Abs(distanceFromTarget - AttackDistance);
                //Debug.Log("Attack" + " dis: " + distanceFromTarget + " / tolerance: " + tolerance);
                if (distanceFromTarget <= AttackDistance || tolerance < attackTolerance)
                {
                    m_TargetHandler.GetType().InvokeMember("TakeDamage", BindingFlags.InvokeMethod, null, m_TargetHandler, new object [] { transform, demage, true, true});
                }
            }
        }

        public bool CheckAttack()
        {
            // Debug.Log("CheckAttack" + " m_TargetCharacterHandler: " + m_TargetHandler + " /  m_TargetCharacterHandler.IsAlive(): " + m_TargetHandler.IsAlive());
            if (m_TargetHandler != null && m_TargetHandler.IsAlive())
            {
                float distanceFromTarget = GetActualDistanceFromTarget();
                Vector3 direction = m_TargetHandler.GetTransform().position - this.transform.position;
                float angle = Vector3.Angle(direction, this.transform.forward);
                //Debug.Log("Zombie" + " dis: " + distanceFromTarget + " / angle: " + angle);
                if (distanceFromTarget <= AttackDistance && angle <= 60f)
                {
                    //Debug.Log("CheckAttack true" + " dis: " + distanceFromTarget + " / angle: " + angle);
                    return true;
                }
                //Debug.Log("CheckAttack false/" + " dis: " + distanceFromTarget + " / angle: " + angle);
            }
            return false;
        }

        public bool SetDestination()
        {
            // todo: in case target died
            if (m_TargetHandler != null)
            {
                float distanceFromTarget = GetActualDistanceFromTarget();
                if (distanceFromTarget <= AttackDistance)
                {
                    return false;
                }
                else
                {
                    transform.LookAt(m_TargetHandler.GetTransform().position);
                    transform.eulerAngles = new Vector3(0, transform.eulerAngles.y, 0);
                    //transform.localPosition = new Vector3(gameObject.transform.localPosition.x,
                    // m_Target.transform.localPosition.y - 0.9f,
                    //gameObject.transform.localPosition.z);
                    //GameInfoScreen.SetInfo("Des", "dis: " + transform.eulerAngles);                    
                }

            }

            return true;
        }
        protected void HandleDead()
        {
            Debug.Log("[hit] HandleDead");
            state = States.dead;
            Destroy(transform.root.gameObject, 5f);
            _lootManager.OnLoot();
        }

        protected virtual void HitEffect(RaycastHit hit, Vector3 origin, Quaternion rot, Vector3 direction)
        {
            BloodEffect(hit, origin, rot, direction);
        }

        protected virtual void BloodEffect(RaycastHit hit, Vector3 origin, Quaternion rot, Vector3 direction)
        {
            Debug.Log("[BloodEffect]");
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
            Debug.Log("[PlaySFX] soundState " + soundState);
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
            if (!_health.IsAlive && state == States.dead)
            {
                return true;
            }
            return false;
        }


        protected float GetActualDistanceFromTarget()
        {
            return GetDistanceFrom(m_Target.transform.position, this.transform.position);
        }

        protected float GetDistanceFrom(Vector3 src, Vector3 dist)
        {
            return Vector3.Distance(src, dist);
        }
    }
}
