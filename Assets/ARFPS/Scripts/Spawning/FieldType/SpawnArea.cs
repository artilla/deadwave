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

        private void Awake()
        {
            Debug.Log("[SpawnArea] Awake name: " + gameObject.name);
        }
        // Start is called before the first frame update
        void Start()
        {
            Debug.Log("[SpawnArea] Start name: " + gameObject.name);
        }

        // Update is called once per frame
        void Update()
        {

        }

        //    /// <summary>
        //    /// Called by Unity to render spawn links.
        //    /// </summary>
        //    protected virtual void OnDrawGizmos()
        //    {
        //        // Get the spawn info
        //        SpawnInfo info = getSpawnInfo();

        //#if UNITY_EDITOR
        //        // Force recalualte the cache spawn info
        //        info = new SpawnInfo(this, transform);
        //#endif

        //        // Find the center point
        //        Vector3 center = info.SpawnLocation + new Vector3(0, spawnRadius, 0);

        //#if UNITY_EDITOR
        //        // Use green for the spawn area
        //        Gizmos.color = colliderColour;
        //#endif
        //        // Draw 3d sphere
        //        Gizmos.DrawWireSphere(center, spawnRadius);

        //        // Draw the facing direction arrow
        //#if UNITY_EDITOR
        //        Gizmos.color = directionColour;
        //#endif
        //    Gizmos.DrawRay(center, transform.forward * 2);
        //}

        void OnDrawGizmos()
        {
#if UNITY_EDITOR
            Gizmos.color = Color.yellow;
            //Gizmos.DrawSphere(transform.position, 0.2f);
            Gizmos.DrawWireCube(transform.position, new Vector3(width, 0, height));
            Handles.Label(transform.position, "Spawner");
#endif
        }

        public override Vector3 GetPosition()
        {
            //Vector3 position = new Vector3(Random.Range(-spawnRadius/2, spawnRadius/2), 0, Random.Range(-spawnRadius, spawnRadius));
            //Vector3 result = transform.position + new Vector3(Random.Range(-spawnRadius/2, spawnRadius/2), 0, Random.Range(-spawnRadius/2, spawnRadius/2));
            Vector3 result = transform.position + new Vector3(Random.Range(-width / 2, width / 2), 0, Random.Range(-height / 2, height / 2));
            Debug.Log("[SpawnArea] GetPosition position: " + transform.position  + ", result: " + result);
            return result;
        }
    }
}
