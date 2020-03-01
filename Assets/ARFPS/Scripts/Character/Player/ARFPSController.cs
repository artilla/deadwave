using UnityEngine;
using Input = ARFPS.Input;
using ARZombieShooter;

namespace ARFPS
{

    [RequireComponent(typeof(AudioSource))]
    public class ARFPSController : MonoBehaviour
    {
        //[SerializeField] private bool m_UseFovKick;
        //[SerializeField] private FOVKick m_FovKick = new FOVKick();
        [SerializeField] private MouseLook              m_MouseLook;
        [SerializeField] private bool                   m_UseHeadBob;
        [SerializeField] private CurveControlledBob     m_HeadBob = new CurveControlledBob();
        [SerializeField] private LerpControlledBob      m_JumpBob = new LerpControlledBob();
        [SerializeField] private float                  m_StepInterval;
        [SerializeField] private AudioClip[]            m_FootstepSounds;    // an array of footstep sounds that will be randomly selected from.

        private Camera      m_Camera;
        private Vector3     m_Move;
        private float       m_YRotation;
        private Vector3     m_OriginalCameraPosition;
        private float       m_StepCycle;
        private float       m_NextStep;
        private bool        m_Jumping;
        private AudioSource m_AudioSource;

        float               m_CapsuleHeight;
        Vector3             m_CapsuleCenter;
        CapsuleCollider     m_Capsule;
        const float         k_Half = 0.5f;
        bool                m_Crouching;

        private bool        isPaused = false;
        IGameManager        gameManager;
        private bool        isAR;
        private bool        useMobileInput;

        public bool IsPaused
        {
            get { return isPaused; }
        }

        //public float XSensitivity = 2f;
        //public float YSensitivity = 2f;
        //public bool clampVerticalRotation = true;
        //public float MinimumX = -90F;
        //public float MaximumX = 90F;
        //public bool smooth;
        //public float smoothTime = 5f;
        //public bool lockCursor = true;
        private void Awake()
        {
            isAR = Store.Get<bool>("IsAR");
            useMobileInput = Store.Get<bool>("UseMobileInput");
            // Debug.Log("isAR: " + isAR + ", useMobieInput: " + useMobieInput);
            // MobileInput.InputImpl.UseMobileInput = useMobieInput;
        }

        // Use this for initialization
        private void Start()
        {
            m_Camera = Camera.main;
            m_OriginalCameraPosition = m_Camera.transform.localPosition;
            //m_FovKick.Setup(m_Camera);
            //m_HeadBob.Setup(m_Camera, m_StepInterval);
            m_StepCycle = 0f;
            m_NextStep = m_StepCycle / 2f;
            m_Jumping = false;
            m_AudioSource = GetComponent<AudioSource>();

            //m_Capsule = GetComponent<CapsuleCollider>();
            //m_CapsuleHeight = m_Capsule.height;
            //m_CapsuleCenter = m_Capsule.center;

            m_MouseLook.Init(transform, m_Camera.transform);
            m_MouseLook.SetCursorLock(!useMobileInput);
        }


        private void Update()
        {
            if( !isPaused )
            {
                RotateView();
            }
        }


        // Fixed update is called in sync with physics
        private void FixedUpdate()
        {
            if (!useMobileInput)
            {
                float speed;
                Vector2 delta;
                GetInput(out delta, out speed);

                Move(delta, speed);

                //ProgressStepCycle(speed);
            }
            //UpdateCameraPosition(speed);

            //UpdateCursorLock();
        }

        private void Move(Vector2 delta, float speed)
        {
            transform.Translate(delta.x * speed * Time.fixedDeltaTime, 0f, delta.y * speed * Time.fixedDeltaTime);
        }

        private void ProgressStepCycle(float speed)
        {
            if (!(m_StepCycle > m_NextStep))
            {
                return;
            }

            m_NextStep = m_StepCycle + m_StepInterval;

            PlayFootStepAudio();
        }


        private void PlayFootStepAudio()
        {
            // pick & play a random footstep sound from the array,
            // excluding sound at index 0
            int n = Random.Range(1, m_FootstepSounds.Length);
            m_AudioSource.clip = m_FootstepSounds[n];
            m_AudioSource.PlayOneShot(m_AudioSource.clip);
            // move picked sound to index 0 so it's not picked next time
            m_FootstepSounds[n] = m_FootstepSounds[0];
            m_FootstepSounds[0] = m_AudioSource.clip;
        }


        private void UpdateCameraPosition(float speed)
        {
            Vector3 newCameraPosition;
            if (!m_UseHeadBob)
            {
                return;
            }
            m_Camera.transform.localPosition = m_HeadBob.DoHeadBob(speed);
            newCameraPosition = m_Camera.transform.localPosition;
            newCameraPosition.y = m_Camera.transform.localPosition.y - m_JumpBob.Offset();

            m_Camera.transform.localPosition = newCameraPosition;
        }


        private void GetInput(out Vector2 delta, out float speed)
        {
            // Read input
            //float horizontal = CrossPlatformInputManager.GetAxis("Horizontal");
            //float vertical = CrossPlatformInputManager.GetAxis("Vertical");
            float horizontal = Input.GetAxis("Horizontal");
            float vertical = Input.GetAxis("Vertical");
            delta = new Vector2(horizontal, vertical);
            // set the desired speed to be walking or running
            speed = 5; // m_IsWalking ? m_WalkSpeed : m_RunSpeed;
        }


        private void RotateView()
        {
            if( isAR ) {
                // Camara의 TrackedPoseDriver에서 처리
            } else {
                // call UpdateCursorLock() internally
                //m_MouseLook.LookRotationByInput(transform, m_Camera.transform);
                m_MouseLook.LookRotation(transform, m_Camera.transform);                     
            }
        }

        public void SetPause(bool flag)
        {
            this.isPaused = flag;
            if( !flag && !useMobileInput)
            {
                m_MouseLook.SetCursorLock(!flag);
            }
        }

        //private void OnControllerColliderHit(ControllerColliderHit hit)
        //{
        //    Rigidbody body = hit.collider.attachedRigidbody;
        //    //dont move the rigidbody if the character is on top of it
        //    if (m_CollisionFlags == CollisionFlags.Below)
        //    {
        //        return;
        //    }

        //    if (body == null || body.isKinematic)
        //    {
        //        return;
        //    }
        //    body.AddForceAtPosition(m_CharacterController.velocity * 0.1f, hit.point, ForceMode.Impulse);
        //}
    }


}
