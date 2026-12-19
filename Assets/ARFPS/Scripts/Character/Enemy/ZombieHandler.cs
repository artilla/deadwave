using System.Collections.Generic;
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
        internal int Plates { get; private set; }
        BruteArmor armor;
        internal bool ArmorReady => Plates == 0 || (armor && armor.HasRendered);
        internal bool HeadDetached => _dismanager && _dismanager.HeadDetached;
        internal bool CanMakeContact(bool mouth) => !_deathHandled && _health && _health.IsAlive && (!mouth || !HeadDetached);
        internal void EquipArmor()
        {
            if (!armor) armor = gameObject.AddComponent<BruteArmor>();
            SetPlates(3);
        }

        void SetPlates(int count)
        {
            Plates = count;
            if (armor) armor.Show(count);
        }
        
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
            SetPlates(0);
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
            SetPlates(0);
            if (_sds) _sds.Clear();
            if (_stateMachine) {
                _stateMachine.Disable();
            }
            base.Uninitialize(self);
        }

        public override void Reset()
        {
            base.Reset();
            if (_stateMachine) {
                _stateMachine.ResetState(AIStateType.Idle);
            }
        }

        #region Dispatcher Methods
        void CreditKill(Dispatcher shooter, bool head)
        {
            int points = score + (head ? headshotScore : 0);
            if (shooter is PlayerHandler player)
                player.CreditKill(this, points, head);
            else
                shooter?.Dispatch("OnEnemyKilled", new object[] { type, points });
        }

        // A direct head hit bypasses the plates. Blasts strip them without
        // turning a grenade kill into a precision kill.
        internal bool AbsorbHit(bool bypass, bool explosion = false)
        {
            if (Plates == 0) return false;
            int before = Plates;
            SetPlates(bypass ? 0 : Plates - 1);
            if (Plates == 0)
                PlayMetrics.Event(!bypass ? "armor_broken" : explosion ? "armor_blast" : "armor_headshot", before);
            return !bypass;
        }

        public void OnExplosion(Dispatcher dispatcher, float damage, Vector3 force,
                                Transform hitBodyPart, Transform hitParent,
                                Vector3 point, Vector3 hitNormal, Vector3 origin,
                                Quaternion rot, Vector3 direction, Rigidbody rigidbody)
        {
            //Debug.Log("[hit] [OnHit] damage: " + damage + ", health: " + _health.Value + ", dispatcher: " + dispatcher);
            if (!_health.IsAlive && _deathHandled ) {
                return;
            }

            if (damage > 0)
            {
                DeadWave.PlayMetrics.FirstHit();
                AbsorbHit(true, explosion: true);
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
                CreditKill(dispatcher, false);
                HandleDead();
                PlaySFX(States.dead);
            }
        }

        public void OnHit(Dispatcher dispatcher, float damage, Vector3 force, RaycastHit hit, Vector3 origin, Quaternion rot, Vector3 direction)
        {
            //Debug.Log("[hit] [OnHit] damage: " + damage + ", tag:" + hit.transform.tag + ", " + hit.collider.tag + ", health: " + _health.Value);
            if (!_health.IsAlive && _deathHandled) { 
                return;
            }

            bool head = !HeadDetached && hit.rigidbody && hit.rigidbody.CompareTag("Head");
            if (damage > 0)
            {
                DeadWave.PlayMetrics.FirstHit();
                if (AbsorbHit(head))
                {
                    if (sfx && sfx.Hit != null && sfx.Hit.Length > 0) PlaySFX(States.hit);
                    return;
                }
            }
            // Use the actual limb result. Only a lethal detachment consumes all remaining HP.
            var body = hit.rigidbody;
            if (head && damage > 0 && HandleHeadShot(hit, origin, direction))
                damage = Mathf.Max(damage, _health.Value);

            if (_stateMachine) {
                _stateMachine.TakeDamage(hit.point, force, (int)damage, body, this);
            } else {
                _health.ApplyDamage(damage);
            }
            if (!head) {
                HitEffect(hit.transform, hit.transform.parent, hit.point, hit.normal, origin, rot, direction);
            }

            if (!_health.IsAlive)
            {
                //Debug.Log("SetTrigger/Dead");
                CreditKill(dispatcher, head);
                HandleDead();
                PlaySFX(States.dead);
            }
        }
        #endregion

        bool HandleHeadShot(RaycastHit hit, Vector3 origin, Vector3 direction)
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
                PlayBurst(headshotEffect, hit.transform.parent, hit.point, hit.normal, 0.5f);
            }

            GenericDismembering limbScript = hit.transform.GetComponent<GenericDismembering>();
            if (limbScript && _dismanager && limbScript.mesh)
            {
                limbScript.manager = _dismanager;
                limbScript.LH_Damage(damageAmount, canDismember);
                return HeadDetached && limbScript.dieOnDismember;
            }
            if (_sds && skinnedDecal != null && skinnedDecal.Length > 0)
                _sds.CreateDecal(skinnedDecal[Random.Range(0, skinnedDecal.Length)], origin, direction, hit.normal);
            return false;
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
                PlayBurst(prefab, hitParent, hitPoint, hitNormal, 1f);

                if (_sds)
                {
                    //Debug.Log("_sds: " + _sds);
                    _sds.CreateDecal(skinnedDecal[Random.Range(0, skinnedDecal.Length)], origin, direction, hitNormal);
                }
            }
        }

        // Keep bursts local to the pooled zombie so unloading a scene releases them too.
        private sealed class Burst
        {
            public GameObject prefab;
            public GameObject instance;
            public float expires;
            public float lastUsed;
        }

        private const int MaxCachedBursts = 6;
        private readonly List<Burst> _bursts = new List<Burst>();
        private int _activeBursts;

        private void PlayBurst(GameObject prefab, Transform parent, Vector3 position, Vector3 normal, float duration)
        {
            Burst slot = null;
            Burst spare = null;
            foreach (var burst in _bursts)
            {
                if (burst.expires > 0f) continue;
                if (burst.instance && burst.prefab == prefab)
                {
                    slot = burst;
                    break;
                }
                if (!burst.instance) slot = burst;
                else if (spare == null || burst.lastUsed < spare.lastUsed) spare = burst;
            }

            // On a full cache miss, preserve the only copy of each effect when possible.
            if (slot == null && _bursts.Count >= MaxCachedBursts && spare != null)
            {
                slot = OldestIdleDuplicate() ?? spare;
                if (Application.isPlaying) Destroy(slot.instance);
                else DestroyImmediate(slot.instance);
                slot.instance = null;
            }

            var rotation = Quaternion.LookRotation(normal);
            if (slot == null)
            {
                // Never cut off a previous impact during a burst of hits.
                if (_bursts.Count >= MaxCachedBursts)
                {
                    var extra = Instantiate(prefab, position, rotation);
                    extra.transform.SetParent(parent, true);
                    Destroy(extra, duration);
                    return;
                }
                slot = new Burst();
                _bursts.Add(slot);
            }

            if (!slot.instance)
            {
                slot.prefab = prefab;
                slot.instance = Instantiate(prefab, position, rotation);
            }

            var tr = slot.instance.transform;
            tr.SetParent(null, false);
            tr.localScale = prefab.transform.localScale;
            tr.SetPositionAndRotation(position, rotation);
            tr.SetParent(parent, true);
            // All four configured particle prefabs use Play On Awake.
            slot.instance.SetActive(true);
            slot.lastUsed = Time.time;
            slot.expires = slot.lastUsed + duration;
            _activeBursts++;
        }

        private Burst OldestIdleDuplicate()
        {
            Burst oldest = null;
            foreach (var candidate in _bursts)
            {
                if (candidate.expires > 0f || !candidate.instance) continue;
                if (oldest != null && candidate.lastUsed >= oldest.lastUsed) continue;
                foreach (var other in _bursts)
                {
                    if (other == candidate || !other.instance || other.prefab != candidate.prefab) continue;
                    oldest = candidate;
                    break;
                }
            }
            return oldest;
        }

        private void LateUpdate()
        {
            if (_activeBursts == 0) return;
            float now = Time.time;
            foreach (var burst in _bursts)
                if (burst.expires > 0f && now >= burst.expires) Recycle(burst);
        }

        private void OnDisable()
        {
            foreach (var burst in _bursts)
                if (burst.expires > 0f) Recycle(burst);
        }

        private void Recycle(Burst burst)
        {
            burst.expires = 0f;
            _activeBursts--;
            if (!burst.instance) return;
            burst.instance.SetActive(false);
            if (isActiveAndEnabled) burst.instance.transform.SetParent(transform, false);
        }
    }
}
