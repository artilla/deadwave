using UnityEngine;
using System.Collections;
using Input = ARFPS.Input;
using LHGame.Core;

namespace ARFPS
{
    public class minigun : WeaponHandler
    {

        public Vector3          normalposition;
        public Vector3          aimposition;
        public Vector3          retractPos;

        public float            aimFOV = 45f;
        public float            normalFOV = 65f;
        public float            weaponnormalFOV = 32f;
        public float            weaponaimFOV = 20f;
        public float            speed = 1f;

        public AudioSource      myAudioSource;

        public AudioSource      fireAudioSource;
        public AudioSource      servoAudioSource;
        public AudioClip        emptySound;
        public AudioClip        fireSound;

        public AudioClip        servosound;
        public AudioClip        readySound;
        public AudioClip        reloadSound;

        public Transform        barrels;
        public Vector3          barrelrotatedirection;

        private float           barrelsrotatespeed = 0f;
        private float           wantedspeed = 0f;
        private float           wantedpitch = 0f;
        private float           pitchspeed;

        public int              ammoToReload = 20;

        public int              projectilecount = 1;
        public float            inaccuracy = 0.02f;
        public float            spreadNormal = 0.08f;
        public float            spreadAim = 0.02f;
        public float            smoothdamping = 2f;
        public float            recoil = 5f;


        public AnimationClip    fireAnim;
        public float            fireAnimSpeed = 1.1f;

        public AnimationClip    reloadAnim;
        public AnimationClip    readyAnim;

        public AnimationClip    hideAnim;
        public GameObject       shell;

        public Transform        shellPos;

        public float            shellejectdelay = 0;
        //public int ammo = 200;
        //public int currentammo = 20;
        //public EventValue m_Ammo = new EventValue("Ammo", 200);
        //public EventValue m_CurrentAmmo = new EventValue("CurrentAmmo", 20);
        //public int clipSize = 20;

        public Transform        muzzle;
        public Transform        muzzlesmoke;

        private float           nextshot;
        public float            shotinterval = 0.2f;
        public Camera           weaponcamera;
        public Transform        recoilCamera;

        private float           nextField;
        private float           weaponnextfield;
        public float            runXrotation = 20f;
        public float            runYrotation = 0f;
        public Vector3          runposition = Vector3.zero;

        private Vector3         wantedrotation;
        private bool            canaim = true;

        private bool            canfire = false;
        private bool            canfire2 = true;
        private bool            canreload = true;
        private bool            retract = false;
        private bool            isreloading = false;
        public Transform        grenadethrower;
        public Transform        meleeweapon;
        public Transform        rayfirer;
        public Transform        player;

        raycastfire             weaponfirer;
        PlayerInventory         inventory;
        camerarotate            cameracontroller;
        GrenadeThrower          _grenadeThrower;

        void Awake()
        {
            weaponfirer = rayfirer.GetComponent<raycastfire>();
            inventory = player.GetComponent<PlayerInventory>();
            myanimation = GetComponent<Animation>();
            cameracontroller = recoilCamera.GetComponent<camerarotate>();
            if (grenadethrower) {
                _grenadeThrower = grenadethrower.GetComponent<GrenadeThrower>();
            }
        }
   
        void Update()
        {
            if (Time.timeScale == 0)
            {
                return;
            }

            //Debug.Log("playercontrol.running: " + playercontrol.running);
            if (Input.GetButton("Reload"))
            {
                //Debug.Log("RELOAD");
                if (m_CurrentAmmo.m_Value != ClipSize && m_Ammo.m_Value > 0)
                {
                    reload();
                }
            }

            float step = speed * Time.deltaTime;

            // float newField = Mathf.Lerp(Camera.main.fieldOfView, nextField, Time.deltaTime * 2);
            // Camera.main.fieldOfView = newField;
            float newfieldweapon = Mathf.Lerp(weaponcamera.fieldOfView, weaponnextfield, Time.deltaTime * 2);
            weaponcamera.fieldOfView = newfieldweapon;
            
            wantedspeed = Mathf.Lerp(wantedspeed, barrelsrotatespeed, Time.deltaTime * 2f);
            wantedpitch = Mathf.Lerp(wantedpitch, pitchspeed, Time.deltaTime * 2f);
            servoAudioSource.pitch = wantedpitch;
            barrels.Rotate(barrelrotatedirection * Time.deltaTime * wantedspeed);
            //inventory.currentammo = currentammo;
            if (Input.GetButton("Grenade") && !myanimation.isPlaying && inventory.grenade > 0)
            {
                if (Time.timeSinceLevelLoad > (inventory.lastGrenade + 1))
                {
                    inventory.lastGrenade = Time.timeSinceLevelLoad;
                    StartCoroutine(setThrowGrenade());
                    inventory.ModifyGrenade(-1);
                }
            }
            if (Input.GetButton("Melee") && !myanimation.isPlaying && canfire2)
            {
                StartCoroutine(setMelee());
            }
            if (retract)
            {
                canfire = false;
                canaim = false;
                transform.localPosition = Vector3.MoveTowards(transform.localPosition, retractPos, step * 2f);
                weaponnextfield = weaponnormalFOV;
                nextField = normalFOV;
            }
            //else if (playercontrol.running)
            //{
            //  canfire = false;
            //  transform.localPosition = Vector3.MoveTowards(transform.localPosition,runposition, step);
            //  wantedrotation = new Vector3(runXrotation,runYrotation,0f);
            //  weaponnextfield = weaponnormalFOV;
            //  nextField = normalFOV;
            //  pitchspeed = 0.3f;
            //  barrelsrotatespeed =0f;
            //}
            else
            {
                wantedrotation = new Vector3(-9f, 0f, 0f);
                if ((Input.GetButton("Aim") || Input.GetAxis("Aim") > 0.1) && canaim) // !playercontrol.running)
                {
                    inaccuracy = spreadAim;
                    barrelsrotatespeed = 600f;
                    pitchspeed = 1.0f;
                    transform.localPosition = Vector3.MoveTowards(transform.localPosition, aimposition, step);
                    weaponnextfield = weaponaimFOV;
                    nextField = aimFOV;
                    recoil = 1f;
                }
                else
                {

                    inaccuracy = spreadNormal;
                    barrelsrotatespeed = 0f;
                    pitchspeed = 0.3f;
                    transform.localPosition = Vector3.MoveTowards(transform.localPosition, normalposition, step);
                    weaponnextfield = weaponnormalFOV;
                    nextField = normalFOV;
                    recoil = 5f;
                }

            }

            transform.localRotation = Quaternion.Lerp(transform.localRotation, Quaternion.Euler(wantedrotation), step * 3f);
            if (wantedspeed >= 0.35f)
            {
                if (!servoAudioSource.isPlaying)
                {

                    servoAudioSource.clip = servosound;
                    servoAudioSource.loop = true;
                    servoAudioSource.Play();
                }
                if (wantedspeed >= 500f)
                {
                    canfire = true;
                }
                else
                {
                    canfire = false;
                }
            }
            else
            {
                servoAudioSource.Stop();
            }

            canfire = true;
            if ( ((int)m_CurrentAmmo.m_Value) == 0.0 || m_CurrentAmmo.m_Value <= 0)
            {
                if (m_Ammo.m_Value <= 0)
                {
                    canfire = false;
                    canreload = false;
                    if ((Input.GetButton("Fire1") || Input.GetAxis("Fire1") > 0.1) && !myAudioSource.isPlaying)
                    {
                        myAudioSource.PlayOneShot(emptySound);
                    }
                    else
                    {
                        canreload = true;
                    }
                }
                else
                {
                    reload();
                }
            }

            if (!isreloading && canfire)
            {
                //inventory.showAIM(true);
                if ((Input.GetButton("Fire1"))) // || Input.GetAxis ("Fire1")>0.1)  )
                {
                    fire();
                }
            } else {
                //inventory.showAIM(false);
            }
        }

        protected override void TakeOut()
        {
            onstart();
        }

        protected override IEnumerator TakeIn()
        {
            //myanimation[hideAnim.name].speed = 1.5f;
            myanimation.Play(hideAnim.name);
            yield return new WaitForSeconds(myanimation[hideAnim.name].length * myanimation[hideAnim.name].normalizedTime);
        }

        void onstart()
        {
            //Debug.Log("[onstart]");
            m_Ammo.m_Value = inventory.GetWeaponAmmo(m_WeaponID.RefId);
            if (m_CurrentAmmo.m_Value == 0)
            {
                m_CurrentAmmo.Set(0 + (Mathf.Clamp(ClipSize, ClipSize, m_Ammo.m_Value)));
                m_Ammo -= Mathf.Clamp(ClipSize, ClipSize, m_Ammo.m_Value);

                inventory.UpdateCurrentWeaponAmmo(m_Ammo.m_Value);
            }

            nextField = normalFOV;
            weaponnextfield = weaponnormalFOV;
            myanimation.Stop();
            myAudioSource.Stop();
            fireAudioSource.Stop();

            if (weaponfirer == null) weaponfirer = rayfirer.GetComponent<raycastfire>();
            weaponfirer.inaccuracy = inaccuracy;
            weaponfirer.damage = damage;
            weaponfirer.range = range;
            weaponfirer.force = force;
            weaponfirer.projectilecount = projectilecount;

            //if(inventory==null){ 
            //  inventory = player.GetComponent<weaponselector>();
            //  //Init the Current Weapon with ammo value
            //  inventory.InitCurrentWeaponAmmo(ammo);
            //}
            //inventory.showAIM(false);

            myanimation.Stop();
            if (isreloading) {
                reload();
            } else {
                myAudioSource.clip = readySound;
                myAudioSource.loop = false;
                myAudioSource.volume = 1;
                myAudioSource.Play();

                myanimation.Play(readyAnim.name);
                canaim = true;
            }

            m_Ammo.Update();
            m_CurrentAmmo.Update();
        }

        void fire()
        {
            if (!myanimation.isPlaying)
            {
                float randomZ = Random.Range(-0.05f, -0.01f);
                //float randomY = Random.Range (-0.1f,0.1f);
                transform.localPosition = new Vector3(transform.localPosition.x, transform.localPosition.y, transform.localPosition.z + randomZ);
                cameracontroller.dorecoil(recoil);
                StartCoroutine(flashthemuzzle());
                // weaponfirer.currentmuzzle = muzzle;
                TriggerHeavyImpact();

                weaponfirer.fire(this.Owner);
                if (this.Owner) {
                    Owner.Dispatch("OnFire", new object[] { soundRadius });
                }

                fireAudioSource.clip = fireSound;
                fireAudioSource.pitch = 0.9f + 0.1f * Random.value;
                fireAudioSource.Play();
                myanimation[fireAnim.name].speed = fireAnimSpeed;
                myanimation.Play(fireAnim.name);
                m_CurrentAmmo -= 1;
                StartCoroutine(ejectshell(shellejectdelay));

                if (m_CurrentAmmo.m_Value <= 0) {
                    reload();
                }
            }
        }

        void reload()
        {
            if (!myanimation.isPlaying && canreload && !isreloading)
            {
                StartCoroutine(setreload(myanimation[reloadAnim.name].length));

                myanimation.Play(reloadAnim.name);

                myAudioSource.clip = reloadSound;
                myAudioSource.loop = false;
                myAudioSource.volume = 1;
                myAudioSource.Play();
            }
        }
        
        void doNormal()
        {
            onstart();
        }

        IEnumerator ejectshell(float waitTime)
        {
            yield return new WaitForSeconds(waitTime);
            GameObject shellInstance;
            shellInstance = Instantiate(shell, shellPos.transform.position, shellPos.transform.rotation) as GameObject;
            yield return null;
            shellInstance.GetComponent<Rigidbody>().AddRelativeForce(60, 70, 0);
            shellInstance.GetComponent<Rigidbody>().AddRelativeTorque(500, 20, 800);
            shellInstance.transform.localRotation = transform.localRotation * Quaternion.Euler(0, Random.Range(-90f, 90f), 0);

        }

        IEnumerator setreload(float waitTime)
        {
            //playercontrol.canclimb = false;
            //inventory.canswitch = false;
            int oldammo = (int)m_CurrentAmmo.m_Value;
            isreloading = true;

            canaim = false;
            yield return new WaitForSeconds(waitTime * .5f);
            m_CurrentAmmo.Set(0 + (Mathf.Clamp(ClipSize, ClipSize - oldammo, m_Ammo.m_Value)));
            m_Ammo -= Mathf.Clamp(ClipSize, ClipSize, m_Ammo.m_Value);

            //inventory.UpdateCurrentWeaponAmmo(ammo);
            yield return new WaitForSeconds(waitTime * .5f);
            isreloading = false;
            canaim = true;
            //inventory.canswitch = true;
            //playercontrol.canclimb = true;

        }

        IEnumerator flashthemuzzle()
        {
            ParticleSystem smoke = muzzlesmoke.GetComponent<ParticleSystem>();
            smoke.Emit(1);
            muzzle.transform.localEulerAngles = new Vector3(0f, 0f, Random.Range(0f, 360f));
            muzzle.gameObject.SetActive(true);
            yield return new WaitForSeconds(0.05f);
            muzzle.gameObject.SetActive(false);
        }

        IEnumerator setThrowGrenade()
        {
            canfire2 = false;
            retract = true;
            grenadethrower.gameObject.SetActive(true);
            if (_grenadeThrower) {
                _grenadeThrower.ThrowStuff(this.Owner);
            } else {
                grenadethrower.gameObject.BroadcastMessage("ThrowStuff");
            }
            Animation throwerAnimation = grenadethrower.GetComponent<Animation>();

            yield return new WaitForSeconds(throwerAnimation.clip.length);
            retract = false;
            canaim = true;
            canfire2 = true;
            grenadethrower.gameObject.SetActive(false);
        }

        void pickAmmo(int inventoryAmmo)
        {
            m_Ammo.m_Value = inventoryAmmo;
        }

        IEnumerator setMelee()
        {
            if (!meleeweapon.gameObject.activeInHierarchy)
            {
                retract = true;
                canfire2 = false;
                meleeweapon.gameObject.SetActive(true);
                meleeweapon.gameObject.BroadcastMessage("melee");
                Animation meleeAnimation = meleeweapon.GetComponent<Animation>();
                yield return new WaitForSeconds(meleeAnimation.clip.length);
                retract = false;
                canaim = true;
                canfire2 = true;
                meleeweapon.gameObject.SetActive(false);
            }
        }

    }
}

