using System.Collections.Generic;
using UnityEngine;

namespace DeadWave
{
    internal sealed class WeaponFinish : MonoBehaviour
    {
        readonly Dictionary<Material, Material> finishes = new();
        int current;

        internal static void Apply(GameObject model, int tier)
        {
            if (!model || tier < 2) return;
            if (!model.TryGetComponent<WeaponFinish>(out var finish))
            {
                var shader = Resources.Load<Shader>("DeadWaveFinish");
                if (!shader) return;
                finish = model.AddComponent<WeaponFinish>();
                finish.Bind(shader);
            }
            if (finish.current == tier) return;
            finish.current = tier;
            Color32 color = tier == 3 ? new Color32(255,185,46,255) : new Color32(42,121,248,255);
            foreach (var material in finish.finishes.Values) material.SetColor("_MetalColor",color);
        }

        // The FPS prefabs also contain hands, muzzle flashes and sights. Only coat the gun.
        void Bind(Shader shader)
        {
            foreach (var renderer in GetComponentsInChildren<Renderer>(true))
            {
                if (!(renderer is MeshRenderer || renderer is SkinnedMeshRenderer)) continue;
                var slots = renderer.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < slots.Length; i++)
                {
                    var source = slots[i];
                    if (!source || renderer.name == "shell" || renderer.name.StartsWith("bullet")) continue;
                    switch (source.name.Replace(" (Instance)", ""))
                    {
                        case "pistolD": case "pistol2D": case "pistol3C":
                        case "shotgun2D": case "scarColor": case "bfg_color":
                        case "Stencil_PistolD": case "pistol3": case "Mat": case "scar":
                            break;
                        default: continue;
                    }
                    if (!finishes.TryGetValue(source, out var coating))
                    {
                        coating = new Material(shader) {
                            mainTexture = source.mainTexture,
                            mainTextureScale = source.mainTextureScale,
                            mainTextureOffset = source.mainTextureOffset
                        };
                        finishes.Add(source,coating);
                    }
                    slots[i] = coating;
                    changed = true;
                }
                if (changed) renderer.sharedMaterials = slots;
            }
        }

        void OnDestroy()
        {
            foreach (var material in finishes.Values) if (material) Destroy(material);
        }
    }
}
