using System.Collections;
using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace ARFPS
{
    public class SpawnArea : SpawnField
    {
        public float width = 1;
        public float height = 1;

        void OnDrawGizmos()
        {
#if UNITY_EDITOR
            Gizmos.color = Color.yellow;
            //Gizmos.DrawSphere(transform.position, 0.2f);
            //var rotationMatrix4 = Matrix4x4.TRS(transform.position, transform.rotation, transform.lossyScale);
            //Gizmos.matrix = rotationMatrix;
            Gizmos.DrawWireCube(transform.position, new Vector3(width, 0, height));
            Handles.Label(transform.position, "Spawner");
#endif
        }

        public override Vector3 GetPosition()
        {
            //Vector3 position = new Vector3(Random.Range(-spawnRadius/2, spawnRadius/2), 0, Random.Range(-spawnRadius, spawnRadius));
            //Vector3 result = transform.position + new Vector3(Random.Range(-spawnRadius/2, spawnRadius/2), 0, Random.Range(-spawnRadius/2, spawnRadius/2));
            Vector3 result = transform.position + new Vector3(Random.Range(-width / 2, width / 2), transform.position.y, Random.Range(-height / 2, height / 2));
            //Debug.Log("[SpawnArea] GetPosition position: " + transform.position + ", result: " + result);
            return result;
        }
    }
}
