using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public interface IHittable
{
    // raycast damage
    void OnHit(Dispatcher dispatcher, float damage, RaycastHit hit, Vector3 origin, Quaternion rot, Vector3 direction);
}

public interface IDamageHandler : IHittable
{
    // directly damage
    void TakeDamage(float damage);
    void TakeReward(float damage);
    Transform GetTransform();
    bool IsAlive();
}
