using UnityEngine;

namespace ARFPS

{
    public class FixRenDec : MonoBehaviour
    {
        public static bool Fixed;

        private void OnApplicationPause()
        {
            if (FixRenDec.Fixed)
                return;
            Renderer[] objectsOfType = Object.FindObjectsOfType(typeof(Renderer)) as Renderer[];
            for (int index1 = 0; index1 < objectsOfType.Length; ++index1)
            {
                bool flag = false;
                for (int index2 = 0; index2 < objectsOfType[index1].sharedMaterials.Length; ++index2)
                {
                    if ((bool)((Object)objectsOfType[index1].sharedMaterials[index2].mainTexture) && objectsOfType[index1].sharedMaterials[index2].mainTexture.name.Equals("TotalRen") && !flag)
                    {
                        UVPaint.FIX(objectsOfType[index1]);
                        flag = true;
                    }
                }
            }
            FixRenDec.Fixed = true;
        }

        private void OnApplicationFocus()
        {
            if (FixRenDec.Fixed)
                return;
            Renderer[] objectsOfType = Object.FindObjectsOfType(typeof(Renderer)) as Renderer[];
            for (int index1 = 0; index1 < objectsOfType.Length; ++index1)
            {
                bool flag = false;
                for (int index2 = 0; index2 < objectsOfType[index1].sharedMaterials.Length; ++index2)
                {
                    if ((bool)((Object)objectsOfType[index1].sharedMaterials[index2].mainTexture) && objectsOfType[index1].sharedMaterials[index2].mainTexture.name.Equals("TotalRen") && !flag)
                    {
                        UVPaint.FIX(objectsOfType[index1]);
                        flag = true;
                    }
                }
            }
            FixRenDec.Fixed = true;
        }
    }
}
