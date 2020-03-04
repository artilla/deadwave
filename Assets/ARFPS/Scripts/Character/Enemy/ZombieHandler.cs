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
        public GameObject           deadEffect;
        public GameObject           headshotEffect;
        public AudioClip            headshotClip;
        public int                  headshotScore = 5;
        
        public SkinnedDecal[]       skinnedDecal;
        private SkinnedDecalSystem  _sds;

        [Header("Can this ammotype dismember limbs")]
        public bool canDismember    = true;
        public float damageAmount   = 10f;
        [Header("How much force is given to the target")]
        public float forceAmount    = 0f;

        private AIStateMachine      _stateMachine;
        private DismemberManager    _dismanager;
        //public ExploderObject exploder = null;

        #region Monobehavior
        protected override void Awake()
        {
            //Debug.Log("[ZombieHandler] Awake");
            base.Awake();
            _stateMachine   = GetComponent<AIStateMachine>();
            _sds            = GetComponent<SkinnedDecalSystem>();
            _dismanager     = GetComponent<DismemberManager>();
        }

        // Use this for initialization
        protected override void Start()
        {
            //Debug.Log("[ZombieHandler] Start");
            base.Start();
        }
        #endregion

        #region Dispatcher Methods
        public void OnHit(Dispatcher dispatcher, float damage, Vector3 force, RaycastHit hit, Vector3 origin, Quaternion rot, Vector3 direction)
        {
            //Debug.Log("[hit] [OnHit] damage: " + damage + ", tag:" + hit.transform.tag + ", " + hit.collider.tag + ", health: " + _health.Value);
            if ( IsDead() ) { 
                return;
            }

            if (hit.rigidbody.CompareTag("Head")) {
                HandleHeadShot(hit, origin, direction);
            } else {
                HitEffect(hit, origin, rot, direction);
            }

            if (_stateMachine) {
                _stateMachine.TakeDamage(hit.point, force, (int)damage, hit.rigidbody,  this);
            } else {
                _health.ApplyDamage(damage);
            }

            if (!_health.IsAlive)
            {
                //Debug.Log("SetTrigger/Dead");
                dispatcher?.Dispatch("OnEnemyKilled", new object[] { this.type, this.score + this.headshotScore });
                HandleDead();
                PlaySFX(States.dead);
                StartCoroutine(ExplodeObject(gameObject));
            }
        }
        #endregion

        public override void Initialize()
        {
            base.Initialize();
        }

        public override void Reset()
        {
            base.Reset();
            _stateMachine.Reset(AIStateType.Idle);
        }

        public void HandleHeadShot(RaycastHit hit, Vector3 origin, Vector3 direction)
        {
            if (headshotClip != null)
            {
                //_audioSource.Stop();
                //_audioSource.clip = headshotClip;
                //_audioSource.PlayOneShot(headshotClip);
                AudioManager.instance.PlayOneShotSound("Zombies",
                                        headshotClip,
                                        transform.position,
                                        0.486f,
                                        1,
                                        128);
            }

            if (headshotEffect != null)
            {
                GameObject effect = Instantiate(headshotEffect, hit.point, new Quaternion()) as GameObject;
                effect.transform.rotation = Quaternion.LookRotation(hit.normal);
                effect.transform.parent = hit.transform.parent;
                var childs = effect.GetComponentsInChildren<Transform>();
                foreach (var child in childs)
                {
                    child.gameObject.SetActive(false);
                    child.gameObject.SetActive(true);
                }
                Destroy(effect, 0.5f);
            }

            if (_sds)
            {
                Debug.Log("_sds: " + _sds);
                _sds.CreateDecal(skinnedDecal[Random.Range(0, skinnedDecal.Length)], origin, direction, hit.normal);
                //Debug.Log("hit: " + hit.transform.tag);
            }
        }

        // 3가지 효과:  Blood Splitter / Decal / Dismembering 
        protected override void HitEffect(RaycastHit hit, Vector3 origin, Quaternion rot, Vector3 direction) {
            //Debug.Log("hit.transform.tag: " + hit.transform.tag);
            //PlaySFX(States.hit); // Hit sound는 animator에서 처리 
            BloodEffect(hit, origin, rot, direction);
            GenericDismembering limbScript = hit.transform.GetComponent<GenericDismembering>();
            if (limbScript)
            {
                limbScript.Damage(damageAmount, direction * forceAmount, canDismember);
            }
        }

        protected override void BloodEffect(RaycastHit hit, Vector3 origin, Quaternion rot, Vector3 direction) {
            //Debug.Log("[BloodEffect] hit.transform.tag: " + hit.transform.tag);
            GameObject prefab = null;
            if(hit.transform.tag.ToLower().Contains("arm"))
            {
                prefab = hitEffect[0];
            }
            else if (hit.transform.CompareTag("Body"))
            {
                prefab = hitEffect[2];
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
                Destroy(effect, 1.0f);

                if (_sds)
                {
                    Debug.Log("_sds: " + _sds);
                    _sds.CreateDecal(skinnedDecal[Random.Range(0, skinnedDecal.Length)], origin, direction, hit.normal);
                    //Debug.Log("hit: " + hit.transform.tag);
                }
            }
        }

        IEnumerator ExplodeObject(GameObject go)
        {
            yield return new WaitForSeconds(1);
            //if (ExploderSingleton.ExploderInstance != null)
            //{
            //    ExploderSingleton.ExploderInstance.ExplodeObject(go);
            //}
        }
    }

}

