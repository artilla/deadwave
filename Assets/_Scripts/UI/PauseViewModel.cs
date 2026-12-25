using ARFPS;
using ARZombieShooter;
using com.ootii.Messages;
using Core;
using DeadWave;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using static DeadWave.MenuTypography;

public class PauseViewModel : ViewModel
{
    public GameObject pauseButton;
    public GameObject pauseMenu;
    RectTransform safe, actions;
    RawImage backdrop;
    Text mission;

    protected override void Awake()
    {
        base.Awake();
        // The old animation activates View and writes the same CanvasGroup on every frame.
        GetComponent<Animator>().enabled = false;
        pauseMenu.SetActive(false);
        var ui = GetComponentInParent<GameUIManager>();
        var results = ui.GetComponentInChildren<CompleteViewModel>(true);
        var fonts = results.Typography;
        backdrop = Paint(Fill(transform, "Pause backdrop"), results.PauseBackdrop, Color.white);
        backdrop.raycastTarget = true;
        Paint(Fill(backdrop.transform, "Shade"), null, new Color32(5, 15, 15, 182));
        safe = Fill(backdrop.transform, "Safe area");
        actions = RectAt(safe, "Pause actions", Middle, 0, 0, 640, 720);

        for (int i = 0; i < 3; i++)
            Paint(RectAt(actions, "Stripe", Middle, -196 + 16*i, 294, 10, 27), null, Gold)
                .rectTransform.localRotation = Quaternion.Euler(0, 0, -24);
        mission = Write(RectAt(actions, "Mission", Middle, 42, 294, 380, 52), fonts.caption, "", 31, Gold);
        Write(RectAt(actions, "Title", Middle, 0, 184, 640, 154), fonts.headline, "PAUSED", 132, Paper);
        Paint(RectAt(actions, "Rule", Middle, 0, 85, 560, 2), null, new Color(1,1,1,.44f));
        Paint(RectAt(actions, "Accent", Middle, 0, 85, 84, 5), null, Gold);

        void ActionRow(string label, float y, UnityAction action, bool primary = false)
        {
            var row = RectAt(actions, label, Middle, 0, y, 560, 108);
            var button = Control(row, action);
            var ink = new Color32(10, 21, 20, 255);
            if (primary)
            {
                button.targetGraphic.color = Gold;
                fonts.Icon(row, Glyph.Play, -110, 0, 37, ink);
            }
            Write(RectAt(row, "Caption", Middle, primary ? 20 : 0, 0, 450, 82), fonts.caption,
                label, 39, primary ? (Color)ink : Paper);
        }
        ActionRow("RESUME", -10, ui.Unpause, true);
        ActionRow("MAIN MENU", -145, ui.OnHomeButton);
        ActionRow("EXIT GAME", -280, ui.OnExitButton);
        Show(false);
    }

    void Show(bool visible)
    {
        backdrop.gameObject.SetActive(visible);
        canvasGroup.alpha = visible ? 1 : 0;
        canvasGroup.interactable = canvasGroup.blocksRaycasts = visible;
        if (!visible) return;
        string mode = GameManager.PlayMode == GamePlayMode.Story ? "CAMPAIGN" : "SURVIVAL";
        GameText.Set(mission, GameText.Pair(mode, GameText.Format("DAY {0}", LevelManager.TimeController.currentDay.ToString("00"))));
        Fit();
    }

    void LateUpdate()
    {
        if (backdrop.gameObject.activeSelf) Fit();
    }

    void Fit()
    {
        var area = PortraitLayout.Safe;
        var size = new Vector2(Screen.width, Screen.height);
        if (size.x <= 0 || size.y <= 0) return;
        safe.anchorMin = area.min / size;
        safe.anchorMax = area.max / size;
        var bounds = safe.rect;
        actions.localScale = Vector3.one * Mathf.Min(bounds.width / 768, bounds.height / 786);
        backdrop.uvRect = PortraitLayout.Cover(backdrop.texture, new Rect(0,0,1,1), size.x / size.y);
    }

    protected override void OnGameStateChanged(IMessage message)
    {
        var state = (GameState)message.Data;
        pauseButton.SetActive(state.Current == GameState.State.Normal);
        Show(state.Current == GameState.State.Paused && state.Sub == GameState.SubState.Pause);
    }
}
