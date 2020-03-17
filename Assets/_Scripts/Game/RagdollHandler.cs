using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class RagdollHandler : MonoBehaviour
{
	[SerializeField] Rigidbody _ragdollRigid;
	[SerializeField] LayerMask _layerMask;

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
			if (IsInLayerMask(collider.gameObject.layer, _layerMask))
			{
				//Debug.Log("collider.gameObject.layer: " + collider.gameObject.layer + ", name: " + collider.name);
                Physics.IgnoreCollision(mainCollider, collider, offCollision);
                collider.isTrigger = !offCollision; // false 시에 ragdoll에서 중력 작용에 오류 발생할 수 있음(?)
            }
		}

	}

	public static bool IsInLayerMask(int layer, LayerMask layermask)
	{
		return layermask == (layermask | (1 << layer));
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
