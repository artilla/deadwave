using System.Collections;
using DeadWave;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static DeadWave.MenuTypography;

public class SplashManager : MonoBehaviour
{
    [SerializeField] MenuTypography typography;
    [SerializeField] Texture2D backdrop, shade;
    RectTransform safe, progress;
    CanvasScaler scaler;
    Text percent;
    AsyncOperation loading;

    IEnumerator Start()
    {
        if (backdrop && shade && typography?.headline)
            BuildWarning();
        yield return null;
        LoadScene();
        float elapsed = 0;
        while (loading.progress < .9f || elapsed < 3f)
        {
            elapsed += Time.unscaledDeltaTime;
            if (progress)
            {
                float value = Mathf.Clamp01(loading.progress / .9f);
                progress.anchorMax = new Vector2(value, 1);
                percent.text = $"{Mathf.RoundToInt(100 * value)}%";
                Fit();
            }
            yield return null;
        }
        loading.allowSceneActivation = true;
    }

    public void LoadScene()
    {
        if (loading != null) return;
        loading = SceneManager.LoadSceneAsync("ARMainMenu");
        loading.allowSceneActivation = false;
    }

    void Fit()
    {
        var screen = new Vector2(Mathf.Max(Screen.width, 1), Mathf.Max(Screen.height, 1));
        var area = PortraitLayout.Safe;
        scaler.referenceResolution = PortraitLayout.Active ? new Vector2(780,960) : new Vector2(1280,720);
        safe.anchorMin = area.min / screen;
        safe.anchorMax = area.max / screen;
        safe.offsetMin = safe.offsetMax = Vector2.zero;
    }

    void BuildWarning()
    {
        var canvas = new GameObject("AR safety", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.GetComponent<Canvas>().sortingOrder = 100;
        scaler = canvas.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        var picture = Fill(canvas.transform, "Police");
        Paint(picture, backdrop, Color.white);
        var crop = picture.gameObject.AddComponent<AspectRatioFitter>();
        crop.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        crop.aspectRatio = (float)backdrop.width / backdrop.height;
        Paint(Fill(canvas.transform, "Contrast"), shade, Color.white);
        safe = Fill(canvas.transform, "Safe area");
        Fit();
        typography.Logo(RectAt(safe, "Dead Wave", Vector2.up, 361, -171, 578, 210), 145);
        Write(RectAt(safe, "Genre", Vector2.up, 316, -285, 485, 58), typography.caption,
            "A R   Z O M B I E   S H O O T E R", 24, Paper);
        var warning = RectAt(safe, "Safety", Vector2.zero, 181, 296, 218, 42);
        typography.Icon(warning, Glyph.Warning, -91, 0, 36, Gold);
        Write(Fill(warning, "Title"), typography.caption, "AR SAFETY", 27, Gold, TextAnchor.MiddleRight);
        Write(RectAt(safe, "Warning", Vector2.zero, 387, 214, 630, 112), typography.body,
            "Stay aware of your surroundings.\nChildren should play with adult supervision.", 24, Color.white, TextAnchor.MiddleLeft);
        var track = Fill(safe, "Loading");
        track.anchorMax = Vector2.right;
        track.offsetMin = new Vector2(72, 48);
        track.offsetMax = new Vector2(-72, 55);
        Paint(track, null, new Color(1, 1, 1, .25f));
        progress = Fill(track, "Progress");
        Paint(progress, null, Gold);
        Write(RectAt(track, "Status", Vector2.zero, 63, 37, 126, 34), typography.caption, "LOADING", 22, Paper, TextAnchor.MiddleLeft);
        percent = Write(RectAt(track, "Percent", Vector2.right, -44, 37, 88, 34), typography.caption, "", 22, Gold, TextAnchor.MiddleRight);
    }
}
