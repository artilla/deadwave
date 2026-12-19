using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace DeadWave
{
    // Only render when selecting or dragging. Keep the preview scene away from AR content.
    internal sealed class ArmoryPreview : MonoBehaviour, IDragHandler
    {
        Camera view;
        Transform stage, pivot;
        Vector3 extent;
        RenderTexture target;
        float yaw, pitch;

        public void Show(GameObject prefab, int tier)
        {
            const int layer = 30;
            stage = new GameObject("Inspection stage").transform;
            stage.position = new Vector3(0, -2000, 0);
            pivot = new GameObject("Turntable").transform;
            pivot.SetParent(stage, false);
            var model = Instantiate(prefab, pivot, false);
            WeaponFinish.Apply(model, tier);
            if (model.TryGetComponent<RotateAxisObj>(out var spin)) spin.enabled = false;
            var meshes = model.GetComponentsInChildren<Renderer>();
            if (meshes.Length == 0) return;
            var bounds = meshes[0].bounds;
            foreach (var mesh in meshes)
            {
                mesh.gameObject.layer = layer;
                bounds.Encapsulate(mesh.bounds);
            }
            model.transform.position += pivot.position - bounds.center;
            pivot.localScale = Vector3.one / bounds.size.magnitude;

            extent = bounds.extents / bounds.size.magnitude;
            var cameraObject = new GameObject("Inspection camera");
            cameraObject.transform.SetParent(stage, false);
            cameraObject.transform.localPosition = Vector3.back * 2;
            view = cameraObject.AddComponent<Camera>();
            view.enabled = false;
            view.cullingMask = 1 << layer;
            view.orthographic = true;
            view.farClipPlane = 4;
            view.clearFlags = CameraClearFlags.SolidColor;
            view.backgroundColor = Color.clear;
            view.allowHDR = false;
            target = new RenderTexture(1024, 1024, 24, RenderTextureFormat.ARGB32);
            view.targetTexture = target;
            LightAt(new Vector3(-.35f,.7f,-.85f), new Color(1,.92f,.81f), 2.6f);
            LightAt(new Vector3(.65f,.22f,.65f), new Color(1,.72f,.45f), 2);
            var image = MenuTypography.Paint(MenuTypography.RectAt(transform,"Weapon",MenuTypography.Middle,0,0,820,820),target,Color.white);
            image.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(4,-9);
            yaw = bounds.size.z > bounds.size.x * .55f ? -28 : -9;
            pitch = 5;
            Draw();

            void LightAt(Vector3 pos, Color color, float power)
            {
                var lightObject = new GameObject("Inspection light");
                lightObject.transform.SetParent(stage, false);
                lightObject.transform.localPosition = pos;
                var lamp = lightObject.AddComponent<Light>();
                lamp.cullingMask = 1 << layer;
                lamp.range = 3;
                lamp.color = color;
                lamp.intensity = power;
            }
        }

        public void OnDrag(PointerEventData e)
        {
            if (!view) return;
            float degrees = 280f / Screen.width;
            yaw -= e.delta.x * degrees;
            pitch = Mathf.Clamp(pitch + e.delta.y * degrees, -85, 85);
            Draw();
        }

        void Draw()
        {
            pivot.localRotation = Quaternion.Euler(pitch,yaw,-9);
            // Fit rotated geometry, including the two separate pistol grips.
            var q = pivot.localRotation;
            var up = Quaternion.Inverse(q) * Vector3.up;
            float height = Mathf.Abs(up.x)*extent.x + Mathf.Abs(up.y)*extent.y + Mathf.Abs(up.z)*extent.z;
            view.orthographicSize = Mathf.Max(.515f, height * 2.32f);
            view.Render();
        }

        void OnDisable()
        {
            if (stage) stage.gameObject.SetActive(false);
        }

        void OnDestroy()
        {
            if (stage) Destroy(stage.gameObject);
            if (view) view.targetTexture = null;
            if (target) { target.Release(); Destroy(target); }
        }
    }
}
