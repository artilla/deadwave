using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;

namespace ARFPS
{
    public class KillCam : MonoBehaviour
    {
        [SerializeField] private Camera     fpsCamera;
        [SerializeField] private Camera     weaponCamera;
        [SerializeField] private Transform  killCamera;
        [SerializeField] private float      radius;
        [SerializeField] private float      minDistance;
        [SerializeField] private GameObject bodyModel;
        [SerializeField] private GameObject fpsModel;
        [SerializeField] private Transform  lookAt;

        public Transform Camera { get { return killCamera; } set { killCamera = value; } }

        public float Radius { get { return radius; } set { radius = value; } }

        public GameObject BodyModel { get { return bodyModel; } set { bodyModel = value; } }

        public float attackForce = 2.75f;

        public UnityAction OnComplete;

        private Vector3 _origin;

        float authoredFov, deathTime;
        Vector3 deathForward, weaponEye;
        bool showingDeath, weaponFitted;

        void Awake()
        {
            if (weaponCamera)
            {
                weaponEye = weaponCamera.transform.localPosition;
                FitWeaponCamera(DeadWave.PortraitLayout.Active, Screen.width, Screen.height);
            }
            if (!fpsCamera) return;
            authoredFov = fpsCamera.fieldOfView;
            FitCombatCamera();
        }

        void FitCombatCamera()
        {
            // Widen only the virtual combat layer. Leave the AR feed and center ray alone.
            float fov = authoredFov;
            if (DeadWave.PortraitLayout.Active && Screen.width > 0)
            {
                float aspect = (float)Screen.width / Screen.height;
                float vertical = UnityEngine.Camera.HorizontalToVerticalFieldOfView(51f, aspect);
                fov = Mathf.Max(fov, Mathf.Min(95f, vertical));
            }
            if (!Mathf.Approximately(fpsCamera.fieldOfView, fov)) fpsCamera.fieldOfView = fov;
        }

        // Weapon scripts ease weaponCamera.fieldOfView toward their own landscape value every frame.
        // Keep that value theirs and override only the projection, after they have run.
        void FitWeaponCamera(bool portrait, float width, float height)
        {
            if (!portrait || width <= 0)
            {
                if (!weaponFitted) return;
                weaponFitted = false;
                weaponCamera.ResetProjectionMatrix();
                weaponCamera.transform.localPosition = weaponEye;
                return;
            }
            weaponFitted = true;
            // The authored angle now spans the narrow side, so a weapon keeps its landscape size on screen.
            float aspect = width / height;
            float vertical = UnityEngine.Camera.HorizontalToVerticalFieldOfView(weaponCamera.fieldOfView, aspect);
            weaponCamera.projectionMatrix = Matrix4x4.Perspective(vertical, aspect,
                weaponCamera.nearClipPlane, weaponCamera.farClipPlane);
            // Tall screens see below the authored frame. Raise the eye until the open sleeve ends stay
            // under the bottom edge (the shotgun arm needs the most). Barrels still point at the reticle.
            float lift = .1f * Mathf.Max(0, height / width - 1.6f);
            weaponCamera.transform.localPosition = weaponEye + Vector3.up * lift;
        }

        void LateUpdate()
        {
            if (weaponCamera) FitWeaponCamera(DeadWave.PortraitLayout.Active, Screen.width, Screen.height);
            if (!fpsCamera) return;
            FitCombatCamera();
            if (showingDeath) FrameFall();
        }

        void FrameFall()
        {
            float elapsed = Time.time - deathTime;
            float fall = Mathf.SmoothStep(0, 1, elapsed / 1.5f);
            float pullback = Mathf.SmoothStep(0, 1, elapsed / 3f);
            var focus = bodyModel.transform.position + Vector3.up * Mathf.Lerp(.95f, .35f, fall);
            // Leave space for the legs as the body falls across a narrow screen.
            float distance = DeadWave.PortraitLayout.Active
                ? 2.55f + 1.05f * pullback
                : 1.65f + .55f * pullback;
            var eye = focus - deathForward * distance + Vector3.up * (1.3f + 1.7f * pullback);
            killCamera.SetPositionAndRotation(eye, Quaternion.LookRotation(focus - eye));
        }

        public void StartKillCam()
        {
            _StartKillCam();
            StartCoroutine(CoUpdateKillCam());
        }

        public void StartDeadBody()
        {
            fpsCamera.enabled = false;
            weaponCamera.enabled = false;
            _origin = bodyModel.transform.position;
            bodyModel.SetActive(true);
            // This is a third-person shot. A tracked phone pose would overwrite it before render.
            var tracking = killCamera.GetComponent<UnityEngine.SpatialTracking.TrackedPoseDriver>();
            if (tracking) tracking.enabled = false;
            deathForward = Vector3.ProjectOnPlane(fpsCamera.transform.forward, Vector3.up).normalized;
            if (deathForward.sqrMagnitude < .01f) deathForward = Vector3.forward;
            deathTime = Time.time;
            showingDeath = true;
            killCamera.gameObject.SetActive(true);
            FrameFall();
        }

        public void ResetDeadBody()
        {
            killCamera.gameObject.SetActive(false);
            bodyModel.SetActive(false);
            if (showingDeath) bodyModel.transform.position = _origin;
            showingDeath = false;
            fpsCamera.enabled = true;
            weaponCamera.enabled = true;
        }

        IEnumerator CoUpdateKillCam()
        {
            // This will wait 1 second like Invoke could do, remove this if you don't need it
            //yield return new WaitForSeconds(1);
            float timePassed = 0;
            while (timePassed < 3f)
            {
                // Code to go left here
                timePassed += Time.deltaTime;
                UpdateKillCam();
                yield return null;
            }
            OnComplete?.Invoke();
        }

        /// <summary>
        /// Start handling Kill Camera
        /// </summary>
        public virtual void _StartKillCam()
        {
            Debug.Log("KillCam/StartKillCam");
            DisableComponents();
            EnableComponents();
            bodyModel.GetComponent<Animator>().enabled = true;
            //bodyModel.GetComponent<Animator>().SetTrigger("Dead");
            fpsModel.SetActive(false);
            //Collider[] collider = Physics.OverlapSphere(killCamera.position, radius);
            //for (int i = 0; i < collider.Length; i++)
            //{
            //    if (killCamera.root != collider[i].transform && (Vector3.Distance(killCamera.position, collider[i].transform.position) > minDistance))
            //    {
            //        Vector3 dir = killCamera.position - collider[i].transform.position;
            //        killCamera.position = Vector3.MoveTowards(killCamera.position, (killCamera.position + dir * 2), 5 * Time.deltaTime);
            //    }
            //}
            //Quaternion targetRotation = Quaternion.LookRotation(lookAt.position - killCamera.position);
            //killCamera.rotation = Quaternion.Slerp(killCamera.rotation, targetRotation, 2 * Time.deltaTime);
            //Collider[] collider = Physics.OverlapSphere(killCamera.position, radius);
            //for (int i = 0; i < collider.Length; i++)
            //{
            //    if (killCamera.root != collider[i].transform && (Vector3.Distance(killCamera.position, collider[i].transform.position) > minDistance))
            //    {
            //        Vector3 dir = killCamera.position - collider[i].transform.position;
            //        killCamera.position = Vector3.MoveTowards(killCamera.position, (killCamera.position + dir * 5), 5 * Time.deltaTime);
            //    }
            //}
            //Quaternion targetRotation = Quaternion.LookRotation(lookAt.position - killCamera.position);
            //killCamera.rotation = Quaternion.Slerp(killCamera.rotation, targetRotation, 2 * Time.deltaTime);
        }

        public virtual void UpdateKillCam()
        {
            //Debug.Log("UpdateKillCam");
            ARFPS.LevelManager.SyncBeforeQuery();
            Collider[] collider = Physics.OverlapSphere(killCamera.position, radius);
            for (int i = 0; i < collider.Length; i++)
            {
                if (killCamera.root != collider[i].transform && (Vector3.Distance(killCamera.position, collider[i].transform.position) > minDistance))
                {
                    Vector3 dir = killCamera.position - collider[i].transform.position;
                    killCamera.position = Vector3.MoveTowards(killCamera.position, (killCamera.position + dir * 5), 5 * Time.deltaTime);
                }
            }
            Quaternion targetRotation = Quaternion.LookRotation(lookAt.position - killCamera.position);
            killCamera.rotation = Quaternion.Slerp(killCamera.rotation, targetRotation, 2 * Time.deltaTime);
        }
        /// <summary>
        /// Reset components on deflaut settigns
        /// </summary>
        public virtual void Reset()
        {
            Debug.Log("KillCam/Reset");
            killCamera.gameObject.SetActive(false);
            //SetKinematic(true);
            bodyModel.GetComponent<Animator>().enabled = true;
            bodyModel.SetActive(false);
            fpsModel.SetActive(true);
            //GameManager.instance.Player.GetComponent<CharacterController>().enabled = true;
            //GameManager.instance.FPSCamera.gameObject.SetActive(true);
            // PlayerHealth에서 StartKillCam()을 부르기 전에 호출 수미상관이 안 맞음 
            //GameManager.instance.PlayerControllPause(false);
        }

        /// <summary>
        /// Disable Interfering Components
        /// </summary>
        public virtual void DisableComponents()
        {
            //GameManager.instance.Player.GetComponent<CharacterController>().enabled = false;
            //GameManager.instance.FPSCamera.gameObject.SetActive(false);
            bodyModel.GetComponent<Animator>().enabled = false;
            //SetKinematic(false);
        }

        /// <summary>
        /// Enable Required Components
        /// </summary>
        public virtual void EnableComponents()
        {
            killCamera.gameObject.SetActive(true);
            bodyModel.SetActive(true);
        }

        /// <summary>
        /// Enable/Disable Kinematic on Player bones
        /// </summary>
        /// <param name="active"></param>
        private void SetKinematic(bool active)
        {
            Rigidbody[] rigidbody = bodyModel.GetComponentsInChildren<Rigidbody>();
            for (int i = 0; i < rigidbody.Length; i++)
            {
                rigidbody[i].isKinematic = active;
            }
        }
    }
}