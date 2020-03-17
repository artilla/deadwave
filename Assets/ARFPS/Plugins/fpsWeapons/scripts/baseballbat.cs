using UnityEngine;
using System.Collections;

namespace ARFPS
{

	public class baseballbat : WeaponHandler
	{
		public Vector3          normalposition;
		public float            speed = 2f;

		public AudioSource      myAudioSource;
		public AudioSource      fireAudioSource;
		public AudioClip[]      fireSounds;
		public AudioClip        readySound;
		public AnimationClip[]  fireAnimsA;

		public float            normalFOV = 65f;
		public float            weaponnormalFOV = 32f;

		public float            fireAnimSpeed = 1.1f;
		public float            inaccuracy = 0.02f;

		public AnimationClip    readyAnim;
		public AnimationClip    hideAnim;

		public Vector3          retractPos;

		private bool            retract = false;
		private bool            canfire = true;
		public Transform        rayfirer;
		public Transform        grenadethrower;
		public float            runXrotation = 20f;
		public float            runYrotation = 0f;
		public Vector3          runposition = Vector3.zero;

		private Vector3         wantedrotation;
		public Camera           weaponcamera;
		public Transform        player;
		raycastfire             weaponfirer;
		PlayerInventory         inventory;
		GrenadeThrower          _grenadeThrower;

		void Awake()
		{
			weaponfirer = rayfirer.GetComponent<raycastfire>();
			inventory = player.GetComponent<PlayerInventory>();
			myanimation = GetComponent<Animation>();
			if (grenadethrower) {
				_grenadeThrower = grenadethrower.GetComponent<GrenadeThrower>();
			}
		}

		//void Start()
		//{
		//	myanimation.Stop();
		//	onstart();
		//}

		void Update()
		{
			if (Time.timeScale == 0) {
				return;
			}

			float step = speed * Time.deltaTime;

			//float newField = Mathf.Lerp(Camera.main.fieldOfView, normalFOV, Time.deltaTime * 2);
			//float newfieldweapon = Mathf.Lerp(weaponcamera.fieldOfView, weaponnormalFOV, Time.deltaTime * 2);
			//Camera.main.fieldOfView = newField;
			//weaponcamera.fieldOfView = newfieldweapon;

			if (retract)
			{
				canfire = false;
				transform.localPosition = Vector3.MoveTowards(transform.localPosition, retractPos, 5 * Time.deltaTime);
			}
			//else if (playercontrol.running)
			//{
			//	canfire = true;
			//	transform.localPosition = Vector3.MoveTowards(transform.localPosition, runposition, step);
			//	wantedrotation = new Vector3(runXrotation, runYrotation, 0f);

			//}
			else
			{
				canfire = true;
				wantedrotation = Vector3.zero;
				transform.localPosition = Vector3.MoveTowards(transform.localPosition, normalposition, step);
			}

			transform.localRotation =
				Quaternion.Lerp(transform.localRotation, Quaternion.Euler(wantedrotation), step * 3f);

			if (Input.GetButton("Grenade") && !myanimation.isPlaying && inventory.grenade > 0)
			{
				if (Time.timeSinceLevelLoad > (inventory.lastGrenade + 1))
				{
					inventory.lastGrenade = Time.timeSinceLevelLoad;
					StartCoroutine(setThrowGrenade());
					inventory.ModifyGrenade(-1);
				}
			}

			if (Input.GetButton("Fire1") && canfire || Input.GetAxis("Fire1") > 0.1 && canfire)
			{
 				fire();
			}
		}

		void onstart()
		{
			//Debug.Log("[weapon] [onstart] activeSelf: " + gameObject.name + ", " +  gameObject.activeSelf);
			m_Ammo.m_Value = -1; // inventory.GetWeaponAmmo(m_WeaponID.Id);

			myAudioSource.Stop();
			fireAudioSource.Stop();
			retract = false;

			myanimation.Stop();
			if (weaponfirer == null) weaponfirer = rayfirer.GetComponent<raycastfire>();
			weaponfirer.inaccuracy = inaccuracy;
			weaponfirer.damage = damage;
			weaponfirer.range = range;
			weaponfirer.force = force;
			weaponfirer.projectilecount = 1;

			//if (inventory == null)
			//{
			//	inventory = player.GetComponent<weaponselector>();
			//	//Init the Current Weapon with ammo value
			//	inventory.InitCurrentWeaponAmmo(-1);
			//}

			//inventory.showAIM(false);

			myAudioSource.clip = readySound;
			myAudioSource.loop = false;
			//myAudioSource.volume = 1;
			myAudioSource.Play();

            myanimation.Play(readyAnim.name);
            canfire = true;

			m_Ammo.Update();
			m_CurrentAmmo.Update();
		}

		void fire()
		{
			//Debug.Log("[weapon] [fire] activeSelf: " + gameObject.name + ", " + gameObject.activeSelf);
			if (!myanimation.isPlaying)
			{
				fireAudioSource.clip = fireSounds[Random.Range(0, fireSounds.Length)];
				fireAudioSource.pitch = 0.98f + 0.1f * Random.value;
				fireAudioSource.Play();
				myanimation.clip = fireAnimsA[Random.Range(0, fireAnimsA.Length)];
				myanimation.Play();
				StartCoroutine(firedelayed(0.3f));
			}
		}

		void doNormal()
		{
			retract = false;
			onstart();
		}

		IEnumerator firedelayed(float waitTime)
		{
			yield return new WaitForSeconds(waitTime);
			weaponfirer.fireMelee(Owner);
		}

		IEnumerator setThrowGrenade()
		{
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

			grenadethrower.gameObject.SetActive(false);
		}

		protected override void TakeOut()
		{
			onstart();
		}

		protected override IEnumerator TakeIn()
		{
			myanimation.Play(hideAnim.name);
			yield return new WaitForSeconds(myanimation[hideAnim.name].length);
		}
	}
}

