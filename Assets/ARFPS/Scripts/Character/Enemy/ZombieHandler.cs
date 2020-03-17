using System.Collections;
using UnityEngine;
using Random = UnityEngine.Random;
using SkinnedDecals;
using com.ootii.Messages;
using DeadWave;
using Ungamed.Dismember;
using ARZombieShooter;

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
            //Animator animator = GetComponent<Animator>();
            //animator.runtimeAnimatorController = GameManager.GameConfig.ZombieAnimators.GetRandomController();
        }
        #endregion

        // Pool을 이용할 경우 초기화를 여기서 해주어야 한다.
        public override void Initialize()
        {
            base.Initialize();
            _deathHandled = false;
            _health.Fill(false);
            if (_dismanager) {
                _dismanager.Reset();
            }
            _stateMachine.ResetState(AIStateType.Idle);
        }

        public override void Uninitialize(bool self)
        {
            // Pool을 사용하면 OnDestroy가 호출되지 않는다
            base.Uninitialize(self);
            if (_stateMachine) {
                _stateMachine.Disable();
            }
        }

        public override void Reset()
        {
            base.Reset();
            if (_stateMachine) {
                _stateMachine.ResetState(AIStateType.Idle);
            }
        }

        #region Dispatcher Methods
        public void OnExplosion(Dispatcher dispatcher, float damage, Vector3 force,
                                Transform hitBodyPart, Transform hitParent,
                                Vector3 point, Vector3 hitNormal, Vector3 origin,
                                Quaternion rot, Vector3 direction, Rigidbody rigidbody)
        {
            //Debug.Log("[hit] [OnHit] damage: " + damage + ", health: " + _health.Value + ", dispatcher: " + dispatcher);
            if (!_health.IsAlive && _deathHandled ) {
                return;
            }

            HitEffect(hitBodyPart, hitParent, point, hitNormal, origin, rot, direction);

            if (_stateMachine) {
                _stateMachine.TakeDamage(point, force, (int)damage, rigidbody, this);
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

        public void OnHit(Dispatcher dispatcher, float damage, Vector3 force, RaycastHit hit, Vector3 origin, Quaternion rot, Vector3 direction)
        {
            //Debug.Log("[hit] [OnHit] damage: " + damage + ", tag:" + hit.transform.tag + ", " + hit.collider.tag + ", health: " + _health.Value);
            if (!_health.IsAlive && _deathHandled) { 
                return;
            }

            if (_stateMachine) {
                _stateMachine.TakeDamage(hit.point, force, (int)damage, hit.rigidbody, this);
            } else {
                _health.ApplyDamage(damage);
            }
            // dismembering 때문에 TakeDage가 먼저 
            if (hit.rigidbody.CompareTag("Head")) {
                HandleHeadShot(hit, origin, direction);
            } else {
                HitEffect(hit.transform, hit.transform.parent, hit.point, hit.normal, origin, rot, direction);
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

            GenericDismembering limbScript = hit.transform.GetComponent<GenericDismembering>();
            if (limbScript) {
                limbScript.LH_Damage(damageAmount, canDismember);
            } else
            {
                if (_sds)
                {
                    _sds.CreateDecal(skinnedDecal[Random.Range(0, skinnedDecal.Length)], origin, direction, hit.normal);
                    //Debug.Log("hit: " + hit.transform.tag);
                }
            }
        }

        // 3가지 효과:  Blood Splitter / Decal / Dismembering 
        protected override void HitEffect(Transform hitBodyPart, Transform hitParent, Vector3 hitPoint, Vector3 hitNormal, Vector3 origin, Quaternion rot, Vector3 direction) {
            //Debug.Log("hit.transform.tag: " + hit.transform.tag);
            //PlaySFX(States.hit); // Hit sound는 animator에서 처리
            bool onlyBody = false;
            GenericDismembering limbScript = hitBodyPart.GetComponent<GenericDismembering>();
            if (limbScript) {
                limbScript.LH_Damage(damageAmount, canDismember);
                onlyBody = true;
            }
            if (hitEffect != null && hitEffect.Length > 0)
            {
                BloodEffect(hitBodyPart, hitParent, hitPoint, hitNormal, origin, rot, direction, onlyBody);
            }
        }

        protected override void BloodEffect(Transform hitBodyPart, Transform hitParent, Vector3 hitPoint, Vector3 hitNormal, Vector3 origin, Quaternion rot, Vector3 direction, bool onlyBody) {
            //Debug.Log("[BloodEffect] hit.transform.tag: " + hit.transform.tag);
            GameObject prefab = null;
            if (hitBodyPart.CompareTag("Body"))
            {
                prefab = hitEffect[2];
            }
            else if( !onlyBody )
            {
                if (hitBodyPart.tag.ToLower().Contains("arm"))
                {
                    prefab = hitEffect[0];
                } else
                {
                    prefab = hitEffect[1];
                }
            }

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
                Destroy(effect, 1.0f);

                if (_sds)
                {
                    //Debug.Log("_sds: " + _sds);
                    _sds.CreateDecal(skinnedDecal[Random.Range(0, skinnedDecal.Length)], origin, direction, hitNormal);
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

