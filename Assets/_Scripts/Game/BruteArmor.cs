using System.Collections.Generic;
using UnityEngine;

namespace DeadWave
{
    // Visuals only. All hit tests still go through the original body and head colliders.
    internal sealed class BruteArmor : MonoBehaviour
    {
        readonly GameObject[] plates = new GameObject[3];
        readonly Mesh[] meshes = new Mesh[3];
        Transform vest, hips, neck, left, right;
        Material paint;
        MeshRenderer firstPlate;
        bool revealed;

        // Keep the direction marker when the target leaves the screen after its first appearance.
        internal bool HasRendered => revealed || (revealed = isActiveAndEnabled && firstPlate &&
            firstPlate.enabled && firstPlate.gameObject.activeInHierarchy && firstPlate.isVisible);

        internal void Show(int count)
        {
            if (count == 0) revealed = false;
            if (!vest && count > 0) Build();
            if (!vest) return;
            enabled = count > 0;
            if (enabled) LateUpdate();
            for (int i = 0; i < plates.Length; i++) plates[i].SetActive(i < count);
        }

        void Build()
        {
            var shader = Resources.Load<Shader>("DeadWaveFinish");
            if (!shader) return;
            var animator = GetComponentInChildren<Animator>(true);
            if (animator && animator.isHuman)
            {
                hips = animator.GetBoneTransform(HumanBodyBones.Hips);
                neck = animator.GetBoneTransform(HumanBodyBones.Neck);
                left = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
                right = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
            }
            paint = new Material(shader);
            paint.SetFloat("_Plate", 1);
            var skin = GetComponentInChildren<SkinnedMeshRenderer>(true);
            vest = new GameObject("Brute vest").transform;
            vest.SetParent(transform, false);
            for (int i = 0; i < plates.Length; i++)
            {
                var plate = plates[i] = new GameObject("Armor " + (i + 1));
                plate.layer = skin ? skin.gameObject.layer : gameObject.layer;
                plate.transform.SetParent(vest, false);
                plate.transform.localPosition = new Vector3(0, (1-i)*.144f, 0);
                meshes[i] = MakePlate(i);
                plate.AddComponent<MeshFilter>().sharedMesh = meshes[i];
                var renderer = plate.AddComponent<MeshRenderer>();
                if (i == 0) firstPlate = renderer;
                renderer.sharedMaterial = paint;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        void LateUpdate()
        {
            if (!vest) return;
            if (!neck || !hips)
            {
                vest.localPosition = Vector3.up * 1.31f;
                return;
            }
            Vector3 up = neck.position - hips.position;
            Vector3 across = left && right ? right.position - left.position : transform.right;
            Vector3 forward = Vector3.Cross(across, up);
            if (forward.sqrMagnitude < .00001f) return;
            if (Vector3.Dot(forward, transform.forward) < 0) forward = -forward;
            vest.SetPositionAndRotation(hips.position + up * .62f, Quaternion.LookRotation(forward, up));
            vest.localScale = Vector3.one * Mathf.Clamp(up.magnitude / .56f, .8f, 1.35f)
                / Mathf.Max(.01f, Mathf.Abs(transform.lossyScale.y));
        }

        // The lower plates break away first. The last one carries the shoulder guards.
        static Mesh MakePlate(int index)
        {
            var vertices = new List<Vector3>();
            var colors = new List<Color32>();
            var triangles = new List<int>();
            Color32 steel = new Color32(48,62,76,255), amber = new Color32(255,111,18,255);
            Color32 trim = new Color32(255,220,133,255), dark = new Color32(22,28,36,255);

            void Panel(float x, float y, float z, float w, float h, float depth, Color32 color, float tilt = 0)
            {
                float bevel = Mathf.Min(w,h) * .18f;
                var ring = new Vector2[] {
                    new(w-bevel,h), new(-w+bevel,h), new(-w,h-bevel), new(-w,-h+bevel),
                    new(-w+bevel,-h), new(w-bevel,-h), new(w,-h+bevel), new(w,h-bevel)
                };
                Vector3 Point(int i, float dz)
                {
                    var v = ring[i % 8];
                    return new Vector3(x + v.x, y + v.y + tilt * v.x, z + dz);
                }
                void Face(Vector3 a, Vector3 b, Vector3 c)
                {
                    triangles.Add(vertices.Count);
                    triangles.Add(vertices.Count+1);
                    triangles.Add(vertices.Count+2);
                    vertices.Add(a); vertices.Add(b); vertices.Add(c);
                    colors.Add(color); colors.Add(color); colors.Add(color);
                }
                for (int i = 0; i < 8; i++)
                {
                    Vector3 a = Point(i,0), b = Point(i+1,0), c = Point(i+1,-depth), d = Point(i,-depth);
                    Face(new Vector3(x,y,z),a,b);
                    Face(new Vector3(x,y,z-depth),c,d);
                    Face(a,d,c);
                    Face(a,c,b);
                }
            }

            float width = .222f - index * .018f;
            Panel(0,0,.161f,width,.069f,.175f,dark);
            Panel(0,0,.175f,width-.011f,.059f,.020f,steel);
            for (int side = -1; side <= 1; side += 2)
            {
                Panel(side*.061f,0,.182f,.061f,.017f,.009f,amber,side*.44f);
                Panel(side*(width-.033f),0,.181f,.009f,.029f,.008f,trim);
                if (index == 0)
                {
                    Panel(side*.248f,.006f,.107f,.079f,.079f,.215f,steel,-side*.32f);
                    Panel(side*.25f,.026f,.116f,.080f,.035f,.232f,amber,-side*.32f);
                }
            }
            var mesh = new Mesh { name = "Brute plate" };
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles,0);
            mesh.RecalculateNormals();
            return mesh;
        }

        void OnDestroy()
        {
            foreach (var mesh in meshes) if (mesh) Destroy(mesh);
            if (paint) Destroy(paint);
        }
    }
}
