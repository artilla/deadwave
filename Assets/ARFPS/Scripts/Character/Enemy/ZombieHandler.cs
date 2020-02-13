using System.Collections;
using UnityEngine;
using Random = UnityEngine.Random;
using SkinnedDecals;
using com.ootii.Messages;
using DeadWave;
using Ungamed.Dismember;

namespace ARFPS {
    public class ZombieHandler : EnemyHandler
    {
        public GameObject deadEffect;
        public GameObject headshotEffect;
        public AudioClip headshotClip;
        public int headshotScore = 5;
        
        //public ExploderObject exploder = null;

        Color current;
        float DecalSize = 1.0f;
        public Texture2D Decal;
        public SkinnedDecal[] skinnedDecal;
        private SkinnedDecalSystem _sds;

        [Header("Can this ammotype dismember limbs")]
        public bool canDismember = true;
        public float damageAmount = 10f;
        [Header("How much force is given to the target")]
        public float forceAmount = 0f;

        private AIStateMachine _stateMachine;
        private DismemberManager _dismanager;
        #region Monobehavior
        protected override void Awake()
        {
            Debug.Log("[ZombieHandler] Awake");
            base.Awake();
            _stateMachine = GetComponent<AIStateMachine>();
            _sds = GetComponent<SkinnedDecalSystem>();
            _dismanager = GetComponent<DismemberManager>();
        }

        // Use this for initialization
        protected override void Start()
        {
            Debug.Log("[ZombieHandler] Start");
            base.Start();
            current = new Color(256, 1, 1, 0.3f);
            // StartCoroutine(PlaySoundRandomly());
        }

        //protected override void Update()
        //{
        //    Debug.Log("[ZombieHandler] Update");
        //    base.Update();
        //}

        #endregion

        #region Dispatcher Methods
        public override void OnHit((Dispatcher dispatcher, float damage, Vector3 force, RaycastHit hit, Vector3 origin, Quaternion rot, Vector3 direction) o)
        {
            Debug.Log("[hit] OnHit: " + o.damage + ", tag:" + o.hit.transform.tag + ", " + o.hit.collider.tag + ", health: " + _health.Value);
            if (IsDead())
                return;
            if (_stateMachine)
            {
                _stateMachine.TakeDamage(o.hit.point, o.force, (int)o.damage, o.hit.rigidbody,  this);
            } else
            {
                _health.ApplyDamage(o.damage);
            }
            if (o.hit.collider.tag == "Head" )
            {
                if (headshotClip != null)
                {
                    //_audioSource.Stop();
                    //_audioSource.clip = headshotClip;
                    _audioSource.PlayOneShot(headshotClip);
                }

                if (headshotEffect != null)
                {
                    GameObject effect = Instantiate(headshotEffect, o.hit.point, new Quaternion()) as GameObject;
                    effect.transform.rotation = Quaternion.LookRotation(o.hit.normal);
                    effect.transform.parent = o.hit.transform.parent;
                    var childs = effect.GetComponentsInChildren<Transform>();
                    foreach (var child in childs)
                    {
                        child.gameObject.SetActive(false);
                        child.gameObject.SetActive(true);
                    }
                    //Destroy(effect, 0.5f);
                }
                //_health.ApplyDamage(_health.Value);
                //o.dispatcher.Dispatch("OnEnemyKilled", (object)(this.type, this.score + this.headshotScore));
                //this.HandleDead();
            } else
            {
                HitEffect(o.hit, o.origin, o.rot, o.direction);
            }

            if (!_health.IsAlive && state != States.dead)
            {
                Debug.Log("SetTrigger/Dead");
                o.dispatcher?.Dispatch("OnEnemyKilled", (object)(this.type, this.score + this.headshotScore));
                HandleDead();
                //state = States.dead;
                //_animator.SetTrigger("Dead");
                //Destroy(gameObject, 3f);

                PlaySFX(state);
                //_animator.SetTrigger("Idle");
                //BloodEffect(deadEffect, hit);
                StartCoroutine(ExplodeObject(gameObject));
                //if( ExploderSingleton.ExploderInstance)
                //{
                //    ExploderSingleton.ExploderInstance.ExplodeObject(gameObject);
                //}
            }
        }
        #endregion

        IEnumerator ExplodeObject(GameObject go) {
            yield return new WaitForSeconds(1);
            //if (ExploderSingleton.ExploderInstance != null)
            //{
            //    ExploderSingleton.ExploderInstance.ExplodeObject(go);
            //}
        }

        IEnumerator PlaySoundRandomly()
        {
            bool canPlay = true;
            while (canPlay && _health.IsAlive)
            {
                yield return new WaitForSeconds(Random.Range(5f, 10f));
                Debug.Log("PlaySoundRandomly: !!!!! " + _health.IsAlive);
                if (gameObject != null && gameObject.activeSelf && _health.IsAlive)
                {
                    if (!_audioSource.isPlaying && !_animator.GetCurrentAnimatorStateInfo(0).IsName("attack"))
                    {
                        PlaySFX(States.walk);
                    }
                }
                else
                {
                    canPlay = false;
                }

            }
        }

        private float lastHitAnimationTime = 0f;
        private float HitAnimationTimeGap = 0.5f;

        protected override void HitEffect(RaycastHit hit, Vector3 origin, Quaternion rot, Vector3 direction) {
            Debug.Log("hit.transform.tag: " + hit.transform.tag);
            //PlaySFX(States.hit);
            BloodEffect(hit, origin, rot, direction);
            //if ((Time.time - lastHitAnimationTime) >= HitAnimationTimeGap)
            //{
            //    Debug.Log("Set Hit");

            //    if (hit.transform.tag == "Body")
            //    {
            //        _animator.SetTrigger("HitBody");
            //    } else if (hit.transform.tag == "Head")
            //    {
            //        _animator.SetTrigger("HitHead");
            //    } else
            //    {
            //        _animator.SetTrigger("Hit");
            //    }
            //    lastHitAnimationTime = Time.time;
            //} else
            //{
            //    {
            //        _animator.SetTrigger("Hit2");
            //    }
            //    //lastHitAnimationTime = Time.time;
            //}
            GenericDismembering limbScript = hit.transform.GetComponent<GenericDismembering>();
            if (limbScript)
            {
                limbScript.Damage(damageAmount, direction * forceAmount, canDismember);
            }
        }

        protected override void BloodEffect(RaycastHit hit, Vector3 origin, Quaternion rot, Vector3 direction) {
            Debug.Log("[BloodEffect] hit.transform.tag: " + hit.transform.tag);
            GameObject prefab = null;
            if(hit.transform.tag.ToLower().Contains("arm"))
            {
                Debug.Log("no effect !!!!!");
            }
            else if (hit.transform.CompareTag("Body"))
            {
                prefab = hitEffect[0];
            }
            else
            {
                prefab = hitEffect[1];
            }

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


                Debug.Log("_sds: " + _sds);
                if (_sds)
                {
                    _sds.CreateDecal(skinnedDecal[Random.Range(0, skinnedDecal.Length)], origin, direction, hit.normal);
                    //Debug.Log("hit: " + hit.transform.tag);
                }
            }
        }

        public override void Initialize()
        {

        }
    }

}

