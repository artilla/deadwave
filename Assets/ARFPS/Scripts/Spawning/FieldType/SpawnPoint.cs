using System.Collections;
using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace ARFPS
{
    public class SpawnPoint : SpawnField
    {
        public float baseY;

        // Start is called before the first frame update
        void Start()
        {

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
            Gizmos.DrawSphere(transform.position, 0.2f);
            //Gizmos.DrawWireCube(transform.position, this.transform.localScale);
            Handles.Label(transform.position, "Spawn Point");
#endif
        }

        public override Vector3 GetPosition()
        {
            Vector3 position = new Vector3(transform.position.x, baseY + transform.position.y, transform.position.z);
            Debug.Log("[SpawnPoint] GetPosition " + position);
            return position;
        }
    }
}
