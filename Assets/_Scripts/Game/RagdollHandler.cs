using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class RagdollHandler : MonoBehaviour
{
	[SerializeField]
	Rigidbody _ragdollRigid;

	// Start is called before the first frame update
	void Start()
    {
        EnableRigids(false);
        ResolveMainColliders(true);
    }

	private void ResolveMainColliders(bool offCollision)
	{
		var mainCollider = GetComponent<Collider>();
		if (mainCollider == null)
			return;

		var colliders = _ragdollRigid.transform.GetComponentsInChildren<Collider>();
		for (int i = 0; i < colliders.Length; i++)
		{
			var collider = colliders[i];
			if (collider == mainCollider)
				continue;

			Physics.IgnoreCollision(mainCollider, collider, offCollision);
			collider.isTrigger = !offCollision;
		}

	}

	private void EnableRigids(bool enable)
	{
		var rigids = _ragdollRigid.GetComponentsInChildren<Rigidbody>();

		for (int i = 0; i < rigids.Length; i++)
		{
			var rigid = rigids[i];
			if (rigid.transform == transform)
				continue;

			rigid.isKinematic = !enable;
			rigid.detectCollisions = true;
		}

	}
}
