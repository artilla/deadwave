using UnityEngine;

namespace DeadWave
{
    // The portrait has its own lights, while the actor at the barricade also follows the AR scene.
    internal static class ZedSurface
    {
        internal static void Configure(Material material, string key)
        {
            bool face = key == "Expression";
            bool atlas = key == "Weave";
            material.SetFloat("_FaceAtlas",face ? 1 : 0);
            material.SetFloat("_ClothAtlas",atlas ? 1 : 0);
            if(face || atlas)
            {
                var relief = Resources.Load<Texture2D>("LastSelfie/" + key + "Relief");
                material.SetTexture("_Relief", relief);
                material.SetFloat("_Depth",face ? .38f : .54f);
            }
            material.SetFloat("_Polish",key switch {
                "Glass" => .72f, "Nickel" => .48f, "Paint" => .24f, "Flash" => .55f,
                "Expression" => .095f, _ => .032f
            });
        }

        internal static void UseCampLighting(Material material) => material.SetFloat("_InCamp",1);
    }
}
