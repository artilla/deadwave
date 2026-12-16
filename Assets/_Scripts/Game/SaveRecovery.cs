using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

// Remains available even when the shop and HUD have not been constructed.
internal sealed class SaveRecovery : MonoBehaviour
{
    static SaveRecovery panel;
    public static bool Blocked => panel && panel.jobs.Count != 0;
    readonly Queue<(string message, Action retry, Action reset)> jobs = new();
    EventSystem suspended;
    float previousScale;
    bool confirm;

    public static void Report(Exception error, string message, Action retry, Action reset = null)
    {
        Debug.LogError(message + " " + error.Message);
        if (!panel)
        {
            panel = new GameObject("Save recovery").AddComponent<SaveRecovery>();
            DontDestroyOnLoad(panel.gameObject);
        }
        if (!Blocked) panel.previousScale = Time.timeScale;
        panel.jobs.Enqueue((message, retry, reset));
        panel.LateUpdate();
    }

    void LateUpdate()
    {
        if (!Blocked) return;
        Time.timeScale = 0;
        if (EventSystem.current)
        {
            suspended = EventSystem.current;
            suspended.enabled = false;
        }
    }

    void OnGUI()
    {
        if (!Blocked) return;
        var job = jobs.Peek();
        GUI.depth = -1000;
        var safe = Screen.safeArea;
        float scale = Mathf.Min(safe.width / 400f, safe.height / 280f);
        if (scale <= 0) return;
        var old = GUI.matrix;
        GUI.matrix = Matrix4x4.TRS(new Vector3(safe.center.x, Screen.height - safe.center.y), Quaternion.identity, Vector3.one * scale);
        var label = new GUIStyle(GUI.skin.label) { fontSize = 18, wordWrap = true, alignment = TextAnchor.MiddleCenter };
        var button = new GUIStyle(GUI.skin.button) { fontSize = 18 };
        GUI.color = new Color(.06f,.08f,.10f,1);
        GUI.DrawTexture(new Rect(-194,-118,388,236), Texture2D.whiteTexture);
        GUI.color = Color.white;
        GUI.Label(new Rect(-176,-106,352,120), confirm ? "Start fresh for this data? The old file will be kept but no longer used." : job.message, label);
        bool retry = GUI.Button(new Rect(-172,36,job.reset == null ? 344 : 164,56), confirm ? "Cancel" : "Retry", button);
        bool reset = job.reset != null && GUI.Button(new Rect(8,36,164,56), confirm ? "Start fresh" : "Reset options", button);
        GUI.matrix = old;
        if (!retry && !reset) return;
        if (reset != confirm) { confirm = reset; return; }
        confirm = false;
        jobs.Dequeue();
        if (!Blocked)
        {
            var ui = ARZombieShooter.GameUIManager.instance;
            bool paused = ui && (ui.stateMain == Core.GameState.State.Paused ||
                                 ui.stateMain == Core.GameState.State.GameOver);
            Time.timeScale = paused ? 0 : previousScale;
            if (suspended) suspended.enabled = true;
        }
        try { (reset ? job.reset : job.retry)(); }
        catch (Exception ex) { Report(ex, job.message, job.retry, job.reset); }
    }
}
